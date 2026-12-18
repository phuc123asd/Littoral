using System.Collections.Generic;
using UnityEngine;
namespace Littoral.AnimationLab {
public sealed class LabDebugView : MonoBehaviour {
    AnimationLab lab;
    readonly List<LineRenderer> lines=new List<LineRenderer>();
    readonly Queue<Vector3>[] paths=new Queue<Vector3>[6];
    Transform[] tracked;
    Material material;
    int used;
    public void Initialize(AnimationLab owner){
        lab=owner;material=new Material(lab.library.debugMaterial);
        var rig=lab.sampler.athlete.rig;
        tracked=new[]{lab.sampler.athlete.transform,rig.GetBoneTransform(HumanBodyBones.Hips),rig.GetBoneTransform(HumanBodyBones.LeftFoot),rig.GetBoneTransform(HumanBodyBones.RightFoot),rig.GetBoneTransform(HumanBodyBones.LeftHand),rig.GetBoneTransform(HumanBodyBones.RightHand)};
        for(int i=0;i<paths.Length;i++)paths[i]=new Queue<Vector3>();
    }
    LineRenderer Line(Color color,int count){
        if(used==lines.Count){var go=new GameObject("Analysis line");go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=material;l.startWidth=l.endWidth=.008f;l.useWorldSpace=true;lines.Add(l);}
        var line=lines[used++];line.enabled=true;line.positionCount=count;line.startColor=line.endColor=color;return line;
    }
    void Segment(Vector3 a,Vector3 b,Color color){var l=Line(color,2);l.SetPosition(0,a);l.SetPosition(1,b);}
    void Cross(Vector3 p,Color color,float size=.035f){Segment(p-Vector3.right*size,p+Vector3.right*size,color);Segment(p-Vector3.forward*size,p+Vector3.forward*size,color);Segment(p-Vector3.up*size,p+Vector3.up*size,color);}
    void LateUpdate(){
        if(lab==null||lab.sampler==null)return;used=0;
        var bones=lab.sampler.bones;
        foreach(var bone in bones){
            if(lab.skeleton&&bone.parent&&bone.parent.name.StartsWith("mixamorig:"))Segment(bone.position,bone.parent.position,Color.cyan);
            if(lab.joints)Cross(bone.position,Color.white,.015f);
            if(lab.rotations){Segment(bone.position,bone.position+bone.right*.09f,Color.red);Segment(bone.position,bone.position+bone.up*.09f,Color.green);Segment(bone.position,bone.position+bone.forward*.09f,Color.blue);}
        }
        for(int i=0;i<paths.Length;i++){
            if(lab.playing){if(paths[i].Count>0&&Vector3.Distance(paths[i].Peek(),tracked[i].position)>10)paths[i].Clear();paths[i].Enqueue(tracked[i].position);while(paths[i].Count>120)paths[i].Dequeue();}
            bool show=i==0?lab.rootTrajectory:i==1?lab.pelvisTrajectory:lab.trajectories;
            if(show&&paths[i].Count>1){var l=Line(i==0?Color.yellow:i==1?Color.magenta:Color.cyan,paths[i].Count);int n=0;foreach(var p in paths[i])l.SetPosition(n++,p);}
        }
        for(int i=2;i<=3;i++){
            float sole=tracked[i].position.y-.081f;
            if(lab.contacts&&sole<.03f)Cross(new Vector3(tracked[i].position.x,0,tracked[i].position.z),Color.green,.09f);
            if(lab.penetration&&sole<-.015f)Segment(tracked[i].position,new Vector3(tracked[i].position.x,0,tracked[i].position.z),Color.red);
        }
        if(lab.centerOfMass){
            // Segment-mass approximation, not a force-plate or mesh-volume measurement.
            var rig=lab.sampler.athlete.rig;
            Vector3 p=tracked[1].position*.5f+rig.GetBoneTransform(HumanBodyBones.Chest).position*.25f+rig.GetBoneTransform(HumanBodyBones.Head).position*.08f;
            p+=(rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position+rig.GetBoneTransform(HumanBodyBones.RightUpperLeg).position)*.055f;
            p+=(tracked[4].position+tracked[5].position)*.03f;
            Cross(p,Color.yellow,.08f);Segment(p,new Vector3(p.x,0,p.z),Color.yellow);
        }
        // Raw clip sampling has no live IK solver/targets. UI states this rather than inventing targets.
        for(int i=used;i<lines.Count;i++)lines[i].enabled=false;
    }
    void OnDestroy(){if(material)Destroy(material);}
}
}
