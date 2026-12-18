using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Random=UnityEngine.Random;
using Object=UnityEngine.Object;
namespace Littoral.Editor {
public static partial class Bake {
    static readonly Dictionary<string,Material> mats=new();
    static Color Hex(string code){ColorUtility.TryParseHtmlString("#"+code,out var c);return c;}
    static T Save<T>(T asset,string path) where T:Object {
        string full=Base+path;
        var old=AssetDatabase.LoadAssetAtPath<T>(full);
        if(!old) {AssetDatabase.CreateAsset(asset,full);return asset;}
        EditorUtility.CopySerialized(asset,old);
        EditorUtility.SetDirty(old); return old;
    }
    static Material Mat(string name,string color,float gloss=.18f,bool unlit=false){
        if(mats.TryGetValue(name,out var m))return m;
        m=new Material(Shader.Find("Universal Render Pipeline/"+(unlit?"Unlit":"Lit"))){name=name,enableInstancing=true};
        m.SetColor("_BaseColor",Hex(color));if(!unlit)m.SetFloat("_Smoothness",gloss);
        return mats[name]=Save(m,"Materials/"+name+".mat");
    }
    static Texture2D Tex(string name,int w,int h,System.Func<float,float,Color> fn,bool normal=false){
        var t=new Texture2D(w,h,TextureFormat.RGBA32,true);
        Color32[] pix=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)pix[y*w+x]=fn((float)x/w,(float)y/h);
        t.SetPixels32(pix); t.Apply();
        string path=Base+"Textures/"+name+".png";
        File.WriteAllBytes(path,t.EncodeToPNG()); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        ti.anisoLevel=8;ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static void Bump(Material m,Texture2D t,float scale){m.EnableKeyword("_NORMALMAP");m.SetTexture("_BumpMap",t);m.SetFloat("_BumpScale",scale); EditorUtility.SetDirty(m);}
    static Transform host;
    static GameObject Shape(string name,PrimitiveType type,Vector3 p,Vector3 size,Material mat,bool solid=false){
        var g=GameObject.CreatePrimitive(type);g.name=name; g.transform.SetParent(host,false);g.transform.localPosition=p;g.transform.localScale=size;
        var r=g.GetComponent<Renderer>();r.sharedMaterial=mat;
        if(!solid) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Box(string n,Vector3 p,Vector3 s,Material m,bool solid=false)=>Shape(n,PrimitiveType.Cube,p,s,m,solid);
    static GameObject Rod(Vector3 a,Vector3 b,float width,Material mat){
        var g=Box(mat.name,(a+b)/2,new Vector3(width,(b-a).magnitude,width),mat);
        g.transform.up=(b-a).normalized;return g;
    }
    static GameObject Prefab(GameObject g,string name){
        var p=PrefabUtility.SaveAsPrefabAsset(g,Base+"Prefabs/"+name+".prefab");Object.DestroyImmediate(g);return p;
    }
    static void Combine(Transform parent,string label){
        var groups=parent.GetComponentsInChildren<MeshRenderer>().GroupBy(r=>r.sharedMaterial).ToArray();
        foreach(var group in groups){
            var mesh=new Mesh{name=label+group.Key.name,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(group.Select(r=>new CombineInstance{mesh=r.GetComponent<MeshFilter>().sharedMesh,transform=parent.worldToLocalMatrix*r.localToWorldMatrix}).ToArray());
            foreach(var r in group)Object.DestroyImmediate(r.gameObject);
            var go=new GameObject(mesh.name);go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=Save(mesh,"Prefabs/"+mesh.name+".asset");
            go.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
        }
    }
    static void BuildBall(){
        host=null;
        var ballMat=Mat("MatchBall","ffffff",.32f);
        var gold=Hex("ffcb21");var blue=Hex("123884");
        ballMat.mainTexture=Tex("Panels",1024,512,(u,v)=>{
            float a=u*6+.54f*Mathf.Sin(v*6.283f),b=v*3+.18f*Mathf.Sin(u*12.566f);
            int patch=(Mathf.FloorToInt(a)+Mathf.FloorToInt(b)+6)%3;
            float seam=Mathf.Min(Mathf.Abs(a-Mathf.Round(a)),Mathf.Abs(b-Mathf.Round(b)));
            return (patch==0?gold:patch==1?blue:Color.white)*(seam<.009f?.42f:Random.Range(.94f,1f));
        });
        var g=Shape("Match ball",PrimitiveType.Sphere,Vector3.up*2,Vector3.one*(2*Court.Radius),ballMat,true);
        var rb=g.AddComponent<Rigidbody>();rb.mass=.27f;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.angularDamping=0;
        var bounce=Save(new PhysicsMaterial("Leather"){bounciness=.38f,dynamicFriction=.42f,bounceCombine=PhysicsMaterialCombine.Maximum},"Materials/Ball.physicMaterial");
        g.GetComponent<Collider>().sharedMaterial=bounce;
        g.AddComponent<VolleyBall>().body=rb;
        Prefab(g,"Ball");
    }
    public static void Foundation(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Random.InitState(4091);mats.Clear();
        var g=new GameObject("Praia do Sol");host=g.transform;
        var sand=Mat("Quartz","ffffff",.07f);
        sand.mainTexture=Tex("Quartz",1024,1024,(u,v)=>{
            float Periodic(float f){
                float ax=u*f,ay=v*f;
                float x=Mathf.SmoothStep(0,1,u),y=Mathf.SmoothStep(0,1,v);
                return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(ax,ay),Mathf.PerlinNoise(ax-f,ay),x),
                    Mathf.Lerp(Mathf.PerlinNoise(ax,ay-f),Mathf.PerlinNoise(ax-f,ay-f),x),y);
            }
            float n=Periodic(8)*.58f+Periodic(29)*.28f+Periodic(96)*.14f, grain=Random.Range(-.09f,.09f);
            float ripple=Mathf.Sin(113.09734f*u+3*Mathf.Sin(v*12.56637f)+n*10)*.026f;
            return Color.Lerp(Hex("c29f72"),Hex("ffeac3"),Mathf.Clamp01(.16f+n*.68f+grain*2+ripple))*(1+grain);
        });
        sand.mainTextureScale=new Vector2(12,13);
        Bump(sand,Tex("Granules",512,512,(u,v)=>new Color(.5f+Random.Range(-.24f,.24f),.5f+Random.Range(-.22f,.22f),1),true),.44f);
        Box("Sand",new Vector3(0,-.16f,0),new Vector3(48,.32f,52),sand,true);
        var line=Mat("Boundary","0071b2");var white=Mat("Canvas","fff7e8");var dark=Mat("Cord","152734");var yellow=Mat("Post padding","ffb51b");
        for(int i=-1;i<=1;i+=2){
            Box("Sideline",new Vector3(3.975f*i,.007f,0),new Vector3(.05f,.012f,16),line);
            Box("Baseline",new Vector3(0,.007f,7.975f*i),new Vector3(8,.012f,.05f),line);
            Shape("Padded post",PrimitiveType.Cylinder,new Vector3(i*4.95f,1.31f,0),new Vector3(.23f,1.31f,.23f),yellow,true);
            for(int j=0;j<3;j++) Shape("Band",PrimitiveType.Cylinder,new Vector3(i*4.95f,.2f+j*1.14f,0),new Vector3(.24f,.046f,.24f),dark);
            for(int j=0;j<9;j++)Box("Antenna",new Vector3(i*4,2.38f+j*.1f,0),new Vector3(.023f,.101f,.023f),j%2==0?Mat("Signal","ff4321"):white);
            Box("Side tape",new Vector3(i*4,1.93f,0),new Vector3(.05f,1,.026f),white);
        }
        var net=new GameObject("Net");net.transform.SetParent(host,false);var nc=net.AddComponent<BoxCollider>();
        nc.center=new Vector3(0,1.93f,0);nc.size=new Vector3(8.5f,1,.035f);
        nc.sharedMaterial=Save(new PhysicsMaterial("Mesh"){bounciness=.06f,bounceCombine=PhysicsMaterialCombine.Minimum},"Materials/Mesh.physicMaterial");
        host=net.transform;
        for(int j=0;j<=85;j++)Box("Thread",new Vector3(j*.1f-4.25f,1.93f,0),new Vector3(.006f,1,.006f),dark);
        for(int j=0;j<=10;j++)Box("Thread",new Vector3(0,1.43f+.1f*j,0),new Vector3(8.5f,.006f,.006f),dark);
        foreach(float y in new[]{1.46f,2.3975f})Box("Tape",new Vector3(0,y,0),new Vector3(9.88f,.065f,.024f),white);
        Combine(host,"Weave");
        host.Find("WeaveCord").GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        var sheet=Shape("Woven grid",PrimitiveType.Quad,new Vector3(0,1.93f,0),new Vector3(8.5f,1,1),
            Save(new Material(Shader.Find("Littoral/Weave")),"Materials/Weave.mat"));
        sheet.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        host=g.transform;
        var umpire=new GameObject("Referee stand");umpire.transform.SetParent(host,false);host=umpire.transform;
        foreach(float z in new[]{-.32f,.32f}){Rod(new Vector3(5.4f,0,z),new Vector3(5.4f,2,z),.045f,white);Rod(new Vector3(6.1f,0,z),new Vector3(5.78f,2,z),.045f,white);}
        for(int j=0;j<6;j++)Box("Rung",new Vector3(6.1f-j*.04f,.24f*j+.1f,0),new Vector3(.06f,.05f,.66f),white);
        Box("Platform",new Vector3(5.64f,1.44f,0),new Vector3(.65f,.09f,.77f),dark);
        Combine(host,"Chair");
        Prefab(g,"Court");BuildBall();
        if(!Get<MatchSettings>("Settings/Match.asset"))Save(ScriptableObject.CreateInstance<MatchSettings>(),"Settings/Match.asset");
        AssetDatabase.SaveAssets();
        var court=(GameObject)PrefabUtility.InstantiatePrefab(Get<GameObject>("Prefabs/Court.prefab"));
        var ball=((GameObject)PrefabUtility.InstantiatePrefab(Get<GameObject>("Prefabs/Ball.prefab"))).GetComponent<VolleyBall>();
        Physics.simulationMode=SimulationMode.Script;Physics.SyncTransforms();
        ball.Hold(new Vector3(0,2,-2));ball.Launch(new Vector3(0,1,9),Vector3.zero);
        bool bounced=false, reversed=false;
        for(int i=0;i<110;i++){ball.Step();Physics.Simulate(Court.Step);
            reversed|=ball.Speed.z<-.2f; bounced|=ball.Position.y<.22f && ball.Speed.y>.5f;
        }
        Debug.Log("LITTORAL court check "+court.GetComponentsInChildren<Collider>().Length+" net "+reversed+" sand "+bounced+" end "+ball.Position);
        if(!reversed || !bounced)throw new System.Exception("Collider check failed");
        ball.Hold(new Vector3(1,2,-7)); var spin=Vector3.right*12;
        var target=new Vector3(-2,Court.Radius,6);
        ball.Launch(VolleyBall.Solve(ball.Position,target,1.65f,spin),spin);
        var prediction=ball.Predict(Court.Radius,out float eta);
        for(int i=0;i<164;i++){ball.Step();Physics.Simulate(Court.Step);}
        Debug.Log("LITTORAL predicted "+prediction+" eta "+eta+" measured before bounce "+ball.Position);
        if(Vector3.Distance(ball.Position,target)>.22f)throw new System.Exception("Ballistics mismatch");
        Physics.simulationMode=SimulationMode.FixedUpdate;
    }
}}
