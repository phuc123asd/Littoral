using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
[Serializable] public sealed class TransitionResult {
    public string id,sourceId,targetId,utc,status,detail;public float duration,exitTime,maxJointRate,maxPelvisSpeed,maxRootSpeed,maxFootSlide,maxRootRotation,directionDegrees;
}
[Serializable] public sealed class SequenceResult {public string id,name,utc,status;public List<TransitionResult> joins=new List<TransitionResult>();}
[Serializable] public sealed class ComparisonResult {
    public string leftId,rightId,leftHash,rightHash,utc,status;public float leftDuration,rightDuration,maxJointDifference,maxRootDistance,maxPelvisDistance,maxBoneTrajectoryDistance,maxComDistance,contactDisagreementFraction,maxMeshVertexDistance;public int normalizedSamples;
}
public static class TransitionAnalysis {
    static LabLibrary.Entry Entry(AnimationRecord r)=>new LabLibrary.Entry{original=RegistryStore.Resolve(r),path=r.path,directionFields=r.adapter=="AthleteFields",productionAction=r.adapterSourceName,productionSegment=r.adapterSourceName,group=r.category};
    public static TransitionResult Run(RegistryDatabase db,TransitionDefinition transition){
        var result=new TransitionResult{id=transition.id,sourceId=transition.sourceId,targetId=transition.targetId,utc=DateTime.UtcNow.ToString("o"),duration=transition.duration,exitTime=transition.exitTime,status="Not Tested"};var root=new GameObject("Isolated transition test");
        try {
            var a=db.clips.First(x=>x.id==transition.sourceId);var b=db.clips.First(x=>x.id==transition.targetId);if(a.adapter=="Unsupported"||b.adapter=="Unsupported")throw new InvalidOperationException("Unsupported bindings");
            var library=AssetDatabase.LoadAssetAtPath<LabLibrary>("Assets/LittoralAnimationLab/Library.asset");
            using(var sampler=new LabPoseSampler(library.productionPrefab,root.transform,"Transition actor")){
                var source=Entry(a);var target=Entry(b);var p=new Vector3[65];var q=new Quaternion[65];var previous=new Quaternion[65];var hips=sampler.athlete.rig.GetBoneTransform(HumanBodyBones.Hips);var foot=sampler.athlete.rig.GetBoneTransform(HumanBodyBones.LeftFoot);
                Vector3 prevH=Vector3.zero,prevF=Vector3.zero,prevRoot=Vector3.zero;Quaternion prevRootRotation=Quaternion.identity;Vector3 first=Vector3.zero,last=Vector3.zero;
                float duration=Mathf.Max(.001f,transition.duration),dt=1f/60;int frames=Mathf.CeilToInt(duration/dt);
                for(int i=0;i<=frames;i++){
                    float t=Mathf.Min(i*dt,duration);sampler.Sample(source,Mathf.Min(a.duration*transition.exitTime+t,a.duration));sampler.Capture(p,q);sampler.Sample(target,Mathf.Min(t,b.duration));sampler.Blend(p,q,t/duration);
                    if(i==0)first=hips.position;last=hips.position;
                    if(i>0){for(int j=0;j<65;j++)result.maxJointRate=Mathf.Max(result.maxJointRate,Quaternion.Angle(previous[j],sampler.bones[j].localRotation)/dt);result.maxPelvisSpeed=Mathf.Max(result.maxPelvisSpeed,Vector3.Distance(prevH,hips.position)/dt);result.maxRootSpeed=Mathf.Max(result.maxRootSpeed,Vector3.Distance(prevRoot,sampler.athlete.rig.transform.position)/dt);result.maxRootRotation=Mathf.Max(result.maxRootRotation,Quaternion.Angle(prevRootRotation,sampler.athlete.rig.transform.rotation));if(foot.position.y<.106f&&prevF.y<.106f)result.maxFootSlide=Mathf.Max(result.maxFootSlide,Vector3.ProjectOnPlane(foot.position-prevF,Vector3.up).magnitude/dt);}
                    for(int j=0;j<65;j++)previous[j]=sampler.bones[j].localRotation;prevH=hips.position;prevF=foot.position;prevRoot=sampler.athlete.rig.transform.position;prevRootRotation=sampler.athlete.rig.transform.rotation;
                }
                result.directionDegrees=Vector3.ProjectOnPlane(last-first,Vector3.up).sqrMagnitude>1e-6f?Vector3.SignedAngle(Vector3.forward,Vector3.ProjectOnPlane(last-first,Vector3.up),Vector3.up):0;
                result.status=result.maxJointRate>RegistryStore.Profile(db,b).jointRate||result.maxPelvisSpeed>RegistryStore.Profile(db,b).pelvisSpeed?"Warning":"Human Review Required";result.detail="Pose blend sweep; stationary scene root, foot contact heuristic. No automatic technique approval.";
            }
        }catch(Exception ex){result.status="Failed";result.detail=ex.Message;}finally {UnityEngine.Object.DestroyImmediate(root);}
        RegistryStore.Write(RegistryStore.Data+"/Transitions/"+transition.id+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+".json",result);return result;
    }
    public static SequenceResult Sequence(RegistryDatabase db,SequenceDefinition sequence){
        var result=new SequenceResult{id=sequence.id,name=sequence.name,utc=DateTime.UtcNow.ToString("o"),status="Human Review Required"};
        for(int i=1;i<sequence.steps.Count;i++){
            var previous=sequence.steps[i-1];var current=sequence.steps[i];var source=db.clips.First(x=>x.id==previous.clipId);
            var join=Run(db,new TransitionDefinition{sourceId=previous.clipId,targetId=current.clipId,duration=current.blend,exitTime=previous.end<0?1:Mathf.Clamp01(previous.end/Mathf.Max(.001f,source.duration))});result.joins.Add(join);if(join.status=="Failed")result.status="Failed";
        }
        RegistryStore.Write(RegistryStore.Data+"/Sequences/"+sequence.id+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+".json",result);return result;
    }
    public static ComparisonResult Compare(RegistryDatabase db,AnimationRecord a,AnimationRecord b){
        var result=new ComparisonResult{leftId=a.id,rightId=b.id,leftHash=a.motionHash,rightHash=b.motionHash,leftDuration=a.duration,rightDuration=b.duration,utc=DateTime.UtcNow.ToString("o"),status="Human Review Required"};
        var root=new GameObject("Version comparison");Mesh ma=new Mesh(),mb=new Mesh();
        try {
            var library=AssetDatabase.LoadAssetAtPath<LabLibrary>("Assets/LittoralAnimationLab/Library.asset");
            using(var sa=new LabPoseSampler(library.productionPrefab,root.transform,"Original version"))using(var sb=new LabPoseSampler(library.productionPrefab,root.transform,"Candidate version")){
                var ra=sa.athlete.GetComponentInChildren<SkinnedMeshRenderer>();var rb=sb.athlete.GetComponentInChildren<SkinnedMeshRenderer>();int contactDifferences=0;
                for(int i=0;i<=60;i++){
                    float phase=i/60f;sa.Sample(Entry(a),phase*a.duration);sb.Sample(Entry(b),phase*b.duration);
                    for(int j=0;j<65;j++){result.maxJointDifference=Mathf.Max(result.maxJointDifference,Quaternion.Angle(sa.bones[j].localRotation,sb.bones[j].localRotation));result.maxBoneTrajectoryDistance=Mathf.Max(result.maxBoneTrajectoryDistance,Vector3.Distance(sa.bones[j].position,sb.bones[j].position));}
                    var ar=sa.athlete.rig;var br=sb.athlete.rig;var ah=ar.GetBoneTransform(HumanBodyBones.Hips);var bh=br.GetBoneTransform(HumanBodyBones.Hips);
                    result.maxRootDistance=Mathf.Max(result.maxRootDistance,Vector3.Distance(ar.transform.position,br.transform.position));result.maxPelvisDistance=Mathf.Max(result.maxPelvisDistance,Vector3.Distance(ah.position,bh.position));
                    var aCom=ah.position*.7f+ar.GetBoneTransform(HumanBodyBones.Head).position*.3f;var bCom=bh.position*.7f+br.GetBoneTransform(HumanBodyBones.Head).position*.3f;result.maxComDistance=Mathf.Max(result.maxComDistance,Vector3.Distance(aCom,bCom));
                    foreach(var bone in new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot})if((ar.GetBoneTransform(bone).position.y<.106f)!=(br.GetBoneTransform(bone).position.y<.106f))contactDifferences++;
                    if(i%5==0){ra.BakeMesh(ma);rb.BakeMesh(mb);var va=ma.vertices;var vb=mb.vertices;for(int j=0;j<Mathf.Min(va.Length,vb.Length);j++)result.maxMeshVertexDistance=Mathf.Max(result.maxMeshVertexDistance,Vector3.Distance(va[j],vb[j]));}
                }
                result.normalizedSamples=61;result.contactDisagreementFraction=contactDifferences/122f;
            }
        }catch(Exception ex){result.status="Failed: "+ex.Message;}finally {UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(ma);UnityEngine.Object.DestroyImmediate(mb);}
        RegistryStore.Write(RegistryStore.Data+"/Comparisons/"+RegistryStore.Hash(a.id+b.id)+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+".json",result);return result;
    }
}
}
