using System;
using System.Collections.Generic;
using UnityEngine;
using H=UnityEngine.HumanBodyBones;

namespace Littoral {
// Blend the shared Athlete-field clips on the original production skeleton.
internal sealed class PoseLayer {
    readonly Transform[] body;
    readonly Athlete athlete;
    readonly Quaternion[] neutral, basePose, outgoing;
    readonly Transform hips;
    readonly Vector3 bindHips;
    Vector3 baseHips, outgoingHips;
    bool applied;
    public PoseLayer(Athlete player){
        athlete=player;
        var nodes=player.rig.GetComponentsInChildren<Transform>(true);
        var targets=new List<Transform>();
        foreach(var t in nodes)if(t.name.StartsWith("mixamorig:",StringComparison.Ordinal))targets.Add(t);
        if(targets.Count!=65)throw new InvalidOperationException("Littoral needs the original 65-bone athlete.");
        body=targets.ToArray();
        hips=player.rig.GetBoneTransform(H.Hips);bindHips=hips.localPosition;
        neutral=new Quaternion[body.Length];basePose=new Quaternion[body.Length];outgoing=new Quaternion[body.Length];
        for(int i=0;i<body.Length;i++)neutral[i]=body[i].localRotation;
    }
    public void Restore(){
        if(!applied)return;
        for(int i=0;i<body.Length;i++)body[i].localRotation=neutral[i];
        hips.localPosition=bindHips;applied=false;
    }
    public void Sample(AnimationClip clip,float t,bool blending,Vector3 target){
        if(blending){baseHips=hips.localPosition;for(int i=0;i<body.Length;i++)basePose[i]=body[i].localRotation;}
        athlete.SamplePose(clip,t,target);
        applied=true;
    }
    public void Blend(float weight){
        if(weight>=1)return;
        hips.localPosition=Vector3.Lerp(baseHips,hips.localPosition,weight);
        for(int i=0;i<body.Length;i++)body[i].localRotation=Quaternion.Slerp(basePose[i],body[i].localRotation,weight);
    }
    public void SaveExit(){
        outgoingHips=hips.localPosition;
        for(int i=0;i<body.Length;i++)outgoing[i]=body[i].localRotation;
    }
    public void Exit(float weight){
        hips.localPosition=Vector3.Lerp(hips.localPosition,outgoingHips,weight);
        for(int i=0;i<body.Length;i++)body[i].localRotation=Quaternion.Slerp(body[i].localRotation,outgoing[i],weight);
        applied=true;
    }
}

// Foot contacts are maintained in world space, with a reach limit so new movement
// input can release a plant. Never set an airborne foot to a world-space anchor.
internal sealed class GroundLeg {
    readonly Transform thigh,knee,ankle,toe;
    readonly float sole,side;
    Vector3 anchor;
    Quaternion footRotation,toeRotation;
    bool pinned;
    public GroundLeg(Athlete p,bool right){
        Transform Bone(H id)=>p.rig.GetBoneTransform(id);
        thigh=Bone(right?H.RightUpperLeg:H.LeftUpperLeg);
        knee=Bone(right?H.RightLowerLeg:H.LeftLowerLeg);
        ankle=Bone(right?H.RightFoot:H.LeftFoot);
        toe=Bone(right?H.RightToes:H.LeftToes);
        sole=ankle.position.y-p.Pos.y+.00035f;side=right?1:-1;
    }
    public void Release()=>pinned=false;
    public void Solve(Athlete p,bool pass,float t,Vector3 originalAnkle){
        // Actual touchdown can precede the clip by two 100 Hz steps.
        // The separate Grounded test below guards every support window.
        bool support=pass || (side>0
            ? t<=.16f || (t>=.44f && t<=.66f) || (t>=1.058f && t<=1.40f) || (t>=2.12f && t<=2.50f) || t>=2.835f
            : t<=.402f || (t>=.70f && t<=.86f) || (t>=1.18f && t<=1.40f) || (t>=2.12f && t<=2.80f) || t>=3.124f);
        float forward=Vector3.Dot(p.velocity,p.Front);
        float plant=side>0?1.058f:1.18f;
        bool brakeStep=!pass&&forward<0&&t>=plant-.09f&&t<=AttackTrack.Lift;
        if(!p.Grounded||(!support&&!brakeStep)){Release();return;}
        // Do not re-seed a planted foot during the final stride or absorption.
        // Reacquire only in moving preparation or recovery, outside firm support.
        bool canStep=pass?t<.34f||t>.65f:t<1.05f||t>2.81f;
        if(!pinned || (canStep&&Court.Flat(originalAnkle-anchor).sqrMagnitude>.23f*.23f)){
            // The landing foot is slightly rolled relative to the bind sole.
            anchor=originalAnkle;anchor.y=sole+(!pass&&t>=2.12f&&t<=2.5f?.00065f:0);
            // A late set may catch the athlete backpedalling. Place the final
            // step around the braking position instead of a full stride ahead.
            if(brakeStep){
                float brake=Mathf.Max(-.32f,forward*(AttackTrack.Lift-t)*.46f);
                var step=p.Pos+p.transform.right*(side*.181f)+p.Front*(brake+(side>0?-.041f:.097f));
                step.y=sole;
                anchor=Vector3.Lerp(originalAnkle,step,Mathf.SmoothStep(0,1,Mathf.InverseLerp(plant-.09f,plant,t)));
            }
            footRotation=ankle.rotation;toeRotation=toe.rotation;pinned=support;
        }
        Vector3 target=anchor;
        if(!pass&&side<0&&t>=2.5f&&t<=2.8f){
            // Fade a stationary recovery back to the authored position as the
            // other foot takes weight. Keep the absorption interval planted.
            float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.53f,2.8f,t));
            target=Vector3.Lerp(anchor,originalAnkle,blend);
            target.y=anchor.y;
        }
        Vector3 d=target-thigh.position;
        float a=(knee.position-thigh.position).magnitude,b=(ankle.position-knee.position).magnitude;
        float length=Mathf.Clamp(d.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0002f);
        Vector3 axis=d.normalized;
        float along=(a*a-b*b+length*length)/(2*length);
        var pole=Vector3.ProjectOnPlane(knee.position-thigh.position,axis);
        if(pole.sqrMagnitude<.0001f)pole=Vector3.ProjectOnPlane(p.transform.forward+p.transform.right*(.28f*side),axis);
        var mid=axis*along+pole.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        thigh.rotation=Quaternion.FromToRotation(knee.position-thigh.position,mid)*thigh.rotation;
        knee.rotation=Quaternion.FromToRotation(ankle.position-knee.position,axis*length-mid)*knee.rotation;
        ankle.rotation=footRotation;toe.rotation=toeRotation;
    }
}
}
