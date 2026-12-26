using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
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
