using System;
using System.Reflection;
using UnityEngine;
namespace Littoral.AnimationLab {
// Preview orchestration reuses the production solver implementations. No replacement IK algorithm.
public sealed class ProductionPreview {
    readonly Athlete athlete;readonly GroundLeg left,right;readonly PassPlatform platform;
    readonly Action<bool,Vector3> align;readonly FieldInfo elapsed,committed,contact;
    public bool footIK=true,handIK=true,contactAlignment=true,rootPlacement=true;
    public bool useDefaultTarget=true;
    public Vector3 target=new Vector3(0,1.09297f,.61f);
    public string status="Raw preview";
    public ProductionPreview(LabPoseSampler sampler){
        athlete=sampler.athlete;left=new GroundLeg(athlete,false);right=new GroundLeg(athlete,true);platform=new PassPlatform(athlete);
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var form=typeof(RallyMotion);align=(Action<bool,Vector3>)Delegate.CreateDelegate(typeof(Action<bool,Vector3>),athlete.Form,form.GetMethod("Align",flags));
        elapsed=form.GetField("elapsed",flags);committed=form.GetField("committed",flags);contact=form.GetField("contact",flags);
    }
    public bool Apply(LabLibrary.Entry entry,float clock){
        string name=string.IsNullOrEmpty(entry.productionSegment)?entry.original.name:entry.productionSegment;bool pass=name=="Ready"||name=="Pass"||name=="Recovery";
        bool attack=name=="Approach"||name=="Spike"||name=="Landing";
        if(!pass&&!attack){status="Production correction adapter unavailable for this clip; raw preview retained";return false;}
        float t=pass?(name=="Ready"?clock/entry.original.length*.32f:name=="Pass"?.32f+clock:.84f+clock/entry.original.length*.76f):name=="Approach"?AttackTrack.Lift+clock-entry.original.length:name=="Spike"?AttackTrack.Start+clock:AttackTrack.End+clock/entry.original.length*(AttackTrack.Duration-AttackTrack.End);
        var rig=athlete.rig;var hips=rig.GetBoneTransform(HumanBodyBones.Hips);var lf=rig.GetBoneTransform(HumanBodyBones.LeftFoot);var rf=rig.GetBoneTransform(HumanBodyBones.RightFoot);var l=lf.position;var r=rf.position;
        athlete.action=pass?Move.Pass:Move.Spike;athlete.velocity=Vector3.zero;
        if(rootPlacement){if(pass)hips.position+=Vector3.up*.0017f;else if(name!="Approach"){var offset=AttackTrack.Offset(t);offset.y+=AttackTrack.Pelvis(t).y-(t>AttackTrack.Lift&&t<AttackTrack.Land?.967f:AttackTrack.Pelvis(t).y);hips.position=athlete.Pos+athlete.transform.rotation*offset;}}
        if(handIK&&pass)platform.Apply(t-.32f);
        if(contactAlignment){
            // The same production Align method, with explicit stationary contact context and no live ball.
            Vector3 localTarget=useDefaultTarget?(pass?new Vector3(0,RallyMotion.PassHeight,RallyMotion.PassDepth):new Vector3(RallyMotion.SpikeSide,RallyMotion.SpikeHeight,RallyMotion.SpikeDepth)):target;
            double relative=pass?t-.32:t-AttackTrack.Start;elapsed.SetValue(athlete.Form,relative);committed.SetValue(athlete.Form,true);contact.SetValue(athlete.Form,athlete.transform.TransformPoint(localTarget));align(pass,athlete.transform.TransformPoint(localTarget));
        }
        if(footIK){left.Solve(athlete,pass,t,l);right.Solve(athlete,pass,t,r);}else {left.Release();right.Release();}
        status="Production GroundLeg / PassPlatform / RallyMotion.Align / AttackTrack; isolated stationary contact context";return true;
    }
    public void Reset(){left.Release();right.Release();athlete.Form.Reset();}
}
}
