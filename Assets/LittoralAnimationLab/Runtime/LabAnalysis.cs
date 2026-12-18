using System;
using System.Collections.Generic;
using UnityEngine;
namespace Littoral.AnimationLab {
[Serializable] public sealed class LabResult {
    public string animationName,assetPath,variant="Original",status="Not Tested",playback="Not Tested",visualReview="Not Tested",transition="Not Tested";
    public float duration,frameRate,maxFootSlideSpeed,maxGroundPenetration,maxJointDegreesPerSecond,maxRootSpeed,maxPelvisSpeed;
    public int boneCount,samples,contactSamples;
    public string footSliding="Not Tested",groundPenetration="Not Tested",jointContinuity="Not Tested",rootMotionContinuity="Not Tested",landing="Not Tested";
    public string measurementContext="Isolated clip, stationary root; contact/landing classification heuristic; no technique certification";
}
[Serializable] public sealed class LabReport {public string generatedUtc; public List<LabResult> animations=new List<LabResult>();}
public sealed class LabAnalysis {
    public float contactHeight=.025f,slideSpeed=.12f,penetrationTolerance=.015f,jointRate=1200,rootSpeed=9,pelvisSpeed=8;
    readonly Transform root,hips,left,right,leftToe,rightToe;
    readonly Transform[] bones;
    readonly Quaternion[] previousRot;
    Vector3 previousLeft,previousRight,previousRoot,previousPelvis;
    bool seeded,wasLeft,wasRight,wasAir;
    float leftSole,rightSole,leftToeSole,rightToeSole;
    public readonly LabResult result;
    public LabAnalysis(LabPoseSampler sampler,LabLibrary.Entry entry,bool refined=false) {
        root=sampler.athlete.transform;bones=sampler.bones;
        var rig=sampler.athlete.rig;
        hips=rig.GetBoneTransform(HumanBodyBones.Hips);left=rig.GetBoneTransform(HumanBodyBones.LeftFoot);right=rig.GetBoneTransform(HumanBodyBones.RightFoot);
        leftToe=rig.GetBoneTransform(HumanBodyBones.LeftToes);rightToe=rig.GetBoneTransform(HumanBodyBones.RightToes);
        // Sole offsets from production adapter. Bone origins are not mesh sole surfaces.
        leftSole=rightSole=.081f;leftToeSole=rightToeSole=.033f;
        previousRot=new Quaternion[bones.Length];var c=refined&&entry.refined?entry.refined:entry.original;
        result=new LabResult{animationName=c.name,assetPath=entry.path,variant=refined?"Experimental copy":"Original",duration=c.length,frameRate=c.frameRate,boneCount=bones.Length};
    }
    public void ResetContinuity(){seeded=false;}
    public void Observe(float dt) {
        if(dt<=0)return;
        Vector3 l=left.position,r=right.position,h=hips.position,p=root.position;
        float ly=Mathf.Min(l.y-leftSole,leftToe.position.y-leftToeSole),ry=Mathf.Min(r.y-rightSole,rightToe.position.y-rightToeSole);
        bool lc=ly<=contactHeight,rc=ry<=contactHeight;
        result.maxGroundPenetration=Mathf.Max(result.maxGroundPenetration,-Mathf.Min(ly,ry));
        if(lc||rc)result.contactSamples++;
        if(seeded){
            if(lc&&wasLeft)result.maxFootSlideSpeed=Mathf.Max(result.maxFootSlideSpeed,Vector3.ProjectOnPlane(l-previousLeft,Vector3.up).magnitude/dt);
            if(rc&&wasRight)result.maxFootSlideSpeed=Mathf.Max(result.maxFootSlideSpeed,Vector3.ProjectOnPlane(r-previousRight,Vector3.up).magnitude/dt);
            result.maxRootSpeed=Mathf.Max(result.maxRootSpeed,Vector3.Distance(p,previousRoot)/dt);
            result.maxPelvisSpeed=Mathf.Max(result.maxPelvisSpeed,Vector3.Distance(h,previousPelvis)/dt);
            for(int i=0;i<bones.Length;i++)result.maxJointDegreesPerSecond=Mathf.Max(result.maxJointDegreesPerSecond,Quaternion.Angle(previousRot[i],bones[i].localRotation)/dt);
            if(wasAir&&(lc||rc))result.landing=(Mathf.Abs(l.y-r.y)>.25f||result.maxGroundPenetration>penetrationTolerance)?"Warning (heuristic)":"Observed; visual review required";
        }
        for(int i=0;i<bones.Length;i++)previousRot[i]=bones[i].localRotation;
        previousLeft=l;previousRight=r;previousRoot=p;previousPelvis=h;wasLeft=lc;wasRight=rc;wasAir=!lc&&!rc;seeded=true;result.samples++;
        result.playback="Sampled";
        result.footSliding=result.contactSamples==0?"Not Tested":result.maxFootSlideSpeed>slideSpeed?"Warning (contact heuristic)":"Within configured threshold";
        result.groundPenetration=result.maxGroundPenetration>penetrationTolerance?"Warning (sole estimate)":"Within configured threshold";
        result.jointContinuity=result.maxJointDegreesPerSecond>jointRate?"Warning (rate heuristic)":"Within configured threshold";
        result.rootMotionContinuity=result.maxRootSpeed>rootSpeed?"Warning":"Within configured threshold (stationary root in clip sweep)";
        string numericStatus=result.maxFootSlideSpeed>slideSpeed||result.maxGroundPenetration>penetrationTolerance||result.maxJointDegreesPerSecond>jointRate||result.maxRootSpeed>rootSpeed||result.maxPelvisSpeed>pelvisSpeed?"Warning":"Not Tested";
        result.status=result.visualReview=="Failed"?"Failed":numericStatus=="Warning"||result.visualReview=="Warning"?"Warning":result.visualReview=="Passed"?"Passed":"Not Tested";
    }
}
}
