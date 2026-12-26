using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    SummonedPawn unseenServant;
    bool HasServant=>unseenServant is {Destroyed:false,Dead:false};
    internal bool OwnsServant(SummonedPawn pawn)=>unseenServant==pawn;
    internal void ForgetServant(SummonedPawn pawn){
        if(OwnsServant(pawn))unseenServant=null;
    }
    void ExposeServant(){
        Scribe_References.Look(ref unseenServant,"rrUnseenServant");
    }
    bool SummonServant(){
        if(HasServant || !Caster.Spawned || Caster.Dead || Caster.Faction!=Faction.OfPlayer)return false;
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).Where(c=>c.InBounds(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true))
            .DefaultIfEmpty(Caster.Position).First();
        unseenServant=SummonedPawn.Conjure(Caster,cell);
        return HasServant;
    }
}

// HearClamor also alerts a pawn's lord. Skip just the disturbance check
// before it records its 300-tick cooldown and the SleepDisturbed memory.
[StaticConstructorOnStartup]
static class ServantSleep
{
    static ServantSleep(){
        var check=AccessTools.DeclaredMethod(typeof(Pawn),"CheckForDisturbedSleep",new[]{typeof(Pawn)});
        if(check==null || check.IsStatic || check.ReturnType!=typeof(void)){
            Log.Warning("[RimRealms] Unrecognized sleep check. Using vanilla sleep disturbances.");
            return;
        }
        new Harmony("rimrealms.unseenservant").Patch(check,
            prefix:new HarmonyMethod(typeof(ServantSleep),nameof(AllowDisturbance)));
    }
    static bool AllowDisturbance(Pawn __0)=>__0 is not SummonedPawn {IsUnseenServant:true};
}
