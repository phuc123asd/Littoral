using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Littoral.AnimationLab.Editor {
// Exports sampled RAW poses, including the Athlete direction-field adapter.
[InitializeOnLoad] public static class BlenderPoseExport {
    static BlenderPoseExport(){AnimationLab.ExportBlenderJson+=ExportFromLab;}
    static void ExportFromLab(AnimationLab lab) {
        try {
            var selected=lab.library.entries[lab.selected];
            var clip=lab.refined&&selected.refined?selected.refined:selected.original;
            if(!clip)throw new InvalidOperationException("Select an animation first.");
            string folder=Path.GetFullPath("AnimationLabExports");Directory.CreateDirectory(folder);
            string path=EditorUtility.SaveFilePanel("Export selected RAW animation for Blender",folder,clip.name+".json","json");
            if(string.IsNullOrEmpty(path))return;
            var entry=new LabLibrary.Entry {original=clip,directionFields=selected.directionFields,productionAction=string.IsNullOrEmpty(selected.productionAction)?selected.original.name:selected.productionAction};
            ExportEntry(lab.library,entry,AssetDatabase.GetAssetPath(clip),path);
            lab.notice="Exported RAW "+clip.name+" JSON: "+path;
            EditorUtility.RevealInFinder(path);
        }catch(Exception ex){lab.notice="JSON export: "+ex.Message;Debug.LogException(ex);}
    }
    [Serializable] public sealed class BonePose {
        public Vector3 position;
        public Quaternion rotation;
    }
    [Serializable] public sealed class BoneInfo {
        public string name;
        public int parent;
        public BonePose rest;
    }
    [Serializable] public sealed class Frame {
        public float time;
        public BonePose[] bones;
    }
    [Serializable] public sealed class RhythmReference {
        public float neutralHipsY,metersPerFocus;
    }
    [Serializable] public sealed class Document {
        public string format="littoral-bone-poses";
        public int version=1;
        public string clip,source,familySource,generatedUtc;
        public string space="athlete-local; Unity meters; quaternion xyzw";
        public float duration,sampleRate;
        public bool loop;
        public BoneInfo[] bones;
        public Frame[] frames;
        public RhythmReference rhythm;
    }
    static BonePose Read(Transform bone,Transform root) {
        return new BonePose {
            position=root.InverseTransformPoint(bone.position),
            rotation=Quaternion.Inverse(root.rotation)*bone.rotation
        };
    }
    public static void ChooseAndExport(AnimationRecord record) {
        try {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before exporting animation.");
            var clip=RegistryStore.Resolve(record);
            if(!clip)throw new InvalidOperationException("Select an existing animation first.");
            string folder=Path.GetFullPath("AnimationLabExports");Directory.CreateDirectory(folder);
            string path=EditorUtility.SaveFilePanel("Export RAW animation for Blender",folder,clip.name+".json","json");
            if(string.IsNullOrEmpty(path))return;
            Export(record,path);
            EditorUtility.RevealInFinder(path);
            Debug.Log("Blender animation JSON exported: "+path);
        } catch(Exception ex) { Debug.LogException(ex);EditorUtility.DisplayDialog("Animation export",ex.Message,"OK"); }
    }
    public static void Export(AnimationRecord record,string path) {
        if(record==null)throw new ArgumentNullException(nameof(record));
        var clip=RegistryStore.Resolve(record);
        var library=AssetDatabase.LoadAssetAtPath<LabLibrary>("Assets/LittoralAnimationLab/Library.asset");
        if(!clip||!library||!library.productionPrefab)throw new InvalidOperationException("Clip or production library/prefab missing.");
        if(record.adapter=="Unsupported")throw new InvalidOperationException(record.compatibility);
        var entry=new LabLibrary.Entry { original=clip,directionFields=record.adapter=="AthleteFields",productionAction=record.adapterSourceName };
        ExportEntry(library,entry,record.path,path);
    }
    public static void ExportEntry(LabLibrary library,LabLibrary.Entry entry,string source,string path) {
        var clip=entry.original;
        var family=library.entries.FirstOrDefault(e=>e.original==clip||e.refined==clip);
        string familySource=family!=null?AssetDatabase.GetAssetPath(family.original):source;
        var owner=new GameObject("Temporary Blender export"){hideFlags=HideFlags.HideAndDontSave};
        try {
            using(var sampler=new LabPoseSampler(library.productionPrefab,owner.transform,"Export actor")) {
                var bones=sampler.bones;var root=sampler.athlete.transform;
                int intervals=Math.Max(1,Mathf.CeilToInt(clip.length*60));
                var data=new Document {clip=clip.name,source=source,familySource=familySource,generatedUtc=DateTime.UtcNow.ToString("o"),duration=clip.length,
                    sampleRate=60,loop=AnimationUtility.GetAnimationClipSettings(clip).loopTime,
                    bones=bones.Select(b=>new BoneInfo{name=b.name,parent=Array.IndexOf(bones,b.parent),rest=Read(b,root)}).ToArray(),
                    frames=new Frame[intervals+1]};
                for(int i=0;i<=intervals;i++) {
                    if(EditorUtility.DisplayCancelableProgressBar("Export animation",clip.name,(float)i/intervals))throw new OperationCanceledException("Export cancelled; output was not changed.");
                    float time=Mathf.Min(i/60f,clip.length);sampler.Sample(entry,time);
                    data.frames[i]=new Frame {time=time,bones=bones.Select(b=>Read(b,root)).ToArray()};
                    if(i==0&&familySource==BlenderDirectionImport.RhythmAsset){
                        var hips=sampler.athlete.rig.GetBoneTransform(HumanBodyBones.Hips);
                        data.rhythm=new RhythmReference {
                            neutralHipsY=root.InverseTransformPoint(hips.position).y-sampler.athlete.focus*Athlete.MetersPerFocus,
                            metersPerFocus=Athlete.MetersPerFocus
                        };
                    }
                    foreach(var p in data.frames[i].bones)
                        if(!float.IsFinite(p.position.x)||!float.IsFinite(p.position.y)||!float.IsFinite(p.position.z)||
                           !float.IsFinite(p.rotation.x)||!float.IsFinite(p.rotation.y)||!float.IsFinite(p.rotation.z)||!float.IsFinite(p.rotation.w))
                            throw new InvalidOperationException("Non-finite pose at "+time);
                }
                File.WriteAllText(path,JsonUtility.ToJson(data,true));
            }
        } finally {EditorUtility.ClearProgressBar();UnityEngine.Object.DestroyImmediate(owner);}
    }
}
}
