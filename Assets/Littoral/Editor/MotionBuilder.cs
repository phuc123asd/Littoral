using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Littoral.Editor {
public static partial class Bake {
#pragma warning disable 0649
    [Serializable] class Frame {
        public float[] lean,gaze,lArm,lElbow,rArm,rElbow,lThigh,lKnee,rThigh,rKnee,lFoot,rFoot;
        public float height;
    }
    [Serializable] class Take {public string name; public Frame[] frames;}
    [Serializable] class Library {public Take[] clips;}
#pragma warning restore 0649
    static Dictionary<string,Take> sources;
    static float[] V(float x,float y,float z)=>new[]{x,y,z};
    static Frame Key(string name,float t){
        float phase=t*Mathf.PI*2,s=Mathf.Sin(phase);
        bool run=name=="Run"||name=="Approach", walk=name=="Walk";
        float lead=Enum.TryParse(name,out Move m)?Court.Lead(m)/Court.Length(m):.5f;
        float peak=Mathf.SmoothStep(0,1,t<lead?t/lead:(1-t)/(1-lead));
        float bend=run?.36f:walk?.17f:.09f;
        if(name=="Landing"||name=="Recovery")bend+=.46f*(1-t);
        if(name=="Jump")bend+=.26f*Mathf.Abs(2*t-1);
        var f=new Frame{lean=V(0,1,bend),gaze=V(0,1,.12f),height=1};
        for(int i=-1;i<=1;i+=2){
            float cycle=s*i, thigh=(run?.83f:walk?.43f:.01f)*cycle+bend;
            float knee=thigh-bend*1.7f-(run?.92f:walk?.32f:0)*Mathf.Max(0,-i*Mathf.Cos(phase));
            float[] a=V(i*.27f,-1,(run?-.90f:walk?-.32f:.06f)*cycle),e=V(-i*.09f,run?-.16f:-.8f,run?1:.32f);
            if(m==Move.Spike||m==Move.Serve){
                float follow=Mathf.Clamp01((t-lead)*2.6f);
                if(i>0){a=V(.32f,-.68f+1.75f*peak, t<lead?-.72f+peak*.84f:.18f+follow);e=V(-.12f,-.65f+1.7f*peak, t<lead?-.75f+peak:.33f+follow);}
                else {a=V(-.45f,.18f-peak,.72f);e=V(.12f,.6f-peak,.7f);}
            }
            if(m==Move.Block||m==Move.Jump){a=V(i*.25f,-.5f+1.6f*peak,.31f);e=V(-i*.14f,.55f+peak,.3f);}
            float[] u=V(i*.12f,-Mathf.Cos(thigh),Mathf.Sin(thigh)),l=V(i*.06f,-Mathf.Cos(knee),Mathf.Sin(knee)),foot=V(i*.1f,-.36f-.22f*Mathf.Max(0,-cycle),1);
            if(i<0){f.lArm=a;f.lElbow=e;f.lThigh=u;f.lKnee=l;f.lFoot=foot;}
            else {f.rArm=a;f.rElbow=e;f.rThigh=u;f.rKnee=l;f.rFoot=foot;}
        }
        return f;
    }
    static AnimationClip Clip(string name,float duration,bool loop=false,bool layer=false){
        var clip=new AnimationClip{name=name,frameRate=30};
        var fields=typeof(Frame).GetFields();
        var curves=new Dictionary<string,AnimationCurve>();
        void Put(string path,float t,float v){
            if(!curves.ContainsKey(path))curves[path]=new AnimationCurve();
            curves[path].AddKey(t,v);
        }
        int count=Mathf.CeilToInt(duration*30);
        for(int j=0;j<=count;j++){
            float t=(float)j/count;
            if(layer){Put("focus",t*duration,.5f-.5f*Mathf.Cos(t*4*Mathf.PI));continue;}
            Frame frame;
            if(sources.TryGetValue(name,out Take take)){
                float f=t;
                if(name=="Pass"||name=="Set"||name=="Dive"){
                    Move m=Enum.Parse<Move>(name);float hit=Court.Lead(m)/duration;
                    f=t<hit?.51f*t/hit:.51f+.49f*(t-hit)/(1-hit);
                }
                frame=take.frames[Mathf.RoundToInt(f*(take.frames.Length-1))];
            }else frame=Key(name,t);
            foreach(var field in fields){
                if(field.GetValue(frame) is float[] v)for(int k=0;k<3;k++)Put(field.Name+"."+"xyz"[k],t*duration,v[k]);
                else Put(field.Name,t*duration,frame.height);
            }
        }
        foreach(var pair in curves)clip.SetCurve("",typeof(Athlete),pair.Key,pair.Value);
        if(Enum.TryParse(name,out Move kind) && kind>=Move.Pass && kind<=Move.Serve)
            AnimationUtility.SetAnimationEvents(clip,new[]{new AnimationEvent{functionName="Impact",intParameter=(int)kind,time=Court.Lead(kind)}});
        var cfg=AnimationUtility.GetAnimationClipSettings(clip);cfg.loopTime=loop; AnimationUtility.SetAnimationClipSettings(clip,cfg);
        return Save(clip,"Animations/"+name+".anim");
    }
    public static void Motion(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        sources=JsonUtility.FromJson<Library>(File.ReadAllText(Base+"Editor/Motion.json")).clips.ToDictionary(c=>c.name);
        string path=Base+"Animations/Beach.controller";
        var ctrl=Get<AnimatorController>("Animations/Beach.controller");
        if(ctrl==null)ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
        else{
            var sm=ctrl.layers[0].stateMachine;
            foreach(var st in sm.states)sm.RemoveState(st.state);
            while(ctrl.layers.Length>1)ctrl.RemoveLayer(1);
            ctrl.parameters=Array.Empty<AnimatorControllerParameter>();
        }
        foreach(string id in new[]{"Side","Pace","Rest"})ctrl.AddParameter(id,AnimatorControllerParameterType.Float);
        var machine=ctrl.layers[0].stateMachine;
        var root=machine.AddState("Locomotion");machine.defaultState=root;
        var tree=new BlendTree{name="Footwork",blendType=BlendTreeType.FreeformDirectional2D,blendParameter="Side",blendParameterY="Pace"};
        AssetDatabase.AddObjectToAsset(tree,ctrl);
        var idle=new BlendTree{name="Ready to receive",blendType=BlendTreeType.Simple1D,blendParameter="Rest",useAutomaticThresholds=false};
        AssetDatabase.AddObjectToAsset(idle,ctrl);
        idle.AddChild(Clip("Ready",1.65f,true),0);idle.AddChild(Clip("Idle",2,true),1);
        tree.AddChild(idle,Vector2.zero);
        tree.AddChild(Clip("Left",.72f,true),Vector2.left*3.6f);
        tree.AddChild(Clip("Right",.72f,true),Vector2.right*3.6f);
        tree.AddChild(Clip("Back",.72f,true),Vector2.down*3.6f);
        tree.AddChild(Clip("Walk",.94f,true),Vector2.up*1.6f);
        tree.AddChild(Clip("Forward",.7f,true),Vector2.up*3.7f);
        tree.AddChild(Clip("Run",.58f,true),Vector2.up*5.5f);
        tree.AddChild(Clip("Approach",.53f,true),Vector2.up*6.4f);
        root.motion=tree;
        foreach(Move m in Enum.GetValues(typeof(Move))){
            if(m==Move.None)continue;
            var state=machine.AddState(m.ToString(),new Vector3(430+((int)m%2)*250,50+(int)m*60));
            state.motion=Clip(m.ToString(),Court.Length(m));
            var exit=state.AddTransition(root);exit.hasExitTime=true;exit.exitTime=.97f;exit.duration=.13f;
        }
        ctrl.AddLayer("Stride");var layers=ctrl.layers;
        layers[1].stateMachine.AddState("Bounce").motion=Clip("Rhythm",.6f,true,true);
        layers[1].defaultWeight=1;ctrl.layers=layers;
        EditorUtility.SetDirty(ctrl);
        var player=new GameObject("Athlete");
        var agent=player.AddComponent<Athlete>();agent.motion=player.AddComponent<Animator>();
        agent.motion.runtimeAnimatorController=ctrl;
        var body=(GameObject)PrefabUtility.InstantiatePrefab(Get<GameObject>("Characters/Athlete.fbx"));
        body.transform.SetParent(player.transform,false);agent.rig=body.GetComponent<Animator>();
        var tex=Get<Texture2D>("Characters/Body.jpg");var normal=Get<Texture2D>("Characters/Fabric.png");
        string[] kits={"Lagoon","Tide","Ember","Sun"};
        for(int i=0;i<4;i++){
            var mat=Mat(kits[i],"ffffff",.22f);
            if(i==0)mat.mainTexture=tex;
            else {
                var input=new Texture2D(2,2);input.LoadImage(File.ReadAllBytes(Base+"Characters/Body.jpg"));
                var colors=input.GetPixels32();
                var hue=Hex(new[]{"00acb3","2675ea","f34827","ff9b18"}[i]);
                for(int j=0;j<colors.Length;j++){
                    Color c=colors[j];float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.18f,Mathf.Min(c.g,c.b)-c.r));
                    Color tint=hue*(.16f+Mathf.Max(c.g,c.b)*.97f)+Color.white*Mathf.Max(0,c.r-.41f)*.6f;
                    Color changed=Color.Lerp(c,tint,blend);
                    if(c.r>c.g && c.g>c.b)changed*=i==1?.8f:i==2?.68f:1.04f;
                    changed.a=1;colors[j]=changed;
                }
                input.SetPixels32(colors);input.Apply();
                string file="Characters/"+kits[i]+".jpg";File.WriteAllBytes(Base+file,input.EncodeToJPG(93));AssetDatabase.ImportAsset(Base+file);
                mat.mainTexture=Get<Texture2D>(file);Object.DestroyImmediate(input);
            }
            Bump(mat,normal,.63f);
        }
        body.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial=Mat("Lagoon","ffffff");
        AssetDatabase.SaveAssets();var prefab=Prefab(player,"Athlete");
        agent=((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<Athlete>();
        agent.Bind();agent.Place(Vector3.zero,-1);
        var settings=Get<MatchSettings>("Settings/Match.asset");agent.Play(Move.Pass);
        for(int i=0;i<25;i++)agent.Step(Vector3.zero,new Vector3(0,1.18f,.58f),settings,Court.Step);
        Debug.Log("LITTORAL marker events "+agent.events+" hand "+agent.ContactPoint(Vector3.zero)+" lean "+agent.lean+" feet "+agent.rig.GetBoneTransform(HumanBodyBones.LeftFoot).position);
        if(agent.events==0 || agent.lean.sqrMagnitude<.7f)throw new Exception("Animation check failed");
    }
}}
