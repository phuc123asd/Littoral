using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
namespace Littoral.AnimationLab {
// Opt-in standalone QA. No device injection or screenshots without --lab-verify.
public sealed class LabRuntimeVerification : MonoBehaviour {
    AnimationLab lab;
    Keyboard keys;
    string folder;
    System.Collections.Generic.List<string> failures=new System.Collections.Generic.List<string>();
    public static bool Requested=>Array.IndexOf(Environment.GetCommandLineArgs(),"--lab-verify")>=0;
    void Check(bool value,string description){if(!value)failures.Add(description);}
    IEnumerator Start(){
        lab=GetComponent<AnimationLab>();folder=Path.Combine(Application.persistentDataPath,"AnimationLabVerification");Directory.CreateDirectory(folder);
        Application.runInBackground=true;Screen.SetResolution(1600,1000,false);
        yield return null;yield return null;
        float start=lab.clock;yield return new WaitForSecondsRealtime(.2f);Check(lab.clock>start,"Playback clock did not advance");
        Check(lab.sampler.bones.Length==65,"Skeleton count changed");
        Check(GetComponentInChildren<Canvas>()!=null,"Canvas missing");
        Check(GetComponentsInChildren<UnityEngine.UI.Button>().Length>50,"UI controls missing");
        lab.playing=false;start=lab.clock;yield return new WaitForSecondsRealtime(.1f);Check(Mathf.Abs(lab.clock-start)<.001f,"Pause failed");
        lab.Scrub(.1f);Check(Mathf.Abs(lab.clock-.1f)<.001f,"Scrub failed");lab.Stop();Check(lab.clock==0&&!lab.playing,"Stop failed");
        lab.Restart();Check(lab.playing&&lab.clock==0,"Restart failed");
        lab.SetMode(1);lab.ResetPosition();keys=InputSystem.AddDevice<Keyboard>();InputSystem.onAfterUpdate+=UseKeyboard;
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W,Key.LeftShift));
        yield return new WaitForSecondsRealtime(.7f);Check(lab.sampler.athlete.Pos.z>.5f&&lab.velocity.magnitude>2,"Sprint movement failed");
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.S));yield return new WaitForSecondsRealtime(.5f);Check(lab.velocity.z<0,"Forward/backward reversal failed");
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.D));yield return new WaitForSecondsRealtime(.4f);Check(lab.velocity.x>.5f,"Lateral movement failed");
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));yield return new WaitForSecondsRealtime(.2f);Check(Quaternion.Angle(lab.sampler.athlete.transform.rotation,Quaternion.identity)>10,"Smooth rotation failed");
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Space));yield return new WaitForSecondsRealtime(.15f);Check(!lab.grounded&&lab.sampler.athlete.Pos.y>.1f,"Jump failed");
        InputSystem.QueueStateEvent(keys,new KeyboardState());yield return new WaitForSecondsRealtime(1);Check(lab.grounded&&Mathf.Abs(lab.sampler.athlete.Pos.y)<.001f,"Landing failed");
        lab.ResetPosition();Check(lab.sampler.athlete.Pos==Vector3.zero,"Reset failed");
        InputSystem.onAfterUpdate-=UseKeyboard;InputSystem.RemoveDevice(keys);keys=null;
        lab.SetMode(3);lab.source=0;lab.destination=1;lab.automaticBlend=true;lab.Restart();yield return new WaitForSecondsRealtime(2.5f);Check(lab.blendWeight>.99f,"Timed blend failed");
        lab.automaticBlend=false;lab.blendWeight=.35f;yield return null;Check(Mathf.Abs(lab.blendWeight-.35f)<.001f,"Manual blend failed");
        lab.SetMode(0);lab.Enqueue(0);lab.Enqueue(1);lab.PlayQueue();yield return new WaitForSecondsRealtime(3);Check(lab.selected==1,"Queue failed");
        lab.SetRefined(true);Check(lab.refined,"Experimental comparison failed");lab.SetRefined(false);
        // Verify actual motion, not just the playback clock, for every transform clip in the player.
        foreach(var transformEntry in lab.library.entries){if(transformEntry.directionFields||transformEntry.original.humanMotion)continue;
            lab.sampler.Sample(transformEntry,0);var first=new Quaternion[65];for(int j=0;j<65;j++)first[j]=lab.sampler.bones[j].localRotation;
            lab.sampler.Sample(transformEntry,transformEntry.original.length*.65f);float movement=0;for(int j=0;j<65;j++)movement=Mathf.Max(movement,Quaternion.Angle(first[j],lab.sampler.bones[j].localRotation));Check(movement>.001f,"Transform clip did not change pose in player: "+transformEntry.original.name);
        }
        // Production corrections and data-driven sequences use the same isolated actor.
        var productionEntry=Array.Find(lab.library.entries,e=>e.original.name=="Pass");
        lab.SetMode(0);lab.Skill("Pass");lab.productionRuntimePreview=true;
        yield return new WaitForSecondsRealtime(.15f);Check(lab.productionPreview.status.Contains("Production"),"Production runtime preview not active");
        foreach(var bone in lab.sampler.bones)Check(float.IsFinite(bone.position.y),"Production correction produced non-finite pose");
        lab.productionRuntimePreview=false;lab.productionPreview.Reset();
        var sequencePlayer=gameObject.AddComponent<LabSequencePlayer>();
        sequencePlayer.Begin(lab,new[]{new RuntimeSequenceStep{entry=Array.Find(lab.library.entries,e=>e.original.name=="Ready"),speed=3},new RuntimeSequenceStep{entry=productionEntry,speed=3},new RuntimeSequenceStep{entry=Array.Find(lab.library.entries,e=>e.original.name=="Recovery"),speed=3}});
        yield return new WaitForSecondsRealtime(2);Check(!sequencePlayer.Active&&!lab.externalClock,"Custom full sequence did not complete/release clock");
        // Two fresh visual passes: plain stage and analysis overlays.
        lab.SetMode(0);lab.Skill("Pass");lab.Scrub(.18f);lab.SetCamera(5);yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(folder,"01-overview.png"));
        yield return new WaitForSecondsRealtime(.1f);
        lab.skeleton=lab.contacts=lab.centerOfMass=lab.penetration=true;lab.SetCamera(1);yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(folder,"02-skeleton-side.png"));
        yield return new WaitForSecondsRealtime(.1f);lab.skeleton=lab.contacts=lab.centerOfMass=lab.penetration=false;
        // Every clip can be reached, sampled and switched between 3 required camera directions.
        foreach(var e in lab.library.entries){lab.Select(Array.IndexOf(lab.library.entries,e));lab.Scrub(e.original.length*.5f);foreach(int view in new[]{0,1,2}){lab.SetCamera(view);yield return null;Check(lab.observationCamera.isActiveAndEnabled,"Camera inactive for "+e.original.name);} }
        lab.Skill("Ready");lab.loop=true;lab.SetCamera(5);lab.Restart();
        string report=lab.ExportReport();
        File.WriteAllText(Path.Combine(folder,"RuntimeChecks.txt"),failures.Count==0?"PASS: playback, pause, stop, scrub, restart, original rig, Canvas, controls, sprint, reversal, lateral movement, rotation, jump, landing, reset, timed/manual blends, queue, comparison, all clips/camera directions, production corrections, custom full sequence.\nSession: "+report:"FAIL:\n"+string.Join("\n",failures));
        Debug.Log("LITTORAL LAB RUNTIME "+(failures.Count==0?"PASS":"FAIL")+" "+folder);
        Application.Quit(failures.Count==0?0:1);
    }
    void UseKeyboard(){if(keys!=null)keys.MakeCurrent();}
    void OnDestroy(){InputSystem.onAfterUpdate-=UseKeyboard;if(keys!=null&&keys.added)InputSystem.RemoveDevice(keys);}
}
}
