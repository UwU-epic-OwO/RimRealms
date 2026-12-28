using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    internal sealed partial class SubclassPreview
    {
        internal void ScrollPreview(float y)=>scroll.y=y;
        internal float PreviewOffset=>scroll.y;
    }
    internal static void CheckVitalityText(bool zh,Action<bool,string> check){
        foreach(string name in new[]{"Boon of Fortitude","Tough"}){
            string text=DisplayText.Get(FeatDescription(name));
            int gain=Progression.FeatVitality(name,1);
            check(text.Contains(gain+(zh?" 点基础活力":" base vitality")) &&
                !text.Contains("Barbarian") && !text.Contains("野蛮人"),name+" · "+text);
        }
    }
    internal void PreviewTrainingPage(string key,Action<bool,string> check)
    {
        var row=GrantRows().Single(r=>r.id==key);
        check(row.options.Length>1,"Training ledger offers alternatives for "+key);
        selectedKey=key;
        optionScroll=UnityEngine.Vector2.zero;
    }
}

public sealed partial class GameProbe
{
    // Disposable, unclassed colony. Run -rimdndclass -rrtrainingpreview, with
    // Chinese preferences and -rrchinese for the translated planner.
    void TrainingPreviewFrame(Action<bool,string> check,Action<string> report,Action<string> shot)
    {
        Find.TickManager.Pause();
        if(++frames<12)return;
        const PathClass rogue=PathClass.Rogue;
        if(frames==12){
            foreach(var w in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())w.Close(false);
            bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
            ClassWindow.CheckVitalityText(zh,check);
            check(DisplayText.Get("Investigation")==(zh?"调查":"Investigation") &&
                DisplayText.Get("Scouting")==(zh?"侦察":"Scouting"),
                "Training language "+LanguageDatabase.activeLanguage.folderName);
            subject=Find.CurrentMap.mapPawns.FreeColonistsSpawned
                .Where(p=>p.Awake() && !p.Downed && p.GetComp<OriginComp>() is {CanAdvance:true,Active:false})
                .OrderByDescending(p=>p.skills.skills.Count(s=>!s.TotallyDisabled)).First();
            var hero=subject.GetComp<OriginComp>();
            planner=new ClassWindow(hero);
            Find.WindowStack.Add(planner);
            planner.Select(rogue);
            var available=hero.Build.AvailableTrainings(rogue);
            check(planner.PickingTraining && available.Contains("Investigation") && available.Contains("Scouting"),
                "Rogue training offers both Investigation and Scouting");
        }
        var c=subject.GetComp<OriginComp>();
        void Capture(string name){
            check(Find.WindowStack.WindowOfType<ClassWindow>()==planner,"Planner open for "+name);
            shot(name);
        }
        switch(frames){
            case 20:Capture("Training");break;
            case 23:
                planner.Choose(ClassWindow.Gift.Training,"Investigation");
                planner.Inspect(1,ClassWindow.Gift.Training);
                planner.PickFeature("Investigation");
                check(planner.Ready && !planner.PickingTraining && c.Build.Level==0,"Pending proficiency can gain expertise before level one");
                break;
            case 30:Capture("ExpertisePending");break;
            case 34:
                planner.Close();
                planner=new ClassWindow(c);
                Find.WindowStack.Add(planner);
                planner.Select(rogue);
                planner.Choose(ClassWindow.Gift.Training,"Athletics");
                planner.PickFeature("Athletics");
                check(planner.Ready && !planner.ReviewChoices() && planner.PendingBuild.SetGrant("Origin","Skilled"),
                    "Skilled grant draft");
                planner.PreviewTrainingPage("Skilled 1",check);
                break;
            case 42:Capture("TrainingGrant");break;
            case 46:{
                var d=planner.PendingBuild;
                check(d.SetGrant("Skilled 1","Scouting") && d.SetGrant("Skilled 2","Investigation") &&
                    d.SetGrant("Skilled 3","Medicine") && c.ApplyChoices(d,c.Build.Pack(),false),
                    "Three training grants committed");
                planner.Close();
                c.Build.XP=Experience.Total(6);
                check(c.Advance(rogue,"","") && c.Advance(rogue,"","","Thief"),"Reach Rogue 3");
                planner=new ClassWindow(c);
                Find.WindowStack.Add(planner);
                planner.PickFeat("Skill Expert");
                check(planner.Ready && !planner.ReviewChoices(),"Choose Skill Expert");
                d=planner.PendingBuild;
                if(d.GrantKeys().Contains("Score Skill Expert")){
                    int index=Enumerable.Range(0,6).OrderBy(i=>c.ChoiceScore(d,i)).First();
                    check(d.SetGrant("Score Skill Expert",Progression.Abilities[index]),"Assign Skill Expert point");
                }
                check(d.SetGrant("Skill Expert","Scholarship"),"New proficiency from Skill Expert");
                planner.PreviewTrainingPage("Expertise",check);
                break;
            }
            case 54:Capture("ExpertiseGrant");break;
            case 58:{
                var d=planner.PendingBuild;
                check(d.SetGrant("Expertise","Medicine") && c.ApplyChoices(d,c.Build.Pack(),false) &&
                    c.Advance(rogue,"",""),"Reach Rogue 5 with Medicine expertise");
                planner.Close();
                var options=c.Build.ExpertiseOptions();
                check(options.Contains("Investigation") && options.Contains("Scouting") && !options.Contains("Medicine"),
                    "Expertise offers both trained proficiencies and excludes prior expertise");
                planner=new ClassWindow(c);
                Find.WindowStack.Add(planner);
                planner.PickFeature("Scouting");
                check(planner.Ready,"Expanded expertise selection at rank six");
                break;
            }
            case 66:Capture("ExpertiseExpanded");break;
            case 70:
                planner.Close();
                ClassWindow.EditChoices(c,null);
                planner=Find.WindowStack.WindowOfType<ClassWindow>();
                planner.PreviewTrainingPage("Expertise",check);
                break;
            case 78:Capture("ExpertiseRetrain");break;
            case 82:
                planner.Close();
                check(c.Build.Level==5 && c.Build.IsExpert("Medicine") && !c.Build.IsExpert("Scouting"),
                    "Closing previews preserves existing choices and unspent level");
                report("Training preview complete");
                UnityEngine.Application.Quit();
                break;
        }
    }
}

public sealed partial class OriginComp
{
    internal void PreviewSetup(){
        build=AdventurerDraft(PathClass.Fighter,2,true,Enumerable.Repeat(12,6).ToArray());
        build.XP=Experience.Total(5);
        Invalidate();
        SetPlan(new BuildPlan(Progression.Unpack(build.Pack())));
    }
}

public sealed partial class GameProbe
{
    string beforePreview,previewPlan;
    int previewXp;
    void SubclassFrame(Action<bool,string> check,Action<string> report,Action<string> shot){
        Find.TickManager.Pause();
        if(++frames<12)return;
        var stack=Find.WindowStack;
        if(frames==12){
            foreach(var w in stack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())w.Close(false);
            subject=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && p.GetComp<OriginComp>() is {CanAdvance:true,Active:false});
            bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
            check(ClassWindow.PreviewLabel==(zh?"查看子职":"View subclasses"),"Language "+LanguageDatabase.activeLanguage.folderName);
            int count=0;
            foreach(PathClass path in Enum.GetValues(typeof(PathClass))){
                foreach(string name in ClassCatalog.PreviewOptions(path)){
                    var page=new ClassWindow.SubclassPreview.Page(path,name);
                    check(page.entries.Count>0 && page.entries.All(e=>e.level is >=1 and <=20 &&
                        !string.IsNullOrWhiteSpace(e.title) && !string.IsNullOrWhiteSpace(e.body) && !e.body.Contains("RR_")) &&
                        ClassCatalog.For(path,name).Where(f=>f.Subclass==name).All(f=>page.entries.Any(e=>e.level==f.Rank && e.title==DisplayText.Get(f.Name))) &&
                        page.Available==(name!="Battle Smith" || ModsConfig.BiotechActive),path+" "+name+" "+page.entries.Count);
                    count++;
                }
            }
            check(count==74,"All 74 subclasses");
            planner=new ClassWindow(subject.GetComp<OriginComp>());
            stack.Add(planner);
        }
        var c=subject.GetComp<OriginComp>();
        var view=stack.WindowOfType<ClassWindow.SubclassPreview>();
        switch(frames){
            case 19:shot("ClassList");break;
            case 20:planner.ClassOffset=10000;break;
            case 23:shot("ArtificerList");break;
            case 24:ClassWindow.Browse(c,PathClass.Wizard,"Evocation");break;
            case 29:shot("Wizard");break;
            case 32:
                view.Pin();view.Show(PathClass.Wizard,"Bladesinger");break;
            case 39:shot("Compare");break;
            case 42:
                view.Close();
                check(c.Build.Level==0 && planner.PickingClass,"First class still unchosen");
                planner.Close();c.PreviewSetup();
                beforePreview=c.Build.Pack();previewXp=c.Build.XP;previewPlan=c.CurrentPlan?.Pack();
                planner=new ClassWindow(c);stack.Add(planner);break;
            case 49:shot("SubclassList");break;
            case 52:ClassWindow.Browse(c,PathClass.Fighter,"Champion",planner.ChooseSubclass);break;
            case 53:view.Pin();break;
            case 57:shot("Maneuvers");break;
            case 58:view.Show(PathClass.Fighter,"Eldritch Knight");break;
            case 62:shot("Knight");break;
            case 63:view.ScrollPreview(10000);break;
            case 66:
                check(view.PreviewOffset>0,"Scroll through late spell and feature unlocks");
                shot("Late");break;
            case 67:view.Use();break;
            case 70:
                check(planner.Ready && c.Build.Level==2 && c.Build.Subclass(PathClass.Fighter)=="","Stage without taking a level");
                planner.Close();stack.Add(new BuildPlanWindow(c));break;
            case 77:shot("Plan");break;
            case 80:stack.WindowOfType<BuildPlanWindow>().Close();CharacterSheet.Open(subject,SheetPage.Features);break;
            case 87:shot("Sheet");break;
            case 90:ClassWindow.Browse(c,PathClass.Artificer,"Battle Smith",_=>{if(!ModsConfig.BiotechActive)throw new Exception("Locked choice");});break;
            case 97:shot("BattleSmith");break;
            case 100:
                if(!ModsConfig.BiotechActive)view.Use();
                view.Close();
                check(previewPlan!=null && beforePreview==c.Build.Pack() && previewXp==c.Build.XP && previewPlan==c.CurrentPlan?.Pack(),"Build, XP and saved plan unchanged");
                foreach(var m in Log.Messages.Where(m=>m.type==LogMessageType.Error))throw new Exception("Engine error "+m.text);
                report("Subclass preview complete");
                UnityEngine.Application.Quit();break;
        }
    }
}
