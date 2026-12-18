using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEngine.Profiling;
using Clock=System.Diagnostics.Stopwatch;
using Process=System.Diagnostics.Process;
using Object=UnityEngine.Object;

namespace Littoral.Editor {
[InitializeOnLoad]
public static class MatchBenchmark {
    const string Key="Littoral.Benchmark";
    static MatchBenchmark(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Run;}
    public static void Start(){
        EditorSceneManager.OpenScene("Assets/Littoral/Scenes/Littoral.unity");
        SessionState.SetBool(Key,true);EditorApplication.update-=Run;EditorApplication.update+=Run;
        EditorApplication.EnterPlaymode();
    }
    public static string Report(){
        var args=Environment.GetCommandLineArgs();
        var result=args[Array.IndexOf(args,"-report")+1];
        Directory.CreateDirectory(result);
        return result;
    }
    static void Run(){
        if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        var match=Object.FindAnyObjectByType<Match>();
        if(!match||match.score==null)return;
        SessionState.EraseBool(Key);EditorApplication.update-=Run;
        try{
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            match.testing=true;Physics.simulationMode=SimulationMode.Script;
            var report=Report();
            using(var log=new StreamWriter(Path.Combine(report,"Benchmark.txt"),false)){
                void Record(string line){log.WriteLine(line);log.Flush();Debug.Log("DEPLOY "+line);}
                UnityEngine.Random.InitState(701);match.rules=0;match.Begin(true);
                var p=match.players[0];var ball=match.ball;
                double Us(long delta)=>delta*1e6/Clock.Frequency;
                long Alloc()=>GC.GetAllocatedBytesForCurrentThread();
                void Measure(string label,Action<int> call,int count,int warm){
                    var ticks=new long[count];var alloc=new long[count];
                    for(int i=-warm;i<count;i++){
                        var bytes=Alloc();var start=Clock.GetTimestamp();call(i+warm);
                        long elapsed=Clock.GetTimestamp()-start;var mem=Alloc()-bytes;
                        if(i>=0){ticks[i]=elapsed;alloc[i]=mem;}
                    }
                    Array.Sort(ticks);Array.Sort(alloc);
                    Record($"{label} n={count} medianUs={Us(ticks[count/2]):F3} p95Us={Us(ticks[(int)(count*.95)]):F3} meanUs={Us(ticks.Sum())/count:F3} medianBytes={alloc[count/2]} bytesTotal={alloc.Sum()}");
                }
                foreach(var move in new[]{Move.Pass,Move.Spike,Move.None}){
                    var goal=new Vector3(-1,move==Move.Pass?1.1f:2.92f,-3.44f);
                    p.Place(new Vector3(-1,0,-4),-1);
                    Measure(move+"Step",i=>{
                        if(i%65==0&&move!=Move.None)p.Play(move);
                        p.Step(Vector3.zero,goal,match.settings,Court.Step);
                    },1950,130);
                }
                match.Begin(true);
                void Tick(){match.Tick(Court.Step);Physics.SyncTransforms();Physics.Simulate(Court.Step);}
                var process=Process.GetCurrentProcess();
                var t0=process.TotalProcessorTime;var timer=Clock.StartNew();
                Measure("FourPlayersAndPhysics",i=>Tick(),10000,400);
                timer.Stop();double cpu=(process.TotalProcessorTime-t0).TotalSeconds;
                Record($"cpuSeconds={cpu:F3} wallSeconds={timer.Elapsed.TotalSeconds:F3} averageCores={cpu/timer.Elapsed.TotalSeconds:F3} allocatedMB={Profiler.GetTotalAllocatedMemoryLong()/1048576d:F2} managedMB={Profiler.GetMonoUsedSizeLong()/1048576d:F2} workingSetMB={process.WorkingSet64/1048576d:F2} contacts={match.contacts}");
                if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
                    var cam=match.view.lens;var old=RenderTexture.active;
                    var rt=new RenderTexture(1280,720,24);rt.Create();cam.targetTexture=rt;
                    var read=new Texture2D(1,1,TextureFormat.RGB24,false);
                    match.Begin(true);match.view.Snap();
                    for(int i=-35;i<150;i++){
                        if(i==0)timer.Restart();
                        Tick();if(i%3!=0)Tick();match.view.LateUpdate();cam.Render();
                        RenderTexture.active=rt;read.ReadPixels(new Rect(601,401,1,1),0,0,false);RenderTexture.active=old;
                    }
                    timer.Stop();
                    Record($"device={SystemInfo.graphicsDeviceName} frames=150 render1280x720fps={150/timer.Elapsed.TotalSeconds:F2} forced readback and 250 ticks, no GUI");
                    cam.targetTexture=null;rt.Release();Object.Destroy(read);Object.Destroy(rt);
                }
            }
            EditorApplication.Exit(0);
        }catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
    }
}
}
