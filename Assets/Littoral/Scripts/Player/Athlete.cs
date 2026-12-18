using UnityEngine;
using System;
using System.Collections.Generic;
using H=UnityEngine.HumanBodyBones;
namespace Littoral {
public class Athlete:MonoBehaviour {
    public Animator rig, motion;
    public RallyMotion Form {get;private set;}
    public int id;
    public int Team=>id/2;
    public int end;
    public Role role;
    public Vector3 velocity,goal;
    public Vector3 Pos=>transform.position;
    public bool Grounded=>Pos.y<=.001f && vertical<=0;
    public Move action;
    public float age,vertical;
    public bool striking=>action>=Move.Pass && action<=Move.Serve;
    public bool CanPlay=>!striking && action!=Move.Recovery;
    public bool Window=>window>0;
    public int events;
    public Vector3 Front=>new Vector3(0,0,-end);
    [HideInInspector] public Vector3 lean,gaze,lArm,rArm,lElbow,rElbow,lThigh,rThigh,lKnee,rKnee,lFoot,rFoot;
    [HideInInspector] public float height,focus;
    public const float MetersPerFocus=.012f;
    float window;
    Transform hips,spine,neck,head,lf,rf,lt,rt,lh,rh;
    Vector3 origin;
    struct Link {
        public Transform a,b;public Quaternion rotation;public Vector3 axis;
        public Link(Transform root,Transform parent,Transform child){
            a=parent;b=child;rotation=Quaternion.Inverse(root.rotation)*a.rotation;
            axis=root.InverseTransformDirection((b.position-a.position).normalized);
        }
        public void Point(Quaternion frame,Vector3 dir){
            if(dir.sqrMagnitude>.001f)a.rotation=frame*Quaternion.FromToRotation(axis,dir.normalized)*rotation;
        }
    }
    Link torso,la,ra,le,re,ll,rl,lk,rk,ls,rs;
    Transform Bone(H b)=>rig.GetBoneTransform(b);
    Link Limb(H x,H y)=>new Link(transform,Bone(x),Bone(y));
    Quaternion neutralHead,neutralNeck;
    public void Bind(){
        rig.enabled=false;motion.enabled=false;
        hips=Bone(H.Hips);spine=Bone(H.Spine);neck=Bone(H.Neck);head=Bone(H.Head);
        origin=hips.localPosition;neutralHead=Quaternion.Inverse(transform.rotation)*head.rotation;neutralNeck=Quaternion.Inverse(transform.rotation)*neck.rotation;
        lf=Bone(H.LeftFoot);rf=Bone(H.RightFoot);lt=Bone(H.LeftToes);rt=Bone(H.RightToes);
        lh=Bone(H.LeftHand);rh=Bone(H.RightHand);
        torso=Limb(H.Spine,H.Neck);
        la=Limb(H.LeftUpperArm,H.LeftLowerArm);ra=Limb(H.RightUpperArm,H.RightLowerArm);
        le=Limb(H.LeftLowerArm,H.LeftHand);re=Limb(H.RightLowerArm,H.RightHand);
        ll=Limb(H.LeftUpperLeg,H.LeftLowerLeg);rl=Limb(H.RightUpperLeg,H.RightLowerLeg);
        lk=Limb(H.LeftLowerLeg,H.LeftFoot);rk=Limb(H.RightLowerLeg,H.RightFoot);
        ls=Limb(H.LeftFoot,H.LeftToes);rs=Limb(H.RightFoot,H.RightToes);
        Form??=new RallyMotion(this);
        motion.cullingMode=AnimatorCullingMode.AlwaysAnimate;motion.Rebind();motion.Update(0);
    }
    public void Place(Vector3 p,int side){
        RestoreLocomotionPose();
        Form.Reset();
        end=side;transform.SetPositionAndRotation(p,Quaternion.LookRotation(Front));
        velocity=Vector3.zero;vertical=window=age=0;goal=p;action=Move.None;
        motion.Play("Locomotion",0,0);motion.SetFloat("Side",0);motion.SetFloat("Pace",0);motion.SetFloat("Rest",0);motion.Update(.01f);Pose(p+Vector3.up*2);
    }
    public void Play(Move next){
        if(striking || action==Move.Recovery || next==Move.None)return;
        action=next;age=window=0;
        Form.Start(next);
        // Keep the locomotion blend tree alive beneath the new pose. Do not also
        // enter the old state, which has its own Impact event and reach correction.
        if(RallyMotion.Owns(next))motion.CrossFadeInFixedTime("Locomotion",.065f,0,0);
        else motion.CrossFadeInFixedTime(next.ToString(),.065f,0,0);
    }
    public void Jump(float speed){
        if(Grounded && !striking && action!=Move.Recovery){vertical=speed;Play(Move.Jump);}
    }
    // All hit clips call this marker. A miss cannot trigger a hit after the window closes.
    public void Impact(int kind){
        if((int)action==kind){window=action==Move.Block?.175f:.105f;events++;}
    }
    public void Consume()=>window=0;
    public void Step(Vector3 desired,Vector3 target,MatchSettings settings,float dt,bool serving=false){
        RestoreLocomotionPose();
        age+=dt;window-=dt;
        if(action!=Move.None && age>=Court.Length(action)){
            bool recover=action==Move.Dive;
            action=Move.None;window=0;
            if(recover)Play(Move.Recovery);else motion.CrossFadeInFixedTime("Locomotion",.12f);
        }
        Form.BeginStep(dt);
        bool grounded=Grounded;
        if(action==Move.Recovery)desired=Vector3.zero;
        if(action==Move.Dive)desired=transform.forward*Mathf.Max(0,3.7f-age*6);
        float accel=(desired.sqrMagnitude>velocity.sqrMagnitude?settings.acceleration:settings.braking)*(grounded?1:.18f);
        velocity=Vector3.MoveTowards(velocity,desired,accel*dt);
        Vector3 p=Pos+velocity*dt;
        if(!grounded){vertical-=10.8f*dt;p.y+=vertical*dt;
            if(p.y<=0){p.y=vertical=0;if(!striking)Play(Move.Landing);}
        }
        p.x=Mathf.Clamp(p.x,serving?-3.78f:-7,serving?3.78f:7);
        p.z=end*Mathf.Clamp(p.z*end,serving?(settings.indoorService?9.35f:8.35f):.24f,serving?10:11);
        transform.position=p;
        Vector3 face=Front;
        if(!serving && !striking && velocity.sqrMagnitude>17)face=Vector3.Slerp(Front,velocity.normalized,.83f);
        else if(!serving && target.z*end<p.z*end && !striking)face=Vector3.Lerp(Front,Court.Flat(target-p).normalized,.46f);
        if(Form.FacingCourt)face=Front;
        transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(face),dt*(striking?720:405));
        Vector3 stride=transform.InverseTransformDirection(velocity);
        motion.SetFloat("Side",stride.x);motion.SetFloat("Pace",stride.z);
        motion.SetFloat("Rest",serving?1:0);
        motion.SetLayerWeight(1,Mathf.Clamp01(velocity.magnitude/5f));
        motion.Update(dt);
        if(Form.NeedsBase){
            Pose(target);
            if(action==Move.None&&stride.sqrMagnitude>.000001f)ApplyAuthoredLocomotion();
        }
        Form.Apply(dt,target);
    }
    internal void SamplePose(AnimationClip clip,float time,Vector3 target){
        if(TrySampleFullPose(clip,time))return;
        clip.SampleAnimation(gameObject,Mathf.Clamp(time,0,clip.length));
        Pose(target);
    }
    Transform poseSample,poseChannels,poseHips;
    Transform[] poseBones,poseRotations;
    Quaternion[] locomotionBase,locomotionRotations;
    Vector3 locomotionHips;
    bool locomotionApplied;
    readonly List<AnimatorClipInfo> locomotionClips=new List<AnimatorClipInfo>();
    // Keep the serialized channel path used by existing Approach assets.
    public const string FullPoseChannels = "ApproachPose";
    internal bool TrySampleFullPose(AnimationClip clip,float time){
        if(!LoadFullPose(clip,time))return false;
        for(int i=0;i<poseBones.Length;i++)
            poseBones[i].rotation=transform.rotation*poseRotations[i].localRotation;
        hips.position=transform.TransformPoint(poseHips.localPosition);
        return true;
    }
    bool LoadFullPose(AnimationClip clip,float time){
        if(!clip.name.StartsWith("Approach",StringComparison.Ordinal)&&
           !clip.name.StartsWith("Back",StringComparison.Ordinal)&&
           !clip.name.StartsWith("Forward",StringComparison.Ordinal)&&
           !clip.name.StartsWith("Left",StringComparison.Ordinal)&&
           !clip.name.StartsWith("Right",StringComparison.Ordinal))return false;
        if(!poseSample){
            // The motion controller still uses Athlete directions for locomotion.
            // Sample the full pose in a separate hierarchy without a Humanoid Animator.
            poseSample=new GameObject("Full pose sampler").transform;
            poseSample.gameObject.hideFlags=HideFlags.HideAndDontSave;
            poseSample.SetParent(transform,false);
            poseChannels=new GameObject(FullPoseChannels).transform;
            poseChannels.SetParent(poseSample,false);
            poseBones=Array.FindAll(rig.GetComponentsInChildren<Transform>(true),
                bone=>bone.name.StartsWith("mixamorig:",StringComparison.Ordinal));
            poseRotations=new Transform[poseBones.Length];
            for(int i=0;i<poseBones.Length;i++){
                poseRotations[i]=new GameObject(poseBones[i].name).transform;
                poseRotations[i].SetParent(poseChannels,false);
                if(poseBones[i]==hips)poseHips=poseRotations[i];
            }
        }
        poseChannels.localPosition=Vector3.zero;
        clip.SampleAnimation(poseSample.gameObject,Mathf.Clamp(time,0,clip.length));
        return poseChannels.localPosition.x>=.5f;
    }
    void ApplyAuthoredLocomotion(){
        motion.GetCurrentAnimatorClipInfo(0,locomotionClips);
        float phase=Mathf.Repeat(motion.GetCurrentAnimatorStateInfo(0).normalizedTime,1);
        float totalWeight=0;
        Vector3 authoredHips=Vector3.zero;
        foreach(var sample in locomotionClips){
            string name=sample.clip.name;
            if(sample.weight<=0||(name!="Back"&&name!="Forward"&&name!="Left"&&name!="Right")||
               !LoadFullPose(sample.clip,phase*sample.clip.length))continue;
            locomotionBase??=new Quaternion[poseBones.Length];
            locomotionRotations??=new Quaternion[poseBones.Length];
            float blend=sample.weight/(totalWeight+sample.weight);
            for(int i=0;i<poseBones.Length;i++)
                locomotionRotations[i]=totalWeight==0?poseRotations[i].localRotation:
                    Quaternion.Slerp(locomotionRotations[i],poseRotations[i].localRotation,blend);
            authoredHips=Vector3.Lerp(authoredHips,poseHips.localPosition,blend);
            totalWeight+=sample.weight;
        }
        if(totalWeight==0)return;
        // Cache the base pose before changing any ancestor of a blended bone.
        locomotionHips=hips.localPosition;
        Vector3 blendedHips=Vector3.Lerp(hips.position,transform.TransformPoint(authoredHips),totalWeight);
        for(int i=0;i<poseBones.Length;i++){
            locomotionBase[i]=poseBones[i].localRotation;
            locomotionRotations[i]=Quaternion.Slerp(poseBones[i].rotation,transform.rotation*locomotionRotations[i],totalWeight);
        }
        for(int i=0;i<poseBones.Length;i++)poseBones[i].rotation=locomotionRotations[i];
        hips.position=blendedHips;
        locomotionApplied=true;
    }
    void RestoreLocomotionPose(){
        if(!locomotionApplied)return;
        for(int i=0;i<poseBones.Length;i++)poseBones[i].localRotation=locomotionBase[i];
        hips.localPosition=locomotionHips;
        locomotionApplied=false;
    }
    void Pose(Vector3 ball){
        Quaternion q=transform.rotation;
        hips.localPosition=origin;
        torso.Point(q,lean);
        neck.rotation=q*neutralNeck; head.rotation=q*Quaternion.Euler(Mathf.Clamp((1.6f-ball.y)*6,-27,14),Mathf.Clamp(gaze.x*20,-22,22),0)*neutralHead;
        ll.Point(q,lThigh);rl.Point(q,rThigh);lk.Point(q,lKnee);rk.Point(q,rKnee);
        ls.Point(q,lFoot);rs.Point(q,rFoot);
        float floor=Mathf.Min(Mathf.Min(lf.position.y,rf.position.y)-.081f,Mathf.Min(lt.position.y,rt.position.y)-.033f);
        hips.position+=Vector3.up*(Pos.y-floor+focus*MetersPerFocus);
        if(action==Move.Dive)hips.position+=Vector3.down*Mathf.Max(0,hips.position.y-Pos.y-.27f)*Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/Court.Length(action)));
        la.Point(q,lArm);ra.Point(q,rArm);le.Point(q,lElbow);re.Point(q,rElbow);
        if(!striking){
            if(role==Role.Server && (ball-Pos).sqrMagnitude<2.6f){
                Reach(la,le,ball-transform.up*.13f-transform.right*.08f,-transform.forward-transform.up,1);
                Reach(ra,re,ball-transform.up*.07f+transform.right*.13f,-transform.forward-transform.up,1);
            }
            return;
        }
        if(RallyMotion.Owns(action))return;
        float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,.04f,Mathf.Abs(age-Court.Lead(action))));
        if(action==Move.Block && age>.23f && age<.44f)w=1;
        if(w<=0)return;
        bool single=action==Move.Spike||action==Move.Serve;
        bool low=action==Move.Pass||action==Move.Dive;
        Vector3 ahead=transform.forward;
        Vector3 center=ball-(low?Vector3.up*.085f:ahead*.065f+Vector3.up*.09f);
        for(int i=0;i<2;i++){
            if(single&&i==0)continue;
            float width=single?0:low?.05f:action==Move.Block?.16f:.102f;
            Vector3 wrist=center+transform.right*(i==0?-width:width);
            Link upper=i==0?la:ra,lower=i==0?le:re;
            Vector3 hint=(low?-Vector3.up: -ahead)+transform.right*(i==0?-.64f:.64f);
            Reach(upper,lower,wrist,hint,w);
        }
    }
    static void Reach(Link upper,Link lower,Vector3 target,Vector3 hint,float w){
        Transform a=upper.a,b=lower.a,c=lower.b;
        Vector3 d=target-a.position;
        float l=Vector3.Distance(a.position,b.position),r=Vector3.Distance(b.position,c.position);
        float length=Mathf.Clamp(d.magnitude,Mathf.Abs(l-r)+.002f,l+r-.002f);
        float along=(l*l-r*r+length*length)/(2*length);
        Vector3 bend=Vector3.ProjectOnPlane(hint,d).normalized;
        Vector3 elbow=d.normalized*along+bend*Mathf.Sqrt(Mathf.Max(0,l*l-along*along));
        a.rotation=Quaternion.Slerp(a.rotation,Quaternion.FromToRotation(b.position-a.position,elbow)*a.rotation,w);
        b.rotation=Quaternion.Slerp(b.rotation,Quaternion.FromToRotation(c.position-b.position,target-b.position)*b.rotation,w);
    }
    public Vector3 ContactPoint(Vector3 ball){
        if(action==Move.Spike||action==Move.Serve)return rh.position+(rh.position-re.a.position).normalized*.095f;
        if(action==Move.Block)return (ball-lh.position).sqrMagnitude<(ball-rh.position).sqrMagnitude?lh.position:rh.position;
        if(action==Move.Pass||action==Move.Dive)return Vector3.Lerp((lh.position+rh.position)/2,(le.a.position+re.a.position)/2,.19f);
        return (lh.position+rh.position)/2;
    }
}
}
