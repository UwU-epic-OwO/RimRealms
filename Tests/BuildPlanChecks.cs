using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal BuildPlan TrialRoute(){
        var d=new Progression();
        for(int n=1;n<=8;n++){
            d.XP=d.Cost;
            var path=n<=5?PathClass.Wizard:PathClass.Fighter;
            if(!d.Take(path,n switch{1=>"Scholarship",8=>"Athletics",_=>""},n==6?"Archery":"",
                n switch{3=>"Evocation",8=>"Battle Master",_=>""},n==8?"Parry":"",n==4?ClassCatalog.Improvement:"") ||
                n==1 && !d.SetGrant("Origin","Tough"))throw new Exception("Bad fixture at "+n);
        }
        var plan=new BuildPlan(d);
        plan.spells.AddRange(new[]{"bolt","shield","misty","fireball"});
        for(int i=0;i<2;i++){
            int a=Enumerable.Range(0,6).OrderBy(j=>ChoiceScore(d,j)).First();
            if(!plan.Allocate(this,a))throw new Exception("Fixture cannot spend a point");
        }
        return plan;
    }
    // Preview only the training change. Use the same actor, class features,
    // work restrictions and attributes for the preview and committed result.
    void ProbeTrainingValues(Action<bool,string> check){
        var original=build;
        try{
            foreach(string name in Progression.Skills){
                var stats=Progression.TrainingStats(name).ToArray();
                check(stats.Length>0 && stats.All(x=>Registry.Affected.Any(s=>s.defName==x.Key)),
                    "Proficiency maps to registered RimWorld stats for "+name);
            }
            var rogue=new Progression{XP=355000};
            var pending=TrainingPreview.Compare(Caster,rogue,1,"Investigation","Investigation",true,"");
            var trained=new Progression();
            check(trained.Take(PathClass.Wizard,"Investigation","","") &&
                pending.SequenceEqual(TrainingPreview.Compare(Caster,trained,1,"","Investigation",true,"")) && rogue.Level==0,
                "First-level expertise previews the pending proficiency as already trained");
            for(int n=1;n<=7;n++){
                int projected=rogue.NextTrainingTier(PathClass.Rogue);
                if(n==7)check(rogue.NextTrainingTier(PathClass.Wizard)==2 && projected==3,
                    "Reliable Talent applies only when taking Rogue 7");
                check(rogue.Take(PathClass.Rogue,n==1?"Investigation":"","",n==3?"Thief":"") &&
                    rogue.TrainingTier(n)==projected,"Projected tier matches committed Rogue "+n);
            }
            build=new Progression{XP=355000};
            for(int n=1;n<=5;n++){
                check(build.Take(PathClass.Wizard,n==1?"Medicine":"","",n==3?"Evocation":"",null,n==4?"Skill Expert":""),
                    "Wizard training fixture "+n);
            }
            check(build.SetGrant("Origin","Skilled") && build.SetGrant("Skilled 1","Scouting") &&
                build.SetGrant("Skilled 2","Scholarship") && build.SetGrant("Skilled 3","Arcana"),
                "Preview begins with existing trap protection and research training");
            Invalidate();
            foreach(string grant in new[]{"Skill Expert","Expertise"}){
                var prior=build;
                string record=prior.Pack();
                var candidate=Progression.Unpack(record);
                check(candidate.SetGrant(grant,"Investigation"),"Preview "+grant+" on Investigation");
                string rows=string.Join("\n",TrainingPreview.Compare(Caster,prior,prior.TrainingTier(prior.Level),"","Investigation",grant=="Expertise","").Select(line=>line.ToString()));
                check(rows.Contains("→") && rows.Contains(DefDatabase<StatDef>.GetNamed("PawnTrapSpringChance").LabelCap.ToString()) &&
                    !rows.Contains("RR_Train"),"Projection contains localized stat changes for "+grant);
                int changed=0;
                foreach(string key in new[]{"PawnTrapSpringChance","ResearchSpeed","HackingStealth","HuntingStealth"}){
                    var stat=DefDatabase<StatDef>.GetNamedSilentFail(key);
                    check(stat!=null && Registry.Affected.Contains(stat),"Registered training stat "+key);
                    if(stat.Worker.IsDisabledFor(Caster))continue;
                    float before=Caster.GetStatValue(stat);
                    float preview=TrainingPreview.Value(Caster,stat,candidate.TrainingFactor(key));
                    check(build==prior && build.Pack()==record && Caster.GetStatValue(stat)==before,
                        "Preview leaves character record and live value unchanged for "+key);
                    build=candidate;
                    Invalidate();
                    float actual=Caster.GetStatValue(stat);
                    check(Math.Abs(actual-preview)<.0001f,$"{grant} {key} projected {preview}, applied {actual}");
                    if(key=="HuntingStealth")check(before==actual,"Investigation does not duplicate Scouting's hunting bonus");
                    else if(Math.Abs(actual-before)>.0001f)changed++;
                    build=prior;
                    Invalidate();
                }
                check(changed>0,"Preview checked an effective "+grant+" change");
                build=candidate;
                Invalidate();
            }
            check(TrainingPreview.Compare(Caster,build,build.TrainingTier(build.Level),"","Investigation",false,"Investigation").All(line=>line.direction==0),
                "Keeping the same expert training changes no stats");
        }finally{build=original;Invalidate();}
    }
    internal void ProbeBuildPlans(Action<bool,string> check){
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25,
            mustBeCapableOfViolence:true,allowPregnant:false));
        GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,6),Caster.Map);
        try{
            var c=p.GetComp<OriginComp>();
            c.ProbeTrainingValues(check);
            c.ProbeRetrainReplay(check);
            check(!c.HasPlan && !c.FollowPlan && c.CurrentPlan==null,"No implicit plan on an unassigned pawn");
            var plan=c.TrialRoute();
            var worker=Caster.GetComp<OriginComp>();
            if(worker.Build.Level==0 && worker.CanAdvance && !worker.HasPlan){
                bool wasDrafted=Caster.Drafted;
                Caster.drafter.Drafted=true;
                check(worker.AssignPlan(plan) && worker.FollowPlan,"Group assignment arms automatic first level");
                worker.CompTickInterval(250);
                check(worker.Build.Level==0,"Drafted template waits for availability");
                Caster.drafter.Drafted=false;
                worker.CompTickInterval(250);
                check(worker.Build.Level==1 && worker.Build.Origin=="Tough" && worker.FollowPlan &&
                    worker.Prepared("bolt") && worker.Prepared("shield"),"Undrafted worker starts a template without opening the class sheet");
                worker.SetPlan(null);Caster.drafter.Drafted=wasDrafted;
            }
            string key="RR Test "+Guid.NewGuid();
            BuildPresets.Colony.entries[key]=plan.Pack();
            c.SetPlan(BuildPlan.Read(BuildPresets.Colony.entries[key]));
            BuildPresets.Colony.entries.Remove(key);
            check(c.CurrentPlan?.Pack()==plan.Pack() && c.Build.Level==0 && !c.FollowPlan,"Plan copies survive preset deletion without granting levels");
            check(BuildPlan.Read("unknown~1~")==null && BuildPlan.Read(plan.Pack()+"~")==null,"Unknown plan records fail closed");
            string damaged=plan.Pack().Replace("Origin=Tough","Origin=MissingDefinition");
            check(damaged!=plan.Pack() && BuildPlan.Read(damaged)==null,"Unknown origin cannot fall back to a free automatic choice");
            check(BuildPlan.Read(plan.Pack().Replace("Origin=Tough","Origin=Tough,Origin=Tough"))==null &&
                BuildPlan.Read(plan.Pack()+",bolt")==null,"Duplicate grants and spell priorities are rejected");
            p.drafter.Drafted=true;
            check(!c.TakePlannedLevel() && c.Build.Level==0,"Drafted pawn cannot apply a planned spell loadout");
            p.drafter.Drafted=false;
            check(c.TakePlannedLevel() && c.Build.Wizard==1 && c.Build.Origin=="Tough" && c.Build.XP==0,"Free planned level grants only its own choices");
            check(c.Prepared("bolt") && c.Prepared("shield") && !c.AvailablePage(SpellLists.Index("fireball")),"Priority cantrip and rank one spell respect unlocks");
            check(!c.TakePlannedLevel() && c.Build.Level==1,"No automatic advance without earned XP");
            c.SetPlan(null);
            ClassWindow.TestTimeline(c,check);
            c.SetPlan(plan);
            c.FollowPlan=true;
            c.Build.XP=Experience.Total(8)+37;
            for(int i=2;i<=8;i++){
                c.AutoPlan();
                check(c.Build.Level==i && c.Build.XP==Experience.Total(8)-Experience.Total(i)+37,"Planned XP and level "+i);
                if(i==3)check(c.Build.Spent(0)+c.Build.Spent(1)+c.Build.Spent(2)+c.Build.Spent(3)+c.Build.Spent(4)+c.Build.Spent(5)==0,"No ASI before its source");
                if(i==4)check(c.Build.AssignedPoints==plan.route.AssignedPoints && c.Build.Points==0,"Queued ASI applied at the earned level");
                if(i==5)check(c.Prepared("fireball") && c.Preparation.Used<=c.Preparation.Total,"Rank three priority at Wizard 5");
            }
            check(c.Build.Subclass(PathClass.Fighter)=="Battle Master" && c.Build.Pick(8)=="Parry" &&
                c.Build.Training(PathClass.Fighter)=="Athletics" && !c.FollowPlan,"End of plan retains second class choices and stops");
            var wrong=new Progression();
            wrong.Take(PathClass.Fighter,"Athletics","Archery");
            wrong.SetGrant("Origin","Tough");
            check(!plan.Compatible(wrong) && plan.Next(c,wrong,true)==null,"Preset cannot replace existing classes");
            var draft=new Progression();
            draft.Take(PathClass.Wizard,"Arcana","","");
            draft.SetGrant("Origin","Magic Initiate");
            draft.FillSpellChoices();
            var magic=new BuildPlan(draft);
            check(magic.Next(c,new Progression())?.Pack()==draft.Pack(),"Magic Initiate spell choices survive replay");
            var conflict=new Progression();
            conflict.Take(PathClass.Wizard,"Scholarship","");
            conflict.SetGrant("Origin","Alert");
            string before=conflict.Pack();
            check(plan.Next(c,conflict,true)==null && conflict.Pack()==before,"No preset can overwrite a conflicting origin grant");
            string old=c.ClassRecord;
            c.RestoreClassRecord(old);
            check(c.ClassRecord==old && c.Build.Pack()==old && !c.FollowPlan,"Class records are independent of plan state");
            c.plannedBuild=damaged;
            c.FollowPlan=true;
            c.Build.XP=c.Build.Cost;
            before=c.Build.Pack();
            c.AutoPlan();
            check(!c.FollowPlan && c.Build.Pack()==before && c.plannedBuild==damaged,"Invalid plan pauses intact with all earned XP");
        }finally{p.Destroy();}
    }
}
internal sealed partial class ChoiceMenu
{
    internal void ApplyTestPreset(){
        var action=items.Single(x=>!x.Disabled).action;
        Close(false);
        action();
    }
}

public sealed partial class ClassWindow
{
    internal static void TestTimeline(OriginComp c,Action<bool,string> check){
        var w=new ClassWindow(c);
        string before=c.Build.Pack();
        w.OpenFeature(3,0);
        w.QueueTo(3);
        check(w.waypoint?.Next==3 && w.waypoint.NeedsSubclass && !c.HasPlan,
            "Timeline skips fixed gains and pauses at the first mandatory choice");
        w.DiscardRoute();
        check(!c.HasPlan && c.Build.Pack()==before,"Canceled route leaves all XP and ranks untouched");
        w.QueueTo(3);
        var pick=w.waypoint;
        pick.subclasses[(int)PathClass.Wizard]="Evocation";
        pick.Select(PathClass.Wizard);
        pick.ReviewChoices();
        check(c.FollowPlan && c.CurrentPlan?.route.Subclass(PathClass.Wizard)=="Evocation" &&
            c.Build.Pack()==before && w.QueuedThrough==3 && w.waypoint==null,"Confirmed forecast queues the choice with auto-level enabled");
        c.SetPlan(null);
    }
}

internal sealed partial class BuildPlanWindow
{
    internal void ProbePlanEdits(Action<bool,string> check){
        Store();
        check(owner.FollowPlan,"Editing a compatible route keeps automatic leveling on");
        Store(replace:true);
        check(owner.FollowPlan,"Importing a compatible preset enables auto-leveling");
        owner.FollowPlan=false;
        Store();
        check(!owner.FollowPlan,"Editing an opted-out route keeps automation off");
        owner.FollowPlan=true;
    }
    internal void ProbeTab(int index){tab=index;rightScroll=UnityEngine.Vector2.zero;}
}

public sealed partial class OriginComp
{
    void ProbeRetrainReplay(Action<bool,string> check){
        var d=new Progression{XP=355000};
        bool Reloads()=>Progression.Unpack(d.Pack()).Pack()==d.Pack();
        check(d.Take(PathClass.Rogue,"Scouting","","","Scouting") && d.SetGrant("Origin","Skilled") &&
            d.SetGrant("Skilled 1","Medicine") && d.SetGrant("Skilled 2","Arcana") && d.SetGrant("Skilled 3","Performance"),
            "Rogue class training precedes Skilled origin grants");
        d.RetrainPick(1,"Medicine");
        check(d.PickOptions(1).SequenceEqual(new[]{"Scouting"}) && d.Pick(1)=="Scouting" && Reloads(),
            "Rogue cannot retrain first expertise onto a later origin grant");
        d.RetrainSkill(PathClass.Rogue,"Investigation");
        check(d.Pick(1)=="Investigation" && d.IsExpert("Investigation") && Reloads(),
            "Class training transfers expertise and survives replay");
        check(d.Take(PathClass.Bard,"","") && d.Take(PathClass.Bard,"","","","Medicine") &&
            d.Take(PathClass.Bard,"Diplomacy","","Lore") && d.SetGrant("Lore proficiency","Scholarship"),
            "Bard can specialize in an earlier origin grant");
        check(d.PickOptions(3).Contains("Arcana") && !d.PickOptions(3).Contains("Scholarship") &&
            !d.PickOptions(3).Contains("Diplomacy") && d.SetGrant("Skilled 1","Survival") &&
            d.Pick(3)=="Survival" && !d.IsExpert("Medicine") && d.IsExpert("Survival") && Reloads(),
            "Skilled replacement carries Bard expertise without admitting future class or Lore choices");
        check(d.Take(PathClass.Bard,"","","","","Skill Expert") && d.SetGrant("Score Skill Expert","INT") &&
            d.SetGrant("Skill Expert","Athletics") && d.SetGrant("Expertise","Athletics") &&
            d.SetGrant("Skill Expert","Field Engineering") && d.Grant("Expertise")=="Field Engineering" && Reloads(),
            "Skill Expert can specialize in its own grant and keep expertise on replacement");
        check(d.SetGrant("Expertise","Scholarship") && d.SetGrant("Lore proficiency","Medicine") &&
            d.Grant("Expertise")=="Medicine" && d.IsExpert("Medicine") && Reloads(),
            "Replacing Lore training transfers granted expertise");
        check(d.Take(PathClass.Fighter,"","Archery") && d.Take(PathClass.Fighter,"","") &&
            d.Take(PathClass.Fighter,"Athletics","","Champion") && !d.GrantOptions("Expertise").Contains("Athletics") &&
            !d.SetGrant("Expertise","Athletics") && Reloads(),
            "Skill Expert cannot depend on a later multiclass training");
        d=new Progression{XP=355000};
        for(int rank=1;rank<=19;rank++)
            if(!d.Take(PathClass.Wizard,rank==1?"Scholarship":"","",rank==3?"Evocation":"",null,rank==19?"Boon of Skill":""))
                throw new Exception("Boon of Skill fixture at Wizard "+rank);
        check(d.Take(PathClass.Rogue,"","","","Investigation") && d.PickOptions(20).Contains("Animal Handling"),
            "Boon of Skill opens all proficiencies for later class expertise");
        d.RetrainPick(20,"Animal Handling");
        check(d.IsExpert("Animal Handling") && Reloads(),"Boon-only expertise survives retraining and reload");
    }
}
public sealed partial class GameProbe
{
    BuildPlanWindow plans;
    void PlanFrame(OriginComp c,Action<bool,string> check,Action<string> report,Action<string> shot){
        bool reload=GenCommandLine.CommandLineArgPassed("rimdndreload");
        if(frames==15){
            bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
            check("RR_Plans".Translate().ToString()==(zh?"成长规划":"Build plans"),"Build planner language "+LanguageDatabase.activeLanguage.folderName);
            var library=BuildPresets.Colony.entries;
            if(reload){
                c=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Select(p=>p.GetComp<OriginComp>()).Single(p=>p?.FollowPlan==true);
                check(c.Build.Level==1 && c.Build.Origin=="Tough" && c.Build.XP==17 && c.CurrentPlan?.route?.Level==8 &&
                    c.CurrentPlan.spells.Contains("fireball") && library.Values.Contains(c.CurrentPlan.Pack()),
                    "Saved route, auto-level, spells, preset, XP and first origin survived reload");
            }else{
                check(!c.HasPlan && !c.FollowPlan && library.Count==0,"Save without plans defaults to manual leveling");
                c.SetPlan(c.TrialRoute());
                library[zh?"战法师":"Battlemage"]=c.CurrentPlan.Pack();
                check(c.TakePlannedLevel(),"Commit first planned level for save");
                c.Build.XP=17;
                c.FollowPlan=true;
                GameDataSaveLoader.SaveGame("BuildPlan");
            }
            plans=new BuildPlanWindow(c);
            plans.ProbePlanEdits(check);
            Find.WindowStack.Add(plans);
        }
        if(frames==24)shot("BuildPlans");
        if(frames==28)plans.ProbeTab(1);
        if(frames==36)shot("PlannedASI");
        if(frames==40)plans.ProbeTab(2);
        if(frames==48)shot("PlanBook");
        if(frames==52){
            plans.Close();
            if(reload)c=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Select(p=>p.GetComp<OriginComp>()).Single(p=>p?.FollowPlan==true);
            var d=c.CurrentPlan.route;
            d.XP=d.Cost;
            Find.WindowStack.Add(new ClassWindow(c,d,_=>{}));
        }
        if(frames==60)shot("PlanNext");
        if(frames==64){
            Find.WindowStack.WindowOfType<ClassWindow>()?.Close();
            var unit=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Select(x=>x.GetComp<OriginComp>()).Single(x=>x?.FollowPlan==true);
            var timeline=new ClassWindow(unit);
            timeline.OpenFeature(9,0);
            Find.WindowStack.Add(timeline);
        }
        if(frames==74)shot("Timeline");
        if(frames==78)Find.WindowStack.WindowOfType<ClassWindow>()?.QueueTo(9);
        if(frames==88)shot("TimelineChoice");
        if(frames==94){
            Find.WindowStack.WindowOfType<ClassWindow>()?.Close();
            Find.Selector.ClearSelection();
            var workers=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Where(p=>p.GetComp<OriginComp>()?.Build.Level==0).Take(2).ToArray();
            check(workers.Length==2,"Two fresh workers for group assignment");
            foreach(var p in workers)Find.Selector.Select(p);
            var commands=workers.Select(p=>p.GetComp<OriginComp>().CompGetGizmosExtra().OfType<Command_Action>()
                .Single(x=>x.defaultLabel=="RR_AssignBuild".Translate())).ToArray();
            check(commands[0].GroupsWith(commands[1]),"Group shares the Assign build command");
            commands[0].action();
        }
        if(frames==104)shot("AssignBuild");
        if(frames==108){
            var menu=Find.WindowStack.WindowOfType<ChoiceMenu>();
            menu.ApplyTestPreset();
            check(Find.Selector.SelectedObjects.OfType<Pawn>().Count(p=>p.GetComp<OriginComp>()?.FollowPlan==true)==2,
                "One menu selection assigns both workers");
        }
        if(frames==115){report("Plan views complete");UnityEngine.Application.Quit();}
    }
}
