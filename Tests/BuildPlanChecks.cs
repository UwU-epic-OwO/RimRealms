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
    internal void ProbeBuildPlans(Action<bool,string> check){
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25,
            mustBeCapableOfViolence:true,allowPregnant:false));
        GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,6),Caster.Map);
        try{
            var c=p.GetComp<OriginComp>();
            check(!c.HasPlan && !c.FollowPlan && c.CurrentPlan==null,"No implicit plan on an unassigned pawn");
            var plan=c.TrialRoute();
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
internal sealed partial class BuildPlanWindow
{
    internal void ProbePlanEdits(Action<bool,string> check){
        Store();
        check(owner.FollowPlan,"Editing a compatible route keeps automatic leveling on");
        Store(replace:true);
        check(!owner.FollowPlan,"Importing a route leaves automation off");
        owner.FollowPlan=true;
    }
    internal void ProbeTab(int index){tab=index;rightScroll=UnityEngine.Vector2.zero;}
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
        if(frames==66){report("Plan views complete");UnityEngine.Application.Quit();}
    }
}
