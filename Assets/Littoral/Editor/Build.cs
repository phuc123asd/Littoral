using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;
namespace Littoral.Editor {
public static partial class Bake {
    [MenuItem("Littoral/Open match scene")]
    static void Open(){
        if(UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
    }
    [MenuItem("Littoral/Build Windows x64")]
    public static void Windows()=>Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Littoral.exe");
    public static void Mac()=>Build(BuildTarget.StandaloneOSX,"Builds/Mac/Littoral.app");
    public static void Preview(){Foundation();Mac();}
    static void Build(BuildTarget target,string file){
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))throw new Exception("Install matching standalone support for "+target);
        var oldName=PlayerSettings.productName;var oldMode=PlayerSettings.fullScreenMode;
        try{
            SessionState.SetBool("Littoral.Standalone",true);
            PlayerSettings.productName="Littoral";PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},target=target,locationPathName=file,options=BuildOptions.None});
            Debug.Log("LITTORAL "+target+" "+report.summary.result+" bytes "+report.summary.totalSize+" errors "+report.summary.totalErrors);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
        }finally{SessionState.SetBool("Littoral.Standalone",false);PlayerSettings.productName=oldName;PlayerSettings.fullScreenMode=oldMode;}
    }
}}
