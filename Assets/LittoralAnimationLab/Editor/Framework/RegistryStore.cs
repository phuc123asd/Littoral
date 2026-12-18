using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
public static class RegistryStore {
    public const string Data="AnimationLabData",RegistryPath=Data+"/registry.json",VersionRoot="Assets/LittoralAnimationLab/Versions";
    public static RegistryDatabase Load(){if(!File.Exists(RegistryPath))return new RegistryDatabase();return JsonUtility.FromJson<RegistryDatabase>(File.ReadAllText(RegistryPath));}
    public static void Save(RegistryDatabase db){db.updatedUtc=DateTime.UtcNow.ToString("o");Write(RegistryPath,db);}
    public static void Write(string path,object value){Directory.CreateDirectory(Path.GetDirectoryName(path));string temporary=path+".tmp";File.WriteAllText(temporary,JsonUtility.ToJson(value,true));if(File.Exists(path))File.Replace(temporary,path,path+".previous");else File.Move(temporary,path);}
    public static string Hash(string value){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();}
    public static string ClipSettings(AnimationClip clip){var cfg=AnimationUtility.GetAnimationClipSettings(clip);return string.Join(";",cfg.GetType().GetProperties(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public).Where(p=>p.CanRead&&p.GetIndexParameters().Length==0&&(p.PropertyType.IsPrimitive||p.PropertyType.IsEnum)).OrderBy(p=>p.Name).Select(p=>p.Name+"="+Convert.ToString(p.GetValue(cfg),CultureInfo.InvariantCulture)));}
    public static string Float(float f)=>f.ToString("R",CultureInfo.InvariantCulture);
    // Excludes clip names, file GUIDs, tangents modes metadata and version labels; includes all evaluated curve/event data.
    public static string MotionHash(AnimationClip clip,bool motionOnly=false){
        var text=new StringBuilder();if(!motionOnly)text.Append(Float(clip.length)).Append('|').Append(clip.humanMotion).Append(Float(clip.frameRate));else text.Append(clip.humanMotion);
        foreach(var binding in AnimationUtility.GetCurveBindings(clip).OrderBy(x=>x.path).ThenBy(x=>x.type.FullName).ThenBy(x=>x.propertyName)){
            if(motionOnly&&binding.type!=typeof(Transform)&&binding.type!=typeof(Animator)&&binding.type!=typeof(Athlete))continue;
            text.Append(binding.path).Append('|').Append(binding.type.FullName).Append('|').Append(binding.propertyName);
            var curve=AnimationUtility.GetEditorCurve(clip,binding);text.Append(curve.preWrapMode).Append(curve.postWrapMode);
            foreach(var k in curve.keys)text.Append('|').Append(Float(k.time)).Append(',').Append(Float(k.value)).Append(',').Append(Float(k.inTangent)).Append(',').Append(Float(k.outTangent)).Append(',').Append(Float(k.inWeight)).Append(',').Append(Float(k.outWeight)).Append(',').Append(k.weightedMode);
        }
        if(!motionOnly)foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip).OrderBy(x=>x.path).ThenBy(x=>x.propertyName)){
            text.Append(binding.path).Append(binding.propertyName);foreach(var k in AnimationUtility.GetObjectReferenceCurve(clip,binding)){AssetDatabase.TryGetGUIDAndLocalFileIdentifier(k.value,out string guid,out long local);text.Append(Float(k.time)).Append(guid).Append(local);}
        }
        if(!motionOnly)foreach(var e in AnimationUtility.GetAnimationEvents(clip))text.Append(e.functionName).Append(Float(e.time)).Append(e.intParameter).Append(Float(e.floatParameter)).Append(e.stringParameter);
        if(!motionOnly)text.Append(ClipSettings(clip));return Hash(text.ToString());
    }
    public static AnimationClip Resolve(AnimationRecord record){
        if(record==null||record.deleted)return null;string path=AssetDatabase.GUIDToAssetPath(record.guid);
        if(string.IsNullOrEmpty(path))return null;
        foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()){AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip,out string guid,out long local);if(guid==record.guid&&local==record.localId)return clip;}return null;
    }
    public static string Id(AnimationClip clip){AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip,out string guid,out long local);return guid+":"+local;}
    public static string ProjectVersion()=>Hash(File.ReadAllText("ProjectSettings/ProjectVersion.txt")+File.ReadAllText("Packages/packages-lock.json"));
    public static string DependencyHash(AnimationRecord r){return AssetDatabase.GetAssetDependencyHash(r.path).ToString()+":"+AssetDatabase.GetAssetDependencyHash("Assets/Littoral/Prefabs/Athlete.prefab")+":"+Hash(File.ReadAllText("Assets/LittoralAnimationLab/Runtime/LabPoseSampler.cs"));}
    public static AnalysisProfile Profile(RegistryDatabase db,AnimationRecord r)=>db.profiles.FirstOrDefault(x=>x.category==r.category)??db.profiles.First(x=>x.id=="General");
    public static void Seed(RegistryDatabase db){
        if(db.profiles.Count>0)return;
        db.profiles.Add(new AnalysisProfile());
        void Add(string id,string category,bool explosive,string[] checks){db.profiles.Add(new AnalysisProfile{id=id,category=category,explosive=explosive,stationaryLocomotion=category=="Locomotion",jointRate=explosive?6000:1800,angularAcceleration=explosive?300000:100000,reviewChecks=checks});}
        Add("Locomotion","Locomotion",false,new[]{"Weight transfer","Foot placement","Direction reversals"});
        Add("Spike","Attack",true,new[]{"Approach distance","Penultimate stride","Final plant","Takeoff","Hip/torso rotation","Arm cocking","Contact","Follow-through","Landing"});
        Add("Pass","Reception",false,new[]{"Foot positioning","COM lowering","Shoulders","Elbow extension","Platform","Contact posture","Recovery"});
        Add("Set","Setting",false,new[]{"Hands","Finger articulation","Wrist orientation","Elbow/body extension","Contact/release"});
        Add("Block","Blocking",true,new[]{"Lateral movement","Jump timing","Shoulder elevation","Arm extension","Hands","Landing"});
        Add("Dive","Diving and Defense",true,new[]{"Anticipation","COM lowering","Push-off","Horizontal trajectory","Ground contact","Recovery"});
    }
}
}
