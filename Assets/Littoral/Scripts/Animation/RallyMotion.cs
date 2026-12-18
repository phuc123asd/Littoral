using System;
using UnityEngine;
using H=UnityEngine.HumanBodyBones;
#if UNITY_EDITOR
using Watch=System.Diagnostics.Stopwatch;
#endif

namespace Littoral {
// Fixed-step pose overlay. Athlete owns movement and action eligibility. Match owns
// physics, range checks, window consumption and scoring. No Update or render clock.
public sealed class RallyMotion {
    const float Ready=.32f, Finish=.52f, PassEnd=1.28f;
    public const float PassHeight=1.09297f, SpikeHeight=2.91625f;
    public const float PassDepth=.61f, SpikeDepth=.29f, SpikeSide=.22f;
    public static float Height(Move m)=>m==Move.Pass?PassHeight:SpikeHeight;
    public static bool Owns(Move m)=>m==Move.Pass||m==Move.Spike;
    public static Vector3 Route(Athlete p,Vector3 hit,float eta){
        float t=Mathf.Clamp(AttackTrack.Hit-eta,0,AttackTrack.Hit);
        return Court.Flat(hit)-Quaternion.LookRotation(p.Front) * new Vector3(SpikeSide,0,SpikeDepth+AttackTrack.Travel(AttackTrack.Hit)-AttackTrack.Travel(t));
    }

    sealed class Clips {
        static AnimationClip Read(Athlete player,string id){
            var clip=Array.Find(player.motion.runtimeAnimatorController.animationClips,c=>c.name==id);
            if(!clip||clip.humanMotion)throw new InvalidOperationException("Invalid canonical clip "+id);
            return clip;
        }
        public readonly AnimationClip ready,pass,recovery,approach,strike,landing;
        public readonly double passAt,spikeAt;
        public Clips(Athlete player){ready=Read(player,"Ready");pass=Read(player,"Pass");recovery=Read(player,"Recovery");approach=Read(player,"Approach");strike=Read(player,"Spike");landing=Read(player,"Landing");passAt=Marker(pass,Move.Pass);spikeAt=Marker(strike,Move.Spike);}
        static double Marker(AnimationClip clip,Move move){
            var e=clip.events;
            if(e.Length!=1||e[0].functionName!=nameof(Athlete.Impact)||e[0].intParameter!=(int)move||
               Mathf.Abs(e[0].time-Court.Lead(move))>1e-6f)throw new InvalidOperationException("Invalid marker "+clip.name);
            return e[0].time;
        }
    }
    static Clips library;
    readonly Athlete player;
    readonly PoseLayer pose;
    readonly PassPlatform platform;
    readonly GroundLeg left,right;
    readonly Transform hips,lf,rf,strikeKnuckle;
    Move cue;
    float lead;
    bool committed,first,fired;
    double elapsed;
    float weight,fade;
    Vector3 adjustment,contact;
    VolleyBall ball;
    public Move Sequence {get;private set;}
    public float TimeInSequence {get;private set;}
    // The base reach test is deliberately generous for the legacy clips. For a
    // calibrated pose, only accept a hit on its marker tick, within 8 mm of target.
    public bool ContactReady {get;private set;}
    public bool Active=>Sequence!=Move.None;
    public bool NeedsBase=>!Active||weight<1;
    public bool FacingCourt=>Active&&(TimeInSequence<(Sequence==Move.Pass?.89f:2.50f));
    public int Dispatches {get;private set;}
    public float LastMarkerSeconds {get;private set;}
    public Vector3 LastBall {get;private set;}
    public Vector3 LastTarget {get;private set;}
#if UNITY_EDITOR
    public long IkTicks {get;private set;}
    public long DispatchTicks {get;private set;}
    public long PoseTicks {get;private set;}
    public int Samples {get;private set;}
#endif
    public RallyMotion(Athlete p){
        library??=new Clips(p);player=p;
        pose=new PoseLayer(p);platform=new PassPlatform(p);
        hips=p.rig.GetBoneTransform(H.Hips);lf=p.rig.GetBoneTransform(H.LeftFoot);rf=p.rig.GetBoneTransform(H.RightFoot);
        strikeKnuckle=p.rig.GetBoneTransform(H.RightMiddleProximal);
        left=new GroundLeg(p,false);right=new GroundLeg(p,true);
    }
    public void Reset(){
        pose.Restore();Sequence=cue=Move.None;weight=fade=0;elapsed=0;ball=null;
        ContactReady=first=fired=committed=false;adjustment=Vector3.zero;left.Release();right.Release();
    }
    public void Prepare(VolleyBall current,Move planned,float eta){
        ball=current;cue=planned;lead=eta;
    }
    void Enter(Move move){
        if(Sequence!=move){
            weight=0;left.Release();right.Release();adjustment=Vector3.zero;
        }
        Sequence=move;fade=0;
    }
    void Release(){
        if(!Active)return;
        pose.SaveExit();fade=1;Sequence=Move.None;committed=false;weight=0;
        left.Release();right.Release();
    }
    public void Start(Move move){
        if(!Owns(move)){
            if(move!=Move.Jump&&move!=Move.Landing)Release();
            return;
        }
        Enter(move);committed=first=true;elapsed=0;fired=false;adjustment=Vector3.zero;
    }
    public void BeginStep(float dt){
        ContactReady=false;
        if(committed){
            if(first)first=false;else elapsed+=dt;
            TimeInSequence=(float)elapsed+(Sequence==Move.Pass?Ready:AttackTrack.Start);
            if(elapsed>=(Sequence==Move.Pass?PassEnd:AttackTrack.Duration-AttackTrack.Start))Release();
        }else if(Owns(cue)&&lead>=0&&lead<=(cue==Move.Pass?.50f:library.approach.length+AttackTrack.JumpLead)
                 &&(player.action==Move.None||player.action==Move.Jump||player.action==Move.Landing)){
            Enter(cue);
            TimeInSequence=cue==Move.Pass?Mathf.Clamp(.50f-lead,0,Ready):Mathf.Min(AttackTrack.Start,AttackTrack.Hit-lead);
        }else Release();
        cue=Move.None;
        if(Active){
            bool pass=Sequence==Move.Pass;
            float t=TimeInSequence;
            // Keep fast locomotion responsive through preparation and recovery.
            float movement=Mathf.InverseLerp(.4f,3.4f,player.velocity.magnitude);
            float exit=pass?S(1.32f,1.60f,t):S(2.90f,3.20f,t);
            float reclaim=movement*(pass?S(.61f,.89f,t):S(2.36f,2.58f,t));
            float desired=1-Mathf.Max(exit,reclaim);
            if(!committed&&pass)desired*=1-.86f*movement;
            weight=Mathf.MoveTowards(weight,desired,dt*9);
        }
        if(NeedsBase)pose.Restore();
    }
    static float S(float start,float end,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

    // Predict the center only through the short action lead. Limit any displacement
    // so a remote set cannot pull a player across court or automatically become a hit.
    void Align(bool pass,Vector3 center){
        if(!committed)return;
        double marker=pass?library.passAt:library.spikeAt;
        float relative=(float)(elapsed-marker);
        if(!fired){
            if(elapsed==0){
                contact=center;
                if(ball){
                    Vector3 v=ball.Speed,spin=ball.body.angularVelocity;
                    for(double s=0;s+1e-7<marker;s+=Court.Step)VolleyBall.Integrate(ref contact,ref v,spin,Court.Step);
                }
            }
            if(relative>=-1e-6f)contact=center;
            float remain=Mathf.Max(0,-relative);
            var predicted=player.Pos+player.velocity*remain;
            if(!pass)predicted.y=Mathf.Max(0,player.Pos.y+player.vertical*remain-5.4f*remain*(remain+Court.Step));
            var nominal=pass?new Vector3(0,PassHeight,PassDepth):new Vector3(SpikeSide,SpikeHeight-.80028f,SpikeDepth);
            Vector3 predictedContact=predicted+player.transform.rotation*nominal;
            if(!pass){
                var measured=StrikeBallCenter()+predicted-player.Pos;
                predictedContact=Vector3.Lerp(predictedContact,measured,S(-.075f,0,relative));
            }
            Vector3 delta=contact-predictedContact;
            delta.y=Mathf.Clamp(delta.y,pass?-.08f:-.115f,pass?.075f:.115f);
            adjustment=Vector3.ClampMagnitude(delta,pass?.245f:.255f);
            LastTarget=predictedContact+adjustment;
        }
        float amount=S(pass?0:-.005f,.16f,(float)elapsed)*(1-S(.015f,pass?.28f:.29f,relative));
        hips.position+=adjustment*amount;
    }
    // Centre of a ball touching the front of the hitting hand at the marker.
    Vector3 StrikeBallCenter()=>strikeKnuckle.position+player.transform.forward*(Court.Radius+.024f);

    public void Apply(float dt,Vector3 center){
        if(!Active){
            if(fade>0){fade=Mathf.Max(0,fade-dt*9);pose.Exit(S(0,1,fade));}
            return;
        }
#if UNITY_EDITOR
        long start=Watch.GetTimestamp();
#endif
        float t=TimeInSequence;bool pass=Sequence==Move.Pass;
        var c=library;
        if(pass){
            var clip=t<Ready?c.ready:t<Ready+Finish?c.pass:c.recovery;
            float local=t<Ready?t/Ready*clip.length:t<Ready+Finish?t-Ready:(t-Ready-Finish)/(PassEnd-Finish)*clip.length;
            pose.Sample(clip,local,weight<1,center);
            hips.position+=Vector3.up*.0017f;
        }else{
            var clip=t<AttackTrack.Start?c.approach:t<AttackTrack.End?c.strike:c.landing;
            float local=AttackTrack.SampleTime(t);
            // Run Approach at its authored speed, ending on the physical takeoff.
            if(t<AttackTrack.Start)local=Mathf.Clamp(clip.length+t-AttackTrack.Lift,0,clip.length);
            else if(t>=AttackTrack.End)local=local/(AttackTrack.Duration-AttackTrack.End)*clip.length;
            pose.Sample(clip,local,weight<1,center);
            if(t>AttackTrack.Lift&&t<AttackTrack.Start){
                pose.SaveExit();
                player.SamplePose(c.strike,0,center);
                pose.Exit(1-S(AttackTrack.Lift,AttackTrack.Start,t));
            }
            var flightHips=player.Pos+player.transform.rotation*AttackTrack.Offset(t);
            hips.position=Vector3.Lerp(hips.position,flightHips,S(AttackTrack.Lift,AttackTrack.Start,t));
        }
#if UNITY_EDITOR
        long ik=Watch.GetTimestamp();
#endif
        var l=lf.position;var r=rf.position;
        if(pass)platform.Apply(t-Ready);
        Align(pass,center);
        left.Solve(player,pass,t,l);right.Solve(player,pass,t,r);
#if UNITY_EDITOR
        IkTicks+=Watch.GetTimestamp()-ik;
#endif
        pose.Blend(S(0,1,weight));
#if UNITY_EDITOR
        long before=Watch.GetTimestamp();
#endif
        // Evaluate the post-IK pose first. Never quantize the marker to a clip frame.
        if(committed&&!fired&&elapsed+1e-7>=(pass?c.passAt:c.spikeAt)&&player.action==Sequence){
            fired=true;Dispatches++;LastMarkerSeconds=(float)elapsed;LastBall=center;
            if(!pass)LastTarget=StrikeBallCenter();
            ContactReady=(LastTarget-center).sqrMagnitude<=.008f*.008f;
            player.Impact((int)Sequence);
        }
#if UNITY_EDITOR
        DispatchTicks+=Watch.GetTimestamp()-before;PoseTicks+=Watch.GetTimestamp()-start;Samples++;
#endif
    }
}
}
