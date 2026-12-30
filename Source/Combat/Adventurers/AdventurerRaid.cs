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
        internal float reserve;
        internal RaidLevels levels;
        internal int frequency;
    }
    [ThreadStatic] static Scope current;

    static AdventurerRaid(){
        var h=new Harmony("rimrealms.adventurers");
        HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(AdventurerRaid),name);
        h.Patch(AccessTools.Method(typeof(IncidentWorker_Raid),"TryGenerateRaidInfo"),
            prefix:Hook(nameof(Begin)),postfix:Hook(nameof(Finish)),finalizer:Hook(nameof(Restore)));
        h.Patch(AccessTools.Method(typeof(IncidentParmsUtility),"GetDefaultPawnGroupMakerParms"),
            postfix:Hook(nameof(Reserve)));
        h.Patch(AccessTools.Method(typeof(IncidentWorker_RaidEnemy),"GetLetterText"),postfix:Hook(nameof(Roster)));
    }

    static void Begin(IncidentWorker_Raid __instance,IncidentParms __0,bool __2,out Scope __state){
        __state=current;
        int frequency=RimDndMod.Settings?.raiderFrequency??0;
        current=!__2 && __instance is IncidentWorker_RaidEnemy && frequency>0 &&
            __0.quest==null && __0.questScriptDef==null && __0.questTag.NullOrEmpty() &&
            __0.pawnKind==null && !__0.raidForceOneDowned
            ?new Scope{raid=__0,frequency=frequency}:null;
    }
    static void Restore(Scope __state)=>current=__state;

    static void Reserve(IncidentParms __1,PawnGroupMakerParms __result){
        if(current==null || current.raid!=__1 || current.reserve>0 || __result==null ||
            __result.groupKind!=PawnGroupKindDefOf.Combat || __result.forceOneDowned ||
            __result.points<400 || __1.raidAgeRestriction!=null ||
            __result.faction?.def.humanlikeFaction!=true || !__result.faction.HostileTo(Faction.OfPlayer))return;
        if(__1.target is not Map map)return;
        current.levels=RaidLevels.For(map);
        current.reserve=current.levels.Reserve(__result.points,current.frequency);
        __result.points-=current.reserve;
    }

    static bool Eligible(Pawn p)=>p!=null && !p.Dead && !p.Downed && !p.IsPrisoner &&
        p.Faction==current.raid.faction && p.RaceProps.Humanlike && !p.IsMutant &&
        p.DevelopmentalStage==DevelopmentalStage.Adult && !p.WorkTagIsDisabled(WorkTags.Violent) &&
        RimDndMod.Included(p) && p.GetComp<OriginComp>() is { Active:false, HasForm:false };

    static void Finish(bool __result,List<Pawn> __1){
        if(!__result || current==null || current.reserve<=0 || __1==null || __1.Count==0)return;
        Rand.PushState(Gen.HashCombineInt(__1[0].thingIDNumber,GenTicks.TicksGame));
        try{
            var pool=__1.Where(Eligible).ToList();
            pool.Shuffle();
            int wanted=GenMath.RoundRandom(pool.Count/(float)RaidLevels.Divisor(current.frequency));
            var draws=new Dictionary<PathClass,int>();
            foreach(var member in AdventurerParty.Plan(pool,wanted,current.levels,current.reserve)){
                // Cycle siblings before repeating a subclass in the same party.
                if(!draws.TryGetValue(member.path,out int draw))draw=Rand.Range(0,OriginComp.RaidBranchCount(member.path));
                var branch=OriginComp.RaidSubclass(member.path,draw);
                draws[member.path]=draw+1;
                var c=member.pawn.GetComp<OriginComp>();
                if(c.MakeAdventurer(member.path,member.rank,branch,raidArrival:true)){
                    c.FitNewAdventurer(destination:current.raid.target as Map);
                    c.raidSiege=current.raid.raidStrategy?.defName is "ImmediateAttackBreaching" or "ImmediateAttackBreachingSmart" or "ImmediateAttackSappers" or "Siege";
                }
            }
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
