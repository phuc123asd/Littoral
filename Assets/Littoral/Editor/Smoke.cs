using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Linq;
namespace Littoral.Editor {
[InitializeOnLoad]
public static partial class Bake {
    const string KeyTest="Littoral.run.sim";
    static Bake(){
        if(SessionState.GetBool(KeyTest,false)) EditorApplication.update+=WaitForPlay;
    }
    public static void Smoke(){
        EditorSceneManager.OpenScene(ScenePath);SessionState.SetBool(KeyTest,true);
        EditorApplication.update-=WaitForPlay;EditorApplication.update+=WaitForPlay;
        EditorApplication.EnterPlaymode();
    }
    static void WaitForPlay(){
        if(!EditorApplication.isPlaying || !SessionState.GetBool(KeyTest,false))return;
        var m=UnityEngine.Object.FindAnyObjectByType<Match>();
        if(!m||m.score==null)return;
        SessionState.SetBool(KeyTest,false);EditorApplication.update-=WaitForPlay;
        try{Test(m);EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
    static void Assert(bool check,string why){if(!check)throw new Exception("LITTORAL failed "+why);}
    static void Test(Match m){
        Physics.simulationMode=SimulationMode.Script;
        m.testing=true;UnityEngine.Random.InitState(701);
        var s=new Score(21,15,2,0,0);
        for(int i=0;i<20;i++){s.Award(0);s.Award(1);}
        Assert(!s.Award(0) && s.SetPoint(0),"deuce");Assert(s.Award(0)&&s.sets[0]==1,"win by two");
        for(int i=0;i<21;i++)s.Award(1);Assert(s.Target==15,"decider");
        for(int i=0;i<15;i++)s.Award(1);Assert(s.winner==1,"match win");
        m.rules=1;m.Begin(true);
        int previous=0;float before=0;bool logged=false;
        for(int i=0;i<120000 && m.phase!=Phase.Finished;i++){
            m.Tick(Court.Step);Physics.SyncTransforms();Physics.Simulate(Court.Step);
            if(m.contacts!=previous){
                if(previous<36)Debug.Log("LITTORAL hit "+m.last+" "+m.lastMove+" "+m.ball.Position+" v "+m.ball.Speed);
                previous=m.contacts;
            }
            if(i<1300 && i%10==0 && m.Live){
                foreach(var p in m.players)if(p.striking)Debug.Log("LITTORAL check "+p.id+" "+p.action+" "+p.age+" win "+p.Window+" p "+p.Pos+" hand "+p.ContactPoint(m.ball.Position)+" ball "+m.ball.Position+" dist "+Vector3.Distance(p.ContactPoint(m.ball.Position),m.ball.Position));
            }
            if(m.phase==Phase.Result && !logged){Debug.Log("LITTORAL point "+m.verdict+" touches "+m.pointHits);logged=true;}
            if(m.phase!=Phase.Result)logged=false;
            before+=Court.Step;
        }
        Debug.Log("LITTORAL complete "+m.phase+" time "+before+" winner "+m.score.winner+" total "+string.Join(",",m.score.total)+" contacts "+m.contacts+" actions "+string.Join(",",m.actions)+" max "+m.maxRally+" crosses "+m.crossings+" land "+m.ball.sandHits+" net "+m.ball.netHits);
        Assert(m.phase==Phase.Finished && m.score.winner>=0 && m.ball.sandHits>0,"end");
        Assert(m.maxRally>=5 && m.actions[(int)Move.Spike]>0 && m.actions[(int)Move.Set]>0 && m.crossings>=3,"full rally");
        m.Begin(false);Assert(m.score.total.Sum()==0&&m.phase==Phase.Service&&m.Human(m.control),"restart");
        for(int mode=0;mode<4;mode++){
            m.difficulty=mode;m.rules=mode==1?0:2;m.firstServe=mode%2;m.Begin(true);
            int step=0;
            while(m.phase!=Phase.Finished && step++<260000){
                m.Tick(Court.Step);Physics.SyncTransforms();Physics.Simulate(Court.Step);
            }
            Debug.Log("LITTORAL level "+mode+" sets "+string.Join(",",m.score.sets)+" points "+string.Join(",",m.score.total)+" contacts "+m.contacts+" max "+m.maxRally+" action totals "+string.Join(",",m.actions));
            Assert(m.phase==Phase.Finished && m.score.winner>=0 && m.score.sets[m.score.winner]==m.score.needed,"mode "+mode);
        }
        Debug.Log("LITTORAL PASS");
    }
}}
