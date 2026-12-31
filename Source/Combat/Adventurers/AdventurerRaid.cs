using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;


namespace RimDND;

// Only the vanilla enemy incident's combat group is eligible. Never modify the
// global pawn generator, quest pawns, allied reinforcements or faction rosters.
[StaticConstructorOnStartup]
static class AdventurerRaid
{
    sealed class Scope
    {
        internal IncidentParms raid;
        internal PawnGroupMakerParms group;
        internal readonly HashSet<Pawn> fresh=new();
        internal readonly HashSet<OriginComp> deferred=new();
        internal float rounding;
        internal List<(PathClass path,int rank)> orders;
        internal RaidLevels levels;
        internal int share;
    }
    [ThreadStatic] static Scope current;

    static AdventurerRaid(){
        var h=new Harmony("rimrealms.adventurers");
        HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(AdventurerRaid),name);
        h.Patch(AccessTools.Method(typeof(IncidentWorker_Raid),"TryGenerateRaidInfo"),
            prefix:Hook(nameof(Begin)),postfix:Hook(nameof(Finish)),finalizer:Hook(nameof(Restore)));
        h.Patch(AccessTools.Method(typeof(IncidentParmsUtility),"GetDefaultPawnGroupMakerParms"),
            postfix:Hook(nameof(Observe)));
        h.Patch(AccessTools.Method(typeof(PawnGenerator),"GenerateNewPawnInternal"),postfix:Hook(nameof(Generated)));
        h.Patch(AccessTools.Method(typeof(PawnGroupMakerUtility),nameof(PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints)),
            postfix:new HarmonyMethod(typeof(AdventurerRaid),nameof(Compose)){priority=Priority.First});
        h.Patch(AccessTools.Method(typeof(IncidentWorker_RaidEnemy),"GetLetterText"),postfix:Hook(nameof(Roster)));
    }

    static void Begin(IncidentWorker_Raid __instance,IncidentParms __0,bool __2,out Scope __state){
        __state=current;
        int share=RimDndMod.Settings?.raidShare??0;
        current=!__2 && __instance is IncidentWorker_RaidEnemy && share>0 &&
            __0.quest==null && __0.questScriptDef==null && __0.questTag.NullOrEmpty() &&
            __0.pawnKind==null && !__0.raidForceOneDowned
            ?new Scope{raid=__0,share=share}:null;
    }
    // Edge arrivals can spawn before TryGenerateRaidInfo returns its roster.
    // Only that incident owns the first fit of its newly generated pawns.
    internal static bool DeferFit(OriginComp c){
        if(current?.group==null || !current.fresh.Contains(c.parent as Pawn))return false;
        current.deferred.Add(c);
        return true;
    }
    static void Restore(Scope __state){
        if(current!=null && current!=__state)
            foreach(var c in current.deferred)c.CloseFirstFit();
        current=__state;
    }

    static void Generated(Pawn __result){
        if(current?.group!=null && __result!=null)current.fresh.Add(__result);
    }
    static void Observe(IncidentParms __1,PawnGroupMakerParms __result){
        if(current==null || current.raid!=__1 || __result?.groupKind!=PawnGroupKindDefOf.Combat ||
            __result.forceOneDowned || __1.raidAgeRestriction!=null || __1.target is not Map map ||
            __result.faction?.def.humanlikeFaction!=true || !__result.faction.HostileTo(Faction.OfPlayer))return;
        current.group=__result;
        int level=RimDndMod.Settings.fixedRaidLevel;
        current.levels=level==0?RaidLevels.For(map):new RaidLevels(new[]{level});
    }
    static int Wanted(int seats)=>(int)Math.Floor(seats*current.share/100d+current.rounding);
    static bool Ordinary(PawnKindDef kind)=>!kind.factionLeader && kind.race.race.Humanlike &&
        (kind.pawnGroupDevelopmentStage??DevelopmentalStage.Adult)==DevelopmentalStage.Adult;

    // Only shorten an unconstrained combat list. A strategy with its own
    // mandatory roles keeps its complete roster and can spend spare points.
    static void Compose(float __0,PawnGroupMakerParms __2,ref IEnumerable<PawnGenOptionWithXenotype> __result){
        if(current?.group==null || current.group!=__2 || current.orders!=null || __result==null)return;
        var native=__result.ToList();
        __result=native;
        var rules=RimDndMod.Settings;
        current.orders=new();
        if(native.Count==0 || !AdventurerParty.Paths.Any(p=>rules.Weight(p)>0))return;
        Rand.PushState(Gen.HashCombineInt(GenTicks.TicksGame,__2.faction.loadID));
        try{
            current.rounding=Math.Min(.99999994f,Rand.Value);
            var seats=native.Where(x=>Ordinary(x.Option.kind)).ToList();
            int wanted=Wanted(seats.Count);
            if(wanted==0)return;
            for(int i=0;i<wanted;i++){
                var type=seats[i].Xenotype;
                var path=AdventurerParty.Draw(i,rules,type==null?null:Ancestry.Mapped(type),AdventurerParty.Paths);
                int rank=rules.fixedRaidLevel>0?rules.fixedRaidLevel:current.levels.Draw();
                current.orders.Add((path,rank));
            }
            if(rules.classCostPercent==0 || __2.raidStrategy!=RaidStrategyDefOf.ImmediateAttack)return;
            var bodies=new float[seats.Count+1];
            bodies[0]=native.Where(x=>!Ordinary(x.Option.kind)).Sum(x=>x.Cost);
            for(int i=0;i<seats.Count;i++)bodies[i+1]=bodies[i]+seats[i].Cost;
            var premiums=new float[wanted+1];
            bool adaptive=rules.fixedRaidLevel==0;
            var lower=new float[wanted+1];
            float scale=rules.classCostPercent/100f;
            // A smaller roster keeps the same prefix. Only try a lower
            // distribution if even the smallest legal group did not fit.
            for(int drop=0;drop<current.levels.ceiling;drop++){
                var target=new RaidPremium();
                var floor=new RaidPremium();
                for(int i=0;i<wanted;i++){
                    var (path,rank)=current.orders[i];
                    int level=Math.Max(1,rank-drop);
                    target.Add(seats[i].Cost,level,path);
                    floor.Add(seats[i].Cost,RaidPremium.Floor(level,adaptive),path);
                    premiums[i+1]=target.Total(scale);
                    lower[i+1]=floor.Total(scale);
                }
                for(int count=seats.Count;count>0 && Wanted(count)>0;count--){
                    int n=Wanted(count);
                    if(!RaidPremium.Fits(bodies[count]+premiums[n],bodies[count]+lower[n],__0,adaptive))continue;
                    int left=count;
                    __result=native.Where(x=>!Ordinary(x.Option.kind) || left-- > 0).ToList();
                    return;
                }
                if(!adaptive)break;
            }
        }finally{Rand.PopState();}
    }

    static bool Eligible(Pawn p)=>p!=null && current.fresh.Contains(p) && Ordinary(p.kindDef) && p.questTags.NullOrEmpty() && !p.Dead && !p.Downed && !p.IsPrisoner &&
        p.Faction==current.raid.faction && p.RaceProps.Humanlike && !p.IsMutant &&
        p.DevelopmentalStage==DevelopmentalStage.Adult && !p.WorkTagIsDisabled(WorkTags.Violent) &&
        RimDndMod.Included(p) && p.GetComp<OriginComp>() is { Active:false, HasForm:false };

    static void Finish(bool __result,List<Pawn> __1){
        if(!__result || current?.orders==null || current.orders.Count==0 || __1==null || __1.Count==0)return;
        Rand.PushState(Gen.HashCombineInt(__1[0].thingIDNumber,GenTicks.TicksGame));
        try{
            var pool=__1.Where(Eligible).ToList();
            pool.Shuffle();
            int wanted=Wanted(pool.Count);
            var rules=RimDndMod.Settings;
            float budget=current.group.points-__1.Sum(p=>p.kindDef.combatPower*(p.genes?.Xenotype?.combatPowerFactor??1f));
            if(rules.classCostPercent==0)budget=Math.Max(0,budget);
            var draws=new Dictionary<PathClass,int>();
            float Deliver(Pawn pawn,PathClass path,int rank,bool keepBody){
                // Cycle siblings before repeating a subclass in the same party.
                if(!draws.TryGetValue(path,out int draw))draw=Rand.Range(0,OriginComp.RaidBranchCount(path));
                var branch=OriginComp.RaidSubclass(path,draw);
                draws[path]=draw+1;
                var c=pawn.GetComp<OriginComp>();
                if(c.MakeAdventurer(path,rank,branch,raidArrival:true,keepBody:keepBody)){
                    c.FitNewAdventurer(destination:current.raid.target as Map);
                    c.raidSiege=current.raid.raidStrategy?.defName is "ImmediateAttackBreaching" or "ImmediateAttackBreachingSmart" or "ImmediateAttackSappers" or "Siege";
                }
                return c.IssuedGearPoints;
            }
            AdventurerParty.Plan(pool,wanted,current.levels,budget,rules,current.orders,Deliver);
        }finally{Rand.PopState();}
    }

    // Append to the vanilla warning rather than interrupting play with another letter.
    static void Roster(List<Pawn> __1,ref string __result){
        if(__1==null)return;
        var team=__1.Select(p=>p?.GetComp<OriginComp>()).Where(c=>c?.HostileAdventurer==true)
            .OrderByDescending(c=>c.Build.Level).ToArray();
        if(team.Length==0)return;
        var lead=team[0];
        var others=team.Skip(1).GroupBy(c=>c.Build.ClassAt(1))
            .Select(g=>g.Count()==1?DisplayText.Get(g.Key.ToString()):$"{DisplayText.Get(g.Key.ToString())} ×{g.Count()}");
        __result+=$"\n\n{"RR_RaidRoster".Translate(team.Length)}   ·   {((Pawn)lead.parent).LabelShortCap}, {lead.VisitorClass}";
        string subclass=lead.Build.Subclass(lead.Build.ClassAt(1));
        if(lead.RevealBuild && !string.IsNullOrEmpty(subclass))__result+=" ("+DisplayText.Specialization(lead.Build.ClassAt(1),subclass)+")";
        if(team.Length>1)__result+="\n"+string.Join("   ·   ",others);
    }
}
