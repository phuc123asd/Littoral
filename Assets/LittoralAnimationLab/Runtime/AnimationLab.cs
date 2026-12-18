using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
namespace Littoral.AnimationLab {
public sealed class AnimationLab : MonoBehaviour {
    public LabLibrary library;
    public bool productionRuntimePreview;
    [NonSerialized] public bool externalClock;
    public ProductionPreview productionPreview {get;private set;}
    public static event Action<AnimationLab> OpenFramework;
    public static event Action<AnimationLab> ExportBlenderJson;
    public static event Action<AnimationLab> ImportBlenderJson;
    public void ImportSelectedBlenderJson(){if(ImportBlenderJson!=null)ImportBlenderJson(this);else notice="Blender JSON import is available in Unity Editor.";}
    public void ExportSelectedBlenderJson(){if(ExportBlenderJson!=null)ExportBlenderJson(this);else notice="Blender JSON export is available in Unity Editor.";}
    public void ShowFramework(){if(OpenFramework!=null)OpenFramework(this);else notice="Framework management is available in Unity Editor: Littoral / Animation Framework";}

    public GameObject editPreview;
    public Camera observationCamera;
    public enum LabMode { Browser, Movement, Skill, Blend, Comparison }
    public LabMode mode;
    public int selected,source,destination,cameraView=5;
    public float speed=1,clock,transitionDuration=.2f,blendWeight,exitTime=.8f;
    public AnimationClip SelectedClip {
        get {
            var entry=library.entries[selected];
            return refined&&entry.refined?entry.refined:entry.original;
        }
    }
    public bool playing=true,loop=true,sequence,refined,automaticBlend=true;
    public bool skeleton,joints,rotations,trajectories,rootTrajectory,pelvisTrajectory,contacts,centerOfMass,penetration,ikTargets;
    public string notice="Original clips • visual review pending";
    public float walkSpeed=1.6f,runSpeed=5.5f,acceleration=12,braking=18,rotationSpeed=160,jumpSpeed=4.15f;
    public LabPoseSampler sampler {get;private set;}
    public LabAnalysis analysis {get;private set;}
    public Vector3 velocity {get;private set;}
    public bool grounded {get;private set;}=true;
    public LabResult CurrentResult=>analysis?.result;
    public readonly List<LabResult> recorded=new List<LabResult>();
    Vector3[] outgoing;
    Quaternion[] outgoingRotation;
    float fade=1,vertical,blendClock,yaw=35,pitch=12,distance=5.8f;
    int locomotion=-1;
    Vector3 freePivot;
    readonly Queue<int> queue=new Queue<int>();
    LabDebugView debug;
    public void Initialize() {
        if(sampler!=null)return;
        if(!library||!library.productionPrefab||library.entries.Length==0)throw new InvalidOperationException("Animation Lab library not configured.");
        if(editPreview)editPreview.SetActive(false);
        sampler=new LabPoseSampler(library.productionPrefab,transform,"Production athlete • lab instance");
        productionPreview=new ProductionPreview(sampler);
        outgoing=new Vector3[sampler.bones.Length];outgoingRotation=new Quaternion[sampler.bones.Length];
        debug=gameObject.AddComponent<LabDebugView>();debug.Initialize(this);
        selected=Mathf.Clamp(selected,0,library.entries.Length-1);destination=Mathf.Min(1,library.entries.Length-1);
        selected=Array.FindIndex(library.entries,e=>e.original.name=="Ready");if(selected<0)selected=0;
        Select(selected);SetCamera(5);
    }
    void Start(){Initialize();if(!GetComponent<LabUI>())gameObject.AddComponent<LabUI>().Initialize(this);if(LabRuntimeVerification.Requested)gameObject.AddComponent<LabRuntimeVerification>();}
    public void SetMode(int value){mode=(LabMode)value;velocity=Vector3.zero;queue.Clear();clock=blendClock=0;analysis?.ResetContinuity();if(mode==LabMode.Blend){Select(source);analysis.result.transition="Live blend observed; visual review pending";analysis.result.measurementContext="Interactive blend: "+library.entries[source].original.name+" -> "+library.entries[destination].original.name;}
        notice=mode==LabMode.Skill?"Production keys active: E pass, Q defense; mouse buttons from MatchSettings":"WASD move • Shift sprint • Space jump • Q/E turn • R reset";}
    public void Select(int index){
        if(sampler==null)return;
        if(analysis!=null&&analysis.result.samples>0)recorded.Add(analysis.result);
        sampler.Capture(outgoing,outgoingRotation);fade=0;
        selected=Mathf.Clamp(index,0,library.entries.Length-1);clock=blendClock=0;playing=true;productionPreview?.Reset();
        analysis=new LabAnalysis(sampler,library.entries[selected],refined);analysis.ResetContinuity();
    }
    public void Review(string verdict){
        analysis.result.visualReview=verdict;
        if(verdict=="Failed")analysis.result.status="Failed";
        else if(verdict=="Warning")analysis.result.status="Warning";
        else if(verdict=="Passed"&&analysis.result.samples>0&&analysis.result.status!="Warning")analysis.result.status="Passed";
        notice="Human visual review recorded: "+verdict+" (session only)";
    }
    public void SkillSequence(bool attack){
        SetMode((int)LabMode.Browser);
        // SetMode clears the queue, so enqueue after switching mode.
        foreach(var name in attack?new[]{"Approach","Spike","Landing"}:new[]{"Ready","Pass","Recovery"}){int i=Find(name);if(i>=0)queue.Enqueue(i);}
        PlayQueue();
    }
    public void Restart(){clock=blendClock=0;playing=true;fade=1;analysis.ResetContinuity();}
    public void Stop(){playing=false;clock=blendClock=0;fade=1;analysis.ResetContinuity();SampleCurrent();}
    public void Scrub(float time){clock=Mathf.Clamp(time,0,SelectedClip.length);playing=false;fade=1;analysis.ResetContinuity();SampleCurrent();}
    public void SetRefined(bool value){refined=value;clock=Mathf.Min(clock,SelectedClip.length);analysis=new LabAnalysis(sampler,library.entries[selected],refined);notice=refined?"Experimental baseline copy — no refinement certified":"Original production clip";SampleCurrent();}
    public void Enqueue(int index){queue.Enqueue(index);notice="Queued clips: "+queue.Count;}
    int Find(string name){return Array.FindIndex(library.entries,e=>e.original.name==name);}
    public void Skill(string name){int i=Find(name);if(i>=0){Select(i);loop=false;}else notice="Missing: "+name;}
    public void PlayQueue(){if(queue.Count>0){Select(queue.Dequeue());sequence=true;loop=false;}}
    void Update(){
        if(sampler==null)return;
        float dt=Mathf.Min(Time.unscaledDeltaTime,.05f),step=dt*speed;
        if(externalClock){UpdateCamera(dt);return;}
        ReadInput(step);
        if(playing){
            clock+=step;blendClock+=step;fade=Mathf.Min(1,fade+step/Mathf.Max(.001f,transitionDuration));
            float duration=SelectedClip.length;
            if(mode!=LabMode.Blend&&clock>duration){
                if(sequence&&queue.Count>0)Select(queue.Dequeue());
                else if(sequence){sequence=false;playing=false;clock=duration;}
                else if(loop||mode==LabMode.Movement){clock=duration>0?clock%duration:0;analysis.ResetContinuity();}
                else {clock=duration;playing=false;}
            }
        }
        SampleCurrent();
        if(productionRuntimePreview&&mode!=LabMode.Blend){productionPreview.Apply(library.entries[selected],clock);notice=productionPreview.status;}
        if(playing)analysis.Observe(step);
        UpdateCamera(dt);
    }
    void SampleCurrent(){
        if(mode==LabMode.Blend){
            var a=library.entries[Mathf.Clamp(source,0,library.entries.Length-1)];var b=library.entries[Mathf.Clamp(destination,0,library.entries.Length-1)];
            float start=a.original.length*exitTime;
            float weight=automaticBlend?Mathf.Clamp01((blendClock-start)/Mathf.Max(.001f,transitionDuration)):blendWeight;
            sampler.Sample(a,Mathf.Min(blendClock,a.original.length),refined);sampler.Capture(outgoing,outgoingRotation);
            sampler.Sample(b,Mathf.Max(0,blendClock-start),refined);sampler.Blend(outgoing,outgoingRotation,weight);blendWeight=weight;
        }else{
            sampler.Sample(library.entries[selected],clock,refined);
            if(fade<1)sampler.Blend(outgoing,outgoingRotation,Mathf.SmoothStep(0,1,fade));
        }
    }
    bool OverUI()=>EventSystem.current&&EventSystem.current.IsPointerOverGameObject();
    void ReadInput(float dt){
        var k=Keyboard.current;var m=Mouse.current;
        if(k!=null&&k.rKey.wasPressedThisFrame)ResetPosition();
        if((mode==LabMode.Movement||mode==LabMode.Skill)&&k!=null){
            if(mode==LabMode.Movement){float turn=(k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0);sampler.athlete.transform.Rotate(0,turn*rotationSpeed*dt,0);}
            var input=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            var desired=sampler.athlete.transform.TransformDirection(Vector3.ClampMagnitude(input,1))*(k.leftShiftKey.isPressed?runSpeed:walkSpeed);
            velocity=Vector3.MoveTowards(velocity,desired,(desired.sqrMagnitude>velocity.sqrMagnitude?acceleration:braking)*dt);
            bool landing=false;
            if(grounded&&k.spaceKey.wasPressedThisFrame){grounded=false;vertical=jumpSpeed;Skill("Jump");}
            var p=sampler.athlete.Pos+velocity*dt;
            if(!grounded){vertical-=10.8f*dt;p.y+=vertical*dt;if(p.y<=0){p.y=vertical=0;grounded=true;landing=true;Skill("Landing");}}
            // Soft braking boundary; no clamping/teleport at the edge of the studio.
            if(new Vector2(p.x,p.z).magnitude>8)velocity=Vector3.MoveTowards(velocity,-new Vector3(p.x,0,p.z).normalized,braking*dt);
            sampler.athlete.transform.position=p;
            if(mode==LabMode.Skill){
                var s=library.productionSettings;
                if(s){
                    if(k[s.pass].wasPressedThisFrame)Skill("Pass");
                    if(k[s.defend].wasPressedThisFrame)Skill(Mathf.Abs(p.z)<1.4f?"Block":"Dive");
                    if(m!=null&&!OverUI()){
                        if(MouseButton(m,s.attackButton))Skill("Spike");
                        if(MouseButton(m,s.setButton))Skill("Set");
                    }
                }
            }
            bool action=library.entries[selected].group!="LOCOMOTION"&&library.entries[selected].group!="IDLE";
            if(grounded&&!landing&&(!action||clock>=library.entries[selected].original.length)){
                var local=sampler.athlete.transform.InverseTransformDirection(velocity);
                string clip=velocity.magnitude<.08f?"Ready":Mathf.Abs(local.x)>Mathf.Abs(local.z)?(local.x<0?"Left":"Right"):local.z<0?"Back":velocity.magnitude>2.4f?"Run":"Walk";
                int i=Find(clip);if(i>=0&&(i!=locomotion||selected!=i)){Select(i);locomotion=i;loop=true;}
            }
        }
        if(m!=null&&!OverUI()){
            distance=Mathf.Clamp(distance-m.scroll.ReadValue().y*.002f,1.8f,15);
            // Middle drag avoids attack/set button conflicts.
            if(m.middleButton.isPressed){
                if(cameraView!=6)freePivot=sampler.athlete.Pos+Vector3.up;
                var delta=m.delta.ReadValue();
                if(k!=null&&(k.leftAltKey.isPressed||k.rightAltKey.isPressed))freePivot+=(-observationCamera.transform.right*delta.x+observationCamera.transform.up*delta.y)*.003f*distance;
                else {yaw+=delta.x*.2f;pitch=Mathf.Clamp(pitch-delta.y*.15f,-15,75);}
                cameraView=6;
            }
        }
    }
    static bool MouseButton(Mouse m,int b)=>(b==0?m.leftButton:b==1?m.rightButton:m.middleButton).wasPressedThisFrame;
    public void ResetPosition(){sampler.athlete.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);velocity=Vector3.zero;vertical=0;grounded=true;Restart();notice="Position reset explicitly (R)";}
    public void SetCamera(int index){cameraView=index;if(index==6)freePivot=sampler.athlete.Pos+Vector3.up;float[] angles={0,90,180,-90,90,35};if(index<6){yaw=angles[index];pitch=8;}UpdateCamera(0);}
    void UpdateCamera(float dt){
        if(!observationCamera)return;
        Vector3 target=sampler.athlete.Pos+Vector3.up*1.0f;
        if(cameraView==6){
            var k=Keyboard.current;
            if(k!=null){freePivot+=(observationCamera.transform.right*((k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0))+observationCamera.transform.forward*((k.upArrowKey.isPressed?1:0)-(k.downArrowKey.isPressed?1:0))+Vector3.up*((k.pageUpKey.isPressed?1:0)-(k.pageDownKey.isPressed?1:0)))*dt*3;}
            target=freePivot;
        }
        observationCamera.transform.position=target+Quaternion.Euler(pitch,yaw,0)*new Vector3(0,0,distance);
        observationCamera.transform.LookAt(target);
        if(cameraView==6&&Keyboard.current!=null&&Mouse.current!=null&&Mouse.current.middleButton.isPressed){
            // Orbit is the free inspection camera, following the moving athlete.
        }
    }
    public string ExportReport(){
        var report=new LabReport{generatedUtc=DateTime.UtcNow.ToString("o")};report.animations.AddRange(recorded);if(analysis!=null)report.animations.Add(analysis.result);
        string folder=Path.Combine(Application.persistentDataPath,"AnimationLabReports");Directory.CreateDirectory(folder);
        string path=Path.Combine(folder,"session-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".json");File.WriteAllText(path,JsonUtility.ToJson(report,true));notice="Exported: "+path;return path;
    }
    void OnDestroy(){sampler?.Dispose();}
}
}
