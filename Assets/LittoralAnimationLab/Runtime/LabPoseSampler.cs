using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
namespace Littoral.AnimationLab {
// Calls the existing direction-to-bone production adapter without changing its API.
// Sampling never executes Impact events or match simulation.
public sealed class LabPoseSampler : IDisposable {
    public readonly Athlete athlete;
    public readonly Transform[] bones;
    readonly Vector3[] bindPosition,scale;
    readonly Quaternion[] bindRotation;
    readonly Action<Vector3> pose;
    readonly GameObject owner;
    readonly GameObject curveRoot;
    readonly Transform[] curveBones;
    readonly Transform[] mappedActual,mappedSample;readonly Vector3[] mappedPosition,mappedScale;readonly Quaternion[] mappedRotation;
    PlayableGraph humanoidGraph;AnimationClipPlayable humanoidPlayable;AnimationClip humanoidClip;
    readonly Vector3[] defaultDirections;
    public LabPoseSampler(GameObject prefab,Transform parent,string name) {
        owner=UnityEngine.Object.Instantiate(prefab,parent);owner.name=name;
        athlete=owner.GetComponent<Athlete>();
        if(!athlete || !athlete.rig || !athlete.rig.avatar || !athlete.rig.avatar.isValid || !athlete.rig.avatar.isHuman)
            throw new InvalidOperationException("Lab requires the valid production Humanoid prefab.");
        var all=athlete.rig.GetComponentsInChildren<Transform>(true);
        bones=Array.FindAll(all,t=>t.name.StartsWith("mixamorig:",StringComparison.Ordinal));
        if(bones.Length!=65)throw new InvalidOperationException("Expected 65 production bones, found "+bones.Length);
        bindPosition=new Vector3[bones.Length];bindRotation=new Quaternion[bones.Length];scale=new Vector3[bones.Length];
        for(int i=0;i<bones.Length;i++){bindPosition[i]=bones[i].localPosition;bindRotation[i]=bones[i].localRotation;scale[i]=bones[i].localScale;}
        var map=new System.Collections.Generic.Dictionary<Transform,Transform>();
        foreach(var node in all){
            if(node!=all[0]&&node.GetComponent<Renderer>())continue;
            var copy=new GameObject(node.name).transform;copy.SetParent(node==all[0]?athlete.transform:map[node.parent],false);
            copy.SetLocalPositionAndRotation(node.localPosition,node.localRotation);copy.localScale=node.localScale;map[node]=copy;
        }
        curveRoot=map[all[0]].gameObject;curveRoot.name="Lab transform sampling skeleton";
        var genericSampler=curveRoot.AddComponent<Animator>();genericSampler.avatar=null;genericSampler.enabled=false;genericSampler.applyRootMotion=false;genericSampler.fireEvents=false;genericSampler.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        curveBones=Array.ConvertAll(bones,b=>map[b]);
        mappedActual=new Transform[map.Count];mappedSample=new Transform[map.Count];map.Keys.CopyTo(mappedActual,0);mappedPosition=new Vector3[map.Count];mappedRotation=new Quaternion[map.Count];mappedScale=new Vector3[map.Count];
        for(int i=0;i<map.Count;i++){mappedSample[i]=map[mappedActual[i]];mappedPosition[i]=mappedActual[i].localPosition;mappedRotation[i]=mappedActual[i].localRotation;mappedScale[i]=mappedActual[i].localScale;}
        athlete.Bind();athlete.end=-1;
        defaultDirections=new[]{athlete.lean,athlete.gaze,athlete.lArm,athlete.rArm,athlete.lElbow,athlete.rElbow,athlete.lThigh,athlete.rThigh,athlete.lKnee,athlete.rKnee,athlete.lFoot,athlete.rFoot};
        athlete.motion.fireEvents=false;athlete.rig.fireEvents=false;
        pose=(Action<Vector3>)Delegate.CreateDelegate(typeof(Action<Vector3>),athlete,typeof(Athlete).GetMethod("Pose",BindingFlags.NonPublic|BindingFlags.Instance));
    }
    public void Sample(LabLibrary.Entry entry,float time,bool refined=false) {
        var clip=refined&&entry.refined?entry.refined:entry.original;
        if(!clip)return;
        for(int i=0;i<mappedActual.Length;i++){mappedActual[i].SetLocalPositionAndRotation(mappedPosition[i],mappedRotation[i]);mappedActual[i].localScale=mappedScale[i];}
        athlete.action=Enum.TryParse(string.IsNullOrEmpty(entry.productionAction)?entry.original.name:entry.productionAction,out Move m)?m:Move.None;athlete.age=time;
        if(clip.humanMotion){
            if(!humanoidGraph.IsValid()||humanoidClip!=clip){
                if(humanoidGraph.IsValid())humanoidGraph.Destroy();
                humanoidGraph=PlayableGraph.Create("Lab humanoid retarget preview");humanoidGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                humanoidPlayable=AnimationClipPlayable.Create(humanoidGraph,clip);humanoidPlayable.SetApplyFootIK(false);humanoidPlayable.SetApplyPlayableIK(false);
                var output=AnimationPlayableOutput.Create(humanoidGraph,"Humanoid",athlete.rig);output.SetSourcePlayable(humanoidPlayable);humanoidGraph.Play();humanoidClip=clip;
            }
            athlete.rig.enabled=true;athlete.rig.applyRootMotion=false;athlete.rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            humanoidPlayable.SetTime(Mathf.Clamp(time,0,clip.length));humanoidGraph.Evaluate(0);return;
        }
        if(humanoidGraph.IsValid()){humanoidGraph.Destroy();humanoidClip=null;}athlete.rig.enabled=false;
        if(entry.directionFields){
            if(athlete.TrySampleFullPose(clip,time))return;
            athlete.lean=defaultDirections[0];athlete.gaze=defaultDirections[1];athlete.lArm=defaultDirections[2];athlete.rArm=defaultDirections[3];athlete.lElbow=defaultDirections[4];athlete.rElbow=defaultDirections[5];athlete.lThigh=defaultDirections[6];athlete.rThigh=defaultDirections[7];athlete.lKnee=defaultDirections[8];athlete.rKnee=defaultDirections[9];athlete.lFoot=defaultDirections[10];athlete.rFoot=defaultDirections[11];athlete.focus=0;

            clip.SampleAnimation(athlete.gameObject,Mathf.Clamp(time,0,clip.length));
            pose(athlete.Pos+athlete.transform.forward*.6f+Vector3.up*1.5f);
        }else {
            // Transform curves cannot be sampled on a Humanoid Animator object.
            // Use the same unanimated skeleton strategy as production PoseLayer.
            for(int i=0;i<mappedSample.Length;i++){mappedSample[i].SetLocalPositionAndRotation(mappedPosition[i],mappedRotation[i]);mappedSample[i].localScale=mappedScale[i];}
            clip.SampleAnimation(curveRoot,Mathf.Clamp(time,0,clip.length));
            for(int i=0;i<mappedActual.Length;i++){mappedActual[i].SetLocalPositionAndRotation(mappedSample[i].localPosition,mappedSample[i].localRotation);mappedActual[i].localScale=mappedSample[i].localScale;}
        }
    }
    public void Capture(Vector3[] positions,Quaternion[] rotations){for(int i=0;i<bones.Length;i++){positions[i]=bones[i].localPosition;rotations[i]=bones[i].localRotation;}}
    public void Blend(Vector3[] positions,Quaternion[] rotations,float weight){for(int i=0;i<bones.Length;i++){bones[i].localPosition=Vector3.Lerp(positions[i],bones[i].localPosition,weight);bones[i].localRotation=Quaternion.Slerp(rotations[i],bones[i].localRotation,weight);}}
    public void Dispose(){if(humanoidGraph.IsValid())humanoidGraph.Destroy();if(owner){if(Application.isPlaying)UnityEngine.Object.Destroy(owner);else UnityEngine.Object.DestroyImmediate(owner);}}
}
}
