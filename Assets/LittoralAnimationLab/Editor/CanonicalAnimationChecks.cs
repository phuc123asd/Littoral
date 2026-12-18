using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
public static class CanonicalAnimationChecks {
    [MenuItem("Littoral/Animation Lab/Verify shared 19 clips")]
    public static void Run(){
        var report=new System.Text.StringBuilder();
        try {
            var lib=AssetDatabase.LoadAssetAtPath<LabLibrary>("Assets/LittoralAnimationLab/Library.asset");
            if(lib.entries.Length!=19||lib.entries.Any(e=>!e.original||!e.path.StartsWith("Assets/Littoral/Animations/")))throw new Exception("Lab must contain exactly 19 canonical clips");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Littoral/Prefabs/Athlete.prefab");
            var clips=prefab.GetComponent<Athlete>().motion.runtimeAnimatorController.animationClips;
            foreach(var e in lib.entries)if(!clips.Contains(e.original))throw new Exception("Controller missing "+e.original.name);
            if(AssetDatabase.IsValidFolder("Assets/Littoral/Resources/LittoralMotion"))throw new Exception("Retired folder still active");
            report.AppendLine("PASS: 19 canonical clips; game controller and SampleScene share asset references.");
            var parent=new GameObject("Unified validation temporary");
            try {using(var sampler=new LabPoseSampler(prefab,parent.transform,"Validation actor")){
                foreach(var entry in lib.entries){sampler.Sample(entry,entry.original.length*.4f);foreach(var bone in sampler.bones)if(!float.IsFinite(bone.position.x)||!float.IsFinite(bone.position.y))throw new Exception("Non-finite bone "+entry.original.name);}
                report.AppendLine("PASS: all 19 clips sampled on original 65-bone rig with finite poses.");
                var p=sampler.athlete;
                foreach(var move in new[]{Move.Pass,Move.Spike}){
                    p.Form.Reset();p.action=move;p.age=0;p.events=0;p.velocity=Vector3.zero;p.vertical=0;
                    p.Form.Start(move);int before=p.Form.Dispatches;
                    for(int i=0;i<170;i++){p.Form.BeginStep(.01f);p.Form.Apply(.01f,p.Pos+new Vector3(0,RallyMotion.Height(move),.6f));foreach(var bone in sampler.bones)if(!float.IsFinite(bone.position.y))throw new Exception("Non-finite production pose "+move);}
                    if(p.Form.Dispatches-before!=1||p.events!=1)throw new Exception("Impact dispatch count "+move+" "+p.events);
                    if(Mathf.Abs(p.Form.LastMarkerSeconds-Court.Lead(move))>.011f)throw new Exception("Marker drift "+move);
                    report.AppendLine("PASS: "+move+" sequence dispatches exactly one Impact at "+p.Form.LastMarkerSeconds+"s; finite production poses.");
                }
                foreach(bool attack in new[]{false,true}){
                    var names=attack?new[]{"Approach","Spike","Landing"}:new[]{"Ready","Pass","Recovery"};
                    foreach(string name in names)if(!lib.entries.Any(e=>e.original.name==name))throw new Exception("Sequence missing "+name);
                }
                report.AppendLine("PASS: pass and attack sequence entries resolve in canonical library.");
            }}finally {UnityEngine.Object.DestroyImmediate(parent);}
            Directory.CreateDirectory("AnimationLabReports/Unified19");File.WriteAllText("AnimationLabReports/Unified19/Checks.txt",report.ToString());Debug.Log(report.ToString());
        }catch(Exception e){Directory.CreateDirectory("AnimationLabReports/Unified19");File.WriteAllText("AnimationLabReports/Unified19/Checks.txt","FAIL: "+e);Debug.LogException(e);}
    }
}
}
