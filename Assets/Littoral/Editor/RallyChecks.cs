using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using Object=UnityEngine.Object;
using H=UnityEngine.HumanBodyBones;
using Clock=System.Diagnostics.Stopwatch;

namespace Littoral.Editor {
// Batch-only, defaults to the beach build scene. No imported asset writes.
[InitializeOnLoad]
public static class RallyChecks {
    const string Key="Littoral.RallyChecks";
    static Match m;
    static InputSettings savedSettings;
    static Keyboard keys;
    static Mouse mouse;
    static Action input;
    static Mesh mesh;
    static string folder;
    static StreamWriter results;
    static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);}
    static RallyChecks(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Run;}
    public static void Start(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch mode.");
        EditorSceneManager.OpenScene(Environment.GetCommandLineArgs().Contains("-championship")
            ? Championship.Editor.ArenaBuilder.ScenePath : "Assets/Littoral/Scenes/Littoral.unity");
        string mode=Environment.GetCommandLineArgs().Contains("-liveRates")?"live":"checks";
        SessionState.SetString(Key,mode);EditorApplication.update-=Run;EditorApplication.update+=Run;
        EditorApplication.EnterPlaymode();
    }
    static void Say(string s){results.WriteLine(s);results.Flush();Debug.Log("DEPLOY "+s);}
    static void Devices(){keys.MakeCurrent();mouse.MakeCurrent();}
    static void Queue(Move move){
        InputSystem.QueueStateEvent(keys,move==Move.Pass?new KeyboardState(m.settings.pass):new KeyboardState());
        var ms=new MouseState();
        if(move==Move.Spike||move==Move.Serve)ms=ms.WithButton(MouseButton.Left);
        if(move==Move.Set)ms=ms.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse,ms);
    }
    static void HoldInput(){
        if(InputState.currentUpdateType==InputUpdateType.Dynamic)Queue(rateCase%2==0?Move.Pass:Move.Spike);
    }
    static void Input(Move move){
        Queue(move);
        InputSystem.Update();Devices();
    }
    static void Run(){
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        m=Object.FindAnyObjectByType<Match>();if(!m||m.score==null)return;
        bool live=SessionState.GetString(Key,"")=="live";
        SessionState.EraseString(Key);EditorApplication.update-=Run;
        try{
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;folder=MatchBenchmark.Report();
            results=new StreamWriter(Path.Combine(folder,"Checks.txt"));
            {
                // Headless Play Mode has no focused Game view. Route the virtual
                // devices through a transient copy, never the project settings asset.
                savedSettings=InputSystem.settings;
                InputSystem.settings=Object.Instantiate(savedSettings);
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            }
            mesh=new Mesh();keys=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
            InputSystem.onAfterUpdate+=Devices;
            input=(Action)Delegate.CreateDelegate(typeof(Action),m,typeof(Match).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance));
            UnityEngine.Random.InitState(701);m.testing=true;
            if(live){InputSystem.onBeforeUpdate+=HoldInput;Application.targetFrameRate=60;StartRate();EditorApplication.update+=Rate;return;}
            Physics.simulationMode=SimulationMode.Script;Audit();
            checks=Cases().GetEnumerator();EditorApplication.update+=Advance;
        }catch(Exception e){Done(e);}
    }
    // Separate rendered poses by a PlayerLoop so Unity refreshes skinning.
    static IEnumerator<int> checks;
    static int renderedFrame=-1;
    static IEnumerable<int> Cases(){
        // Compare independent cases on both venues even when an earlier pose assertion fails.
        // Retain the failure exit code and the original tolerances.
        var failures=new List<string>();
        bool collect=Environment.GetCommandLineArgs().Contains("-allCases");
        void Record(InvalidOperationException error){failures.Add(error.Message);Say("FAIL "+error.Message);}
        foreach(var test in new[]{Human(Move.Pass,false),Human(Move.Spike,false),Human(Move.Set,false),Human(Move.Spike,true)}){
            using var trial=test.GetEnumerator();
            while(true){
                try{if(!trial.MoveNext())break;}
                catch(InvalidOperationException error) when(collect){Record(error);break;}
                yield return trial.Current;
            }
        }
        foreach(var test in new Action[]{Controls,Automatic}){
            try{test();}catch(InvalidOperationException error) when(collect){Record(error);}
        }
        Check(failures.Count==0,string.Join(", ",failures));
        Say("All deterministic gameplay checks completed.");
    }
    static void Advance(){
        if(Time.frameCount==renderedFrame)return;
        try{
            if(checks.MoveNext())renderedFrame=checks.Current;
            else Done(null);
        }catch(Exception e){Done(e);}
    }
    static void Done(Exception e){
        EditorApplication.update-=Advance;
        checks?.Dispose();
        EditorApplication.update-=Rate;
        InputSystem.onBeforeUpdate-=HoldInput;InputSystem.onAfterUpdate-=Devices;
        if(keys!=null)InputSystem.RemoveDevice(keys);
        if(mouse!=null)InputSystem.RemoveDevice(mouse);
        if(savedSettings)InputSystem.settings=savedSettings;
        results?.Dispose();if(mesh)Object.Destroy(mesh);
        if(e!=null)Debug.LogException(e);EditorApplication.Exit(e==null?0:1);
    }
    static void Audit(){
        var roots=m.gameObject.scene.GetRootGameObjects();
        int refs=0,objects=0;
        foreach(var root in roots)foreach(var t in root.GetComponentsInChildren<Transform>(true)){
            objects++;
            var list=t.GetComponents<Component>();
            Check(list.All(c=>c),"Missing component "+t.name);
            foreach(var g in list.OfType<MonoBehaviour>().GroupBy(c=>c.GetType()))
                Check(g.Count()==1,"Duplicate "+g.Key+" on "+t.name);
            foreach(var c in list){
                using var so=new SerializedObject(c);
                var prop=so.GetIterator();
                while(prop.NextVisible(true)){
                    if(prop.propertyType!=SerializedPropertyType.ObjectReference)continue;
                    refs++;Check(prop.objectReferenceValue||prop.objectReferenceEntityIdValue==default,"Missing reference "+t.name+" "+prop.propertyPath);
                }
            }
        }
        Check(m.players.Length==4&&m.players.Distinct().Count()==4&&m.ball&&m.view&&m.settings,"Match objects");
        foreach(var p in m.players){
            Check(p.rig.isHuman&&p.rig.avatar.isValid&&p.Form!=null,"Humanoid missing");
            Check(p.rig.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("mixamorig:"))==65,"Rig count");
            Check(p.rig.GetBoneTransform(H.LeftThumbDistal)&&p.rig.GetBoneTransform(H.RightLittleDistal),"Finger mapping");
        }
        var ctrl=(AnimatorController)m.players[0].motion.runtimeAnimatorController;
        var layer=ctrl.layers[0].stateMachine;
        Check(layer.defaultState.name=="Locomotion"&&layer.states.Select(st=>st.state.name).Distinct().Count()==layer.states.Length,"Controller states");
        foreach(var state in layer.states){
            Check(state.state.motion,"Missing state motion");
            if(state.state!=layer.defaultState)Check(state.state.transitions.Any(t=>t.destinationState==layer.defaultState),"Missing exit "+state.state.name);
        }
        foreach(var clip in new[]{"Ready","Pass","Recovery","Approach","Spike","Landing"}){
            var c=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Littoral/Animations/"+clip+".anim");
            var bindings=AnimationUtility.GetCurveBindings(c);
            Check(c&&bindings.Count(b=>b.type==typeof(Athlete)&&b.path=="")==37,"Athlete channels "+clip);
            var extra=bindings.Where(b=>b.type!=typeof(Athlete)).ToArray();
            if(clip=="Approach"&&extra.Length>0){
                // LoadFullPose samples a flat copy of the rig, plus a marker and hip translation.
                string root=Athlete.FullPoseChannels;
                var expected=new HashSet<string>{root+"/m_LocalPosition.x"};
                foreach(var bone in m.players[0].rig.GetComponentsInChildren<Transform>(true)){
                    if(!bone.name.StartsWith("mixamorig:",StringComparison.Ordinal))continue;
                    foreach(char axis in "xyzw")expected.Add(root+"/"+bone.name+"/m_LocalRotation."+axis);
                }
                foreach(char axis in "xyz")expected.Add(root+"/mixamorig:Hips/m_LocalPosition."+axis);
                Check(extra.All(b=>b.type==typeof(Transform))&&expected.SetEquals(extra.Select(b=>b.path+"/"+b.propertyName)),
                    "Full pose channels "+clip+" ("+extra.Length+")");
            }else Check(extra.Length==0,"Curve binding "+clip);
            Say($"{clip} duration={c.length:F3}s bindings={bindings.Length} events={c.events.Length}");
        }
        Say($"Scene {objects} transforms, {refs} visible reference fields, four valid avatars. No missing scripts, broken serialized links or duplicate behaviours. {layer.states.Length} base states.");
    }
    static Vector3[] Surface(Athlete p){
        var skin=p.rig.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.BakeMesh(mesh,false);var v=mesh.vertices;var tr=skin.transform.localToWorldMatrix;
        for(int k=0;k<v.Length;k++)v[k]=tr.MultiplyPoint3x4(v[k]);
        return v;
    }
    static float Distance(Athlete p,Vector3 at)=>SkinGap(Surface(p),mesh.triangles,at);
    static void Feed(Move shot,bool late){
        m.rules=0;m.firstServe=m.starter=0;m.Begin(false);
        m.phase=Phase.Rally;m.last=shot==Move.Pass?2:1;m.touches=shot==Move.Spike?2:1;
        m.lastMove=shot==Move.Pass?Move.Serve:shot==Move.Set?Move.Pass:Move.Set;
        var p=m.players[0];float duration=shot==Move.Spike&&!late?1.36f:.79f;
        Vector3 start,target,origin;
        if(shot==Move.Spike&&!late){
            target=m.HitLane(0)+Vector3.up*RallyMotion.SpikeHeight;
            origin=RallyMotion.Route(p,target,duration);start=new Vector3(1.35f,2.01f,-2.55f);
        }else{
            origin=shot==Move.Pass?new Vector3(-1.4f,0,-5):shot==Move.Set?new Vector3(-1.35f,0,-2.84f):new Vector3(-1.8f,0,-1.27f);
            target=origin+(shot==Move.Pass?new Vector3(0,1.19f,.62f):shot==Move.Set?new Vector3(0,2.01f,.29f):new Vector3(.15f,2.82f,.23f));
            start=target+new Vector3(.3f,1.55f,shot==Move.Pass?5:1.8f);
        }
        p.Place(origin,-1);
        m.ball.Hold(start);m.ball.Launch(VolleyBall.Solve(start,target,duration,Vector3.zero),Vector3.zero);
        m.view.Snap();Input(shot);
    }
    // Optional diagnostic camera. Render the actual scene before the next physics
    // step without moving a player, the ball or the gameplay camera.
    static void Capture(Athlete p,string name,float height,float z,float distance){
        var go=new GameObject("Contact inspection");var camera=go.AddComponent<Camera>();
        camera.CopyFrom(m.view.lens);camera.enabled=false;
        var target=Court.Flat(p.Pos)+Vector3.up*height+p.Front*z;
        go.transform.position=target+new Vector3(.97f,.13f,name.StartsWith("Spike")?.085f:.36f)*distance;
        go.transform.LookAt(target);camera.fieldOfView=34;
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(960,800,24);
        var copy=new Texture2D(960,800,TextureFormat.RGB24,false);
        try{
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            copy.ReadPixels(new Rect(0,0,960,800),0,0,false);
            File.WriteAllBytes(Path.Combine(folder,name+".png"),copy.EncodeToPNG());
            Say($"{name} rendered. Ball transform to physics separation {1000*Vector3.Distance(m.ball.Position,m.ball.transform.position):F3} mm.");
        }finally{
            camera.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(copy);Object.Destroy(go);
        }
    }
    static void PhysicsStep(){Physics.SyncTransforms();Physics.Simulate(Court.Step);}
    static IEnumerable<int> Human(Move shot,bool late){
        Feed(shot,late);var p=m.players[0];string name=(late?"Short":"")+shot;
        var feet=new[]{H.LeftFoot,H.RightFoot,H.LeftToes,H.RightToes}.Select(k=>p.rig.GetBoneTransform(k)).ToArray();
        var bones=p.rig.GetComponentsInChildren<Transform>(true).Where(b=>b.name.StartsWith("mixamorig:")).ToArray();
        var prev=bones.Select(b=>b.localRotation).ToArray();
        int start=-1,marker=-1,hit=-1,first=p.Form.Dispatches,events=p.events,land=-1;
        bool up=false;float peak=0,drift=0,lowest=100,jump=0,speed=0;int worst=0;string joint="";
        float floor=1000,gap=999,align=999,markerTime=0;
        var anchor=new Vector3[4];bool anchored=false;int stanceTicks=0;
        using var trace=new StreamWriter(Path.Combine(folder,name+".csv"));
        trace.WriteLine("tick,action,sequence,t,hipY,rootY,rootZ,stepDeg,driftMm,minYmm,events,contacts");
        var hip=p.rig.GetBoneTransform(H.Hips);
        bool render=!late&&Environment.GetCommandLineArgs().Contains("-captureRally");
        
        for(int i=0;i<(shot==Move.Spike?295:220);i++){
            if(hit<0){
                Input(shot);m.testing=false;input();m.testing=true;
            }
            m.Tick(Court.Step);
            float t=p.Form.TimeInSequence;
            if(p.action==shot&&start<0)start=i;
            if(p.Form.Dispatches>first&&marker<0){
                marker=i;markerTime=p.Form.LastMarkerSeconds;
                gap=Distance(p,p.Form.LastBall);align=Vector3.Distance(p.Form.LastTarget,p.Form.LastBall)*1000;
            }
            if(m.contacts>0&&hit<0){
                hit=i;speed=m.ball.Speed.magnitude;
                Say($"{name} contactBy={m.last} kind={m.lastMove} tick={hit} start={start} marker={marker} skinMm={(marker<0?"n/a":gap.ToString("F4"))} residualMm={(marker<0?"n/a":align.ToString("F3"))} speed={speed:F2}");
                Check(m.last==0&&m.lastMove==shot,"Unexpected human contact "+name);
                Input(Move.None);
            }
            if(render&&(shot==Move.Pass&&i==hit||shot==Move.Spike&&(i==42||i==88||i==hit||i==189))){
                // Freeze manual simulation at the recorded tick. Allow the skin
                // matrices to update before drawing any extra cameras.
                yield return Time.frameCount;
                if(shot==Move.Pass&&i==hit)Capture(p,"Pass-contact",.91f,.23f,3.4f);
                if(shot==Move.Spike){
                    if(i==42)Capture(p,"Spike-approach",1f,.15f,3.8f);
                    if(i==88)Capture(p,"Spike-plant",.9f,.12f,3.5f);
                    if(i==hit)Capture(p,"Spike-contact",1.68f,.12f,5.1f);
                    if(i==189)Capture(p,"Spike-absorption",.85f,.15f,3.5f);
                }

            }
            if(p.Pos.y>.04f)up=true;
            if(up&&p.Grounded&&land<0)land=i;
            jump=Mathf.Max(jump,p.Pos.y);
            float step=0;
            for(int j=0;j<bones.Length;j++){
                var q=bones[j].localRotation;
                var angle=Quaternion.Angle(prev[j],q);prev[j]=q;
                Check(float.IsFinite(angle),"Nonfinite joint");
                step=Mathf.Max(step,angle);
                if(angle>peak){peak=angle;worst=i;joint=bones[j].name;}
            }
            bool stance=p.Grounded&&p.Form.Active&&(shot==Move.Pass?t>=.37f&&t<=.64f:shot==Move.Spike&&((t>=1.18f&&t<=1.4f)||(t>=2.12f&&t<=2.5f)));
            float dy=0;floor=999;
            if(stance){
                stanceTicks++;
                for(int j=0;j<4;j++){
                    if(!anchored)anchor[j]=feet[j].position;
                    dy=Mathf.Max(dy,1000*Vector3.Distance(anchor[j],feet[j].position));
                }
                floor=Surface(p).Min(v=>v.y)*1000;lowest=Mathf.Min(lowest,floor);
                drift=Mathf.Max(drift,dy);
            }
            if(!stance&&shot==Move.Spike&&t>=1.17f&&t<=2.55f&&p.Form.Active){
                floor=Surface(p).Min(v=>v.y)*1000;lowest=Mathf.Min(lowest,floor);
            }
            anchored=stance;
            trace.WriteLine($"{i},{p.action},{p.Form.Sequence},{t:F4},{hip.position.y:F4},{p.Pos.y:F4},{p.Pos.z:F4},{step:F3},{dy:F4},{floor:F4},{p.events-events},{m.contacts}");
            PhysicsStep();
        }
        Say($"{name} hit={hit} actionStart={start} events={p.events-events} dispatched={p.Form.Dispatches-first} contactDelay={(hit-start)*10}ms jumpM={jump:F3} landingTick={land} stanceTicks={stanceTicks} driftMm={drift:F4} minSkinMm={(stanceTicks==0?"n/a":lowest.ToString("F3"))} maxStep={peak:F2} on {joint} tick={worst} exit={p.Form.Sequence}");
        Check(start>=0&&hit>=0&&speed>1,"No human "+name);
        if(RallyMotion.Owns(shot)){
            Check(Math.Abs(markerTime-Court.Lead(shot))<.000001f&&marker==hit&&p.Form.Dispatches-first==1&&p.events-events==1,"Incorrect marker "+name);
            Check(marker-start==(shot==Move.Pass?18:19),"Action tick mismatch");
            Check(Mathf.Abs(gap)<3&&drift<3&&lowest>=-1&&stanceTicks>20,"Skin or support failure "+name);
            Check(!p.Form.Active&&peak<32,"Unfinished recovery or sharp transition "+name);
            if(shot==Move.Spike)Check(land>hit&&jump>.65f,"Jump/landing");
        }
    }
    static void Controls(){
        void Press(params Key[] key){
            InputSystem.QueueStateEvent(keys,new KeyboardState(key));
            InputSystem.Update();Devices();m.testing=false;input();m.testing=true;
        }
        Input(Move.None);m.firstServe=0;m.starter=0;m.Begin(false);
        Input(Move.Serve);m.testing=false;input();m.testing=true;
        Input(Move.None);m.testing=false;input();m.testing=true;
        for(int i=0;i<60;i++){m.Tick(Court.Step);PhysicsStep();}
        Check(m.phase==Phase.Rally&&m.lastMove==Move.Serve&&m.last==0,$"User service {m.phase} server={m.score.Server} move={m.lastMove} contacts={m.contacts}");
        var s=m.settings;Press(s.forward,s.run);
        for(int i=0;i<30;i++){m.Tick(Court.Step);PhysicsStep();}
        var p=m.players[0];float velocity=p.velocity.magnitude;
        Check(velocity>s.jog,"Sprint");
        Press();Press(s.jump);m.Tick(Court.Step);PhysicsStep();
        Check(p.Pos.y>0,"Manual jump");
        Press();Press(s.swap);Check(m.control==1,"Player swap");
        Press();Press(s.pause);Check(m.paused,"Pause");
        Press();Press(s.pause);Check(!m.paused,"Resume");
        Press();
        Say($"Virtual controls passed service, sprint {velocity:F2} m/s, jump, swap, pause and resume.");
    }
    static void Automatic(){
        m.rules=0;m.difficulty=1;m.firstServe=1;m.Begin(true);UnityEngine.Random.InitState(761);
        int previous=0,passes=0,spikes=0;float maxGap=0;int late=0;
        using var output=new StreamWriter(Path.Combine(folder,"AI.csv"));
        output.WriteLine("tick,player,side,move,delayMs,surfaceMm,targetErrorMm,ballSpeed");
        int[] fired=m.players.Select(p=>p.Form.Dispatches).ToArray();
        for(int i=0;i<17000&&m.phase!=Phase.Finished;i++){
            m.Tick(Court.Step);
            if(m.contacts!=previous){
                previous=m.contacts;
                var a=m.players[m.last];
                if(RallyMotion.Owns(m.lastMove)){
                    if(m.lastMove==Move.Pass)passes++;else spikes++;
                    var f=a.Form;var gap=Distance(a,m.ball.Position);
                    maxGap=Mathf.Max(maxGap,Mathf.Abs(gap));
                    if(f.Dispatches!=fired[a.id]+1||Mathf.Abs(f.LastMarkerSeconds-Court.Lead(m.lastMove))>1e-6f)late++;
                    output.WriteLine($"{i},{a.id},{a.end},{m.lastMove},{f.LastMarkerSeconds*1000:F4},{gap:F5},{Vector3.Distance(f.LastTarget,m.ball.Position)*1000:F4},{m.ball.Speed.magnitude:F4}");
                }
            }
            for(int j=0;j<4;j++)fired[j]=m.players[j].Form.Dispatches;
            PhysicsStep();
        }
        Say($"AI passes={passes} spikes={spikes} rally={m.maxRally} acceptedAfterMarker={late} worstAbsSkinMm={maxGap:F2} contacts={m.contacts}");
        Check(passes>0&&spikes>0&&m.maxRally>=4,"AI rally");
        Check(late==0&&maxGap<9,"AI marker or skin clearance");
        double Avg(Func<RallyMotion,long> selector)=>m.players.Sum(a=>selector(a.Form))*1e6/Clock.Frequency/m.players.Sum(a=>a.Form.Samples);
        Say($"Active mean per pose including blend {Avg(f=>f.PoseTicks):F3} us, IK and alignment {Avg(f=>f.IkTicks):F3} us, marker decision incl dispatch {Avg(f=>f.DispatchTicks):F3} us, calls={m.players.Sum(a=>a.Form.Samples)}");
        Say($"Contact resolution including launches {m.ContactTicks*1e6/Clock.Frequency/m.ContactAttempts:F3} us mean over {m.ContactAttempts} eligible attempts.");
        m.Begin(false);Check(m.contacts==0&&m.score.total.Sum()==0&&m.players.All(a=>!a.Form.Active&&!a.Window),"Rematch stale motion");
    }
    static int rateCase,frames,baseCount;
    static float began,timeout;
    static void StartRate(){
        var shot=rateCase%2==0?Move.Pass:Move.Spike;
        Feed(shot,false);m.testing=false;Time.timeScale=rateCase<2?1:.25f;
        began=Time.time;timeout=Time.realtimeSinceStartup+16;frames=Time.frameCount;baseCount=m.players[0].Form.Dispatches;
    }
    static void Rate(){
        try{
            Check(m.phase==Phase.Rally||m.contacts>0,"No hit before "+m.phase+" "+m.lastMove+" "+m.players[0].action+" dispatched "+(m.players[0].Form.Dispatches-baseCount));
            var p=m.players[0];var shot=rateCase%2==0?Move.Pass:Move.Spike;
            if(m.contacts>0){
                Say($"Real Play Mode speed={Time.timeScale} input={shot} result={m.lastMove} player={m.last} events={p.Form.Dispatches-baseCount} marker={p.Form.LastMarkerSeconds*1000:F3}ms frames={Time.frameCount-frames} elapsedGame={Time.time-began:F3}s");
                Check(m.lastMove==shot&&m.last==0&&p.Form.Dispatches-baseCount==1&&Mathf.Abs(p.Form.LastMarkerSeconds-Court.Lead(shot))<1e-6f,"Real-time action");
                Input(Move.None);
                if(++rateCase==4){Done(null);return;}
                StartRate();
            }else Check(Time.realtimeSinceStartup<timeout,"Playback timeout "+shot+" "+m.phase+" "+p.action);
        }catch(Exception e){Done(e);}
    }
        // Squared distance to a triangle in world space. For a projection outside the triangle
        // the closest point lies on an edge. The edge path also handles degenerate triangles.
        internal static float SkinGap(Vector3[] points,int[] triangles,Vector3 ball)
        {
            float Edge(Vector3 a, Vector3 b){
                var d=b-a;
                float t=Mathf.Clamp01(Vector3.Dot(ball-a,d)/Mathf.Max(1e-18f,d.sqrMagnitude));
                return (a+t*d-ball).sqrMagnitude;
            }
            float min=float.PositiveInfinity;
            for(int j=0;j<triangles.Length;j+=3){
                var a=points[triangles[j]];var b=points[triangles[j+1]];var c=points[triangles[j+2]];
                var n=Vector3.Cross(b-a,c-a);
                if(n.sqrMagnitude>1e-18f && Vector3.Dot(Vector3.Cross(b-a,ball-a),n)>=0 &&
                   Vector3.Dot(Vector3.Cross(c-b,ball-b),n)>=0 && Vector3.Dot(Vector3.Cross(a-c,ball-c),n)>=0){
                    float d=Vector3.Dot(n,ball-a);
                    min=Mathf.Min(min,d*d/n.sqrMagnitude);
                }else min=Mathf.Min(min,Mathf.Min(Edge(a,b),Mathf.Min(Edge(b,c),Edge(c,a))));
            }
            return 1000*(Mathf.Sqrt(min)-Court.Radius);
        }


}
}
