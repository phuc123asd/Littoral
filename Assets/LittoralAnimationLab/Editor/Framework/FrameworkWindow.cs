using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Littoral.AnimationLab.Editor {
[InitializeOnLoad] public sealed class FrameworkWindow : EditorWindow {
    RegistryDatabase db;Vector2 listScroll,detailScroll;string search="",category="All",newCategory="",message="",comment="",reviewer="",issues="",technique="",reason="",sourceFolder="Assets/Littoral",sequenceName="New Sequence";int page,selected,compareIndex,reviewIndex,frame,sequenceIndex,sourceIndex,targetIndex,parentIndex;bool onlyPending;
    readonly HashSet<string> selection=new HashSet<string>();AnimationLab lab;AnalysisResult lastResult;string loadedResultId;
    static readonly string[] Pages={"Registry / Import","Versions / Compare","Batch / Dashboard","Transitions","Sequences","Review Queue","Profiles"};
    static readonly string[] ReviewStatuses={"Not Reviewed","Animator Review","Sports Review","Approved","Rejected","Needs Revision"};
    static FrameworkWindow(){AnimationLab.OpenFramework+=OpenFromLab;}
    [MenuItem("Littoral/Animation Framework/Open dashboard")]
    public static void Open(){var window=GetWindow<FrameworkWindow>("Littoral Animation Framework");window.minSize=new Vector2(1040,620);window.Reload();}
    static void OpenFromLab(AnimationLab actor){Open();GetWindow<FrameworkWindow>().lab=actor;}
    void Reload(){db=RegistryStore.Load();RegistryStore.Seed(db);loadedResultId=null;Repaint();}
    void OnEnable(){Reload();EditorApplication.update+=Repaint;}
    void OnDisable(){EditorApplication.update-=Repaint;}
    void Safe(Action action){try{message="Completed";action();Reload();}catch(Exception ex){message=ex.Message;}}
    AnimationRecord Record=>db.clips.Count==0?null:db.clips[Mathf.Clamp(selected,0,db.clips.Count-1)];
    void OnGUI(){
        if(db==null)Reload();EditorGUILayout.LabelField("LITTORAL / UNIVERSAL ANIMATION QUALITY",EditorStyles.boldLabel);page=GUILayout.Toolbar(page,Pages);EditorGUILayout.HelpBox(message==""?"Metadata registry • incremental import • resumable batch • human approval; production publishing is separate":message,MessageType.Info);
        using(new EditorGUILayout.HorizontalScope()){
            using(new EditorGUILayout.VerticalScope(GUILayout.Width(330))){Browser();}
            detailScroll=EditorGUILayout.BeginScrollView(detailScroll);
            switch(page){case 0:ImportUI();RecordUI();break;case 1:Versions();break;case 2:BatchUI();break;case 3:Transitions();break;case 4:Sequences();break;case 5:Reviews();break;case 6:Profiles();break;}
            EditorGUILayout.EndScrollView();
        }
    }
    void Browser(){
        search=EditorGUILayout.TextField("Search",search);var categories=new[]{"All"}.Concat(db.categories).ToArray();category=categories[Mathf.Clamp(EditorGUILayout.Popup("Category",Mathf.Max(0,Array.IndexOf(categories,category)),categories),0,categories.Length-1)];onlyPending=EditorGUILayout.Toggle("Pending human review",onlyPending);
        listScroll=EditorGUILayout.BeginScrollView(listScroll);
        for(int i=0;i<db.clips.Count;i++){var r=db.clips[i];if(category!="All"&&r.category!=category||onlyPending&&(r.reviewStatus=="Approved"||r.reviewStatus=="Rejected")||search!=""&&!(r.name+" "+string.Join(" ",r.tags)).ToLowerInvariant().Contains(search.ToLowerInvariant()))continue;
            using(new EditorGUILayout.HorizontalScope()){
                bool check=EditorGUILayout.Toggle(selection.Contains(r.id),GUILayout.Width(18));if(check)selection.Add(r.id);else selection.Remove(r.id);
                if(GUILayout.Toggle(selected==i,r.name+"  v"+r.version+" / "+r.versionKind,"Button")){if(selected!=i){selected=i;loadedResultId=null;}}
            }
        }EditorGUILayout.EndScrollView();
        GUILayout.Label(selection.Count+" selected / "+db.clips.Count+" version records");
        if(GUILayout.Button("Preview selected in SampleScene"))Safe(()=>Preview(Record));
    }
    void ImportUI(){
        EditorGUILayout.LabelField("Universal Importer",EditorStyles.boldLabel);sourceFolder=EditorGUILayout.TextField("Production scan folder",sourceFolder);
        if(GUILayout.Button("Add scan folder"))Safe(()=>{if(!AssetDatabase.IsValidFolder(sourceFolder)||sourceFolder.StartsWith("Assets/LittoralAnimationLab"))throw new InvalidOperationException("Choose an existing production Assets folder outside lab");if(!db.scanFolders.Contains(sourceFolder))db.scanFolders.Add(sourceFolder);RegistryStore.Save(db);});
        GUILayout.Label("Watching: "+string.Join(", ",db.scanFolders));
        if(GUILayout.Button("Scan Animation Folder"))Safe(()=>AnimationImporter.Scan());
        if(GUILayout.Button("Import New Animation (FBX / .anim / .blend)")){
            string file=EditorUtility.OpenFilePanel("Import animation source","","fbx,anim,blend");if(!string.IsNullOrEmpty(file))Safe(()=>{
                if(!db.scanFolders.Contains(sourceFolder)||!AssetDatabase.IsValidFolder(sourceFolder))throw new InvalidOperationException("Add a production scan folder first");
                string destination=sourceFolder+"/"+Path.GetFileName(file);if(File.Exists(destination))throw new InvalidOperationException("Destination exists; use a new source filename to preserve it");File.Copy(file,destination);AssetDatabase.ImportAsset(destination,ImportAssetOptions.ForceSynchronousImport);AnimationImporter.Scan(new[]{destination});
            });
        }
        EditorGUILayout.HelpBox("Import does not install animation into gameplay. FBX subclips have individual GUID/local IDs. Unknown clips stay Pending Classification. Blender import requires a working local Blender exporter/Unity importer.",MessageType.None);
    }
    void RecordUI(){
        var r=Record;if(r==null)return;GUILayout.Space(12);EditorGUILayout.LabelField(r.name,EditorStyles.boldLabel);EditorGUILayout.SelectableLabel(r.id,GUILayout.Height(18));
        GUILayout.Label("Source: "+r.path+"\nAdapter: "+r.adapter+"\nCompatibility: "+r.compatibility+"\nDuration: "+r.duration+" s / "+r.frameRate+" fps\nRoot curves: "+r.hasRootCurves+" / importer root motion: "+r.rootMotion+"\nSkeleton: "+r.skeleton+"\nAvatar: "+r.avatarId+"\nDuplicate: "+r.duplicateOf,EditorStyles.wordWrappedLabel);
        r.category=db.categories[Mathf.Clamp(EditorGUILayout.Popup("Category",Mathf.Max(0,db.categories.IndexOf(r.category)),db.categories.ToArray()),0,db.categories.Count-1)];r.skillType=EditorGUILayout.TextField("Skill / variant",r.skillType);r.motionRole=EditorGUILayout.TextField("Transition role",r.motionRole);r.adapterSourceName=EditorGUILayout.TextField("Production adapter segment",r.adapterSourceName);r.sourceProject=EditorGUILayout.TextField("Source project",r.sourceProject);string tags=EditorGUILayout.TextField("Tags (comma separated)",string.Join(",",r.tags));r.tags=tags.Split(',').Select(x=>x.Trim()).Where(x=>x!="").Distinct().ToList();
        newCategory=EditorGUILayout.TextField("New category",newCategory);if(GUILayout.Button("Add category"))Safe(()=>{if(!string.IsNullOrWhiteSpace(newCategory)&&!db.categories.Contains(newCategory))db.categories.Add(newCategory.Trim());RegistryStore.Save(db);});
        if(GUILayout.Button("Save classification / metadata"))Safe(()=>{if(!r.tags.Contains("Classified"))r.tags.Add("Classified");RegistryStore.Save(db);});
    }
    void Versions(){
        var r=Record;if(r==null)return;RecordUI();reason=EditorGUILayout.TextField("Proposal / evidence",reason);
        if(GUILayout.Button("Export RAW poses to Blender JSON (60 fps)"))BlenderPoseExport.ChooseAndExport(r);
        if(GUILayout.Button("Create Experimental version"))Safe(()=>{VersionManager.Create(db,r,reason);});
        var possibleParents=db.clips.Where(x=>x.id!=r.id&&x.sourceAsset&&!x.deleted).ToArray();if(possibleParents.Length>0){parentIndex=EditorGUILayout.Popup("Parent for imported take",Mathf.Clamp(parentIndex,0,possibleParents.Length-1),possibleParents.Select(x=>x.name).ToArray());if(GUILayout.Button("Adopt imported take as a new Experimental child"))Safe(()=>VersionManager.AdoptImported(db,r,possibleParents[parentIndex],reason));}
        if(GUILayout.Button("Refresh motion hash after external editing"))Safe(()=>VersionManager.Refresh(db,r));
        if(GUILayout.Button("Generate evidence / motion change report"))Safe(()=>{message=JsonUtility.ToJson(RefinementWorkflow.Changes(db,r,issues,reason),true);});
        if(GUILayout.Button("Mark Refined (reject identical motion data)"))Safe(()=>VersionManager.MarkRefined(db,r));
        var family=db.clips.Where(x=>x.familyId==r.familyId&&x.id!=r.id).ToArray();if(family.Length>0){compareIndex=EditorGUILayout.Popup("Compare with",Mathf.Clamp(compareIndex,0,family.Length-1),family.Select(x=>x.name+" / "+x.versionKind).ToArray());if(GUILayout.Button("Compare trajectories / joints / mesh / timing"))Safe(()=>{var result=TransitionAnalysis.Compare(db,family[compareIndex],r);message=JsonUtility.ToJson(result,true);});if(GUILayout.Button("Preview other version at same normalized time"))Safe(()=>{float phase=lab&&lab.library.entries[lab.selected].original.length>0?lab.clock/lab.library.entries[lab.selected].original.length:0;Preview(family[compareIndex]);lab.Scrub(phase*family[compareIndex].duration);});}
        EditorGUILayout.HelpBox("Edit only the selected Experimental .anim in Unity Animation window, or export/import a reference-backed Blender take. Refined requires changed motion curves and a parent. Approval does not publish or change gameplay dependencies.",MessageType.None);
        if(GUILayout.Button("Select version asset for editing"))Selection.activeObject=RegistryStore.Resolve(r);
    }
    void BatchUI(){
        var summary=FrameworkReports.Build(db,false);EditorGUILayout.LabelField("Quality Dashboard",EditorStyles.boldLabel);GUILayout.Label("Originals "+summary.totalClips+" · Versions "+summary.versions+" · New "+summary.newClips+" · Missing roles "+summary.missingClips+"\nBroken "+summary.brokenClips+" · Tested "+summary.testedClips+" · Passed "+summary.passedClips+" · Warnings "+summary.warnings+" · Failed "+summary.failedClips+"\nPending human review "+summary.pendingHumanReview+" · Released production "+summary.approvedProductionClips,EditorStyles.wordWrappedLabel);
        if(BatchRunner.Current!=null)GUILayout.Label("Batch "+BatchRunner.Current.state+" / "+BatchRunner.Current.nextIndex+" of "+BatchRunner.Current.clipIds.Count+" / cache hits "+BatchRunner.Current.cacheHits);
        using(new EditorGUI.DisabledScope(BatchRunner.Running||EditorApplication.isPlaying)){
            if(GUILayout.Button("Batch selected versions"))Safe(()=>BatchRunner.Start(selection.Count>0?selection:Record==null?Array.Empty<string>():new[]{Record.id}));
            if(GUILayout.Button("Batch current category"))Safe(()=>BatchRunner.Start(db.clips.Where(x=>!x.deleted&&(category=="All"||x.category==category)).Select(x=>x.id)));
            if(GUILayout.Button("Batch all originals"))Safe(()=>BatchRunner.Start(db.clips.Where(x=>!x.deleted&&x.sourceAsset).Select(x=>x.id)));
            if(GUILayout.Button("Resume interrupted batch"))Safe(BatchRunner.Resume);
        }
        if(GUILayout.Button("Pause at current clip boundary"))BatchRunner.Pause();if(GUILayout.Button("Reload results"))Reload();if(GUILayout.Button("Export JSON / CSV / HTML reports"))Safe(()=>{message=FrameworkReports.Export(db);});
        if(Record!=null){if(loadedResultId!=Record.id){lastResult=BatchRunner.Latest(Record.id);loadedResultId=Record.id;}if(lastResult!=null)foreach(var t in lastResult.tests)GUILayout.Label(t.name+": "+t.status+" — "+t.detail,EditorStyles.wordWrappedLabel);}
    }
    void Transitions(){
        if(GUILayout.Button("Rebuild suggested transitions from editable motion roles"))Safe(()=>{db.autoTransitionRuleVersion=0;AnimationImporter.SeedTransitions(db);RegistryStore.Save(db);});
        if(db.clips.Count==0)return;sourceIndex=EditorGUILayout.Popup("Source",Mathf.Clamp(sourceIndex,0,db.clips.Count-1),db.clips.Select(x=>x.name).ToArray());targetIndex=EditorGUILayout.Popup("Target",Mathf.Clamp(targetIndex,0,db.clips.Count-1),db.clips.Select(x=>x.name).ToArray());
        if(GUILayout.Button("Add custom transition"))Safe(()=>{db.transitions.Add(new TransitionDefinition{sourceId=db.clips[sourceIndex].id,targetId=db.clips[targetIndex].id,name=db.clips[sourceIndex].name+" → "+db.clips[targetIndex].name,userDefined=true});RegistryStore.Save(db);});
        foreach(var tr in db.transitions){using(new EditorGUILayout.VerticalScope("box")){tr.enabled=EditorGUILayout.ToggleLeft(tr.name,tr.enabled);tr.duration=EditorGUILayout.Slider("Blend seconds",tr.duration,.01f,2);tr.exitTime=EditorGUILayout.Slider("Exit normalized",tr.exitTime,0,1);using(new EditorGUILayout.HorizontalScope()){if(GUILayout.Button("Test / save before-after result"))Safe(()=>{message=JsonUtility.ToJson(TransitionAnalysis.Run(db,tr),true);});if(GUILayout.Button("Preview"))Safe(()=>{Preview(db.clips.First(x=>x.id==tr.sourceId));int a=lab.selected;Preview(db.clips.First(x=>x.id==tr.targetId));lab.source=a;lab.destination=lab.selected;lab.SetMode(3);lab.transitionDuration=tr.duration;lab.exitTime=tr.exitTime;lab.Restart();});}}}
        if(GUILayout.Button("Save transition graph"))Safe(()=>RegistryStore.Save(db));
    }
    void Sequences(){
        sequenceName=EditorGUILayout.TextField("Sequence name",sequenceName);if(GUILayout.Button("Create sequence"))Safe(()=>{db.sequences.Add(new SequenceDefinition{name=sequenceName});RegistryStore.Save(db);});if(db.sequences.Count==0)return;
        sequenceIndex=EditorGUILayout.Popup("Sequence",Mathf.Clamp(sequenceIndex,0,db.sequences.Count-1),db.sequences.Select(x=>x.name).ToArray());var sequence=db.sequences[sequenceIndex];sequence.name=EditorGUILayout.TextField("Name",sequence.name);
        if(Record!=null&&GUILayout.Button("Append selected clip"))sequence.steps.Add(new SequenceStep{clipId=Record.id,label=Record.name});
        for(int i=0;i<sequence.steps.Count;i++){int index=i;var step=sequence.steps[i];using(new EditorGUILayout.VerticalScope("box")){step.label=EditorGUILayout.TextField("Phase label",step.label);GUILayout.Label(db.clips.FirstOrDefault(x=>x.id==step.clipId)?.name??"Missing clip");step.start=EditorGUILayout.FloatField("Start seconds",step.start);step.end=EditorGUILayout.FloatField("End seconds (-1 = full)",step.end);step.speed=EditorGUILayout.Slider("Speed",step.speed,.1f,2);step.blend=EditorGUILayout.Slider("Join blend seconds",step.blend,0,1);using(new EditorGUILayout.HorizontalScope()){if(GUILayout.Button("Up")&&i>0){var previous=sequence.steps[i-1];sequence.steps[i-1]=step;sequence.steps[i]=previous;}if(GUILayout.Button("Remove")){sequence.steps.RemoveAt(index);break;}}}}
        if(GUILayout.Button("Save sequence"))Safe(()=>RegistryStore.Save(db));if(GUILayout.Button("Test sequence joins"))Safe(()=>{message=JsonUtility.ToJson(TransitionAnalysis.Sequence(db,sequence),true);});if(GUILayout.Button("Play full sequence in lab"))Safe(()=>{
            EnsureLab();var steps=sequence.steps.Select(s=>{var r=db.clips.First(x=>x.id==s.clipId);return new RuntimeSequenceStep{entry=Entry(r),start=s.start,end=s.end,speed=s.speed,blend=s.blend};}).ToArray();(lab.GetComponent<LabSequencePlayer>()??lab.gameObject.AddComponent<LabSequencePlayer>()).Begin(lab,steps);
        });
    }
    void Reviews(){
        var r=Record;if(r==null)return;EditorGUILayout.LabelField(r.name+" / "+r.reviewStatus,EditorStyles.boldLabel);reviewer=EditorGUILayout.TextField("Reviewer",reviewer);reviewIndex=EditorGUILayout.Popup("Status",reviewIndex,ReviewStatuses);frame=EditorGUILayout.IntField("Frame needing work",frame);comment=EditorGUILayout.TextField("Comment",comment);issues=EditorGUILayout.TextField("Issues",issues);technique=EditorGUILayout.TextField("Technique",technique);
        if(GUILayout.Button("Record review for this motion hash"))Safe(()=>{if(string.IsNullOrWhiteSpace(reviewer))throw new InvalidOperationException("Reviewer name is required");VersionManager.Review(db,r,new ReviewNote{reviewer=reviewer,status=ReviewStatuses[reviewIndex],frame=frame,comment=comment,issues=issues,technique=technique});});
        foreach(var note in db.reviews.Where(x=>x.clipId==r.id))GUILayout.Label(note.utc+" / "+note.reviewer+" / "+note.status+" / frame "+note.frame+"\n"+note.comment+" "+note.issues,EditorStyles.wordWrappedLabel);
        if(loadedResultId!=r.id){lastResult=BatchRunner.Latest(r.id);loadedResultId=r.id;}if(lastResult==null)return;
        foreach(var f in lastResult.findings){using(new EditorGUILayout.VerticalScope("box")){GUILayout.Label(f.metric+" / "+f.bone+" / frame "+f.frame+" ("+f.time.ToString("0.000")+"s)\n"+f.value+" / "+f.threshold+" · "+f.classification+"\n"+f.explanation+"\n"+f.recommendation,EditorStyles.wordWrappedLabel);if(GUILayout.Button("Preview finding frame"))Safe(()=>{Preview(r);lab.Scrub(f.time);});using(new EditorGUILayout.HorizontalScope()){foreach(string verdict in new[]{"Confirmed Error","Probable Issue","Advisory","False Positive","Human Review Required"})if(GUILayout.Button(verdict))Safe(()=>{db.decisions.Add(new FindingDecision{findingId=f.id,clipId=r.id,motionHash=lastResult.motionHash,profileHash=lastResult.profileHash,classification=verdict,reviewer=reviewer,note=comment,utc=DateTime.UtcNow.ToString("o")});RegistryStore.Save(db);});}}}
    }
    void Profiles(){foreach(var p in db.profiles){using(new EditorGUILayout.VerticalScope("box")){EditorGUILayout.LabelField(p.id,EditorStyles.boldLabel);p.category=EditorGUILayout.TextField("Category",p.category);p.sampleHz=EditorGUILayout.Slider("Sample Hz",p.sampleHz,15,120);p.slideSpeed=EditorGUILayout.FloatField("Foot slide m/s",p.slideSpeed);p.penetration=EditorGUILayout.FloatField("Sole penetration m",p.penetration);p.jointRate=EditorGUILayout.FloatField("Angular deg/s",p.jointRate);p.angularAcceleration=EditorGUILayout.FloatField("Angular acceleration",p.angularAcceleration);p.pelvisSpeed=EditorGUILayout.FloatField("Pelvis m/s",p.pelvisSpeed);p.explosive=EditorGUILayout.Toggle("Explosive / advisory rate",p.explosive);p.stationaryLocomotion=EditorGUILayout.Toggle("Stationary locomotion",p.stationaryLocomotion);GUILayout.Label(string.Join(" → ",p.reviewChecks),EditorStyles.wordWrappedLabel);}}if(GUILayout.Button("Add category profile"))db.profiles.Add(new AnalysisProfile{id=Guid.NewGuid().ToString("N"),category=category=="All"?"Pending Classification":category});if(GUILayout.Button("Save profiles / invalidate cache by hash"))Safe(()=>RegistryStore.Save(db));}
    static LabLibrary.Entry Entry(AnimationRecord r){var clip=RegistryStore.Resolve(r);if(!clip)throw new InvalidOperationException("Missing clip");if(r.adapter=="Unsupported")throw new InvalidOperationException(r.compatibility);return new LabLibrary.Entry{id=r.id,path=r.path,original=clip,group=r.category,directionFields=r.adapter=="AthleteFields",productionAction=r.adapterSourceName,productionSegment=r.adapterSourceName,auditStatus=r.testStatus,notes=r.reviewStatus};}
    void EnsureLab(){if(!EditorApplication.isPlaying)throw new InvalidOperationException("Open SampleScene and enter Play, then use Framework button");if(!lab)lab=UnityEngine.Object.FindFirstObjectByType<AnimationLab>();if(!lab)throw new InvalidOperationException("No running Animation Lab");if(AssetDatabase.Contains(lab.library))lab.library=UnityEngine.Object.Instantiate(lab.library);}
    void Preview(AnimationRecord r){EnsureLab();lab.GetComponent<LabSequencePlayer>()?.Stop();var entries=lab.library.entries.ToList();var entry=Entry(r);int i=entries.FindIndex(x=>x.original==entry.original);if(i<0){i=entries.Count;entries.Add(entry);lab.library.entries=entries.ToArray();}lab.SetMode(0);lab.Select(i);}
}
}
