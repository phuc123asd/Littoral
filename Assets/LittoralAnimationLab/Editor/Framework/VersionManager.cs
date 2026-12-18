using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
public static class VersionManager {
    public static AnimationRecord AdoptImported(RegistryDatabase db,AnimationRecord source,AnimationRecord parent,string reason){
        if(source.id==parent.id)throw new InvalidOperationException("Choose a distinct imported take and parent");
        var template=JsonUtility.FromJson<AnimationRecord>(JsonUtility.ToJson(source));template.familyId=parent.familyId;template.id=parent.id;template.category=parent.category;template.skillType=parent.skillType;template.motionRole=parent.motionRole;template.adapterSourceName=parent.adapterSourceName;
        return Create(db,template,"Imported take "+source.id+"; "+reason);
    }
    public static AnimationRecord Create(RegistryDatabase db,AnimationRecord parent,string reason){
        var clip=RegistryStore.Resolve(parent);if(!clip)throw new InvalidOperationException("Parent clip missing");
        Directory.CreateDirectory(RegistryStore.VersionRoot);AssetDatabase.Refresh();
        int next=db.clips.Where(x=>x.familyId==parent.familyId).Max(x=>x.version)+1;
        string name=string.Concat(parent.name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c));
        string path=RegistryStore.VersionRoot+"/"+name+"_v"+next.ToString("D3")+"_"+Guid.NewGuid().ToString("N").Substring(0,8)+".anim";
        var copy=UnityEngine.Object.Instantiate(clip);copy.name=name+"_v"+next.ToString("D3");AssetDatabase.CreateAsset(copy,path);AssetDatabase.SaveAssetIfDirty(copy);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(copy,out string guid,out long local);
        var record=JsonUtility.FromJson<AnimationRecord>(JsonUtility.ToJson(parent));record.id=guid+":"+local;record.guid=guid;record.localId=local;record.path=path;record.name=copy.name;record.parentId=parent.id;record.version=next;record.versionKind="Experimental";record.sourceAsset=false;record.snapshotPath=null;record.testStatus="Not Tested";record.reviewStatus="Not Reviewed";record.productionStatus="Not Released";record.motionHash=RegistryStore.MotionHash(copy);record.duplicateOf=parent.id;record.importedUtc=DateTime.UtcNow.ToString("o");db.clips.Add(record);
        db.reviews.Add(new ReviewNote{clipId=record.id,versionHash=record.motionHash,status="Not Reviewed",comment="Experimental created: "+reason,utc=DateTime.UtcNow.ToString("o")});RegistryStore.Save(db);return record;
    }
    public static void Refresh(RegistryDatabase db,AnimationRecord record){var clip=RegistryStore.Resolve(record);if(!clip)throw new InvalidOperationException("Missing version");string hash=RegistryStore.MotionHash(clip);if(hash!=record.motionHash){record.motionHash=hash;record.reviewStatus="Needs Revision";record.testStatus="Not Tested";record.productionStatus="Not Released";if(record.versionKind=="Approved")record.versionKind="Experimental";}record.duration=clip.length;record.frameRate=clip.frameRate;record.dependencyHash=RegistryStore.DependencyHash(record);var parent=db.clips.FirstOrDefault(x=>x.id==record.parentId);record.duplicateOf=parent!=null&&hash==RegistryStore.MotionHash(RegistryStore.Resolve(parent))?parent.id:null;RegistryStore.Save(db);}
    public static void MarkRefined(RegistryDatabase db,AnimationRecord record){
        Refresh(db,record);var parent=db.clips.FirstOrDefault(x=>x.id==record.parentId);
        if(parent==null||RegistryStore.MotionHash(RegistryStore.Resolve(parent),true)==RegistryStore.MotionHash(RegistryStore.Resolve(record),true))throw new InvalidOperationException("Refined rejected: no motion-data difference from parent.");
        // Renaming, tags or file duplication cannot pass this gate.
        record.versionKind="Refined";RegistryStore.Save(db);
    }
    public static void Review(RegistryDatabase db,AnimationRecord record,ReviewNote note){
        Refresh(db,record);note.clipId=record.id;note.versionHash=record.motionHash;note.utc=DateTime.UtcNow.ToString("o");
        if(note.status=="Approved"){
            bool animator=db.reviews.Any(x=>x.clipId==record.id&&x.versionHash==record.motionHash&&x.status=="Animator Review");
            bool sports=db.reviews.Any(x=>x.clipId==record.id&&x.versionHash==record.motionHash&&x.status=="Sports Review");
            if(!animator||!sports)throw new InvalidOperationException("Approval requires recorded Animator Review and Sports Review for this exact motion hash.");
            if(record.versionKind!="Original"&&record.versionKind!="Refined")throw new InvalidOperationException("Experimental must pass the actual-change Refined gate before approval.");
            record.versionKind="Approved";note.approvedVersion=record.id;
        }
        if(note.status=="Rejected")record.versionKind="Rejected";
        record.reviewStatus=note.status;db.reviews.Add(note);RegistryStore.Save(db);
    }
}
}
