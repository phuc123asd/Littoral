using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
[Serializable] public sealed class RefinementChangeReport {public string candidateId,parentId,utc,parentHash,candidateHash,evidence,proposal,status;public int addedCurves,removedCurves,changedCurves;public string[] affectedBindings;}
public static class RefinementWorkflow {
    public static RefinementChangeReport Changes(RegistryDatabase db,AnimationRecord candidate,string evidence,string proposal){
        var parent=db.clips.FirstOrDefault(x=>x.id==candidate.parentId);if(parent==null)throw new InvalidOperationException("Select a candidate with a parent");var a=RegistryStore.Resolve(parent);var b=RegistryStore.Resolve(candidate);if(!a||!b)throw new InvalidOperationException("Version asset missing");
        string Key(EditorCurveBinding x)=>x.path+"|"+x.type.FullName+"|"+x.propertyName;
        var left=AnimationUtility.GetCurveBindings(a).ToDictionary(Key);var right=AnimationUtility.GetCurveBindings(b).ToDictionary(Key);var changed=new System.Collections.Generic.List<string>();
        string HashCurve(AnimationClip c,EditorCurveBinding binding){var curve=AnimationUtility.GetEditorCurve(c,binding);return curve.preWrapMode+"|"+curve.postWrapMode+"|"+string.Join(";",curve.keys.Select(k=>string.Join(",",new[]{RegistryStore.Float(k.time),RegistryStore.Float(k.value),RegistryStore.Float(k.inTangent),RegistryStore.Float(k.outTangent),RegistryStore.Float(k.inWeight),RegistryStore.Float(k.outWeight),k.weightedMode.ToString()})));}
        foreach(var key in left.Keys.Intersect(right.Keys))if(HashCurve(a,left[key])!=HashCurve(b,right[key]))changed.Add(key);
        var report=new RefinementChangeReport{candidateId=candidate.id,parentId=parent.id,utc=DateTime.UtcNow.ToString("o"),parentHash=RegistryStore.MotionHash(a,true),candidateHash=RegistryStore.MotionHash(b,true),addedCurves=right.Keys.Except(left.Keys).Count(),removedCurves=left.Keys.Except(right.Keys).Count(),changedCurves=changed.Count,affectedBindings=changed.ToArray(),evidence=evidence,proposal=proposal,status=RegistryStore.MotionHash(a,true)==RegistryStore.MotionHash(b,true)?"Unchanged baseline; Refined blocked":"Motion changed; tests and animator/sports approval required"};
        RegistryStore.Write(RegistryStore.Data+"/Refinement/"+RegistryStore.Hash(candidate.id)+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+".json",report);return report;
    }
    [Serializable] sealed class CurveData {public Keyframe[] keys;}
}
public sealed class ApprovedVersionGuard : AssetModificationProcessor {
    static string[] OnWillSaveAssets(string[] paths){
        if(!File.Exists(RegistryStore.RegistryPath))return paths;var db=RegistryStore.Load();var protectedPaths=db.clips.Where(x=>x.versionKind=="Approved"&&x.path.StartsWith(RegistryStore.VersionRoot+"/",StringComparison.Ordinal)).Select(x=>x.path).ToHashSet();
        return paths.Where(p=>{if(!protectedPaths.Contains(p))return true;Debug.LogWarning("Animation Lab: approved version is protected. Create a new Experimental version to edit: "+p);return false;}).ToArray();
    }
}
}
