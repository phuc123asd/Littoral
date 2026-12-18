using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
namespace Littoral.Editor {
public static partial class Bake {
    const string Base="Assets/Littoral/";
    static T Get<T>(string path) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(Base+path);
    public static void Rig(){
        var imp=(ModelImporter)AssetImporter.GetAtPath(Base+"Characters/Athlete.fbx");
        imp.animationType=ModelImporterAnimationType.Human;
        imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        imp.globalScale=1.89f;
        imp.importAnimation=false;
        imp.materialImportMode=ModelImporterMaterialImportMode.None;
        imp.SaveAndReimport();
        var normal=(TextureImporter)AssetImporter.GetAtPath(Base+"Characters/Fabric.png");
        normal.textureType=TextureImporterType.NormalMap;
        normal.SaveAndReimport();
        var go=UnityEngine.Object.Instantiate(Get<GameObject>("Characters/Athlete.fbx"));
        var a=go.GetComponent<Animator>();
        Debug.Log("LITTORAL Avatar "+a.avatar+" human "+a.isHuman+" valid "+a.avatar.isValid+" "+go.GetComponentInChildren<SkinnedMeshRenderer>().bounds);
        if(!a.isHuman || !a.avatar.isValid) throw new Exception("Humanoid mapping required");
        foreach(var id in new[]{HumanBodyBones.Hips,HumanBodyBones.Head,HumanBodyBones.LeftHand,HumanBodyBones.RightHand,HumanBodyBones.LeftToes,HumanBodyBones.LeftFoot}) Debug.Log("LITTORAL "+id+" "+a.GetBoneTransform(id).position);
        UnityEngine.Object.DestroyImmediate(go);
    }
}}
