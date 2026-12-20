using System;
using HarmonyLib;
using RimWorld.Planet;
using Verse;

namespace RimDND;

// Giddy-Up remounts reserved animals when an entering caravan has spawned.
// A caravan split can leave the rider and reserved mount in different groups.
// Discard only invalid RimRealms pairs before the provider reads that reservation.
[StaticConstructorOnStartup]
internal static class CaravanRiding
{
    static CaravanRiding(){
        if(!DragonRiding.Available)return;
        var entry=AccessTools.Method(typeof(CaravanEnterMapUtility),nameof(CaravanEnterMapUtility.Enter),
            new[]{typeof(Caravan),typeof(Map),typeof(Func<Pawn,IntVec3>),typeof(CaravanDropInventoryMode),typeof(bool)});
        new Harmony("rimrealms.caravanriding").Patch(entry,
            prefix:new HarmonyMethod(typeof(CaravanRiding),nameof(BeforeEntry)));
    }

    static bool Managed(Pawn p)=>p!=null && (p is SummonedPawn {IsSteed:true} || SkywyrmComp.IsNative(p));
    static void BeforeEntry(Caravan __0){
        if(__0?.IsPlayerControlled!=true)return;
        foreach(var pawn in __0.PawnsListForReading){
            if(Managed(pawn)){
                var rider=DragonRiding.ReservedBy(pawn);
                if(rider!=null && (!__0.ContainsPawn(rider) || rider.Downed || rider.Dead ||
                    pawn.Downed || pawn.Dead || pawn is SummonedPawn {SteedLost:true}))
                    DragonRiding.Release(pawn);
            }else if(pawn.IsColonist){
                var mount=DragonRiding.ReservedMount(pawn);
                if(Managed(mount) && !__0.ContainsPawn(mount) && DragonRiding.ReservedBy(mount)==pawn)
                    DragonRiding.Release(mount);
            }
        }
    }
}
