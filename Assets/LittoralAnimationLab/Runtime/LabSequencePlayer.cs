using System;
using UnityEngine;
namespace Littoral.AnimationLab {
[Serializable] public sealed class RuntimeSequenceStep {public LabLibrary.Entry entry;public float start,end=-1,speed=1,blend=.2f;}
[DefaultExecutionOrder(100)] public sealed class LabSequencePlayer : MonoBehaviour {
    AnimationLab lab;RuntimeSequenceStep[] steps;int index;float elapsed;Vector3[] outgoing;Quaternion[] rotations;
    public bool Active {get;private set;}
    public void Begin(AnimationLab owner,RuntimeSequenceStep[] sequence){
        Stop();lab=owner;steps=sequence;if(steps.Length==0)return;outgoing=new Vector3[65];rotations=new Quaternion[65];index=0;Active=true;lab.externalClock=true;Enter();
    }
    void Enter(){
        lab.sampler.Capture(outgoing,rotations);var entries=new System.Collections.Generic.List<LabLibrary.Entry>(lab.library.entries);int selected=entries.FindIndex(x=>x.original==steps[index].entry.original);if(selected<0){entries.Add(steps[index].entry);selected=entries.Count-1;lab.library.entries=entries.ToArray();}
        lab.SetMode(0);lab.Select(selected);elapsed=0;
    }
    void LateUpdate(){
        if(!Active)return;var step=steps[index];float dt=Mathf.Min(.05f,Time.unscaledDeltaTime)*lab.speed;elapsed+=dt;
        float end=step.end<0?step.entry.original.length:Mathf.Min(step.end,step.entry.original.length);lab.Scrub(Mathf.Min(end,step.start+elapsed*Mathf.Max(.01f,step.speed)));
        lab.sampler.Blend(outgoing,rotations,step.blend<=0?1:Mathf.Clamp01(elapsed/step.blend));
        if(lab.productionRuntimePreview)lab.productionPreview.Apply(step.entry,lab.clock);
        lab.analysis.Observe(dt);lab.notice="Sequence step "+(index+1)+" / "+steps.Length+" • "+step.entry.original.name;
        if(lab.clock>=end){index++;if(index>=steps.Length)Stop();else Enter();}
    }
    public void Stop(){Active=false;if(lab)lab.externalClock=false;}
    void OnDisable(){Stop();}
}
}
