using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Championship.Editor {
public static partial class ArenaBuilder {
    const string Root="Assets/Arena/";
    public const string ScenePath=Root+"Championship.unity";
    static readonly V U=V.up, X=V.right, Z=V.forward;
    static readonly Dictionary<string,Material> mats=new();
    static T Asset<T>(string path) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
    static T Store<T>(T source,string path) where T:UnityEngine.Object {
        var asset=Asset<T>(path);
        if(!asset){AssetDatabase.CreateAsset(source,path);return source;}
        EditorUtility.CopySerialized(source,asset);
        UnityEngine.Object.DestroyImmediate(source);EditorUtility.SetDirty(asset);return asset;
    }
    static GameObject Node(string name,Transform parent=null) {
        var g=new GameObject(name);g.transform.SetParent(parent,false);return g;
    }
    static GameObject Link(GameObject obj,Transform parent) =>
        (GameObject)PrefabUtility.InstantiatePrefab(obj,parent);
    static GameObject Module(GameObject obj) {
        var result=PrefabUtility.SaveAsPrefabAsset(obj,Root+"Prefabs/"+obj.name+".prefab");
        UnityEngine.Object.DestroyImmediate(obj);return result;
    }
    static Color Hex(string code){ColorUtility.TryParseHtmlString("#"+code,out var c);return c;}
    static void Finish(string key,Material m) {
        m.name=key;m.enableInstancing=true;
        mats[key]=Store(m,Root+"Materials/"+key+".mat");
    }
    static void Surface(string key,string tint,string map,float smooth,float metal=0,float bump=.36f) {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor",Hex(tint));
        m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
        if(map!=null) {
            Texture2D T(string file)=>Asset<Texture2D>("Assets/Textures/Arena/"+file+".png");
            m.SetTexture("_BaseMap",T("BaseColor/"+map+"_Tint"));
            m.SetTexture("_BumpMap",T("Normal/"+map+"_N"));
            m.SetFloat("_BumpScale",bump);m.EnableKeyword("_NORMALMAP");
            var mask=T("Metallic/"+map+"_MOS");
            m.SetTexture("_OcclusionMap",mask);m.EnableKeyword("_OCCLUSIONMAP");
            m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        Finish(key,m);
    }
    static void LED(string key,string color="ffffff",bool graphic=true) {
        var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        if(graphic)m.SetTexture("_BaseMap",Asset<Texture2D>(Root+"Textures/"+key+".png"));
        m.SetColor("_BaseColor",Hex(color));
        if(key=="Digits")m.SetTextureScale("_BaseMap",new Vector2(.1f,1));
        Finish(key,m);
    }
    static void Library() {
        Surface("Royal","0954a4","Polymer",.85f);Surface("Cobalt","0a4083","Polymer",.87f);
        Surface("Marine","0c4088","Polymer",.8f);Surface("Sky","1475be","Polymer",.82f);
        Surface("Apron","008ebb","Sport",.98f,0,.25f);Surface("Clay","f44c12","Sport",.96f,0,.24f);
        Surface("White","fffdf8","Polymer",.62f);
        Surface("Vermilion","dc2238","Polymer",.8f);Surface("Concrete","99a9bd","Concrete",.94f);
        Surface("Underseat","546479","Concrete",.86f);
        Surface("Ash","667387","Concrete",.95f);Surface("Wall","475469","Acoustic",.85f);
        Surface("Graphite","526681","Steel",.76f);Surface("Rib","a5b8cc","Steel",.75f);
        Surface("Silver","d8e2e9","Steel",.92f);Surface("Smoke","293849","Steel",.84f);
        Surface("Black","10192b",null,.3f,.22f);Surface("Ink","0d2443","Polymer",.6f);
        Surface("SteelBlue","284e74","Steel",.86f);
        LED("Ice","6ce6ff",false);LED("Pearl","effaff",false);LED("Amber","ffc667",false);
        for(int i=0;i<4;i++)LED("Ribbon"+i);
        for(int i=0;i<8;i++)LED("Gate"+i);
        LED("Matrix0");LED("Matrix1");LED("Digits");
        var clear=new Material(Shader.Find("Championship/Court clearcoat"));
        clear.SetTexture("_BumpMap",Asset<Texture2D>("Assets/Textures/Arena/Normal/Sport_N.png"));
        Finish("Clearcoat",clear);
        Finish("Weave",new Material(Shader.Find("Championship/Weave")));
    }
    // Mesh batches retain local module pivots. UV units are metres unless a display fills its quad.
    class Batch {
        readonly List<V> vertices=new();
        readonly List<Vector2> uv=new();
        readonly Dictionary<string,List<int>> faces=new();
        public void Quad(string mat,V a,V b,V c,V d,bool screen=false) {
            int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            float w=screen?1:V.Distance(a,b)*.5f,h=screen?1:V.Distance(a,d)*.5f;
            uv.Add(Vector2.zero);uv.Add(new Vector2(w,0));uv.Add(new Vector2(w,h));uv.Add(new Vector2(0,h));
            if(!faces.TryGetValue(mat,out var f))faces[mat]=f=new List<int>();
            f.Add(i);f.Add(i+1);f.Add(i+2);f.Add(i);f.Add(i+2);f.Add(i+3);
        }
        public void Display(string mat,V center,V right,V up) {
            // Front faces the viewer, opposite the right cross up axis.
            var a=center-right*.5f-up*.5f;int n=vertices.Count;
            Quad(mat,a,a+up,a+up+right,a+right,true);
            uv[n+1]=Vector2.up;uv[n+3]=Vector2.right;
        }
        public void Box(string m,V p,V size)=>Solid(m,p,X*size.x,U*size.y,Z*size.z);
        public void Solid(string m,V p,V x,V y,V z) {
            if(V.Dot(V.Cross(x,y),z)<0)z=-z;
            V o=p-(x+y+z)*.5f, f=o+x+y+z;
            Quad(m,o,o+y,o+y+x,o+x);Quad(m,f,f-x,f-x-y,f-y);
            Quad(m,o,o+z,o+z+y,o+y);Quad(m,f,f-y,f-y-z,f-z);
            Quad(m,o,o+x,o+x+z,o+z);Quad(m,f,f-z,f-z-x,f-x);
        }
        public void Beam(string mat,V a,V b,float width,float depth=0) {
            V u=(b-a).normalized,r=V.Cross(u,Abs(u.y)>.98f?Z:U).normalized;
            Solid(mat,(a+b)*.5f,b-a,V.Cross(r,u)*(depth>0?depth:width),r*width);
        }
        public void Pipe(string mat,V a,V b,float radius,int sides=10){
            V u=(b-a).normalized,r=V.Cross(u,Abs(u.y)>.98f?Z:U).normalized*radius;
            V t=V.Cross(u,r),prev=r;
            for(int j=1;j<=sides;j++){
                float angle=j*2*PI/sides;V next=r*Cos(angle)+t*Sin(angle);
                Quad(mat,a+prev,a+next,b+next,b+prev);prev=next;
            }
        }
        public Renderer Bake(string section,string name,Transform parent,bool shadows=true) {
            string path=Root+"Generated/"+section+"/"+name+".asset";
            var mesh=Asset<Mesh>(path);
            if(mesh)mesh.Clear(false);
            else mesh=new Mesh{name=name};
            mesh.indexFormat=vertices.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=faces.Count;
            int n=0;foreach(var f in faces.Values)mesh.SetTriangles(f,n++,false);
            mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
            var g=Node(name,parent);
            if(!AssetDatabase.Contains(mesh))AssetDatabase.CreateAsset(mesh,path);
            else EditorUtility.SetDirty(mesh);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var rend=g.AddComponent<MeshRenderer>();rend.sharedMaterials=faces.Keys.Select(k=>mats[k]).ToArray();
            if(!shadows)rend.shadowCastingMode=ShadowCastingMode.Off;
            return rend;
        }
    }
    static V Ray(float a)=>new V(Sin(a),0,Cos(a));
    static V Tangent(float a)=>new V(Cos(a),0,-Sin(a));
    static void Place(GameObject g,V p,float yaw=0) {
        g.transform.localPosition=p;g.transform.localRotation=Quaternion.Euler(0,yaw,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);
    }
}
}
