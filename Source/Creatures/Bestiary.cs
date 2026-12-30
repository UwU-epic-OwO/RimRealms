using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// One entry per species. A provider owns the whole pawn, including its body,
// attacks and AI. A selected alternative never inherits the other race's comps.
public sealed class BestiaryEntryDef : Def
{
    public PawnKindDef native;
    public string concept;
    public List<string> habitats=new();
    public float wildlifeWeight,visitWeight,encounterWeight=1,dungeonWeight;
    public int minVisitors=1,maxVisitors=1;
    internal PawnKindDef alternative;
    internal bool ambiguous;
    internal int Mode(Options options)=>options.monsterChoices.TryGetValue(defName,out var n)?Math.Clamp(n,0,2):0;
    internal PawnKindDef Resolve(Options options)=>Mode(options) switch{
        2=>null,1=>native,_=>ambiguous?null:alternative??native
    };

    internal void FindProvider(){
        var providers=DefDatabase<PawnKindDef>.AllDefsListForReading.Where(k=>
            k.race!=native.race && (k.RaceProps?.Animal==true || concept=="Mimic" && k.RaceProps?.Humanlike==false) && k.combatPower>0 &&
            string.Equals(Creatures.Mapping(k.race)?.concept,concept,StringComparison.OrdinalIgnoreCase))
            .GroupBy(k=>k.race).Select(g=>g.OrderByDescending(k=>k.defName==k.race.defName || k.defName=="DankPyon_RusticMimic_WoodLog")
            .ThenBy(k=>k.defName,StringComparer.Ordinal).First()).ToList();
        // Unknown exact name matches are a reason to suppress a duplicate,
        // never permission to put an unverified pawn in a hostile encounter.
        bool unknown=DefDatabase<PawnKindDef>.AllDefsListForReading.Any(k=>
            k.race!=native.race && k.RaceProps?.Animal==true && Creatures.Mapping(k.race)==null &&
            string.Equals(k.race.defName.Split('_').Last(),concept.Replace(" ",""),StringComparison.OrdinalIgnoreCase));
        alternative=providers.Count==1?providers[0]:null;
        ambiguous=providers.Count>1 || providers.Count==0 && unknown;
    }
    internal string Description(Options o){
        var k=Resolve(o);
        if(k==null)return Mode(o)==2?"Excluded from Bestiary encounters.":"An overlapping animal has no unique provider. Bestiary will skip this species.";
        var source=k==native?"RimRealms":k.race.modContentPack.Name;
        var role=encounterWeight<=0?"Dungeon only":k!=native?"Provider ecology":
            wildlifeWeight>0?"Local wildlife":visitWeight>0?"Passing visitors":"Lairs and caravan encounters";
        return source+"  ·  "+role+
            "  ·  "+k.combatPower.ToString("0")+" combat power";
    }
    internal bool Habitat(BiomeDef biome)=>biome!=null && !biome.inVacuum && !biome.impassable &&
        habitats.Any(key=>biome.defName.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0);
}

[StaticConstructorOnStartup]
internal static class Bestiary
{
    internal const string LegacyPackage="rimrealms.bestiary";
    internal static readonly BestiaryEntryDef[] Entries;
    static Bestiary(){
        Entries=DefDatabase<BestiaryEntryDef>.AllDefsListForReading
            .Where(e=>e.native?.RaceProps?.Animal==true && e.native.combatPower>0 && !e.concept.NullOrEmpty()).ToArray();
        foreach(var entry in Entries)entry.FindProvider();
        SyncWildlife();
    }

    // Use the native biome list and population budget. Only our own records
    // can be removed, including when settings change in a running colony.
    static readonly Dictionary<BestiaryEntryDef,List<AnimalBiomeRecord>> added=new();
    internal static void SyncWildlife(bool? encounters=null){
        bool enabled=(encounters??SetupControls.BestiaryEncounters) && RimDndMod.Settings.monsterWildlife;
        var changed=new HashSet<BiomeDef>();
        var cache=AccessTools.Field(typeof(BiomeDef),"cachedAnimalCommonalities");
        foreach(var entry in Entries){
            if(entry.wildlifeWeight<=0)continue;
            var race=entry.native.RaceProps;
            if(!added.TryGetValue(entry,out var records))added[entry]=records=new();
            // AllWildAnimals reads CommonalityOfAnimal's cache. Clear it before
            // checking for provider-owned wildlife or a second settings write
            // can mistake our just-removed entry for another mod's animal.
            foreach(var rec in records)
                if(race.wildBiomes?.Remove(rec)==true)cache?.SetValue(rec.biome,null);
            records.Clear();
            if(!enabled || entry.Resolve(RimDndMod.Settings)!=entry.native)continue;
            race.wildBiomes??=new();
            foreach(var b in DefDatabase<BiomeDef>.AllDefsListForReading){
                if(!entry.Habitat(b) || b.animalDensity<=0 || race.wildBiomes.Any(x=>x.biome==b) ||
                    b.AllWildAnimals.Contains(entry.native))continue;
                var rec=new AnimalBiomeRecord{biome=b,commonality=entry.wildlifeWeight};
                records.Add(rec);
                race.wildBiomes.Add(rec);
                changed.Add(b);
            }
        }
        if(changed.Count==0)return;
        foreach(var b in changed)cache?.SetValue(b,null);
    }

    static IEnumerable<BestiaryEntryDef> Pool(BiomeDef biome,float points){
        foreach(var entry in Entries){
            var kind=entry.Resolve(RimDndMod.Settings);
            if(kind!=null && kind.combatPower<=points && entry.encounterWeight>0 && entry.Habitat(biome))yield return entry;
        }
    }
    internal static bool IsMimic(PawnKindDef kind)=>kind!=null &&
        Entries.Any(e=>e.concept=="Mimic" && (kind==e.native || kind==e.alternative));

    // An underground population can inhabit any land biome. If no specialist
    // fits the budget, a local predator can occupy the abandoned rooms.
    static IEnumerable<BestiaryEntryDef> Underground(BiomeDef biome,float points){
        if(biome==null || biome.inVacuum || biome.impassable)yield break;
        foreach(var e in Entries)
            if(e.dungeonWeight>0 && e.Resolve(RimDndMod.Settings) is PawnKindDef kind &&
                kind.combatPower<=points && (e.habitats.Count==0 || e.Habitat(biome)))yield return e;
    }
    internal static bool DungeonAvailable(BiomeDef biome,float points)=>Underground(biome,points).Any() || Available(biome,points);
    internal static PawnKindDef PickDungeon(BiomeDef biome,float points)=>Underground(biome,points)
        .TryRandomElementByWeight(e=>e.dungeonWeight,out var found)?found.Resolve(RimDndMod.Settings):Pick(biome,points);

    internal static bool Available(BiomeDef biome,float points)=>Pool(biome,points).Any();
    internal static PawnKindDef Pick(BiomeDef biome,float points)=>Pool(biome,points)
        .TryRandomElementByWeight(e=>e.encounterWeight,out var found)?found.Resolve(RimDndMod.Settings):null;
}

public sealed class BestiaryPassage : IncidentWorker
{
    static IEnumerable<BestiaryEntryDef> Visitors(Map map){
        if(!SetupControls.BestiaryEncounters || !RimDndMod.Settings.monsterVisitors || map==null || !map.IsPlayerHome || map.IsPocketMap ||
            !map.Tile.Valid || map.Tile.LayerDef!=PlanetLayerDefOf.Surface ||
            GenHostility.AnyHostileActiveThreatToPlayer(map))yield break;
        foreach(var entry in Bestiary.Entries){
            var kind=entry.Resolve(RimDndMod.Settings);
            if(kind==null || entry.visitWeight<=0 || !entry.Habitat(map.Biome) ||
                !map.mapTemperature.SeasonAndOutdoorTemperatureAcceptableFor(kind.race))continue;
            if(!map.mapPawns.AllPawnsSpawned.Any(p=>p.Faction==null &&
                (p.def==entry.native.race || p.def==kind.race)))yield return entry;
        }
    }
    protected override bool CanFireNowSub(IncidentParms parms)=>base.CanFireNowSub(parms) &&
        parms.target is Map map && Visitors(map).Any();

    protected override bool TryExecuteWorker(IncidentParms parms){
        if(parms.target is not Map map || !Visitors(map).TryRandomElementByWeight(e=>e.visitWeight,out var entry) ||
            !RCellFinder.TryFindRandomPawnEntryCell(out var cell,map,0f,false,
                c=>c.Standable(map) && !c.Roofed(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null))return false;
        var kind=entry.Resolve(RimDndMod.Settings);
        int count=Rand.RangeInclusive(entry.minVisitors,entry.maxVisitors);
        var visitors=new List<Thing>();
        int leave=GenTicks.TicksGame+Rand.RangeInclusive(60000,120000);
        var positions=GenRadial.RadialCellsAround(cell,5,true).Where(c=>c.InBounds(map) && c.Standable(map) &&
            !c.Roofed(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null && map.reachability.CanReach(cell,c,Verse.AI.PathEndMode.OnCell,TraverseParms.For(TraverseMode.PassDoors))).Take(count).ToList();
        if(positions.Count<entry.minVisitors)return false;
        foreach(var pos in positions){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,null,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,developmentalStages:DevelopmentalStage.Adult));
            GenSpawn.Spawn(p,pos,map);
            p.mindState.exitMapAfterTick=leave;
            visitors.Add(p);
        }
        if(visitors.Count==0)return false;
        SendStandardLetter(parms,new LookTargets(visitors),new NamedArgument(kind.LabelCap.ToString(),"SPECIES"),
            new NamedArgument(visitors.Count,"COUNT"));
        return true;
    }
}
