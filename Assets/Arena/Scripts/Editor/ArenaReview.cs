using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;
using System.IO;
using System;
using Littoral;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;
namespace Championship.Editor {
[InitializeOnLoad]
public static class ArenaReview {
    const string Key="Championship.PlayReview",Dir="Docs/ArenaViews/";
    static ArenaReview(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Check;}
    public static void Rebuild(){ArenaBuilder.Build();Run();}
    public static void Run(){
        if(!Application.isBatchMode)throw new Exception("Run the verification in batch mode only");
        EditorSceneManager.OpenScene(ArenaBuilder.ScenePath);
        SessionState.SetBool(Key,true);EditorApplication.update-=Check;EditorApplication.update+=Check;
        EditorApplication.EnterPlaymode();
    }
    static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Check(){
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        var m=Object.FindAnyObjectByType<Match>();
        if(!m||m.score==null)return;
        SessionState.EraseBool(Key);EditorApplication.update-=Check;
        try {
            Directory.CreateDirectory(Dir);
            using(var log=new StreamWriter(Dir+"Measurements.txt")){
                void Note(string line){log.WriteLine(line);log.Flush();Debug.Log("ARENA QA "+line);}
                var all=m.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
                var renderers=all.Select(t=>t.GetComponent<Renderer>()).Where(r=>r!=null).ToArray();
                var bad=renderers.Where(r=>r.sharedMaterials.Any(mat=>!mat||!mat.shader||!mat.shader.isSupported)).ToArray();
                var missing=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                Note($"Unity {Application.unityVersion} / {SystemInfo.graphicsDeviceName} / {QualitySettings.names[QualitySettings.GetQualityLevel()]} / {GraphicsSettings.currentRenderPipeline}");
                Note($"Transforms {all.Length}, renderers {renderers.Length}, invalid materials {bad.Length}, missing behaviours {missing}, lights {all.Count(t=>t.GetComponent<Light>())}");
                Require(missing==0 && bad.Length==0,"Renderer or script check");
                var net=m.indoorNet;var col=net.assembly.GetComponentInChildren<BoxCollider>();
                foreach(var div in new[]{CompetitionNet.Division.Women,CompetitionNet.Division.Men}){
                    net.division=div;net.Apply();Physics.SyncTransforms();
                    Note($"{div} net {col.bounds.size.x} x {col.bounds.size.y}, tape {col.bounds.max.y:F3}, match {m.TapeHeight:F3}");
                    Require(Mathf.Abs(col.bounds.max.y-m.TapeHeight)<.001f,"Tape");
                }
                var crown=GameObject.Find("Suspension and bezels").GetComponent<Renderer>();
                Note("Crown underside "+crown.bounds.min.y.ToString("F3")+" m");Require(crown.bounds.min.y>=12.5f,"Overhead clearance");
                var obstacle=Physics.OverlapBox(new V(0,6.26f,0),new V(9.5f,6.24f,15.5f)).Select(c=>c.name).ToArray();
                Note("Free footprint collider inventory "+string.Join(", ",obstacle));
                Require(obstacle.All(s=>s=="Padded post"||s=="Ball"||s=="Net"),"Unexpected collider");
                var surface=GameObject.Find("Regulation finish").GetComponent<MeshFilter>().sharedMesh;
                var v=surface.vertices;var area=new Bounds(v[4],V.zero);for(int i=5;i<8;i++)area.Encapsulate(v[i]);
                Note("Orange field "+area.size.ToString("F3")+"  |  deck "+surface.bounds.size.ToString("F3"));
                Require(area.size.x==9 && area.size.z==18 && m.InBounds(new V(4.5f,0,9)) && !m.InBounds(new V(4.51f,0,0)) && !m.InBounds(new V(0,0,9.01f)),"Boundaries");
                foreach(var p in m.players){
                    var rig=p.rig.GetComponentInChildren<SkinnedMeshRenderer>();
                    Note($"{p.name} root {p.transform.lossyScale}, bones {rig.bones.Length}, bounds height {rig.bounds.size.y:F3}");
                    Require(p.transform.lossyScale==V.one && rig.bones.All(t=>t) && rig.bones.Length==65,"Rig");
                }
                Note("Ball "+m.ball.GetComponent<SphereCollider>().bounds.size.ToString("F3")+" mass "+m.ball.body.mass);
                var allProps=all.Where(t=>t.name.StartsWith("Studio ")).GroupBy(t=>t.name).Select(group=>group.Key+" "+group.Count());
                Note("Installed "+string.Join(", ",allProps));
                var panel=Object.FindAnyObjectByType<ArenaScore>();Require(panel.match==m && panel.displays.Length==4 && panel.digits.Length==16,"Score wiring");
                m.testing=true;Physics.simulationMode=SimulationMode.Script;
                UnityEngine.Random.InitState(701);m.rules=1;m.Begin(true);
                void Tick(){m.Tick(Court.Step);Physics.SyncTransforms();Physics.Simulate(Court.Step);}
                int steps=0;var timer=System.Diagnostics.Stopwatch.StartNew();
                while(steps<120000 && m.phase!=Phase.Finished){Tick();steps++;if(steps%25==0)panel.LateUpdate();}
                timer.Stop();Note($"Seed 701 {m.phase} after {steps} ticks, wall {timer.Elapsed.TotalSeconds:F3}s, points {string.Join("-",m.score.total)}, contacts {m.contacts}, longest {m.maxRally}, crossings {m.crossings}, landings {m.ball.sandHits}, net hits {m.ball.netHits}, actions {string.Join(",",m.actions)}");
                bool completed=m.phase==Phase.Finished&&m.ball.sandHits>0&&m.crossings>=3&&m.maxRally>=4;
                m.Begin(false);Require(m.Human(m.control)&&m.phase==Phase.Service&&m.score.total.Sum()==0,"Human restart");
                Note("Human restart passed. Service z "+m.players[m.score.Server].Pos.z);
                m.Begin(true);
                var surfaceFX=m.GetComponent<SurfaceContact>();
                int warm=0;
                while(warm++<5000 && !(m.score.total.Sum()>=3 && m.phase==Phase.Rally && m.lastMove==Move.Set && m.ball.Position.y>2.65f))Tick();
                panel.LateUpdate();surfaceFX.LateUpdate();
                var block=new MaterialPropertyBlock();
                for(int i=0;i<16;i++){
                    panel.digits[i].GetPropertyBlock(block);
                    int points=m.score.points[i%4<2?0:1];
                    int value=i%2==0?points/10:points%10;
                    Require(Mathf.Abs(block.GetVector("_BaseMap_ST").z-.1f*value)<.001f,"Digit "+i);
                }
                Note("Score UVs on all faces "+string.Join("-",m.score.points)+" phase "+m.phase+" after "+warm+" ticks");
                var cam=m.view.lens;cam.enabled=false;var previous=RenderTexture.active;
                var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
                var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                cam.targetTexture=rt;cam.aspect=16f/9;cam.allowMSAA=true;
                void Snap(string id,V eye,V target,float fov){
                    cam.transform.position=eye;cam.transform.LookAt(target);cam.fieldOfView=fov;
                    cam.Render();cam.Render();RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);tex.Apply();
                    File.WriteAllBytes(Dir+id+".png",tex.EncodeToPNG());RenderTexture.active=previous;Note("Capture "+id);
                }
                Snap("01-Court",new V(.01f,1.67f,-17.3f),new V(0,8.19f,0),71);
                Snap("02-Corner",new V(-15.8f,9.25f,-20.4f),new V(0,6.84f,0),62);
                Snap("03-Overview",new V(8.85f,16.8f,-37.5f),new V(0,7.82f,0),65);
                Snap("04-Roof",new V(0,3.5f,-5.1f),new V(0,25,1.7f),89);
                Snap("05-Seating",new V(17.4f,6.34f,-10.15f),new V(24.45f,6.12f,2.42f),56);
                Snap("06-Endline",new V(0,6.2f,-24f),new V(0,7f,0),62);
                Snap("07-Technical",new V(-7.7f,1.43f,-1.2f),new V(-10.3f,.93f,-3.88f),56);
                m.view.Snap();Snap("08-Gameplay",cam.transform.position,cam.transform.position+cam.transform.forward,cam.fieldOfView);
                cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);
                rt=RenderTexture.GetTemporary(1280,720,24);cam.targetTexture=rt;var read=new Texture2D(1,1,TextureFormat.RGB24,false);
                m.Begin(true);m.view.Snap();double[] ms=new double[60];
                for(int i=-8;i<60;i++){
                    timer.Restart();Tick();Tick();m.view.LateUpdate();panel.LateUpdate();surfaceFX.LateUpdate();cam.Render();
                    RenderTexture.active=rt;read.ReadPixels(new Rect(640,360,1,1),0,0,false);RenderTexture.active=previous;
                    timer.Stop();if(i>=0)ms[i]=timer.Elapsed.TotalMilliseconds;
                }
                Array.Sort(ms);Note($"1280x720, 60 forced GPU readbacks, 2 ticks/frame, no GUI. Mean {ms.Average():F2} ms, median {ms[30]:F2} ms, p95 {ms[56]:F2} ms, {1000/ms.Average():F1} fps equivalent.");
                cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(read);
                Require(completed,"Rally acceptance");Note("PASS");
            }
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
}
