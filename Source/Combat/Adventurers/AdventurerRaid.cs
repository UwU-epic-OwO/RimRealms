using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;


namespace RimDND;

// Reserve a standard roster before applying small-party relief. Otherwise
// points saved on training buy extra shooters against the smallest parties.
internal readonly struct RaidDistribution
{
    internal readonly RaidLevels levels;
    readonly double share,width,offset;
    readonly float scale;
    readonly bool adaptive;
    internal static double Growth(int level)=>.1+.9*(level-1)/19;
    internal static double Width(int count)=>(Math.Clamp(count,1,4)+2)/6d;
    internal RaidDistribution(RaidLevels defenders,Options rules,float roll){
        levels=rules.fixedRaidLevel==0?defenders:new RaidLevels(new[]{rules.fixedRaidLevel});
        scale=rules.classCostPercent/100f;
        adaptive=rules.fixedRaidLevel==0;
        share=rules.raidShare/100d*Growth(defenders.party);
        width=Width(defenders.defenders);
        offset=Math.Min(.99999994f,roll);
    }
    internal int Reserved(int seats)=>(int)Math.Floor(seats*share+offset);
    internal int Delivered(int seats)=>(int)Math.Floor(seats*share*width+offset);

    // Both the native body cost and training bill grow with the prefix.
    // Stop at the first overflow. Only lower draws if no legal prefix fits.
    internal int Fit(float[] costs,float protectedCost,List<(PathClass path,int rank)> orders,float budget){
        for(int drop=0;drop<(adaptive?levels.ceiling:1);drop++){
            float bodies=protectedCost;
            var target=new RaidPremium();
            var floor=new RaidPremium();
            int best=0,charged=0;
            for(int count=1;count<=costs.Length;count++){
                bodies+=costs[count-1];
                int wanted=Reserved(count);
                if(wanted==0)continue;
                if(charged<wanted){
                    var (path,rank)=orders[charged];
                    int level=Math.Max(1,rank-drop);
                    target.Add(costs[charged],level,path);
                    floor.Add(costs[charged],RaidPremium.Floor(level,adaptive),path);
                    charged++;
                }
                if(!RaidPremium.Fits(bodies+target.Total(scale),bodies+floor.Total(scale),budget,adaptive))break;
                best=count;
            }
            if(best>0)return best;
        }
        return costs.Length;
    }
}

// Only the vanilla enemy incident's combat group is eligible. Never modify the
// global pawn generator, quest pawns, allied reinforcements or faction rosters.
[StaticConstructorOnStartup]
static class AdventurerRaid
{
    sealed class Scope
    {
        internal IncidentParms raid;
        internal bool ordinary;
        internal PawnGroupMakerParms group;
        internal readonly HashSet<Pawn> fresh=new();
        internal readonly HashSet<OriginComp> deferred=new();
        internal RaidDistribution distribution;
        internal List<(PathClass path,int rank)> orders;
        internal RaidLevels defenders;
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
        current=__instance is IncidentWorker_RaidEnemy ? new Scope{
            raid=__0,
            ordinary=!__2 && __0.quest==null && __0.questScriptDef==null && __0.questTag.NullOrEmpty() &&
                __0.pawnKind==null && !__0.raidForceOneDowned
        }:null;
    }
    // Vanilla may resolve the faction after Begin. Use the actual definition
    // owner, including for ancestry draws before the first pawn exists.
    static bool Protected(Faction faction)=>RimDndMod.Settings?.onlyRimRealmsRaids==true &&
        faction?.def.modContentPack!=RimDndMod.Instance.Content;
    internal static bool SkipAncestry(Faction faction)=>current!=null && Protected(faction);

    static bool CanTrain(Faction faction){
        return current.ordinary && RimDndMod.Settings?.raidShare>0 && !Protected(faction);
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
            __result.faction?.def.humanlikeFaction!=true || !__result.faction.HostileTo(Faction.OfPlayer) ||
            !CanTrain(__result.faction))return;
        current.group=__result;
        current.defenders=RaidLevels.For(map);
    }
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
            var distribution=current.distribution=new RaidDistribution(current.defenders,rules,Rand.Value);
            var seats=native.Where(x=>Ordinary(x.Option.kind)).ToList();
            int wanted=distribution.Reserved(seats.Count);
            if(wanted==0)return;
            for(int i=0;i<wanted;i++){
                var type=seats[i].Xenotype;
                var path=AdventurerParty.Draw(i,rules,type==null?null:Ancestry.Mapped(type),AdventurerParty.Paths);
                int rank=rules.fixedRaidLevel>0?rules.fixedRaidLevel:distribution.levels.Draw();
                current.orders.Add((path,rank));
            }
            if(rules.classCostPercent==0 || __2.raidStrategy!=RaidStrategyDefOf.ImmediateAttack)return;
            float protectedCost=native.Where(x=>!Ordinary(x.Option.kind)).Sum(x=>x.Cost);
            int left=distribution.Fit(seats.Select(x=>x.Cost).ToArray(),protectedCost,current.orders,__0);
            if(left<seats.Count)__result=native.Where(x=>!Ordinary(x.Option.kind) || left-- > 0).ToList();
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
            int wanted=current.distribution.Delivered(pool.Count);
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
            AdventurerParty.Plan(pool,wanted,current.distribution.levels,budget,rules,current.orders,Deliver);
        }finally{Rand.PopState();}
    }

    // Append to the vanilla warning rather than interrupting play with another letter.
    static void Roster(List<Pawn> __1,ref string __result){
        if(__1==null || Protected(__1.FirstOrDefault()?.Faction))return;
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
