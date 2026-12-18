using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;
namespace Littoral.Editor {
public static partial class Bake {
    public const string ScenePath=Base+"Scenes/Littoral.unity";
    static GameObject Instance(string name)=>(GameObject)PrefabUtility.InstantiatePrefab(Get<GameObject>("Prefabs/"+name+".prefab"));
    public static void Scene(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Littoral");var m=root.AddComponent<Match>();
        m.ball=Instance("Ball").GetComponent<VolleyBall>();Instance("Court");
        m.settings=Get<MatchSettings>("Settings/Match.asset");
        m.kits=new[]{"Lagoon","Tide","Ember","Sun"}.Select(n=>Get<Material>("Materials/"+n+".mat")).ToArray();
        m.players=new Athlete[4];
        for(int i=0;i<4;i++){
            var agent=Instance("Athlete").GetComponent<Athlete>();agent.id=i;agent.name="Player "+(i+1);
            agent.transform.SetPositionAndRotation(new Vector3(i%2==0?-1.85f:1.85f,0,i<2?-4.5f:4.5f),Quaternion.Euler(0,i<2?0:180,0));
            agent.rig.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial=m.kits[i];
            m.players[i]=agent;PrefabUtility.RecordPrefabInstancePropertyModifications(agent);PrefabUtility.RecordPrefabInstancePropertyModifications(agent.transform);
        }
        var camera=new GameObject("Broadcast camera",typeof(Camera),typeof(AudioListener),typeof(CameraRig));
        camera.tag="MainCamera";m.view=camera.GetComponent<CameraRig>();m.view.match=m;m.view.lens=camera.GetComponent<Camera>();m.view.lens.nearClipPlane=.09f;
        camera.transform.position=new Vector3(0,5,-14);camera.transform.LookAt(Vector3.up);
        var extra=m.view.lens.GetUniversalAdditionalCameraData();extra.renderPostProcessing=true;extra.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional; light.color=Hex("fff1da");light.intensity=1.78f;
        light.transform.rotation=Quaternion.Euler(44,-36,0);light.shadows=LightShadows.Soft;light.shadowStrength=.78f;RenderSettings.sun=light;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Hex("adcde7");RenderSettings.ambientEquatorColor=Hex("97a6b0");RenderSettings.ambientGroundColor=Hex("ac916d");
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=Hex("bde5ed");RenderSettings.fogStartDistance=22;RenderSettings.fogEndDistance=118;
        var audioSettings=new GameObject("Audio Settings");
        m.sounds=audioSettings.AddComponent<MatchAudio>();m.sounds.source=audioSettings.AddComponent<AudioSource>();
        Dress(m);
        EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
        Debug.Log("LITTORAL saved "+ScenePath);
    }
    static partial void Dress(Match m);
}}
