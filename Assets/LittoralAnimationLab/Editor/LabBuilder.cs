using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace Littoral.AnimationLab.Editor {
public static class LabBuilder {
    const string Root="Assets/LittoralAnimationLab",ScenePath="Assets/Scenes/SampleScene.unity",Reports="AnimationLabReports";
    [MenuItem("Littoral/Animation Lab/Open SampleScene")]
    public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
    [MenuItem("Littoral/Animation Lab/Audit assets and test clips")]
    public static void AuditMenu(){RunChecks(Audit(false));}
    [MenuItem("Littoral/Animation Lab/Build lab (backs up SampleScene)")]
    public static void BuildMenu(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Build();}
    public static void BuildPlayer(){
        Build();
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},target=BuildTarget.StandaloneOSX,locationPathName="Builds/AnimationLab.app",options=BuildOptions.Development});
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Lab standalone build failed: "+result.summary.result);
        Debug.Log("LITTORAL LAB PLAYER BUILD: "+result.summary.result+" errors="+result.summary.totalErrors);
    }
    public static void Build(){
        Directory.CreateDirectory(Reports);Directory.CreateDirectory(Root+"/Experimental");
        string backup="Backups/AnimationLab-SampleScene-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity";
        Directory.CreateDirectory("Backups");if(File.Exists(ScenePath))File.Copy(ScenePath,backup);
        var library=Audit(false);
        // Always create a new scene through Unity APIs; never open/save the match scene.
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        scene.name="Littoral Animation Testing Lab";
        RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.45f,.49f,.53f);
        var floorMat=Material("StudioFloor",new Color(.20f,.235f,.25f));var gridMat=Material("Grid",new Color(.31f,.37f,.39f));var axisMat=Material("ContactReference",new Color(.07f,.65f,.57f));
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Neutral studio floor • metres";floor.transform.position=new Vector3(0,-.06f,0);floor.transform.localScale=new Vector3(24,.12f,24);floor.GetComponent<Renderer>().sharedMaterial=floorMat;
        var grid=new GameObject("1 metre grid and contact reference lines");
        for(int n=-10;n<=10;n++){
            Line(grid.transform,new Vector3(n,.003f,-10),new Vector3(n,.003f,10),n==0?axisMat:gridMat,n==0?.018f:.006f);
            Line(grid.transform,new Vector3(-10,.003f,n),new Vector3(10,.003f,n),n==0?axisMat:gridMat,n==0?.018f:.006f);
            var text=new GameObject(n+" m marker");text.transform.SetParent(grid.transform);text.transform.position=new Vector3(n,.012f,-2);text.transform.rotation=Quaternion.Euler(90,0,0);var t=text.AddComponent<TextMesh>();t.text=n+" m";t.characterSize=.045f;t.fontSize=48;t.anchor=TextAnchor.MiddleCenter;t.color=Color.white;
        }
        Light("Key light",new Vector3(35,-35,0),1.4f,new Color(1,.96f,.88f));Light("Fill light",new Vector3(25,125,0),.85f,new Color(.77f,.87f,1));Light("Rim light",new Vector3(65,180,0),1.0f,Color.white);
        var cameraObject=new GameObject("Observation camera");var camera=cameraObject.AddComponent<Camera>();cameraObject.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.15f,.18f);camera.fieldOfView=36;camera.nearClipPlane=.05f;camera.farClipPlane=100;cameraObject.AddComponent<AudioListener>();
        cameraObject.transform.position=new Vector3(3,1.9f,5);cameraObject.transform.LookAt(Vector3.up);
        var root=new GameObject("Littoral Animation Testing Lab");var lab=root.AddComponent<AnimationLab>();lab.library=library;lab.observationCamera=camera;
        // An editor-visible production prefab preview is hidden when the runtime sampler starts.
        var preview=new LabPoseSampler(library.productionPrefab,root.transform,"Production preview (Edit Mode)");preview.Sample(library.entries.First(e=>e.original.name=="Ready"),0);
        lab.editPreview=preview.athlete.gameObject;
        EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
        RunChecks(library);Debug.Log("LITTORAL LAB BUILT AND CHECKED: "+ScenePath);
    }
    static Material Material(string name,Color color){string p=Root+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.color=color;return m;}
    static void Light(string name,Vector3 angles,float intensity,Color color){var g=new GameObject(name);g.transform.rotation=Quaternion.Euler(angles);var l=g.AddComponent<Light>();l.type=LightType.Directional;l.intensity=intensity;l.color=color;l.shadows=name=="Key light"?LightShadows.Soft:LightShadows.None;}
    static void Line(Transform parent,Vector3 a,Vector3 b,Material mat,float width){var g=new GameObject("Grid line");g.transform.SetParent(parent);var l=g.AddComponent<LineRenderer>();l.sharedMaterial=mat;l.startWidth=l.endWidth=width;l.positionCount=2;l.SetPosition(0,a);l.SetPosition(1,b);}
    static string Group(string name){
        if(new[]{"Idle","Ready"}.Contains(name))return "IDLE";
        if(new[]{"Walk","Run","Left","Right","Forward","Back","Approach"}.Contains(name))return "LOCOMOTION";
        if(new[]{"Pass","Recovery"}.Contains(name))return "RECEPTION";
        if(name=="Set")return "SETTING";
        if(new[]{"Spike","Approach","Landing"}.Contains(name))return "ATTACK";
        if(new[]{"Block","Dive","Recovery","Jump","Landing"}.Contains(name))return "DEFENSE";
        return name=="Serve"?"SERVING":"OTHER";
    }
    public static LabLibrary Audit(bool createExperimental){
        Directory.CreateDirectory(Reports);
        string p=Root+"/Library.asset";var library=AssetDatabase.LoadAssetAtPath<LabLibrary>(p);
        if(!library){library=ScriptableObject.CreateInstance<LabLibrary>();AssetDatabase.CreateAsset(library,p);}
        library.productionPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Littoral/Prefabs/Athlete.prefab");library.productionSettings=AssetDatabase.LoadAssetAtPath<MatchSettings>("Assets/Littoral/Settings/Match.asset");library.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Littoral/UI/BarlowCondensed-SemiBold.ttf");
        if(!TMPro.TMP_Settings.instance||!Shader.Find("TextMeshPro/Mobile/Distance Field"))
            throw new InvalidOperationException("Bundled lab TMP resources have not imported yet. Refresh assets and run again.");
        if(!library.fontAsset){
            var font=TMPro.TMP_FontAsset.CreateFontAsset(library.font);font.name="Lab UI Font";AssetDatabase.CreateAsset(font,Root+"/LabUIFont.asset");
            AssetDatabase.AddObjectToAsset(font.material,font);foreach(var tex in font.atlasTextures)AssetDatabase.AddObjectToAsset(tex,font);
            library.fontAsset=font;
        }
        if(!library.debugMaterial){var mat=new Material(Shader.Find("Littoral/AnimationLab/DebugLines"));mat.name="Analysis lines";AssetDatabase.CreateAsset(mat,Root+"/AnalysisLines.mat");library.debugMaterial=mat;}
        library.debugMaterial.shader=Shader.Find("Littoral/AnimationLab/DebugLines");
        var clips=AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets/Littoral/Animations"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(x=>!x.StartsWith(Root+"/Experimental/",StringComparison.Ordinal)&&!x.StartsWith(Root+"/Versions/",StringComparison.Ordinal)).SelectMany(x=>AssetDatabase.LoadAllAssetsAtPath(x).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal)).Select(c=>(path:x,clip:c))).OrderBy(x=>x.path).ThenBy(x=>x.clip.name).ToArray();
        var entries=new List<LabLibrary.Entry>();var audit=new System.Text.StringBuilder("# Animation asset audit\n\nGenerated UTC: "+DateTime.UtcNow.ToString("o")+"\n\n");
        audit.AppendLine("Available = asset exists; not a visual quality pass. Incomplete = additive stride layer only. Missing = requested role has no verified dedicated clip. Broken = load/binding failure. Requires refinement = measured heuristic warning or pending visual review.\n");
        foreach(var item in clips){
            var bindings=AnimationUtility.GetCurveBindings(item.clip);bool fields=bindings.Any(b=>b.type==typeof(Athlete));
            string id=AssetDatabase.AssetPathToGUID(item.path)+":"+item.clip.name;
            var entry=new LabLibrary.Entry{id=id,path=item.path,original=item.clip,directionFields=fields,group=Group(item.clip.name),auditStatus=item.clip.name=="Rhythm"?"Incomplete":"Available",notes=item.clip.name=="Rhythm"?"Additive focus channel; not a standalone action":"Requires visual review; original preserved"};
            string copy=Root+"/Experimental/"+item.clip.name+"_"+AssetDatabase.AssetPathToGUID(item.path).Substring(0,8)+".anim";
            entry.refined=AssetDatabase.LoadAssetAtPath<AnimationClip>(copy);
            if(createExperimental&&!entry.refined){var c=Object.Instantiate(item.clip);c.name=item.clip.name+" • Experimental baseline";AssetDatabase.CreateAsset(c,copy);entry.refined=c;}
            entries.Add(entry);
            audit.AppendLine("## "+item.clip.name+" — "+entry.auditStatus+"\n\n- Asset: `"+item.path+"`\n- Duration: "+item.clip.length.ToString("0.000")+" s; frame rate: "+item.clip.frameRate+"; curves: "+bindings.Length+"; humanMotion: "+item.clip.humanMotion+"\n- Adapter: "+(fields?"Athlete direction fields → production Pose":"Transform sampling on original model root")+"\n- "+entry.notes);
            foreach(var evt in AnimationUtility.GetAnimationEvents(item.clip))audit.AppendLine("- Event: `"+evt.functionName+"` at "+evt.time+" s, int="+evt.intParameter);
            foreach(var binding in bindings)audit.AppendLine("  - `"+binding.path+"` / "+binding.type.Name+" / `"+binding.propertyName+"`");
            audit.AppendLine();
        }
        library.entries=entries.ToArray();library.requirements=Requirements(library);
        audit.AppendLine("## Requested roles\n");foreach(var r in library.requirements)audit.AppendLine("- "+r.group+" / "+r.label+": "+(r.clipIds.Length==0?"Missing (no verified dedicated clip)":string.Join(", ",r.clipIds)));
        audit.AppendLine("\n## Controllers\n");
        foreach(var guid in AssetDatabase.FindAssets("t:AnimatorController",new[]{"Assets"})){string path=AssetDatabase.GUIDToAssetPath(guid);var c=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);audit.AppendLine("### "+path);audit.AppendLine("- Referenced clips: "+string.Join(", ",c.animationClips.Select(x=>x.name).Distinct()));foreach(var par in c.parameters)audit.AppendLine("- Parameter "+par.name+" / "+par.type);foreach(var layer in c.layers){audit.AppendLine("- Layer "+layer.name+", weight "+layer.defaultWeight);States(audit,layer.stateMachine);}}
        var prefab=library.productionPrefab.GetComponent<Athlete>();var renderer=library.productionPrefab.GetComponentInChildren<SkinnedMeshRenderer>();
        audit.AppendLine("\n## Production rig and movement\n\n- Prefab: Assets/Littoral/Prefabs/Athlete.prefab\n- Model: Assets/Littoral/Characters/Athlete.fbx\n- Skin bone count: "+renderer.bones.Length+"\n- Avatar valid: "+prefab.rig.avatar.isValid+"; humanoid: "+prefab.rig.avatar.isHuman+"\n- Root Animator applyRootMotion: "+prefab.motion.applyRootMotion+"; rig applyRootMotion: "+prefab.rig.applyRootMotion+"\n- CharacterController count: "+library.productionPrefab.GetComponentsInChildren<CharacterController>(true).Length+"; Rigidbody count: "+library.productionPrefab.GetComponentsInChildren<Rigidbody>(true).Length+"\n- Athlete.Bind disables Animators; Step integrates movement, jump and rotation manually. No production root-motion extraction.\n- Beach controller drives custom Athlete pose fields. RallyMotion samples the same Ready, Pass, Recovery, Approach, Spike and Landing assets as the lab through Athlete direction fields; GroundLeg implements foot planting; PassPlatform aligns forearms; Athlete.Reach implements two-bone contact IK.\n- Lab raw sampling bypasses match contact/ball logic and runtime production IK; do not equate raw-clip metrics with final gameplay output.\n- Production inputs read from MatchSettings. Lab Movement Q/E rotate; Skill Q/E retain contextual defense/pass.\n- Experimental assets are identical baseline copies until an evidence-backed refinement is approved through visual review.\n");
        audit.AppendLine("## Skin hierarchy (original bone references)\n");
        foreach(var bone in renderer.bones)audit.AppendLine("- "+bone.name+" ← "+(bone.parent?bone.parent.name:"root"));
        audit.AppendLine("\nMaterials: "+string.Join(", ",renderer.sharedMaterials.Select(x=>x?AssetDatabase.GetAssetPath(x):"Missing")));
        File.WriteAllText(Reports+"/AssetAudit.md",audit.ToString());EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();return library;
    }
    static void States(System.Text.StringBuilder b,AnimatorStateMachine machine){foreach(var state in machine.states){b.AppendLine("  - State "+state.state.name+" → "+(state.state.motion?state.state.motion.name:"None"));foreach(var tr in state.state.transitions)b.AppendLine("    - Transition duration="+tr.duration+", exit="+tr.exitTime+", target="+(tr.destinationState?tr.destinationState.name:"Exit"));}foreach(var child in machine.stateMachines)States(b,child.stateMachine);}
    static LabLibrary.Requirement[] Requirements(LabLibrary lib){
        var list=new List<LabLibrary.Requirement>();
        void Add(string group,string label,params string[] names){list.Add(new LabLibrary.Requirement{group=group,label=label,clipIds=lib.entries.Where(e=>names.Contains(e.original.name)).Select(e=>e.original.name).ToArray()});}
        Add("IDLE","Idle","Idle");Add("IDLE","Ready Stance","Ready");
        Add("LOCOMOTION","Walk","Walk");Add("LOCOMOTION","Run","Run");Add("LOCOMOTION","Shuffle Left","Left");Add("LOCOMOTION","Shuffle Right","Right");Add("LOCOMOTION","Shuffle Forward","Forward");Add("LOCOMOTION","Shuffle Backward","Back");
        Add("RECEPTION","Forearm Pass","Pass");Add("RECEPTION","Moving Forearm Pass");Add("RECEPTION","Recovery","Recovery");
        Add("SETTING","Overhead Set","Set");Add("SETTING","Jump Set");Add("SETTING","Moving Set");Add("SETTING","Back Set");
        Add("ATTACK","Spike Approach","Approach");Add("ATTACK","Spike Load");Add("ATTACK","Spike","Spike");Add("ATTACK","Spike Follow-through");Add("ATTACK","Spike Landing","Landing");
        Add("DEFENSE","Block Ready");Add("DEFENSE","Block Jump","Block");Add("DEFENSE","Block Landing");Add("DEFENSE","Dive","Dive");Add("DEFENSE","Dive Recovery","Recovery");
        Add("SERVING","Standing Serve","Serve");Add("SERVING","Jump Serve");return list.ToArray();
    }
    public static void RunChecks(LabLibrary library){
        Directory.CreateDirectory(Reports);var report=new LabReport{generatedUtc=DateTime.UtcNow.ToString("o")};var root=new GameObject("Lab clip verification");
        try {
            using(var sampler=new LabPoseSampler(library.productionPrefab,root.transform,"Sweep athlete")){
                foreach(var e in library.entries){
                    try {sampler.athlete.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);var analysis=new LabAnalysis(sampler,e);Quaternion initial=Quaternion.identity;float motion=0;float dt=1f/60;int n=Mathf.CeilToInt(e.original.length/dt);for(int i=0;i<=n;i++){sampler.Sample(e,Mathf.Min(i*dt,e.original.length));analysis.Observe(dt);if(i==0)initial=sampler.bones[0].localRotation;else motion=Mathf.Max(motion,Quaternion.Angle(initial,sampler.bones[0].localRotation));foreach(var bone in sampler.bones)if(!float.IsFinite(bone.position.x)||!float.IsFinite(bone.rotation.x))throw new InvalidOperationException("Non-finite bone transform");}if(!e.directionFields&&motion<.001f)throw new InvalidOperationException("Transform clip produced no hips rotation; verify sampling adapter");report.animations.Add(analysis.result);}
                    catch(Exception ex){report.animations.Add(new LabResult{animationName=e.original.name,assetPath=e.path,status="Failed",playback=ex.Message});}
                }
                TransitionChecks(sampler,library);
                foreach(var result in report.animations)result.transition="Numeric pair sweep completed; visual review pending";
            }
        }finally {Object.DestroyImmediate(root);}
        File.WriteAllText(Reports+"/ClipReports.json",JsonUtility.ToJson(report,true));
        var csv=new System.Text.StringBuilder("Animation,Duration,FPS,Bones,Playback,FootSlide_m_s,Penetration_m,Joint_deg_s,Root_m_s,Pelvis_m_s,Transition,VisualReview,Status\n");
        foreach(var r in report.animations){File.WriteAllText(Reports+"/"+r.animationName+".json",JsonUtility.ToJson(r,true));csv.AppendLine($"{r.animationName},{r.duration},{r.frameRate},{r.boneCount},{r.playback},{r.maxFootSlideSpeed},{r.maxGroundPenetration},{r.maxJointDegreesPerSecond},{r.maxRootSpeed},{r.maxPelvisSpeed},{r.transition},{r.visualReview},{r.status}");}
        File.WriteAllText(Reports+"/Summary.csv",csv.ToString());
        File.WriteAllText(Reports+"/Summary.md","# Animation lab results\n\n"+report.animations.Count+" clips sampled on original 65-bone avatar at 60 Hz.\n\nPassed: 0 (visual review required)\n\nWarning: "+report.animations.Count(x=>x.status=="Warning")+"\n\nFailed: "+report.animations.Count(x=>x.status=="Failed")+"\n\nNot Tested: "+report.animations.Count(x=>x.status=="Not Tested")+"\n\nVisual review and real volleyball technique: Not Tested. See AssetAudit.md for missing roles; Summary.csv for refinement priority. Experimental copies contain unchanged originals. No joint curves were invented or overwritten.\n\nFoot contact is inferred from bone/sole height; rates, penetration and trajectories are measurements under that assumption. High rates can be legitimate fast actions. A stationary root test cannot certify gameplay root-motion continuity, contact IK or correct landings. TransitionSweep.csv measures all ordered clip pairs at source exit=.8 and duration=.2 s; selected runtime parameters require their own review.\n");
        var priority=new System.Text.StringBuilder("# Refinement review queue\n\nThese are measured preview values, not certified technique errors. Review locomotion while moving; raw transform clips omit production root placement and IK. Preserve originals.\n\n| Clip | Slide m/s | Penetration mm | Joint deg/s | Pelvis m/s | Visual |\n|---|---:|---:|---:|---:|---|\n");
        foreach(var r in report.animations.OrderByDescending(x=>x.maxGroundPenetration).ThenByDescending(x=>x.maxJointDegreesPerSecond))priority.AppendLine($"| {r.animationName} | {r.maxFootSlideSpeed:0.000} | {r.maxGroundPenetration*1000:0.0} | {r.maxJointDegreesPerSecond:0} | {r.maxPelvisSpeed:0.00} | {r.visualReview} |");
        priority.AppendLine("\nStart with visually confirming penetration/landing, then weight transfer, pelvis/hips/spine coordination, shoulder/elbow/wrist timing, foot placement, anticipation/follow-through and transitions. Experimental assets are unchanged baseline copies. Artist/keyframe refinement remains pending reference-backed review.");
        File.WriteAllText(Reports+"/RefinementQueue.md",priority.ToString());
        var inventory=new System.Text.StringBuilder("# Inventory status\n\n");
        inventory.AppendLine("Available assets: "+library.entries.Length+". Available means loadable, not visually approved.\n");
        foreach(var entry in library.entries)inventory.AppendLine("- "+entry.original.name+" — "+entry.auditStatus+" — `"+entry.path+"`");
        inventory.AppendLine("\n## Missing dedicated clips\n");foreach(var requirement in library.requirements.Where(x=>x.clipIds.Length==0))inventory.AppendLine("- "+requirement.group+" / "+requirement.label);
        inventory.AppendLine("\n## Broken\n");foreach(var r in report.animations.Where(x=>x.status=="Failed"))inventory.AppendLine("- "+r.animationName+": "+r.playback);if(!report.animations.Any(x=>x.status=="Failed"))inventory.AppendLine("None detected by this sampling sweep.");
        inventory.AppendLine("\n## Requires refinement review\n");foreach(var r in report.animations.Where(x=>x.status=="Warning"))inventory.AppendLine("- "+r.animationName+" — heuristic warning; see RefinementQueue.md");
        inventory.AppendLine("\nIncomplete: Rhythm is an additive stride channel, not a standalone action. Every clip still requires human visual/technique review.");
        File.WriteAllText(Reports+"/InventoryStatus.md",inventory.ToString());
        if(report.animations.Any(x=>x.status=="Failed"))throw new Exception("Lab clip sweep failed; inspect AnimationLabReports.");
    }
    static void TransitionChecks(LabPoseSampler sampler,LabLibrary library){
        var positions=new Vector3[65];var rotations=new Quaternion[65];var previous=new Quaternion[65];
        var csv=new System.Text.StringBuilder("Source,Target,Duration,ExitTime,MaxJointDegreesPerSecond,Result\n");
        foreach(var a in library.entries)foreach(var b in library.entries){float maximum=0;for(int n=0;n<=12;n++){float t=n/60f;sampler.Sample(a,Mathf.Min(a.original.length*.8f+t,a.original.length));sampler.Capture(positions,rotations);sampler.Sample(b,t);sampler.Blend(positions,rotations,t/.2f);for(int i=0;i<65;i++){if(n>0)maximum=Mathf.Max(maximum,Quaternion.Angle(previous[i],sampler.bones[i].localRotation)*60);previous[i]=sampler.bones[i].localRotation;}}csv.AppendLine($"{a.original.name},{b.original.name},0.2,0.8,{maximum},{(maximum>1200?"Warning (heuristic)":"Numeric sweep only; visual review pending")}");}
        File.WriteAllText(Reports+"/TransitionSweep.csv",csv.ToString());
    }
}
}
