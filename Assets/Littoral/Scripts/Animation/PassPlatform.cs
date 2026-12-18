using UnityEngine;
using H=UnityEngine.HumanBodyBones;

namespace Littoral {
    // Post-pose correction. The caller must sample a fresh pose before every evaluation.
    // The frame is attached to the athlete, so the same constraint works at either end.
    internal sealed class PassPlatform
    {
        readonly Transform root,spine,head;
        readonly Transform leftArm,rightArm,leftElbow,rightElbow,leftWrist,rightWrist,leftMiddle,rightMiddle;
        public PassPlatform(Athlete athlete)
        {
            Transform Bone(H id)=>athlete.rig.GetBoneTransform(id);
            root=athlete.transform;
            spine=Bone(H.Spine); head=Bone(H.Head);
            leftArm=Bone(H.LeftUpperArm); rightArm=Bone(H.RightUpperArm);
            leftElbow=Bone(H.LeftLowerArm); rightElbow=Bone(H.RightLowerArm);
            leftWrist=Bone(H.LeftHand); rightWrist=Bone(H.RightHand);
            leftMiddle=Bone(H.LeftMiddleProximal); rightMiddle=Bone(H.RightMiddleProximal);
        }
        public void Apply(float secondsFromPassStart)
        {
            // Include the preparation and release intervals on either side of the action.
            float t=secondsFromPassStart+.32f;
            float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.17f,.407f,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,.978f,t)));
            if(w<.00001f)return;
            Quaternion basis=root.rotation,inverse=Quaternion.Inverse(basis);
            var right=basis*Vector3.right;
            var ahead=basis*Vector3.forward;
            var up=basis*Vector3.up;
            Vector3 axis=inverse*(rightArm.position-leftArm.position);
            float yaw=Mathf.Atan2(axis.z,axis.x)*Mathf.Rad2Deg;
            var look=head.rotation;
            Vector3 l=leftWrist.position,r=rightWrist.position;
            Quaternion lh=leftWrist.rotation,rh=rightWrist.rotation;
            spine.rotation=Quaternion.AngleAxis(w*yaw,up)*spine.rotation;
            head.rotation=look;
            Vector3 center=(l+r)*.5f;
            center-=right*Vector3.Dot(center-root.position,right);
            float Depth(Transform arm,Transform elbow,Transform wrist,float s)
            {
                float reach=Vector3.Distance(arm.position,elbow.position)+Vector3.Distance(elbow.position,wrist.position)-.0022f;
                var d=inverse*(center+right*(s*.037f)-arm.position);
                return -d.z+Mathf.Sqrt(Mathf.Max(.01f,reach*reach-d.x*d.x-d.y*d.y));
            }
            center+=ahead*Mathf.Min(Depth(leftArm,leftElbow,leftWrist,-1)+.004f,Depth(rightArm,rightElbow,rightWrist,1)-.004f);
            void Solve(Transform arm,Transform elbow,Transform wrist,Transform middle,float s,Vector3 start,Quaternion rotation)
            {
                var dest=Vector3.Lerp(start,center+right*(s*.037f)+ahead*(s*.004f),w);
                var d=dest-arm.position;
                float upper=Vector3.Distance(elbow.position,arm.position);
                float fore=Vector3.Distance(wrist.position,elbow.position);
                float length=Mathf.Clamp(d.magnitude,Mathf.Abs(upper-fore)+.0004f,upper+fore-.0004f);
                float along=(upper*upper-fore*fore+length*length)/(2*length);
                var normal=Vector3.ProjectOnPlane(elbow.position-arm.position,d).normalized;
                var cue=Vector3.ProjectOnPlane(right*(s*.55f)-up,d).normalized;
                var bend=Vector3.Slerp(normal,cue,w).normalized;
                var mid=d.normalized*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,mid)*arm.rotation;
                elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,d-mid)*elbow.rotation;
                var forward=(wrist.position-elbow.position).normalized;
                elbow.rotation=Quaternion.AngleAxis(s*31*w,forward)*elbow.rotation;
                wrist.rotation=rotation;
                var local=inverse*forward;
                var guide=basis*new Vector3(-s*.125f,local.y+.045f,local.z).normalized;
                var align=Quaternion.FromToRotation(middle.position-wrist.position,guide);
                wrist.rotation=Quaternion.Slerp(rotation,Quaternion.AngleAxis(s*56,guide)*align*rotation,w);
            }
            Solve(leftArm,leftElbow,leftWrist,leftMiddle,-1,l,lh);
            Solve(rightArm,rightElbow,rightWrist,rightMiddle,1,r,rh);
        }
    }

}
