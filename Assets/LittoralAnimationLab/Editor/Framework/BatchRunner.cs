using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
[InitializeOnLoad] public static class BatchRunner {
    public const string JobPath=RegistryStore.Data+"/batch-checkpoint.json";
    public static BatchJob Current {get;private set;}
    public static bool Running=>Current!=null&&Current.state=="Running";
    static BatchRunner(){EditorApplication.update+=Tick;}
    public static void Start(IEnumerable<string> ids){if(Running)throw new InvalidOperationException("Batch already running");Current=new BatchJob{id=Guid.NewGuid().ToString("N"),createdUtc=DateTime.UtcNow.ToString("o"),projectVersion=RegistryStore.ProjectVersion(),clipIds=ids.Distinct().ToList()};Save();}
    public static void Resume(){if(Running)return;if(!File.Exists(JobPath))throw new InvalidOperationException("No checkpoint");Current=JsonUtility.FromJson<BatchJob>(File.ReadAllText(JobPath));Current.state="Running";Save();}
    public static void Pause(){if(Current!=null){Current.state="Paused";Save();}}
    static void Save(){Current.updatedUtc=DateTime.UtcNow.ToString("o");RegistryStore.Write(JobPath,Current);}
    static void Tick(){if(!Running||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;Step();}
    public static void Drain(){while(Running)Step();}
    public static void Step(){
        if(!Running)return;if(Current.nextIndex>=Current.clipIds.Count){Current.state="Complete";Save();return;}
        var db=RegistryStore.Load();var id=Current.clipIds[Current.nextIndex];var r=db.clips.FirstOrDefault(x=>x.id==id);string resultPath;
        try {
            if(r==null)throw new InvalidOperationException("Registry record missing");
            var profile=RegistryStore.Profile(db,r);var clip=RegistryStore.Resolve(r);string key=clip?UniversalAnalyzer.CacheKey(r,profile):RegistryStore.Hash(id+"missing"+DateTime.UtcNow.ToString("o"));resultPath=RegistryStore.Data+"/Cache/"+key+".json";
            AnalysisResult result;
            if(File.Exists(resultPath)){result=JsonUtility.FromJson<AnalysisResult>(File.ReadAllText(resultPath));Current.cacheHits++;}
            else {result=UniversalAnalyzer.Analyze(r,profile);RegistryStore.Write(resultPath,result);}
            foreach(var finding in result.findings){var decision=db.decisions.LastOrDefault(x=>x.findingId==finding.id&&x.motionHash==result.motionHash&&x.profileHash==result.profileHash);if(decision!=null)finding.classification=decision.classification;}
            if(!result.tests.Any(x=>x.status=="Failed"))result.overall=result.findings.Any(x=>x.classification=="Confirmed Error")?"Failed":result.findings.Any(x=>x.classification=="Probable Issue"||x.classification=="Human Review Required")?"Warning":"Human Review Required";
            r.testStatus=result.overall;r.motionHash=result.motionHash;r.isNew=false;r.dependencyHash=clip?RegistryStore.DependencyHash(r):"Missing";
            Directory.CreateDirectory(RegistryStore.Data+"/Results");RegistryStore.Write(RegistryStore.Data+"/Results/"+RegistryStore.Hash(id)+".json",result);RegistryStore.Save(db);
        }catch(Exception ex){resultPath=RegistryStore.Data+"/Results/"+RegistryStore.Hash(id)+".json";RegistryStore.Write(resultPath,new AnalysisResult{clipId=id,utc=DateTime.UtcNow.ToString("o"),overall="Failed",tests=new List<TestOutcome>{new TestOutcome{name="Batch item",status="Failed",detail=ex.ToString()}}});if(r!=null){r.testStatus="Failed";RegistryStore.Save(db);}}
        Current.results.Add(resultPath);Current.nextIndex++;Save();
    }
    public static AnalysisResult Latest(string id){string path=RegistryStore.Data+"/Results/"+RegistryStore.Hash(id)+".json";return File.Exists(path)?JsonUtility.FromJson<AnalysisResult>(File.ReadAllText(path)):null;}
}
}
