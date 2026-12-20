using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class SkywyrmArrival : IncidentWorker
{
    const string Fire="RimRealms_WildSkywyrm",Frost="RimRealms_FrostSkywyrm",
        Storm="RimRealms_StormSkywyrm",Venom="RimRealms_VenomSkywyrm";
    static readonly string[] Kinds={Fire,Frost,Storm,Venom};

    // Relative weights within a single visit. Unrecognized biomes still
    // get a temperature-driven mix. Leave a margin inside each comfort band.
    internal static float Weight(string kindName,string biomeName,float temp){
        var b=biomeName?.ToLowerInvariant()??"";
        bool cold=b.Contains("tundra") || b.Contains("icesheet") || b.Contains("seaice") ||
            b.Contains("boreal") || b.Contains("glacier") || b.Contains("snow");
        bool dry=b.Contains("arid") || b.Contains("desert") || b.Contains("volcan") || b.Contains("badland");
        bool wet=b.Contains("swamp") || b.Contains("marsh") || b.Contains("jungle") ||
            b.Contains("tropical") || b.Contains("rainforest") || b.Contains("mangrove");
        return kindName switch{
            Fire when temp is >=0 and <=50=>(dry?8:1)*(temp>=25?3:1),
            Frost when temp is >=-60 and <=20=>(cold?8:1)*(temp<=5?3:1),
            Storm when temp is >=-20 and <=40=>(!cold && !dry && !wet?4:1)*(temp is >=6 and <=24?2:1),
            Venom when temp is >=10 and <=50=>(wet?8:1)*(temp>=20?3:1),
            _=>0
        };
    }
    static float VisitWeight(Map map,string name){
        float weight=Weight(name,map.Biome.defName,map.mapTemperature.OutdoorTemp);
        return weight>0 && map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(PawnKindDef.Named(name).race)?weight:0;
    }

    internal static bool BlocksVisit(Pawn p,bool allowOverlap)=>p.Faction==null &&
        (p.GetComp<SkywyrmComp>()!=null || !allowOverlap && p is not SummonedPawn && Creatures.Of(p).ExternalDragon);

    static bool Suitable(Map map){
        if(!ModsConfig.IsActive("rimrealms.bestiary") || !RimDndMod.Settings.wildDragons || map==null || !map.IsPlayerHome ||
            !map.Tile.Valid || map.Tile.LayerDef!=PlanetLayerDefOf.Surface ||
            GenHostility.AnyHostileActiveThreatToPlayer(map))return false;
        return !map.Biome.inVacuum && !map.IsPocketMap &&
            !map.mapPawns.AllPawnsSpawned.Any(p=>BlocksVisit(p,RimDndMod.Settings.overlapDragons));
    }

    protected override bool CanFireNowSub(IncidentParms parms)=>
        base.CanFireNowSub(parms) && parms.target is Map map && Suitable(map) &&
            Kinds.Any(name=>VisitWeight(map,name)>0);

    protected override bool TryExecuteWorker(IncidentParms parms){
        if(parms.target is not Map map || !Suitable(map) ||
            !Kinds.TryRandomElementByWeight(name=>VisitWeight(map,name),out var kind) ||
            !RCellFinder.TryFindRandomPawnEntryCell(out var cell,map,0f,false,
                c=>c.Standable(map) && !c.Roofed(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null))
            return false;
        var dragon=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),null,tile:map.Tile,
            forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
            fixedBiologicalAge:Rand.Range(3f,15f)));
        GenSpawn.Spawn(dragon,cell,map);
        // As with passing thrumbos, vanilla owns the migration timer and resets
        // the animal's mind state on taming. No forced removal or despawn.
        dragon.mindState.exitMapAfterTick=GenTicks.TicksGame+Rand.RangeInclusive(90000,150000);
        SendStandardLetter(parms,dragon,new NamedArgument(kind==Fire?"fire-breathing skywyrm":dragon.def.label,"WYRM"));
        return true;
    }
}
