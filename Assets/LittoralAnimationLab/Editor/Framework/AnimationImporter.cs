using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
public static class AnimationImporter {
    static bool scanning;
    public static void ScanAll(){Scan();}
    public static void Scan(IEnumerable<string> paths=null){
        if(scanning)return;scanning=true;
        try {
            var db=RegistryStore.Load();RegistryStore.Seed(db);
            var assets=paths??AssetDatabase.FindAssets("t:AnimationClip",db.scanFolders.Where(AssetDatabase.IsValidFolder).ToArray()).Select(AssetDatabase.GUIDToAssetPath).Distinct();
            var target=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Littoral/Prefabs/Athlete.prefab").GetComponent<Athlete>();
            var targetPaths=new HashSet<string>(target.rig.GetComponentsInChildren<Transform>(true).Select(t=>AnimationUtility.CalculateTransformPath(t,target.rig.transform)));
            foreach(string path in assets.Distinct().ToArray()){
                if(!db.scanFolders.Any(f=>path.StartsWith(f+"/",StringComparison.Ordinal))||path.StartsWith("Assets/LittoralAnimationLab/",StringComparison.Ordinal))continue;
                foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal))){
                    string id=RegistryStore.Id(clip),hash=RegistryStore.MotionHash(clip);var record=db.clips.FirstOrDefault(x=>x.id==id);
                    if(record==null){record=new AnimationRecord{id=id,familyId=id,importedUtc=DateTime.UtcNow.ToString("o")};db.clips.Add(record);}
                    else if(record.motionHash!=hash){
                        var snapshot=AssetDatabase.LoadAssetAtPath<AnimationClip>(record.snapshotPath);
                        if(snapshot){
                            var archived=JsonUtility.FromJson<AnimationRecord>(JsonUtility.ToJson(record));AssetDatabase.TryGetGUIDAndLocalFileIdentifier(snapshot,out archived.guid,out archived.localId);archived.id=archived.guid+":"+archived.localId;archived.path=record.snapshotPath;archived.sourceAsset=false;
                            if(!db.clips.Any(x=>x.id==archived.id))db.clips.Add(archived);
                            record.parentId=archived.id;record.version=db.clips.Where(x=>x.familyId==record.familyId).Max(x=>x.version)+1;
                        }
                        record.reviewStatus="Needs Revision";record.testStatus="Not Tested";record.productionStatus="Source changed; release review required";
                    }
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip,out record.guid,out record.localId);
                    record.path=path;record.name=clip.name;if(string.IsNullOrEmpty(record.adapterSourceName))record.adapterSourceName=clip.name;record.duration=clip.length;record.frameRate=clip.frameRate;record.humanMotion=clip.humanMotion;record.motionHash=hash;record.sourceRevision=hash;record.deleted=false;
                    var bindings=AnimationUtility.GetCurveBindings(clip);var cfg=AnimationUtility.GetAnimationClipSettings(clip);
                    record.rootMotionConfiguration=RegistryStore.ClipSettings(clip);record.loop=cfg.loopTime;record.hasRootCurves=bindings.Any(b=>b.path==""&&b.type==typeof(Transform)||b.propertyName.StartsWith("Root",StringComparison.Ordinal)||b.propertyName.StartsWith("Motion",StringComparison.Ordinal));
                    var importer=AssetImporter.GetAtPath(path) as ModelImporter;
                    record.rootMotion=importer&&!string.IsNullOrEmpty(importer.motionNodeName);
                    var avatar=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                    record.avatarId=avatar?AssetDatabase.GetAssetPath(avatar)+":"+avatar.name:AssetDatabase.GetAssetPath(target.rig.avatar);
                    record.boneMapping=bindings.Where(b=>b.type==typeof(Transform)).Select(b=>b.path).Distinct().OrderBy(x=>x).ToList();
                    bool fields=bindings.Any(b=>b.type==typeof(Athlete));bool transforms=record.boneMapping.Count>0&&record.boneMapping.All(targetPaths.Contains);
                    if(fields){record.adapter="AthleteFields";record.compatibility="Compatible";}
                    else if(clip.humanMotion){record.adapter="Humanoid";record.compatibility=target.rig.avatar.isValid&&target.rig.avatar.isHuman?"Compatible humanoid; retarget review required":"Incompatible";}
                    else if(transforms){record.adapter="ProductionTransforms";record.compatibility="Compatible";}
                    else {record.adapter="Unsupported";record.compatibility="Incompatible or empty bindings";}
                    record.skeleton=record.adapter=="Unsupported"?"Unmapped source hierarchy":"Original production Mixamo 65 bones";record.boneCount=record.adapter=="Unsupported"?record.boneMapping.Count:65;
                    if(clip.humanMotion){record.skeleton="Humanoid muscle clip; target = original 65-bone athlete; source topology "+(importer?importer.humanDescription.skeleton.Length+" nodes":"not embedded in standalone .anim");if(importer)record.boneMapping=importer.humanDescription.human.Select(h=>h.boneName+" -> "+h.humanName).ToList();}
                    string snapshotPath=RegistryStore.VersionRoot+"/SourceHistory/"+record.guid+"_"+record.localId+"_"+hash+".anim";
                    if(!File.Exists(snapshotPath)){
                        Directory.CreateDirectory(RegistryStore.VersionRoot+"/SourceHistory");AssetDatabase.Refresh();var saved=UnityEngine.Object.Instantiate(clip);saved.name=clip.name;AssetDatabase.CreateAsset(saved,snapshotPath);
                    }
                    record.snapshotPath=snapshotPath;
                    record.dependencyHash=RegistryStore.DependencyHash(record);
                    record.duplicateOf=db.clips.FirstOrDefault(x=>x.id!=id&&!x.deleted&&x.motionHash==hash)?.id;
                }
            }
            foreach(var record in db.clips.Where(x=>!x.deleted))if(string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(record.guid))){record.deleted=true;record.testStatus="Failed";record.compatibility="Missing asset";}
            MigrateExisting(db);
            foreach(var duplicates in db.clips.Where(x=>!x.deleted).GroupBy(x=>x.motionHash)){
                var canonical=duplicates.OrderByDescending(x=>x.sourceAsset).ThenBy(x=>x.version).ThenBy(x=>x.id,StringComparer.Ordinal).First();foreach(var record in duplicates)record.duplicateOf=record.id==canonical.id?null:canonical.id;
            }
            SeedTransitions(db);RegistryStore.Save(db);
        }finally {scanning=false;}
    }
    static void MigrateExisting(RegistryDatabase db){
        var library=AssetDatabase.LoadAssetAtPath<LabLibrary>("Assets/LittoralAnimationLab/Library.asset");if(!library)return;
        var groups=new Dictionary<string,string>{{"IDLE","Idle and Ready"},{"LOCOMOTION","Locomotion"},{"RECEPTION","Reception"},{"SETTING","Setting"},{"ATTACK","Attack"},{"SERVING","Serving"},{"OTHER","Transition and Secondary Motion"}};
        foreach(var entry in library.entries){
            var r=db.clips.FirstOrDefault(x=>x.id==RegistryStore.Id(entry.original));if(r==null)continue;r.isNew=false;if(r.sourceProject.StartsWith("Unknown",StringComparison.Ordinal))r.sourceProject="Littoral";
            if(r.category=="Pending Classification"&&!r.tags.Contains("Classified")){
                r.category=groups.TryGetValue(entry.group,out string category)?category:entry.original.name=="Block"?"Blocking":entry.original.name=="Dive"?"Diving and Defense":"Landing and Recovery";
                r.skillType=r.category;r.tags.Add("Classified");
                r.motionRole=entry.original.name switch {"Idle"=>"Idle","Ready"=>"Ready","Walk"=>"Walk","Run"=>"Run","Approach"=>"Approach","Pass"=>"Pass","Recovery"=>"Recovery","Spike"=>"Spike","Landing"=>"Landing","Dive"=>"Dive","Block"=>"Block","Set"=>"Set","Serve"=>"Serve",_=>"Secondary"};
            }
            // Existing baseline copies remain Experimental; never migrate them to Refined.
            if(entry.refined&&!db.clips.Any(x=>x.id==RegistryStore.Id(entry.refined))){
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(entry.refined,out string guid,out long local);
                var child=JsonUtility.FromJson<AnimationRecord>(JsonUtility.ToJson(r));child.id=guid+":"+local;child.guid=guid;child.localId=local;child.path=AssetDatabase.GetAssetPath(entry.refined);child.familyId=r.familyId;child.parentId=r.id;child.version=2;child.versionKind="Experimental";child.isNew=false;child.sourceAsset=false;child.snapshotPath=null;child.name=entry.refined.name;child.motionHash=RegistryStore.MotionHash(entry.refined);child.duplicateOf=child.motionHash==r.motionHash?r.id:null;child.productionStatus="Not Released";child.reviewStatus="Not Reviewed";child.testStatus="Not Tested";db.clips.Add(child);
            }
        }
    }
    public static void SeedTransitions(RegistryDatabase db){
        if(db.autoTransitionRuleVersion>=2)return;
        db.transitions.RemoveAll(x=>!x.userDefined);db.autoTransitionRuleVersion=2;
        var rules=new[]{("Idle","Walk"),("Ready","Walk"),("Walk","Run"),("Run","Approach"),("Ready","Pass"),("Pass","Recovery"),("Spike","Landing"),("Landing","Ready"),("Dive","Recovery"),("Ready","Set"),("Ready","Block"),("Approach","Spike"),("Recovery","Ready")};
        foreach(var rule in rules)foreach(var a in db.clips.Where(x=>x.versionKind=="Original"&&x.motionRole==rule.Item1))foreach(var b in db.clips.Where(x=>x.versionKind=="Original"&&x.motionRole==rule.Item2&&x.id!=a.id))db.transitions.Add(new TransitionDefinition{sourceId=a.id,targetId=b.id,name=a.name+" → "+b.name});
        if(db.sequences.Count>0)return;
        void Sequence(string name,params string[] names){var sequence=new SequenceDefinition{name=name};foreach(string clip in names){var r=db.clips.FirstOrDefault(x=>x.versionKind=="Original"&&x.name==clip);if(r!=null)sequence.steps.Add(new SequenceStep{clipId=r.id,label=clip});}db.sequences.Add(sequence);}
        Sequence("Shared pass","Ready","Pass","Recovery","Ready");Sequence("Shared attack","Ready","Approach","Spike","Landing","Ready");Sequence("Defense","Ready","Left","Dive","Recovery","Ready");
    }
}
public sealed class AnimationImportWatcher : AssetPostprocessor {
    static readonly HashSet<string> pending=new HashSet<string>();static bool scheduled;
    internal static bool PendingPath(string path)=>pending.Contains(path);
    internal static void FlushPending(){scheduled=false;if(pending.Count==0)return;var paths=pending.ToArray();pending.Clear();AnimationImporter.Scan(paths);}
    static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] oldPaths){
        foreach(string path in imported.Concat(deleted).Concat(moved).Concat(oldPaths))if(!path.StartsWith("Assets/LittoralAnimationLab/",StringComparison.Ordinal)&&new[]{".anim",".fbx",".blend"}.Contains(Path.GetExtension(path).ToLowerInvariant()))pending.Add(path);
        if(pending.Count==0||scheduled)return;scheduled=true;
        EditorApplication.delayCall+=FlushPending;
    }
}
}
