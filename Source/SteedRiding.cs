using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class SummonedPawn
{
    internal bool IsSteed=>SpiritId is "steed" or "phantom";
    internal bool SteedLost=>IsSteed && (Expired || Downed || Faction!=RimWorld.Faction.OfPlayer ||
        summoner==null || summoner.Destroyed || summoner.Dead || summoner.Faction!=RimWorld.Faction.OfPlayer ||
        summoner.GetComp<OriginComp>()?.Spirit(SpiritId)!=this);

    void ReleaseSteed(){
        DragonRiding.Release(this);
        if(Spawned || this.GetCaravan() is not Caravan party)return;
        // Preserve the original item stacks even if losing a pack animal
        // leaves the caravan over its weight limit.
        if(inventory?.innerContainer.Count>0)
            CaravanInventoryUtility.MoveAllInventoryToSomeoneElse(this,party.PawnsListForReading,new List<Pawn>{this});
        if(party.ContainsPawn(this))party.RemovePawn(this);
    }
}
