using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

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
        float fraction=current.frequency switch{1=>.07f,2=>.12f,_=>.24f};
        current.reserve=Math.Min(__result.points-350,__result.points*fraction);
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
            int divisor=current.frequency switch{1=>10,2=>5,_=>2};
            int wanted=GenMath.RoundRandom(pool.Count/(float)divisor);
            int cap=Math.Clamp((int)(current.raid.points/400),1,6);
            float left=current.reserve;
            for(int i=0;i<pool.Count && wanted>0;i++){
                var p=pool[i];
                float power=p.kindDef.combatPower;
                int rank=cap;
                float cost=0;
                while(rank>0){
                    cost=Math.Max(10*rank,Experience.RaidCost(power,rank)-power);
                    if(cost<=left/Math.Min(wanted,pool.Count-i))break;
                    rank--;
                }
                if(rank==0)continue;
                C path=Rand.Range(0,4) switch{
                    0=>C.Wizard,1=>C.Cleric,2 when p.equipment?.Primary?.def.IsRangedWeapon!=true=>C.Barbarian,_=>C.Fighter
                };
                if(!p.GetComp<OriginComp>().MakeAdventurer(path,rank))continue;
                left-=cost;
                wanted--;
            }
        }finally{Rand.PopState();}
    }
}
