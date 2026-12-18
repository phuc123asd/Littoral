using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace Championship.Editor {
public static partial class ArenaBuilder {
    static readonly Dictionary<string,GameObject> parts=new();
    static void Studio(string category,string name,V dimensions){
        Texture2D Map(string suffix){
            string path=Root+"Textures/"+name+suffix+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(suffix=="Normal" && importer.textureType!=TextureImporterType.NormalMap){
                importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();
            }
            if(suffix=="Mask" && importer.sRGBTexture){importer.sRGBTexture=false;importer.SaveAndReimport();}
            return Asset<Texture2D>(path);
        }
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetTexture("_BaseMap",Map("Albedo"));mat.SetTexture("_BumpMap",Map("Normal"));
        mat.SetTexture("_MetallicGlossMap",Map("Mask"));mat.SetFloat("_Smoothness",.82f);
        mat.SetFloat("_BumpScale",.52f);mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        Finish("Studio "+name,mat);
        var obj=Node("Studio "+name);
        var mesh=Asset<GameObject>(Root+"Generated/"+category+"/Studio"+name+".fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
        var visual=Node(name,obj.transform);
        visual.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=visual.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[obj.name];
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var s=mesh.bounds.size;
        Debug.Log("ARENA "+name+" FBX "+s.ToString("F4")+" triangles "+mesh.triangles.Length/3);
        visual.transform.localScale=new V(dimensions.x/s.x,dimensions.y/s.y,dimensions.z/s.z);
        visual.transform.localRotation=Quaternion.Euler(0,180,0);
        visual.transform.localPosition=-V.Scale(mesh.bounds.center,visual.transform.localScale).y*U+U*dimensions.y*.5f;
        if(name=="VIP"){
            var proxy=new Batch();Seat(proxy,V.zero,X,Z,"Cobalt",false);
            var far=proxy.Bake("Seating","Club distance",obj.transform,false);
            var lod=obj.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.055f,new[]{renderer}),new LOD(.001f,new[]{far})});lod.RecalculateBounds();
        }
        parts[name]=Module(obj);
    }
    static GameObject Prop(string name,Transform parent,V p,float yaw=0) {
        var obj=Link(parts[name],parent);Place(obj,p,yaw);return obj;
    }
    static void Models(){
        Studio("Seating","VIP",new V(.59f,1.04f,.59f));
        Studio("Architecture","Gate",new V(2.73f,2.34f,.49f));
        Studio("Lighting","Lamp",new V(.92f,.62f,.45f));
        Studio("VolleyballEquipment","Cart",new V(.72f,1.13f,.72f));
        Studio("Roof","Truss",new V(5.98f,1.36f,.33f));
        Studio("LED","Board",new V(7.65f,4.47f,7.65f));
    }
    static void Shell(Transform parent) {
        var shell=Node("01  •  ROOT   /   Original dome",parent);
        foreach(var pair in new[]{"Roof/Dome:Smoke","Roof/Radial:Graphite","Roof/Rings:Rib","Architecture/Scrim:Wall","Architecture/Piers:Rib","Architecture/Portals:Graphite","Architecture/Footings:Ash","Architecture/Doors:Black"}){
            var kv=pair.Split(':');
            var f=Link(Asset<GameObject>(Root+"Generated/"+kv[0]+".fbx"),shell.transform);
            foreach(var r in f.GetComponentsInChildren<Renderer>()){
                r.sharedMaterial=mats[kv[1]];r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                Debug.Log("ARENA "+kv[0]+" "+r.bounds);
            }
        }
        var b=new Batch();
        for(int i=0;i<48;i++) {
            float a=i*PI/24,ang=a+PI/48;
            V c=Ray(ang)*51.56f,t=Tangent(ang),n=Ray(ang);
            b.Solid("Graphite",c+U*18.1f,t*6.81f,U*3.73f,n*.15f);
            b.Solid("Wall",c+U*18.02f-n*.12f,t*6.55f,U*3.28f,n*.13f);
            for(int j=0;j<13;j++)b.Solid("Smoke",c+U*18f+t*(j-6)*.49f-n*.24f,t*.095f,U*3.21f,n*.18f);
            b.Solid("Pearl",c+U*19.52f-n*.39f,t*6.58f,U*.24f,n*.11f);
            b.Solid("Ice",c+U*16.63f-n*.39f,t*6.58f,U*.073f,n*.13f);
            b.Solid("Rib",Ray(a)*51.13f+U*17.96f,Tangent(a)*.25f,U*4.35f,Ray(a)*.37f);
        }
        b.Bake("Architecture","Upper acoustic bays",shell.transform,false);
        for(int k=0;k<8;k++){
            float a=k*PI/4;
            foreach(int j in new[]{0,Split}){
                float h=j==0?0:Rise(j-1);
                V pos=(Corner(a-PI/24,Run(j),h)+Corner(a+PI/24,Run(j),h))*.5f;
                V z=V.Cross((Corner(a+PI/24,Run(j),h)-pos).normalized,U);
                Prop("Gate",shell.transform,pos+z*5.10f,Atan2(z.x,z.z)*Rad2Deg);
            }
        }
        for(int i=-1;i<=1;i+=2){
            var section=Node("Club  /  "+(i>0?"East":"West"),shell.transform);
            for(int j=-4;j<=4;j++)if(j!=0&&Abs(j)>2)Prop("VIP",section.transform,new V(i*(14.65f+Run(Split)+.41f)*Cos(PI/24),Rise(Split),j*.65f),90*i);
        }
    }
}
}
