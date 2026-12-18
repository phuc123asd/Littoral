using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Littoral.AnimationLab.Editor {
[InitializeOnLoad] public static class BlenderDirectionImport {
    const string ApproachAsset="Assets/Littoral/Animations/Approach.anim";
    const string BackAsset="Assets/Littoral/Animations/Back.anim";
    const string ForwardAsset="Assets/Littoral/Animations/Forward.anim";
    const string LeftAsset="Assets/Littoral/Animations/Left.anim";
    const string RightAsset="Assets/Littoral/Animations/Right.anim";
    internal const string RhythmAsset="Assets/Littoral/Animations/Rhythm.anim";
    const string HipsBone="mixamorig:Hips";
    static readonly string[] Fields={"lean","lArm","rArm","lElbow","rElbow","lThigh","rThigh","lKnee","rKnee","lFoot","rFoot"};
    [Serializable] public sealed class BoneRotation {public float x,y,z,w;}
    [Serializable] public sealed class Frame {
        public float time;
        public float[] lean,lArm,rArm,lElbow,rElbow,lThigh,rThigh,lKnee,rKnee,lFoot,rFoot;
        public float[] hips,focus;
        public BoneRotation[] rotations;
    }
    [Serializable] public sealed class Document {
        public string format,clip,sourceAsset,blenderAction;
        public int version,frameRate;
        public float duration;
        public bool loop;
        public string[] fields,bones;
        public Frame[] frames;
    }
    static BlenderDirectionImport(){AnimationLab.ImportBlenderJson+=ImportFromLab;}
    static void ImportFromLab(AnimationLab lab) {
        try {
            var entry=lab.library.entries[lab.selected];
            var clip=lab.refined&&entry.refined?entry.refined:entry.original;
            if(!entry.directionFields)throw new InvalidOperationException("Select an Athlete direction-field animation (such as Idle).");
            string path=EditorUtility.OpenFilePanel("Import edited JSON and overwrite selected animation",Path.GetFullPath("AnimationLabExports"),"json");
            if(string.IsNullOrEmpty(path))return;
            string backup=Apply(clip,File.ReadAllText(path),AssetDatabase.GetAssetPath(entry.original));
            // Keep sampling the selected version after the asset's curves change.
            lab.Scrub(Mathf.Min(lab.clock,clip.length));
            lab.notice="Overwritten "+AssetDatabase.GetAssetPath(clip)+" | "+clip.length.ToString("0.000")+" s / "+(Mathf.CeilToInt(clip.length*clip.frameRate-.0001f)+1)+" samples @ "+clip.frameRate+" fps | Backup: "+backup;
            try {AnimationImporter.Scan(new[]{AssetDatabase.GetAssetPath(clip)});}
            catch(Exception ex){Debug.LogException(ex);lab.notice+=" | Registry scan failed; rescan in Framework.";}
        }catch(Exception ex){lab.notice="Import failed: "+ex.Message;Debug.LogException(ex);}
    }
    public static string Apply(AnimationClip target,string json,string expectedSource=null) {
        string path=AssetDatabase.GetAssetPath(target);
        if(!target||!path.StartsWith("Assets/",StringComparison.Ordinal)||!path.EndsWith(".anim",StringComparison.OrdinalIgnoreCase)||AssetDatabase.IsSubAsset(target))
            throw new InvalidOperationException("Target must be a standalone .anim asset under Assets.");
        var db=RegistryStore.Load();string id=RegistryStore.Id(target);
        if(db.clips.Any(r=>r.id==id&&(r.reviewStatus=="Approved"||r.versionKind=="Approved")))
            throw new InvalidOperationException("Approved animation is locked. Create an Experimental version first.");
        var data=JsonUtility.FromJson<Document>(json);
        if(data==null||data.format!="littoral-athlete-directions"||data.frameRate!=60)
            throw new InvalidOperationException("Use the edited JSON from ExportAnimationToUnity.py (60 fps).");
        string family=expectedSource??path;
        if(data.sourceAsset!=family&&data.sourceAsset!=path)
            throw new InvalidOperationException("JSON belongs to "+data.sourceAsset+"; select its source animation or the matching Experimental copy.");
        var bindings=AnimationUtility.GetCurveBindings(target);
        bool rhythm=family==RhythmAsset;
        bool fullPose=data.version==2&&
            (family==ApproachAsset||family==BackAsset||family==ForwardAsset||family==LeftAsset||family==RightAsset);
        if(!fullPose&&(data.version!=1||family==ApproachAsset||bindings.Any(IsFullPoseCurve)))
            throw new InvalidOperationException("Unsupported animation JSON version. Export this Action again with ExportAnimationToUnity.py.");
        if(!float.IsFinite(data.duration)||data.duration<=0)
            throw new InvalidOperationException("JSON duration must be positive and finite.");
        bool resize=fullPose&&Mathf.Abs(data.duration-target.length)>.001f;
        if(!resize&&Mathf.Abs(data.duration-target.length)>.001f)
            throw new InvalidOperationException("Keep the original duration for hit clips so gameplay markers remain aligned.");
        var fields=rhythm?new[]{"focus"}:Fields;
        if(data.fields==null||data.fields.Length!=fields.Length||!fields.All(f=>data.fields.Count(x=>x==f)==1))
            throw new InvalidOperationException(rhythm?"Rhythm requires its focus curve. Export again with the current Blender script."
                :"JSON must contain all eleven supported direction fields exactly once.");
        if(data.frames==null||data.frames.Length<2||data.frames.Length!=Mathf.CeilToInt(data.duration*60-.0001f)+1)
            throw new InvalidOperationException("Incomplete frame samples.");
        var properties=rhythm?fields:Fields.SelectMany(f=>"xyz".Select(axis=>f+"."+axis)).ToArray();
        foreach(string property in properties)
            if(!bindings.Any(b=>b.type==typeof(Athlete)&&b.path==""&&b.propertyName==property))
                throw new InvalidOperationException("Target does not have Athlete curves: "+property);
        var frameKeys=properties.Select(_=>new Keyframe[data.frames.Length]).ToArray();
        for(int i=0;i<data.frames.Length;i++) {
            var frame=data.frames[i];float expected=Mathf.Min(i/60f,data.duration);
            if(frame==null||!float.IsFinite(frame.time)||Mathf.Abs(frame.time-expected)>.0001f)
                throw new InvalidOperationException("Invalid timestamp at sample "+i);
            if(rhythm){
                if(frame.focus==null||frame.focus.Length!=1||!float.IsFinite(frame.focus[0]))
                    throw new InvalidOperationException("Invalid Rhythm focus at sample "+i);
                frameKeys[0][i]=new Keyframe(frame.time,frame.focus[0]);
                continue;
            }
            for(int j=0;j<Fields.Length;j++) {
                var vector=(float[])typeof(Frame).GetField(Fields[j]).GetValue(frame);
                if(vector==null||vector.Length!=3||vector.Any(v=>!float.IsFinite(v)))throw new InvalidOperationException("Invalid direction: "+Fields[j]+" sample "+i);
                var v=new Vector3(vector[0],vector[1],vector[2]);
                if(v.sqrMagnitude<.000001f)throw new InvalidOperationException("Zero direction at sample "+i);
                v.Normalize();for(int k=0;k<3;k++)frameKeys[j*3+k][i]=new Keyframe(frame.time,v[k]);
            }
        }
        var poseBindings=new List<EditorCurveBinding>();
        var poseCurves=new List<AnimationCurve>();
        if(fullPose)PrepareFullPoseCurves(data,poseBindings,poseCurves);
        // Validate everything before touching the asset or creating a backup.
        string folder=Path.GetFullPath("Backups/AnimationJsonImports/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
        Directory.CreateDirectory(folder);string backup=Path.Combine(folder,Path.GetFileName(path));
        File.Copy(path,backup);if(File.Exists(path+".meta"))File.Copy(path+".meta",backup+".meta");
        var original=UnityEngine.Object.Instantiate(target);
        try {
            Undo.RegisterCompleteObjectUndo(target,"Import Blender directions");
            if(resize) {
                float ratio=data.duration/target.length;
                // Keep unimported gaze/height/focus channels in the same normalized phase.
                foreach(var binding in bindings) {
                    bool replaced=binding.type==typeof(Athlete)&&binding.path==""&&properties.Contains(binding.propertyName);
                    if(replaced||IsFullPoseCurve(binding))continue;
                    var curve=AnimationUtility.GetEditorCurve(target,binding);var keys=curve.keys;
                    for(int i=0;i<keys.Length;i++){keys[i].time*=ratio;keys[i].inTangent/=ratio;keys[i].outTangent/=ratio;}
                    curve.keys=keys;AnimationUtility.SetEditorCurve(target,binding,curve);
                }
                foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(target)) {
                    var keys=AnimationUtility.GetObjectReferenceCurve(target,binding);
                    for(int i=0;i<keys.Length;i++)keys[i].time*=ratio;
                    AnimationUtility.SetObjectReferenceCurve(target,binding,keys);
                }
                var events=AnimationUtility.GetAnimationEvents(target);
                foreach(var marker in events)marker.time*=ratio;
                AnimationUtility.SetAnimationEvents(target,events);
            }
            AnimationUtility.SetEditorCurves(target,
                properties.Select(p=>EditorCurveBinding.FloatCurve("",typeof(Athlete),p)).ToArray(),
                frameKeys.Select(LinearCurve).ToArray());
            target.frameRate=60;
            if(fullPose) {
                foreach(var binding in bindings.Where(b=>IsFullPoseCurve(b)&&!poseBindings.Contains(b))){
                    poseBindings.Add(binding);poseCurves.Add(null);
                }
                AnimationUtility.SetEditorCurves(target,poseBindings.ToArray(),poseCurves.ToArray());
                var settings=AnimationUtility.GetAnimationClipSettings(target);
                settings.startTime=0;settings.stopTime=data.duration;settings.loopTime=data.loop;
                AnimationUtility.SetAnimationClipSettings(target,settings);
            }
            // Hit clips retain their original event timings and settings.
            EditorUtility.SetDirty(target);AssetDatabase.SaveAssetIfDirty(target);
            return backup;
        }catch {
            EditorUtility.CopySerialized(original,target);EditorUtility.SetDirty(target);AssetDatabase.SaveAssetIfDirty(target);throw;
        }finally {UnityEngine.Object.DestroyImmediate(original);}
    }
    static bool IsFullPoseCurve(EditorCurveBinding b)=>b.type==typeof(Transform)&&
        (b.path==Athlete.FullPoseChannels||b.path.StartsWith(Athlete.FullPoseChannels+"/",StringComparison.Ordinal));

    static AnimationCurve LinearCurve(Keyframe[] keys){
        var curve=new AnimationCurve(keys);
        for(int i=0;i<keys.Length;i++){
            AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Linear);
        }
        return curve;
    }

    static void PrepareFullPoseCurves(Document data,List<EditorCurveBinding> bindings,List<AnimationCurve> curves){
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Littoral/Prefabs/Athlete.prefab");
        var expected=prefab.GetComponent<Athlete>().rig.GetComponentsInChildren<Transform>(true)
            .Select(b=>b.name).Where(n=>n.StartsWith("mixamorig:",StringComparison.Ordinal)).ToArray();
        if(data.bones==null||data.bones.Length!=expected.Length||!new HashSet<string>(data.bones).SetEquals(expected))
            throw new InvalidOperationException("The full pose must contain all 65 Athlete bone rotations.");
        for(int i=0;i<data.frames.Length;i++){
            var frame=data.frames[i];
            if(frame.hips==null||frame.hips.Length!=3||frame.hips.Any(x=>!float.IsFinite(x))||
               frame.rotations==null||frame.rotations.Length!=expected.Length)
                throw new InvalidOperationException("Incomplete full pose at sample "+i);
        }
        void Add(string path,string property,Keyframe[] keys){
            bindings.Add(EditorCurveBinding.FloatCurve(path,typeof(Transform),property));
            curves.Add(LinearCurve(keys));
        }
        Add(Athlete.FullPoseChannels,"m_LocalPosition.x",new[]{new Keyframe(0,1),new Keyframe(data.duration,1)});
        var hipPath=Athlete.FullPoseChannels+"/"+HipsBone;
        for(int axis=0;axis<3;axis++){
            Add(hipPath,"m_LocalPosition."+"xyz"[axis],data.frames.Select(f=>new Keyframe(f.time,f.hips[axis])).ToArray());
        }
        for(int b=0;b<data.bones.Length;b++){
            var rotations=new Quaternion[data.frames.Length];
            for(int i=0;i<rotations.Length;i++){
                var r=data.frames[i].rotations[b];
                if(r==null)throw new InvalidOperationException("Missing bone rotation for "+data.bones[b]);
                var q=new Quaternion(r.x,r.y,r.z,r.w);
                float length=Quaternion.Dot(q,q);
                if(!float.IsFinite(length)||length<.0001f)
                    throw new InvalidOperationException("Invalid bone rotation for "+data.bones[b]);
                q=Quaternion.Normalize(q);
                if(i>0&&Quaternion.Dot(rotations[i-1],q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                rotations[i]=q;
            }
            string path=Athlete.FullPoseChannels+"/"+data.bones[b];
            for(int axis=0;axis<4;axis++){
                int component=axis;
                Add(path,"m_LocalRotation."+"xyzw"[axis],data.frames.Select((f,i)=>new Keyframe(f.time,rotations[i][component])).ToArray());
            }
        }
    }
}
}
