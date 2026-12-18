using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using Littoral;

namespace Championship.Editor {
public static partial class ArenaBuilder {
    static void CourtKit(Match m,Transform arena) {
        var court=GameObject.Find("Court");
        PrefabUtility.UnpackPrefabInstance(court,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        court.name="05  •  Competition floor";court.transform.SetParent(arena);
        var net=court.AddComponent<CompetitionNet>();
        var assembly=Node("Adjustable net   •   9.50 m",court.transform).transform;net.assembly=assembly;
        foreach(Transform t in court.GetComponentsInChildren<Transform>().Where(t=>t.parent==court.transform).ToArray()){
            V p=t.localPosition;
            switch(t.name) {
                case "Sand":t.GetComponent<MeshRenderer>().enabled=false;break;
                case "Baseline":case "Sideline":Object.DestroyImmediate(t.gameObject);break;
                case "Padded post":case "Band":
                    t.localPosition=new V(Sign(p.x)*5.5f,p.y,p.z);
                    t.GetComponent<Renderer>().sharedMaterial=mats[t.name=="Padded post"?"Vermilion":"Ink"];break;
                case "Referee stand":t.localPosition=X*.55f;t.Find("ChairCanvas").GetComponent<Renderer>().sharedMaterial=mats["Silver"];
                    t.Find("ChairCord").GetComponent<Renderer>().sharedMaterial=mats["Vermilion"];break;
                case "Side tape":case "Antenna":
                    t.localPosition=new V(Sign(p.x)*4.5f,p.y-(t.name=="Antenna"?.05f:0),p.z);t.SetParent(assembly,true);break;
                case "Net":
                    t.SetParent(assembly,true);t.GetComponent<BoxCollider>().size=new V(9.5f,1,.035f);
                    t.Find("Woven grid").localScale=new V(9.5f,1,1);
                    t.Find("Woven grid").GetComponent<Renderer>().sharedMaterial=mats["Weave"];
                    t.Find("WeaveCord").localScale=new V(9.5f/8.5f,1,1);
                    t.Find("WeaveCanvas").localScale=new V(10.96f/9.88f,1,1);
                    break;
            }
        }
        var markings=new Batch();
        void Paint(string mat,float x,float z,float w,float d,float h){
            V p=new V(x-w*.5f,h,z-d*.5f);
            markings.Quad(mat,p,p+Z*d,p+Z*d+X*w,p+X*w);
        }
        Paint("Apron",0,0,47.5f,51.5f,-.003f);
        Paint("Clay",0,0,9,18,-.0005f);Paint("White",0,0,9,.05f,.001f);
        foreach(int s in new[]{-1,1}){
            Paint("White",4.475f*s,0,.05f,18,.001f);Paint("White",0,8.975f*s,8.9f,.05f,.001f);
            Paint("White",0,2.975f*s,8.9f,.05f,.001f);
            for(int q=-1;q<=1;q+=2){
                Paint("White",4.475f*s,9.275f*q,.05f,.15f,.001f);
                for(int j=0;j<5;j++)Paint("White",s*(4.775f+j*.35f),q*2.975f,.15f,.05f,.001f);
            }
        }
        markings.Bake("VolleyballEquipment","Regulation finish",court.transform,false);
        var coat=new Batch();
        coat.Quad("Clearcoat",new V(-23,.002f,-25),new V(-23,.002f,25),new V(23,.002f,25),new V(23,.002f,-25));
        var contact=m.gameObject.AddComponent<SurfaceContact>();contact.match=m;
        contact.finish=coat.Bake("VolleyballEquipment","Satin finish",court.transform,false);
        var rails=new Batch();
        foreach(int i in new[]{-1,1}){
            V p=new V(6.11f,2.04f,.33f*i);
            rails.Beam("Vermilion",p-X*.2f,p+X*.29f,.052f);rails.Beam("Vermilion",p+X*.29f,p+X*.29f-U*.48f,.052f);
        }
        rails.Bake("VolleyballEquipment","Referee guard",court.transform);
        PrefabUtility.SaveAsPrefabAssetAndConnect(court,Root+"Prefabs/Indoor court.prefab",InteractionMode.AutomatedAction);
        m.indoorNet=court.GetComponent<CompetitionNet>();
        var equip=Node("06  •  Team stations",arena).transform;
        var team=Node("Team bench");var b=new Batch();
        for(int j=-3;j<=3;j++)Seat(b,X*j*.58f,X,Z,"Royal",false);
        b.Box("Silver",U*.32f,new V(4.12f,.08f,.13f));
        foreach(float off in new[]{-1.83f,1.83f})b.Box("Graphite",X*off+U*.15f,new V(.14f,.30f,.47f));
        b.Bake("VolleyballEquipment","Seven seat bench",team.transform);
        var bench=Module(team);
        foreach(int s in new[]{-1,1}){
            Place(Link(bench,equip),new V(-10.43f,0,5.32f*s),-90);
            Prop("Cart",equip,new V(-10.37f,0,2.64f*s),-90);
        }
        var ad=Node("LED   •   sideline case");b=new Batch();
        b.Box("Black",U*.427f,new V(3.87f,.85f,.19f));
        b.Box("Silver",U*.87f,new V(3.88f,.042f,.2f));
        foreach(int s in new[]{-1,1})b.Box("Graphite",new V(1.58f*s,.051f,.06f),new V(.15f,.1f,.48f));
        b.Bake("LED","Advertising cabinet",ad.transform);var board=Module(ad);
        var art=new Batch();int ix=0;
        void Advert(V c,float yaw){
            Place(Link(board,equip),c,yaw);
            art.Display("Ribbon"+((ix+1)%4),c+U*.438f+Ray(yaw*Deg2Rad)*.103f,-Tangent(yaw*Deg2Rad)*3.75f,U*.729f);
            art.Display("Ribbon"+(ix++%4),c+U*.438f-Ray(yaw*Deg2Rad)*.103f,Tangent(yaw*Deg2Rad)*3.75f,U*.729f);
        }
        foreach(int s in new[]{-1,1}){
            for(int j=-2;j<=2;j++)Advert(new V(s*(s<0?11.78f:10.55f),0,j*3.94f),90*s);
            foreach(int j in new[]{-1,1})Advert(new V(j*3.95f,0,16.55f*s),s==1?0:180);
        }
        art.Bake("LED","Pitchside graphics",equip,false);
    }
    static void Video(Match m,Transform arena){
        var head=Node("07  •  Crown display",arena);
        Prop("Board",head.transform,U*13.16f);
        var faces=new List<Renderer>();var digits=new List<Renderer>();
        var cage=new Batch();
        for(int i=0;i<4;i++){
            float a=PI*.5f*i;V normal=-Ray(a),x=Tangent(a),p=normal*3.86f+U*15.37f;
            cage.Solid("Black",p,x*7.72f,U*3.83f,normal*.18f);
            foreach(int s in new[]{-1,1}){
                cage.Beam("Graphite",p+x*3.82f+U*1.96f*s,p-x*3.82f+U*1.96f*s,.19f);
                cage.Beam("Ice",p+x*3.8f+U*1.91f*s+normal*.117f,p-x*3.8f+U*1.91f*s+normal*.117f,.058f);
            }
            V hanger=(normal+x)*3.36f;
            cage.Pipe("Rib",hanger+U*17.53f,hanger+U*25,.079f);
            cage.Beam("Graphite",hanger+U*25,hanger.normalized*3.5f+U*37.86f,.16f);
            cage.Beam("Graphite",hanger+U*25,(normal-x)*3.36f+U*25,.34f);
            var face=new Batch();face.Display("Matrix0",p+normal*.101f,x*7.43f,U*3.73f);
            faces.Add(face.Bake("LED","Match face "+i,head.transform,false));
            for(int j=0;j<4;j++){
                var n=new Batch();n.Display("Digits",p+normal*.132f+x*((j<2?-1.856f:1.856f)+(j%2==0?-.51f:.51f))-U*.57f,x*.986f,U*1.55f);
                digits.Add(n.Bake("LED","Glyph "+i+"-"+j,head.transform,false));
            }
        }
        cage.Box("Smoke",U*13.14f,new V(6.82f,.18f,6.82f));
        for(int j=-12;j<=12;j++)cage.Box("Black",new V(j*.19f,13.04f,0),new V(.105f,.05f,4.8f));
        cage.Bake("LED","Suspension and bezels",head.transform,false);
        var score=head.AddComponent<ArenaScore>();score.displays=faces.ToArray();score.digits=digits.ToArray();
        score.teams=new[]{mats["Matrix0"],mats["Matrix1"]};
        PrefabUtility.SaveAsPrefabAssetAndConnect(head,Root+"Prefabs/Crown.prefab",InteractionMode.AutomatedAction);
        score=head.GetComponent<ArenaScore>();score.match=m;PrefabUtility.RecordPrefabInstancePropertyModifications(score);
    }
    [MenuItem("Littoral/Arena/Open Championship")]
    public static void Open(){
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);
    }
    [MenuItem("Littoral/Arena/Rebuild Championship from beach scene")]
    public static void Build(){
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene("Assets/Littoral/Scenes/Littoral.unity");
        var match=Object.FindAnyObjectByType<Match>();
        foreach(var g in scene.GetRootGameObjects()){
            Debug.Log("ARENA source "+g.name);
            if(new[]{"West stand","East stand","Sun","Coast","Afternoon grade","Electronic score"}.Contains(g.name))Object.DestroyImmediate(g);
        }
        Library();Models();
        var settings=Object.Instantiate(match.settings);settings.name="Indoor match";settings.indoorService=true;settings.points=25;
        match.settings=Store(settings,Root+"Indoor match.asset");match.sounds.waves=0;
        var arena=Node("ROOT   •   Littoral International Arena").transform;
        Shell(arena);Bowl(arena);Roof(arena);CourtKit(match,arena);Video(match,arena);
        match.view.lens.farClipPlane=145;
        match.view.lens.transform.position=new V(0,4.3f,-16);match.view.lens.transform.LookAt(U*2.9f);
        match.view.lens.fieldOfView=56;
        match.ball.transform.position=new V(-1.9f,1.36f,-9.36f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(match.ball.transform);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new System.Exception("Cannot save indoor scene");
        Debug.Log("ARENA saved "+ScenePath);
    }
}
}
