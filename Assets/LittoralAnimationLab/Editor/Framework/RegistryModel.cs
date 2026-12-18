using System;
using System.Collections.Generic;
namespace Littoral.AnimationLab.Editor {
[Serializable] public sealed class RegistryDatabase {
    public int schema=2,autoTransitionRuleVersion;public string updatedUtc;
    public List<string> scanFolders=new List<string>{"Assets/Littoral"};
    public List<string> categories=new List<string>{"Pending Classification","Idle and Ready","Locomotion","Reception","Setting","Attack","Blocking","Diving and Defense","Serving","Landing and Recovery","Transition and Secondary Motion"};
    public List<AnimationRecord> clips=new List<AnimationRecord>();
    public List<AnalysisProfile> profiles=new List<AnalysisProfile>();
    public List<TransitionDefinition> transitions=new List<TransitionDefinition>();
    public List<SequenceDefinition> sequences=new List<SequenceDefinition>();
    public List<ReviewNote> reviews=new List<ReviewNote>();
    public List<FindingDecision> decisions=new List<FindingDecision>();
}
[Serializable] public sealed class AnimationRecord {
    public string rootMotionConfiguration;
    public string snapshotPath;public bool sourceAsset=true;
    public string adapterSourceName,motionRole="Unclassified";
    public string id,familyId,name,guid,path,sourceProject="Unknown (set provenance in Registry)",category="Pending Classification",skillType="Unclassified",skeleton="Unknown",avatarId="Unknown",compatibility="Unverified",adapter="Unsupported",motionHash,dependencyHash,duplicateOf,versionKind="Original",parentId,reviewStatus="Not Reviewed",testStatus="Not Tested",productionStatus="Not Released",importedUtc,sourceRevision;
    public long localId;public int version=1,boneCount;public float duration,frameRate;
    public bool deleted,isNew=true,humanMotion,loop,rootMotion,hasRootCurves;
    public List<string> tags=new List<string>();public List<string> boneMapping=new List<string>();
}
[Serializable] public sealed class AnalysisProfile {
    public string id="General",category="Pending Classification",context="Raw stationary preview";
    public float sampleHz=60,slideSpeed=.12f,contactHeight=.025f,penetration=.015f,jointRate=1200,angularAcceleration=80000,pelvisSpeed=8,meshStretchRatio=3,frameBudgetMs=16.7f;
    public bool stationaryLocomotion,explosive;
    public string[] reviewChecks=Array.Empty<string>();
}
[Serializable] public sealed class Finding {
    public string id,clipId,animationName,bone,metric,classification="Human Review Required",severity="Medium",explanation,recommendation;
    public int frame;public float time,value,threshold;
}
[Serializable] public sealed class FindingDecision {public string findingId,clipId,motionHash,profileHash,classification,reviewer,note,utc;}
[Serializable] public sealed class ReviewNote {public string clipId,versionHash,reviewer,status,comment,issues,technique,approvedVersion,utc;public int frame;}
[Serializable] public sealed class TestOutcome {public string name,status,detail;public double milliseconds;}
[Serializable] public sealed class MotionSample {
    public float time,footContactLeft,footContactRight,comHeight;
    public UnityEngine.Vector3 root,pelvis,com;
    public UnityEngine.Vector3[] positions;public UnityEngine.Quaternion[] rotations;
}
[Serializable] public sealed class AnalysisResult {
    public string clipId,motionHash,dependencyHash,profileHash,utc,unityVersion,projectVersion,configuration,overall="Not Tested",cacheKey;
    public List<TestOutcome> tests=new List<TestOutcome>();public List<Finding> findings=new List<Finding>();
    public List<MotionSample> samples=new List<MotionSample>();
    public string[] boneNames;public float duration,maxAngularVelocity,maxAngularAcceleration,maxPelvisSpeed,maxMeshStretch;public int sampleCount;
}
[Serializable] public sealed class TransitionDefinition {public string id=Guid.NewGuid().ToString("N"),sourceId,targetId,name;public float duration=.2f,exitTime=.8f;public bool enabled=true,userDefined;}
[Serializable] public sealed class SequenceDefinition {public string id=Guid.NewGuid().ToString("N"),name;public List<SequenceStep> steps=new List<SequenceStep>();}
[Serializable] public sealed class SequenceStep {public string clipId,label;public float start=0,end=-1,blend=.2f,speed=1;}
[Serializable] public sealed class BatchJob {public string id,createdUtc,updatedUtc,state="Running",projectVersion;public List<string> clipIds=new List<string>();public int nextIndex,cacheHits;public List<string> results=new List<string>();}
}
