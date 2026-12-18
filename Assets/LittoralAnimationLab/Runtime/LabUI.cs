using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
namespace Littoral.AnimationLab {
public sealed class LabUI : MonoBehaviour {
    AnimationLab lab;
    TMP_FontAsset font;
    RectTransform canvas,left,right,bottom;
    TextMeshProUGUI status,metrics,now,skillNotes;
    Slider timeline;
    Color panel=new Color(.035f,.06f,.08f,.96f),accent=new Color(.12f,.77f,.71f),muted=new Color(.59f,.68f,.72f);
    public void Initialize(AnimationLab owner){
        lab=owner;font=lab.library.fontAsset;
        var c=new GameObject("Lab interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));c.transform.SetParent(transform,false);canvas=c.GetComponent<RectTransform>();
        c.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=c.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,1000);scaler.matchWidthOrHeight=.5f;
        if(!EventSystem.current){var es=new GameObject("Lab EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));es.transform.SetParent(transform,false);}
        var header=Box(canvas,"Header",new Vector2(0,1),new Vector2(1,1),new Vector2(0,-78),Vector2.zero,panel);
        Label(header,"LITTORAL  /  MOTION LAB",26,accent,16,10,500,34);
        Label(header,"PRODUCTION RIG  •  65 BONES  •  INDEPENDENT TEST STUDIO",15,muted,16,44,700,25);
        string[] modes={"Browser","Movement","Skill","Blend","Compare"};for(int i=0;i<modes.Length;i++){int n=i;Button(header,modes[i],650+i*154,18,144,40,()=>lab.SetMode(n));}
        Button(header,"Framework",1428,18,154,40,lab.ShowFramework);
        left=Box(canvas,"Library",new Vector2(0,0),new Vector2(0,1),new Vector2(0,136),new Vector2(324,-82),panel);left.pivot=new Vector2(0,1);left.sizeDelta=new Vector2(324,-218);left.anchoredPosition=new Vector2(0,-82);
        right=Box(canvas,"Tools",new Vector2(1,0),new Vector2(1,1),Vector2.zero,Vector2.zero,panel);right.pivot=new Vector2(1,1);right.sizeDelta=new Vector2(324,-218);right.anchoredPosition=new Vector2(0,-82);
        bottom=Box(canvas,"Transport",new Vector2(0,0),new Vector2(1,0),Vector2.zero,new Vector2(0,132),panel);
        BuildBrowser();BuildTools();BuildTransport();
    }
    RectTransform Rect(Transform parent,string name,float x,float y,float w,float h){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
    RectTransform Box(Transform parent,string name,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=offsetMin;r.offsetMax=offsetMax;go.GetComponent<UnityEngine.UI.Image>().color=color;return r;}
    TextMeshProUGUI Label(Transform parent,string text,float size,Color color,float x,float y,float w,float h){var r=Rect(parent,"Label",x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=color;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Ellipsis;return t;}
    UnityEngine.UI.Button Button(Transform parent,string text,float x,float y,float w,float h,UnityAction action){
        var r=Rect(parent,text,x,y,w,h);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=new Color(.09f,.15f,.19f);var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=image;b.onClick.AddListener(action);
        var colors=b.colors;colors.highlightedColor=new Color(.35f,.9f,.82f);colors.pressedColor=accent;b.colors=colors;
        var label=Label(r,text,17,Color.white,8,3,w-16,h-6);label.alignment=TextAlignmentOptions.MidlineLeft;return b;
    }
    RectTransform Scroll(Transform parent,string name,float y,float height){
        var r=Rect(parent,name,8,y,308,height);r.anchorMin=new Vector2(0,0);r.anchorMax=new Vector2(1,1);r.offsetMin=new Vector2(8,8);r.offsetMax=new Vector2(-8,-y);
        var bg=r.gameObject.AddComponent<UnityEngine.UI.Image>();bg.color=new Color(0,0,0,.05f);r.gameObject.AddComponent<RectMask2D>();
        var sr=r.gameObject.AddComponent<ScrollRect>();sr.horizontal=false;sr.viewport=r;sr.scrollSensitivity=30;sr.movementType=ScrollRect.MovementType.Clamped;
        var content=Rect(r,"Content",0,0,292,100);sr.content=content;return content;
    }
    void BuildBrowser(){
        Label(left,"ANIMATION LIBRARY",20,accent,16,12,290,30);
        Button(left,"Export selected JSON",12,46,296,34,lab.ExportSelectedBlenderJson);
        Button(left,"Import edited JSON (overwrite)",12,84,296,34,lab.ImportSelectedBlenderJson);
        var content=Scroll(left,"Clips",124,700);float y=0;
        string[] groups=System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Concat(new[]{"IDLE","LOCOMOTION","RECEPTION","SETTING","ATTACK","DEFENSE","SERVING","OTHER"},System.Linq.Enumerable.Select(lab.library.entries,e=>e.group))).ToArray();
        foreach(string group in groups){
            Label(content,group,16,muted,8,y,278,28);y+=30;
            for(int i=0;i<lab.library.entries.Length;i++)if(lab.library.entries[i].group==group){
                int n=i;var e=lab.library.entries[i];Button(content,e.DisplayName,4,y,230,34,()=>{lab.SetMode(0);lab.Select(n);});Button(content,"+",240,y,40,34,()=>lab.Enqueue(n));y+=38;
            }
            foreach(var requirement in lab.library.requirements)if(requirement.group==group&&requirement.clipIds.Length==0){Label(content,requirement.label+"  /  MISSING",15,new Color(1,.64f,.36f),8,y,278,40);y+=42;}
            y+=10;
        }
        content.sizeDelta=new Vector2(292,y);
    }
    void Toggle(Transform parent,string label,ref float y,Func<bool> get,Action<bool> set){
        TextMeshProUGUI value=null;var b=Button(parent,"",4,y,284,32,()=>{set(!get());value.text=(get()?"●  ":"○  ")+label;});
        value=b.GetComponentInChildren<TextMeshProUGUI>();value.text=(get()?"●  ":"○  ")+label;y+=36;
    }
    Slider Slider(Transform parent,string label,ref float y,float min,float max,float value,UnityAction<float> change){
        var text=Label(parent,label+"  "+value.ToString("0.00"),16,muted,8,y,280,26);y+=28;
        var r=Rect(parent,label,8,y,276,18);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=new Color(.15f,.24f,.29f);
        var slider=r.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;
        var handle=Rect(r,"Handle",0,0,12,22);var hi=handle.gameObject.AddComponent<UnityEngine.UI.Image>();hi.color=accent;slider.handleRect=handle;slider.targetGraphic=hi;slider.value=value;
        slider.onValueChanged.AddListener(v=>{text.text=label+"  "+v.ToString("0.00");change(v);});y+=30;return slider;
    }
    void BuildTools(){
        Label(right,"INSPECTION TOOLS",20,accent,16,12,290,30);var content=Scroll(right,"Tool controls",50,700);float y=0;
        Toggle(content,"Production Runtime Preview",ref y,()=>lab.productionRuntimePreview,v=>{lab.productionRuntimePreview=v;lab.productionPreview.Reset();});
        Toggle(content,"Production foot IK",ref y,()=>lab.productionPreview.footIK,v=>lab.productionPreview.footIK=v);
        Toggle(content,"Production hand platform",ref y,()=>lab.productionPreview.handIK,v=>lab.productionPreview.handIK=v);
        Toggle(content,"Production contact alignment",ref y,()=>lab.productionPreview.contactAlignment,v=>lab.productionPreview.contactAlignment=v);
        Toggle(content,"Production root placement",ref y,()=>lab.productionPreview.rootPlacement,v=>lab.productionPreview.rootPlacement=v);
        Label(content,"CAMERA VIEWS",16,muted,8,y,280,26);y+=30;
        string[] cameras={"Front","Side","Rear","Left","Right","Three-quarter","Free"};for(int i=0;i<cameras.Length;i++){int n=i;Button(content,cameras[i],4+(i%2)*144,y,138,32,()=>lab.SetCamera(n));if(i%2==1||i==cameras.Length-1)y+=36;}
        Label(content,"SKILL TESTS • EXISTING CLIPS",16,muted,8,y+10,280,28);y+=42;
        string[] skills={"Pass","Set","Spike","Block","Dive","Serve"};foreach(string s in skills){string id=s;Button(content,s,4,y,284,32,()=>{lab.SetMode(2);lab.Skill(id);});y+=36;}
        Button(content,"Pass sequence",4,y,284,34,()=>lab.SkillSequence(false));y+=38;
        Button(content,"Attack sequence",4,y,284,34,()=>lab.SkillSequence(true));y+=42;
        skillNotes=Label(content,"",16,muted,8,y,278,155);y+=160;
        Label(content,"BLEND SOURCE / TARGET",16,muted,8,y+10,280,28);y+=42;
        TextMeshProUGUI a=null,b=null;
        Button(content,"Previous source",4,y,140,32,()=>{lab.source=(lab.source+lab.library.entries.Length-1)%lab.library.entries.Length;a.text=lab.library.entries[lab.source].DisplayName;lab.Restart();});Button(content,"Next source",150,y,138,32,()=>{lab.source=(lab.source+1)%lab.library.entries.Length;a.text=lab.library.entries[lab.source].DisplayName;lab.Restart();});y+=36;
        a=Label(content,lab.library.entries[lab.source].DisplayName,18,accent,8,y,280,28);y+=32;
        Button(content,"Previous target",4,y,140,32,()=>{lab.destination=(lab.destination+lab.library.entries.Length-1)%lab.library.entries.Length;b.text=lab.library.entries[lab.destination].DisplayName;lab.Restart();});Button(content,"Next target",150,y,138,32,()=>{lab.destination=(lab.destination+1)%lab.library.entries.Length;b.text=lab.library.entries[lab.destination].DisplayName;lab.Restart();});y+=36;
        b=Label(content,lab.library.entries[lab.destination].DisplayName,18,accent,8,y,280,28);y+=32;
        Slider(content,"Transition seconds",ref y,.02f,1,lab.transitionDuration,v=>lab.transitionDuration=v);
        Slider(content,"Exit time normalized",ref y,0,1,lab.exitTime,v=>lab.exitTime=v);
        Slider(content,"Manual blend weight",ref y,0,1,0,v=>{lab.automaticBlend=false;lab.blendWeight=v;});
        Toggle(content,"Automatic timed blend",ref y,()=>lab.automaticBlend,v=>lab.automaticBlend=v);
        Button(content,"Start transition",4,y,284,34,()=>{lab.SetMode(3);lab.Restart();});y+=44;
        Label(content,"BIOMECHANICS / DEBUG",16,muted,8,y,280,28);y+=32;
        Toggle(content,"Bone hierarchy",ref y,()=>lab.skeleton,v=>lab.skeleton=v);
        Toggle(content,"Joint positions",ref y,()=>lab.joints,v=>lab.joints=v);
        Toggle(content,"Joint rotation axes",ref y,()=>lab.rotations,v=>lab.rotations=v);
        Toggle(content,"Hand / foot trajectories",ref y,()=>lab.trajectories,v=>lab.trajectories=v);
        Toggle(content,"Root trajectory",ref y,()=>lab.rootTrajectory,v=>lab.rootTrajectory=v);
        Toggle(content,"Pelvis trajectory",ref y,()=>lab.pelvisTrajectory,v=>lab.pelvisTrajectory=v);
        Toggle(content,"Foot contact estimate",ref y,()=>lab.contacts,v=>lab.contacts=v);
        Toggle(content,"Center of mass estimate",ref y,()=>lab.centerOfMass,v=>lab.centerOfMass=v);
        Toggle(content,"Ground penetration",ref y,()=>lab.penetration,v=>lab.penetration=v);
        Label(content,"Production correction: shared pass/attack clips. Other clips retain raw preview with an explicit status.",15,muted,8,y,278,58);y+=66;
        Label(content,"Heuristic thresholds (not certification)",16,accent,8,y,280,40);y+=44;
        Slider(content,"Slide m/s",ref y,.02f,.8f,.12f,v=>lab.analysis.slideSpeed=v);
        Slider(content,"Penetration m",ref y,.002f,.08f,.015f,v=>lab.analysis.penetrationTolerance=v);
        metrics=Label(content,"",16,Color.white,8,y,278,220);y+=224;
        Button(content,"Visual review: Passed",4,y,284,32,()=>lab.Review("Passed"));y+=36;
        Button(content,"Visual review: Warning",4,y,284,32,()=>lab.Review("Warning"));y+=36;
        Button(content,"Visual review: Failed",4,y,284,32,()=>lab.Review("Failed"));y+=40;
        Button(content,"Export session report",4,y,284,36,()=>lab.ExportReport());y+=46;
        content.sizeDelta=new Vector2(292,y);
    }
    void BuildTransport(){
        now=Label(bottom,"",21,accent,16,8,1540,28);
        Button(bottom,"Play",16,46,82,32,()=>lab.playing=true);Button(bottom,"Pause",104,46,82,32,()=>lab.playing=false);Button(bottom,"Stop",192,46,82,32,lab.Stop);Button(bottom,"Restart",280,46,92,32,lab.Restart);
        float y=46;Toggle(bottom,"Loop",ref y,()=>lab.loop,v=>lab.loop=v); // Reposition the generic toggle into the transport row.
        var toggle=bottom.GetChild(bottom.childCount-1).GetComponent<RectTransform>();toggle.anchoredPosition=new Vector2(380,-46);toggle.sizeDelta=new Vector2(100,32);
        float[] speeds={1,.75f,.5f,.25f};for(int i=0;i<speeds.Length;i++){float s=speeds[i];Button(bottom,s+"x",490+i*76,46,70,32,()=>lab.speed=s);}
        Button(bottom,"Play queue",806,46,120,32,lab.PlayQueue);
        Button(bottom,"Original",936,46,112,32,()=>lab.SetRefined(false));Button(bottom,"Experimental",1056,46,142,32,()=>lab.SetRefined(true));
        var r=Rect(bottom,"Timeline",1210,48,370,24);r.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(.15f,.24f,.29f);timeline=r.gameObject.AddComponent<Slider>();var h=Rect(r,"Handle",0,0,12,24);h.gameObject.AddComponent<UnityEngine.UI.Image>().color=accent;timeline.handleRect=h;timeline.minValue=0;timeline.maxValue=1;timeline.onValueChanged.AddListener(v=>lab.Scrub(v*lab.SelectedClip.length));
        status=Label(bottom,"",16,muted,16,88,1560,34);
    }
    void Update(){
        if(lab==null||lab.sampler==null)return;var e=lab.library.entries[lab.selected];var c=lab.SelectedClip;
        now.text=e.group+"  /  "+e.DisplayName+"     "+Mathf.FloorToInt(lab.clock*c.frameRate)+" frame  ·  "+lab.clock.ToString("0.00")+" / "+c.length.ToString("0.00")+" s  ·  "+lab.speed+"x  ·  "+lab.mode+"  ·  "+(lab.refined?"EXPERIMENTAL COPY":"ORIGINAL");
        if(lab.mode==AnimationLab.LabMode.Blend)now.text="BLEND  /  "+lab.library.entries[lab.source].DisplayName+" → "+lab.library.entries[lab.destination].DisplayName+"    weight "+lab.blendWeight.ToString("0.00")+"    exit "+lab.exitTime.ToString("0.00")+"    duration "+lab.transitionDuration.ToString("0.00")+" s";
        timeline.SetValueWithoutNotify(c.length>0?lab.clock/c.length:0);status.text=lab.notice;
        skillNotes.text=e.group switch {
            "RECEPTION"=>"Review: anticipation → feet → lower body → arm platform → contact → follow-through → recovery.\nRaw preview has no ball or production contact IK.",
            "SETTING"=>"Review: tracking → foot adjustment → hands / fingers → shoulder & elbow extension → contact → release → recovery.",
            "ATTACK"=>"Review: approach → penultimate / plant → countermovement → takeoff → arm cocking → contact → follow-through → landing / recovery.",
            "DEFENSE"=>"Block: lateral adjustment → jump → hand extension → landing.\nDive: lower → push-off → reach → ground contact → recovery.",
            _=>"Review weight transfer, feet, pelvis, spine and joint timing. No fabricated phases for missing clips."
        };
        var r=lab.CurrentResult;if(r!=null)metrics.text="LIVE MEASUREMENTS\nFoot slide: "+r.maxFootSlideSpeed.ToString("0.000")+" m/s\nPenetration: "+(r.maxGroundPenetration*1000).ToString("0.0")+" mm\nJoint rate: "+r.maxJointDegreesPerSecond.ToString("0")+" °/s\nRoot speed: "+r.maxRootSpeed.ToString("0.00")+" m/s\nPelvis speed: "+r.maxPelvisSpeed.ToString("0.00")+" m/s\nVisual: "+r.visualReview+"\n"+r.status;
    }
    
}
}
