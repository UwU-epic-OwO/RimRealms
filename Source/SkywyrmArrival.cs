using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class SkywyrmArrival : IncidentWorker
{
    static PawnKindDef Kind=>PawnKindDef.Named("RimRealms_WildSkywyrm");

    static bool Suitable(Map map){
        if(!RimDndMod.Settings.wildDragons || map==null || !map.IsPlayerHome ||
            !map.Tile.Valid || map.Tile.LayerDef!=PlanetLayerDefOf.Surface ||
            GenHostility.AnyHostileActiveThreatToPlayer(map))return false;
        var race=Kind.race;
        return map.mapTemperature.OutdoorTemp is >=0f and <=35f &&
            map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(race) &&
            !map.mapPawns.AllPawnsSpawned.Any(p=>p.def==race && p.Faction==null);
    }

    protected override bool CanFireNowSub(IncidentParms parms)=>
        base.CanFireNowSub(parms) && Suitable(parms.target as Map);

    protected override bool TryExecuteWorker(IncidentParms parms){
        if(parms.target is not Map map || !Suitable(map) ||
            !RCellFinder.TryFindRandomPawnEntryCell(out var cell,map,0f,false,
                c=>c.Standable(map) && !c.Roofed(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null))
            return false;
        var dragon=PawnGenerator.GeneratePawn(new PawnGenerationRequest(Kind,null,tile:map.Tile,
            forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
            fixedBiologicalAge:Rand.Range(3f,15f)));
        GenSpawn.Spawn(dragon,cell,map);
        // As with passing thrumbos, vanilla owns the migration timer and resets
        // the animal's mind state on taming. No forced removal or despawn.
        dragon.mindState.exitMapAfterTick=GenTicks.TicksGame+Rand.RangeInclusive(90000,150000);
        SendStandardLetter(parms,dragon);
        return true;
    }
}
