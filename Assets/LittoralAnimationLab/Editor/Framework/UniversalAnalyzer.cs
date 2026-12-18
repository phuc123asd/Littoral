using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Watch=System.Diagnostics.Stopwatch;
namespace Littoral.AnimationLab.Editor {
public static class UniversalAnalyzer {
    public static string CacheKey(AnimationRecord r,AnalysisProfile p)=>RegistryStore.Hash(RegistryStore.MotionHash(RegistryStore.Resolve(r))+RegistryStore.DependencyHash(r)+JsonUtility.ToJson(p)+RegistryStore.ProjectVersion()+RegistryStore.Hash(File.ReadAllText("Assets/LittoralAnimationLab/Editor/Framework/UniversalAnalyzer.cs")));
    public static AnalysisResult Analyze(AnimationRecord record,AnalysisProfile profile){
        var result=new AnalysisResult{clipId=record.id,motionHash=record.motionHash,dependencyHash=record.dependencyHash,profileHash=RegistryStore.Hash(JsonUtility.ToJson(profile)),utc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,projectVersion=RegistryStore.ProjectVersion(),configuration=JsonUtility.ToJson(profile),duration=record.duration};
        void Test(string name,string status,string detail,double ms=0)=>result.tests.Add(new TestOutcome{name=name,status=status,detail=detail,milliseconds=ms});
        void Finding(string metric,string bone,int frame,float time,float value,float threshold,string classification,string explanation,string recommendation){
            if(result.findings.Any(x=>x.metric==metric&&x.bone==bone))return; // First occurrence per metric/bone; full sampled trajectories retain context.
            result.findings.Add(new Finding{id=RegistryStore.Hash(record.id+record.motionHash+result.profileHash+metric+bone+frame),clipId=record.id,animationName=record.name,bone=bone,frame=frame,time=time,value=value,threshold=threshold,metric=metric,classification=classification,severity=classification=="Confirmed Error"?"High":classification=="Advisory"?"Low":"Medium",explanation=explanation,recommendation=recommendation});
        }
        GameObject root=null;Mesh mesh=null;
        try {
            var clip=RegistryStore.Resolve(record);
            if(!clip)throw new InvalidOperationException("Clip asset/local ID no longer resolves");
            result.motionHash=RegistryStore.MotionHash(clip);result.cacheKey=CacheKey(record,profile);
            Test("Asset integrity","Passed","Clip resolves by GUID/local ID; motion hash captured");
            if(record.adapter=="Unsupported")throw new InvalidOperationException("Unsupported skeleton/bindings; classify/map source before playback");
            Test("Skeleton compatibility",record.adapter=="Humanoid"?"Warning":"Passed",record.skeleton+"; binding map "+record.boneMapping.Count);
            Test("Avatar compatibility","Passed",record.avatarId+"; runtime Humanoid validity checked by sampler");
            var library=AssetDatabase.LoadAssetAtPath<LabLibrary>("Assets/LittoralAnimationLab/Library.asset");root=new GameObject("Universal analyzer isolated actor");
            using(var sampler=new LabPoseSampler(library.productionPrefab,root.transform,"Batch actor")){
                var entry=new LabLibrary.Entry{original=clip,path=record.path,directionFields=record.adapter=="AthleteFields",productionAction=record.adapterSourceName,productionSegment=record.adapterSourceName,group=record.category};
                result.boneNames=sampler.bones.Select(x=>x.name).ToArray();
                var rig=sampler.athlete.rig;var hips=rig.GetBoneTransform(HumanBodyBones.Hips);var lf=rig.GetBoneTransform(HumanBodyBones.LeftFoot);var rf=rig.GetBoneTransform(HumanBodyBones.RightFoot);var chest=rig.GetBoneTransform(HumanBodyBones.Chest)??rig.GetBoneTransform(HumanBodyBones.Spine);var head=rig.GetBoneTransform(HumanBodyBones.Head);
                var render=sampler.athlete.GetComponentInChildren<SkinnedMeshRenderer>();mesh=new Mesh();
                var original=render.sharedMesh.vertices;var triangles=render.sharedMesh.triangles;var edges=new List<(int a,int b,float length)>();
                for(int i=0;i<triangles.Length&&edges.Count<512;i+=Mathf.Max(3,(triangles.Length/512/3)*3)){int a=triangles[i],b=triangles[i+1];float length=Vector3.Distance(original[a],original[b]);if(length>.0001f)edges.Add((a,b,length));}
                Quaternion[] previous=new Quaternion[65];float[] previousSpeed=new float[65];Vector3 prevPelvis=Vector3.zero,prevLeft=Vector3.zero,prevRight=Vector3.zero;
                bool wasL=false,wasR=false;float dt=1/Mathf.Clamp(profile.sampleHz,15,240);int frames=Mathf.CeilToInt(clip.length/dt);double totalMs=0;int meshSamples=0;bool invalid=false;
                var watch=new Watch();
                for(int frame=0;frame<=frames;frame++){
                    float time=Mathf.Min(clip.length,frame*dt);float actual=frame==frames?clip.length-(frame-1)*dt:dt;if(actual<=0)actual=dt;
                    watch.Restart();sampler.Sample(entry,time);
                    var sample=new MotionSample{time=time,root=sampler.athlete.rig.transform.position,pelvis=hips.position,positions=sampler.bones.Select(x=>x.position).ToArray(),rotations=sampler.bones.Select(x=>x.localRotation).ToArray()};
                    sample.com=hips.position*.5f+chest.position*.3f+head.position*.08f+(lf.position+rf.position)*.06f;sample.comHeight=sample.com.y;
                    float left=lf.position.y-.081f,right=rf.position.y-.081f;bool lc=left<=profile.contactHeight,rc=right<=profile.contactHeight;sample.footContactLeft=lc?1:0;sample.footContactRight=rc?1:0;
                    if(Mathf.Min(left,right)<-profile.penetration)Finding("Ground penetration",left<right?lf.name:rf.name,frame,time,-Mathf.Min(left,right),profile.penetration,record.category=="Diving and Defense"?"Advisory":"Probable Issue","Bone sole estimate below floor; not a mesh-surface measurement","Review mesh soles, ground level, phase and production IK");
                    for(int i=0;i<65;i++){
                        var position=sample.positions[i];var q=sample.rotations[i];
                        if(!Finite(position.x)||!Finite(position.y)||!Finite(position.z)||!Finite(q.x)||!Finite(q.y)||!Finite(q.z)||!Finite(q.w)){invalid=true;Finding("Non-finite transform",result.boneNames[i],frame,time,float.MaxValue,0,"Confirmed Error","NaN/Infinity in evaluated transform","Repair invalid curve/import data before any review");}
                        if(frame>0){float angular=Quaternion.Angle(previous[i],q)/actual;result.maxAngularVelocity=Mathf.Max(result.maxAngularVelocity,angular);float acceleration=Mathf.Abs(angular-previousSpeed[i])/actual;result.maxAngularAcceleration=Mathf.Max(result.maxAngularAcceleration,acceleration);
                            if(angular>profile.jointRate)Finding("Angular velocity",result.boneNames[i],frame,time,angular,profile.jointRate,profile.explosive?"Advisory":"Human Review Required","High angular rate depends on skill and phase; explosive motion is not automatically incorrect","Inspect adjacent frames and reference; preserve explosive timing");
                            if(frame>1&&acceleration>profile.angularAcceleration)Finding("Angular acceleration",result.boneNames[i],frame,time,acceleration,profile.angularAcceleration,"Human Review Required","Change in local angular-speed magnitude; not signed biomechanical torque","Inspect trajectory and transition phase");previousSpeed[i]=angular;
                        }previous[i]=q;
                    }
                    if(frame>0){
                        float slide=Mathf.Max(lc&&wasL?Vector3.ProjectOnPlane(lf.position-prevLeft,Vector3.up).magnitude/actual:0,rc&&wasR?Vector3.ProjectOnPlane(rf.position-prevRight,Vector3.up).magnitude/actual:0);
                        if(slide>profile.slideSpeed)Finding("Foot sliding",lc?lf.name:rf.name,frame,time,slide,profile.slideSpeed,profile.stationaryLocomotion?"Advisory":"Probable Issue",profile.stationaryLocomotion?"Stationary locomotion intentionally moves feet; world movement must be reviewed":"Contact inferred from height across adjacent samples","Compare moving/production preview, support timing and sole calibration");
                        float pelvis=Vector3.Distance(sample.pelvis,prevPelvis)/actual;result.maxPelvisSpeed=Mathf.Max(result.maxPelvisSpeed,pelvis);if(pelvis>profile.pelvisSpeed)Finding("Pelvis velocity",hips.name,frame,time,pelvis,profile.pelvisSpeed,profile.explosive?"Advisory":"Human Review Required","World pelvis speed in raw preview","Review authored offsets and production root placement");
                    }
                    if(frame%4==0){render.BakeMesh(mesh);var vertices=mesh.vertices;meshSamples++;foreach(var v in vertices)if(!Finite(v.x)||!Finite(v.y)||!Finite(v.z)){invalid=true;Finding("Non-finite mesh",render.name,frame,time,float.MaxValue,0,"Confirmed Error","Baked vertex contains NaN/Infinity","Inspect weights, transforms and mesh import");break;}
                        foreach(var edge in edges){float stretch=Vector3.Distance(vertices[edge.a],vertices[edge.b])/edge.length;result.maxMeshStretch=Mathf.Max(result.maxMeshStretch,stretch);if(stretch>profile.meshStretchRatio)Finding("Mesh edge stretch",render.name,frame,time,stretch,profile.meshStretchRatio,"Human Review Required","Sampled mesh edges relative to source bind geometry; skin folds and scale can affect ratios","Review local deformation visually; do not auto-edit weights");}
                    }
                    watch.Stop();totalMs+=watch.Elapsed.TotalMilliseconds;result.samples.Add(sample);prevPelvis=sample.pelvis;prevLeft=lf.position;prevRight=rf.position;wasL=lc;wasR=rc;
                }
                result.sampleCount=result.samples.Count;
                Test("Playback",invalid?"Failed":"Passed",result.sampleCount+" samples; events suppressed");
                Test("Root motion","Human Review Required","Root trajectory captured; raw preview does not certify gameplay displacement");
                Test("Foot contact",result.findings.Any(x=>x.metric=="Foot sliding")?"Warning":"Passed","Height-based support estimate, profile-specific");
                Test("Joint continuity",result.findings.Any(x=>x.metric.StartsWith("Angular"))?"Warning":"Passed","Angular velocity/acceleration and joint trajectories captured");
                Test("Mesh deformation",invalid?"Failed":result.maxMeshStretch>profile.meshStretchRatio?"Warning":"Passed",meshSamples+" baked samples; 512 deterministic mesh-edge checks; max ratio "+result.maxMeshStretch);
                double average=totalMs/result.sampleCount;Test("Performance",average>profile.frameBudgetMs?"Advisory":"Passed","Editor CPU sample mean incl. periodic BakeMesh; not target-player FPS",average);
                Test("Production dependency compatibility","Human Review Required","Original rig valid; isolated preview only. No release/integration performed");
                Test("Animation transitions","Not Tested","Transition graph/sequence tests are recorded separately");
                result.overall=invalid?"Failed":result.findings.Count>0?"Warning":"Human Review Required";
            }
        }catch(Exception ex){Test("Asset/playback failure","Failed",ex.Message);result.overall="Failed";}
        finally {if(mesh)UnityEngine.Object.DestroyImmediate(mesh);if(root)UnityEngine.Object.DestroyImmediate(root);}
        foreach(string name in new[]{"Asset integrity","Skeleton compatibility","Avatar compatibility","Playback","Root motion","Foot contact","Joint continuity","Mesh deformation","Animation transitions","Performance","Production dependency compatibility"})if(!result.tests.Any(x=>x.name==name))Test(name,"Not Tested","Prior test failed; batch continues with next clip");
        return result;
    }
    static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
}
}
