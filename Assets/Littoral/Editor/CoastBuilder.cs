using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.Linq;
using Random=UnityEngine.Random;
namespace Littoral.Editor {
public static partial class Bake {
    static Mesh rounded;
    static void Pebble(Vector3 p,Vector3 size,Material mat){
        if(!rounded){
            var v=new List<Vector3>();var tr=new List<int>();
            for(int r=0;r<=6;r++)for(int k=0;k<9;k++){
                float a=k*2*Mathf.PI/9,b=r*Mathf.PI/6;
                v.Add(.5f*new Vector3(Mathf.Sin(a)*Mathf.Sin(b),Mathf.Cos(b),Mathf.Cos(a)*Mathf.Sin(b)));
                int j=r*9+k,h=r*9+(k+1)%9;
                if(r>0)tr.AddRange(new[]{j-9,j,h,h,h-9,j-9});
            }
            rounded=new Mesh();rounded.SetVertices(v);rounded.SetTriangles(tr,0);rounded.RecalculateNormals();
        }
        var g=Box("Oval",p,size,mat);g.GetComponent<MeshFilter>().sharedMesh=rounded;
    }
    static void Palm(Vector3 p,float size){
        var wood=Mat("Coir","876247");var leaf=Mat("Frond","327446");var light=Mat("Sunleaf","71a535");
        Vector3 start=p;float lean=Random.Range(-.24f,.24f);
        for(int j=0;j<10;j++){
            Vector3 next=start+new Vector3(lean*(1-j*.07f),.56f,.037f)*size;
            Rod(start,next,(.31f-j*.014f)*size,wood);start=next;
        }
        for(int j=0;j<13;j++){
            Vector3 axis=Quaternion.AngleAxis(j*137.5f,Vector3.up)*Vector3.forward;
            Vector3 tangent=Vector3.Cross(axis,Vector3.up);
            float length=Random.Range(1.7f,3.5f)*size,rise=(j*.19f-1.4f)*size;
            var material=j%3==0?light:leaf;
            Vector3 prev=start;
            for(int k=1;k<=10;k++){
                float t=k*.1f;
                Vector3 mid=start+axis*length*t+Vector3.up*(rise*t+Mathf.Sin(t*2.95f)*size*.91f);
                Rod(prev,mid,.044f*size,material);
                foreach(int s in new[]{-1,1}){
                    Vector3 tip=mid+(.33f*axis+tangent*s*.54f-Vector3.up*.34f)*size*Mathf.Sin(.15f+t*2.94f);
                    var blade=Rod(mid,tip,.124f*size,material);var sc=blade.transform.localScale;sc.z=.025f*size;blade.transform.localScale=sc;
                }
                prev=mid;
            }
        }
    }
    static void Board(Match m){
        var board=new GameObject("Electronic score");host=board.transform;
        var sign=board.AddComponent<CourtsideScore>();sign.match=m;var all=new List<Renderer>();
        var dark=Mat("Steel","102f42");var blue=Mat("Ice","38deff",0,true);var orange=Mat("Fire","ff7c48",0,true);
        Box("Housing",Vector3.zero,new Vector3(3.1f,1.3f,.14f),dark);
        for(int i=0;i<4;i++){
            float x=(i-1.5f)*.59f+(i<2?-.15f:.15f);
            for(int j=0;j<7;j++){
                bool flat=j==0||j==3||j==6;
                float dx=flat?0:j<3?.19f:-.19f;
                float dy=j==0?.42f:j==3?-.42f:j==6?0:j==5||j==1?.21f:-.21f;
                all.Add(Box("LED",new Vector3(x+dx,dy,-.08f),flat?new Vector3(.34f,.053f,.022f):new Vector3(.055f,.35f,.022f),i<2?blue:orange).GetComponent<Renderer>());
            }
        }
        sign.bars=all.ToArray();foreach(int i in new[]{-1,1})Box("Support",new Vector3(i,-1.15f,0),new Vector3(.08f,2.2f,.08f),dark);
        host.position=new Vector3(-6.5f,2.2f,9.75f);host.rotation=Quaternion.Euler(0,-25,0);
    }
    static void Stands(int side){
        var steel=Mat("Steel","102f42");var white=Mat("Canvas","fff7e8");var blue=Mat("Seats","1d8197");var banner=Mat("Apron","0c4053");
        var clothes=new[]{white,Mat("Peach","ef6543"),Mat("CoastGold","ffbe36"),blue,Mat("Indigo","355f97")};
        var skin=new[]{Mat("Tan","a36246"),Mat("Bronze","744635"),Mat("Rose","d0936a"),Mat("Clay","bf8152")};
        host=new GameObject("Beach terrace").transform;
        for(int row=0;row<4;row++){
            float x=(10.7f+row*.84f)*side;float y=.46f+row*.48f;
            Box("Tier",new Vector3(x,y*.5f,0),new Vector3(.85f,y,21.4f),row%2==0?blue:steel);
            for(int j=-15;j<=15;j++){
                if(j==0 || Random.value<.23f)continue;
                float z=j*.666f+Random.Range(-.06f,.06f),h=Random.Range(.84f,1.1f);
                Vector3 p=new Vector3(x,y,z);var complexion=skin[Random.Range(0,4)];
                var shirt=clothes[Random.Range(0,clothes.Length)];
                Pebble(p+Vector3.up*.35f*h,new Vector3(.34f,.69f*h,.44f),shirt);
                Pebble(p+new Vector3(-side*.045f,.78f*h,0),new Vector3(.23f,.29f,.24f),complexion);
                Pebble(p+new Vector3(-side*.02f,.853f*h,0),new Vector3(.255f,.16f,.253f),Random.value<.8f?steel:shirt);
                foreach(int k in new[]{-1,1}){
                    Vector3 knee=p+new Vector3(-side*.38f,.09f,k*.12f);
                    Rod(p+new Vector3(0,.11f,k*.1f),knee,.16f,steel);Rod(knee,knee+new Vector3(-side*.12f,-.36f,0),.1f,complexion);
                    Rod(p+new Vector3(0,.55f*h,k*.21f),knee+Vector3.up*.13f,.092f,complexion);
                }
            }
        }
        Box("Rail",new Vector3(9.4f*side,.48f,0),new Vector3(.11f,.96f,22),banner);
        for(int j=0;j<11;j++)Box("Hooping",new Vector3(9.33f*side,.89f,j*2-10),new Vector3(.065f,.12f,1.99f),j%2==0?white:clothes[2]);
        for(int j=-1;j<=1;j++){
            float z=j*6.5f;
            Rod(new Vector3(side*13.58f,1,z),new Vector3(side*13.58f,4.62f,z),.084f,steel);
            var shade=Box("Canopy",new Vector3(side*12.38f,4.62f,z),new Vector3(3.62f,.08f,6.21f),white);shade.transform.Rotate(0,0,-side*8);
        }
        Combine(host,"Terrace"+(side>0?"E":"W"));
        var lod=host.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.045f,host.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
        Prefab(host.gameObject,side>0?"East stand":"West stand");Instance(side>0?"East stand":"West stand");
    }
    static partial void Dress(Match m){
        mats.Clear();Random.InitState(405);
        var hud=m.gameObject.AddComponent<MatchHud>();hud.m=m;
        hud.display=Get<Font>("UI/BarlowCondensed-BoldItalic.ttf");hud.body=Get<Font>("UI/BarlowCondensed-SemiBold.ttf");
        hud.fade=Tex("MenuShade",256,4,(x,y)=>new Color(.012f,.077f,.135f,Mathf.SmoothStep(.975f,0,Mathf.InverseLerp(.33f,.96f,x))));
        hud.emblem=Tex("Badge",128,128,(x,y)=>{
            float a=x-.5f,b=y-.5f;float r=Mathf.Sqrt(a*a+b*b);if(r>.48f)return Color.clear;
            float f=Mathf.Atan2(b,a)+r*1.6f;float dist=Mathf.Abs(Mathf.Sin(f*1.5f));
            return dist*r<.036f && r<.415f?Color.clear:Hex("d7fe36");
        });
        foreach(string item in new[]{"MenuShade","Badge"}){
            var ti=(TextureImporter)AssetImporter.GetAtPath(Base+"Textures/"+item+".png");ti.wrapMode=TextureWrapMode.Clamp;ti.alphaIsTransparency=true;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.SaveAndReimport();
        }
        var sky=Save(new Material(Shader.Find("Littoral/Sky")),"Materials/Day.mat");RenderSettings.skybox=sky;
        host=new GameObject("Coastline").transform;
        Box("Atlantic",new Vector3(0,-.24f,0),new Vector3(490,.08f,490),Save(new Material(Shader.Find("Littoral/Sea")),"Materials/Turquoise.mat"));
        var island=Mat("Hills","518780");
        for(int i=0;i<18;i++){
            float x=Random.Range(24f,67f)*(i%2==0?1:-1);
            Pebble(new Vector3(x,-4,Random.Range(52,78)*(i%3==0?-1:1)),new Vector3(Random.Range(19,45),Random.Range(11,32),32),island);
        }
        for(int i=0;i<12;i++){
            float side=i%2==0?1:-1,z=i<6?1:-1;
            Palm(new Vector3(side*Random.Range(6.9f,17.5f),0,z*Random.Range(13.8f,22.4f)),Random.Range(.78f,1.72f));
        }
        var pole=Mat("Steel","102f42");var bright=Mat("Light","fcf5dc",0,true);
        foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
            Vector3 p=new Vector3(11.3f*side,0,12*end);
            Rod(p,p+Vector3.up*8.65f,.1f,pole);Box("Floodlight",p+Vector3.up*8.54f,new Vector3(1.84f,.86f,.19f),pole);
            for(int j=0;j<5;j++)for(int k=0;k<2;k++)Box("Lamp",p+new Vector3((j-2)*.345f,8.38f+.32f*k,-.12f*end),new Vector3(.26f,.24f,.08f),bright);
        }
        for(int i=0;i<7;i++){
            float z=Random.Range(36,60)*(i%2==0?1:-1);
            Vector3 p=new Vector3(Random.Range(-23,23),0,z);
            Pebble(p,new Vector3(3.5f,.68f,1),pole);Rod(p,p+Vector3.up*4.1f,.055f,pole);
            for(int j=0;j<28;j++)Box("Sail",p+new Vector3(.88f-j*.03f,.38f+j*.131f,0),new Vector3(1.68f-.059f*j,.145f,.04f),bright);
        }
        Combine(host,"Shore");Prefab(host.gameObject,"Coast");Instance("Coast");
        Stands(-1);Stands(1);Board(m);
        var vol=new GameObject("Afternoon grade").AddComponent<Volume>();vol.isGlobal=true;
        var prof=ScriptableObject.CreateInstance<VolumeProfile>();
        var film=prof.Add<Tonemapping>();film.mode.Override(TonemappingMode.Neutral);
        var color=prof.Add<ColorAdjustments>();color.contrast.Override(8);color.saturation.Override(7);
        vol.sharedProfile=Save(prof,"Settings/Sun.asset");
        foreach(var part in vol.sharedProfile.components)if(!AssetDatabase.Contains(part))AssetDatabase.AddObjectToAsset(part,vol.sharedProfile);
        EditorUtility.SetDirty(vol.sharedProfile);
    }
}}
