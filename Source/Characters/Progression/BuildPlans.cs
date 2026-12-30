using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// A preset is an independent snapshot. Saving a revision never changes the
// route followed by another colonist, or the classes a pawn already earned.
public sealed class BuildPresets : GameComponent
{
    internal Dictionary<string,string> entries=new();
    internal static BuildPresets Colony=>Current.Game.GetComponent<BuildPresets>();
    public BuildPresets(Game game){}
    public override void ExposeData(){
        Scribe_Collections.Look(ref entries,"rrBuildPresets",LookMode.Value,LookMode.Value);
        entries??=new();
    }
}

internal sealed class BuildPlan
{
    internal readonly Progression route;
    internal readonly List<string> spells=new();
    internal string order;
    internal BuildPlan(Progression draft){
        route=draft;
        order=draft.AssignedPoints;
    }

    // The class packet stores the totals. Preserve allocation order separately
    // so the first two ASI points are applied before later improvements.
    internal string Pack()=>route.Pack()+"~"+order+"~"+string.Join(",",spells);
    internal static BuildPlan Read(string value){
        if(string.IsNullOrEmpty(value))return null;
        var parts=value.Split('~');
        if(parts.Length!=3)return null;
        try{
            var p=Progression.Unpack(parts[0]);
            if(p.Level==0 || p.Pack()!=parts[0] || p.HasPending ||
                !parts[1].OrderBy(c=>c).SequenceEqual(p.AssignedPoints))return null;
            var result=new BuildPlan(p){order=parts[1]};
            if(parts[2]!="")result.spells.AddRange(parts[2].Split(','));
            if(result.spells.Any(id=>SpellLists.Index(id)<0) || result.spells.Distinct().Count()!=result.spells.Count)return null;
            return result;
        }catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or IndexOutOfRangeException or OverflowException){
            return null;
        }
    }
    internal bool Compatible(Progression current)=>current.Follows(route);
    internal bool Allocate(OriginComp owner,int stat){
        if((uint)stat>=6 || route.Points==0 || RimDndMod.Settings.mode==WorldMode.Neutral)return false;
        int[] scores=Enumerable.Range(0,6).Select(i=>owner.ChoiceScore(route,i)).ToArray();
        var inc=new int[6];
        inc[stat]=1;
        if(!route.Spend(scores,inc))return false;
        order+=(char)('0'+stat);
        return true;
    }
    internal Progression Next(OriginComp owner,Progression prior,bool preview=false){
        if(prior.Level>=route.Level || !Compatible(prior) || !preview && prior.XP<prior.Cost)return null;
        var d=Progression.Unpack(prior.Pack());
        if(preview)d.XP=d.Cost;
        if(!d.PlanLevel(route))return null;
        if(d.Points>0 && order.Length!=0 && RimDndMod.Settings.mode!=WorldMode.Neutral){
            var assigned=prior.AssignedPoints.ToList();
            int[] inc=new int[6],scores=new int[6];
            int left=d.Points;
            foreach(char c in order){
                if(assigned.Remove(c))continue;
                inc[c-'0']++;
                if(--left==0)break;
            }
            if(left!=d.Points){
                for(int i=0;i<6;i++)scores[i]=owner.ChoiceScore(d,i);
                if(!d.Spend(scores,inc))return null;
            }
        }
        for(int i=0;i<6;i++)
            if(d.Spent(i)>prior.Spent(i) && owner.ChoiceScore(d,i)>d.AllocationCap(i))return null;
        return d;
    }
}

public sealed partial class Progression
{
    internal string AssignedPoints=>string.Concat(Enumerable.Range(0,6).Select(i=>new string((char)('0'+i),spent[i])));
    internal void UndoPlannedPoint(int i){
        if(spent[i]>0){spent[i]--;Points++;}
    }
    internal bool Follows(Progression goal){
        if(Level>goal.Level || Style!="" && Style!=goal.Style || HasPending)return false;
        for(int i=1;i<=Level;i++)
            if(ClassAt(i)!=goal.ClassAt(i) || Pick(i)!=goal.Pick(i) || FeatAt(i)!=goal.FeatAt(i))return false;
        foreach(var path in Classes)
            if(Rank(path)>=3 && Subclass(path)!=goal.Subclass(path) ||
               Training(path)!="" && Training(path)!=goal.Training(path))return false;
        for(int i=0;i<6;i++)if(spent[i]>goal.spent[i])return false;
        return grants.All(p=>goal.Grant(p.Key)==p.Value);
    }
    // Replay through the ordinary level rules. Never transplant a preset's
    // XP, later choices, ability totals, or pre-rework grandfathered grants.
    internal bool PlanLevel(Progression goal){
        int n=Level+1;
        var c=goal.ClassAt(n);
        string training=NeedsTraining(c)?goal.Training(c):"";
        string style=c==PathClass.Fighter && Fighter==0?goal.Style:"";
        string sub=Rank(c)==2?goal.Subclass(c):"";
        if(Rank(c)==18 && goal.FeatAt(n)=="")return false;
        if(!Take(c,training,style,sub,goal.Pick(n),goal.FeatAt(n)))return false;
        var grantsLeft=goal.grants.Where(p=>!grants.ContainsKey(p.Key)).ToDictionary(p=>p.Key,p=>p.Value);
        return RestoreGrants(grantsLeft) && Follows(goal);
    }
}

public sealed partial class OriginComp
{
    string plannedBuild;
    internal bool FollowPlan;
    internal BuildPlan CurrentPlan=>BuildPlan.Read(plannedBuild);
    internal bool HasPlan=>!string.IsNullOrEmpty(plannedBuild);
    internal void StorePlan(BuildPlan plan,bool replace=false){
        bool auto=replace || !HasPlan || FollowPlan || CurrentPlan?.route.Level<=Build.Level;
        SetPlan(plan);
        FollowPlan=auto && plan!=null && plan.route.Level>Build.Level && !HasRecruitRebuild && plan.Compatible(Build);
    }
    internal void SetPlan(BuildPlan plan){
        plannedBuild=plan?.Pack();
        FollowPlan=false;
    }
    void ExposePlan(){
        if(Scribe.mode==LoadSaveMode.Saving && !HasPlan)return;
        Scribe_Values.Look(ref plannedBuild,"rrBuildPlan");
        Scribe_Values.Look(ref FollowPlan,"rrAutoLevel");
        if(!HasPlan)FollowPlan=false;
    }
    internal bool PlanAvailable=>CanAdvance && !HasRecruitRebuild && !Caster.Drafted && !Caster.Downed &&
        Caster.Awake() && !Caster.InMentalState && !HasForm && !CastingSpell;
    internal bool TakePlannedLevel(){
        if(!PlanAvailable || !Earned)return false;
        var plan=CurrentPlan;
        var d=plan?.Next(this,Build);
        if(d==null || !ApplyChoices(d,Build.Pack(),false))return false;
        PlanLoadout(plan.spells);
        if(Build.Level>=plan.route.Level)FollowPlan=false;
        return true;
    }
    void AutoPlan(){
        if(!PlanAvailable || (!HasClassLevels && AdventureRules.Now.badges))return;
        bool advanced=TakePlannedLevel();
        if(!advanced)FollowPlan=false;
        if(advanced && FollowPlan)return;
        Messages.Message(advanced?"RR_PlanGained".Translate(Caster.LabelShortCap,Build.Level,DisplayText.Get(Build.ClassAt(Build.Level).ToString())):
            "RR_PlanPaused".Translate(Caster.LabelShortCap),Caster,
            advanced?MessageTypeDefOf.PositiveEvent:MessageTypeDefOf.CautionInput,false);
    }

    // Earlier priorities win. Use the live book's unlock, class-capacity and
    // swap rules. Never remove a page until the replacement is known to fit.
    internal void PlanLoadout(IEnumerable<string> priorities){
        var keep=new HashSet<int>();
        foreach(string id in priorities){
            int i=SpellLists.Index(id);
            if(i<0 || !AvailablePage(i) || AlwaysReady(i))continue;
            if(!Prepared(id) && !ChangePage(i)){
                for(int j=Pages.Length-1;j>=0;j--){
                    if(keep.Contains(j) || !AvailablePage(j) || !Prepared(Pages[j].id) || AlwaysReady(j))continue;
                    if(SwapPrepared(i,j))break;
                }
            }
            if(Prepared(id))keep.Add(i);
        }
    }
}
