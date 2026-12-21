using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void BestiaryChecks(Action<bool,string> check,Action<string> log){
        var rules=RimDndMod.Settings;
        var before=rules.Copy();
        var forest=DefDatabase<BiomeDef>.GetNamed("TemperateForest");
        var desert=DefDatabase<BiomeDef>.GetNamed("Desert");
        var tundra=DefDatabase<BiomeDef>.GetNamed("Tundra");
        bool external=ModsConfig.IsActive("mooloh.dndmenagerie");
        var owl=Bestiary.Entries.Single(e=>e.concept=="Owlbear");
        var basilisk=Bestiary.Entries.Single(e=>e.concept=="Basilisk");
        var wolf=Bestiary.Entries.Single(e=>e.concept=="WinterWolf");
        var map=Caster.Map;
        try{
            rules.monsterChoices.Clear();
            rules.monsterWildlife=true;
            Bestiary.SyncWildlife();
            foreach(var e in Bestiary.Entries)log(e.defName+" · "+e.Description(rules));
            check(owl.Resolve(rules)?.defName==(external?"DND_Owlbear":"RimRealms_Owlbear") &&
                basilisk.Resolve(rules)?.defName==(external?"DND_Basilisk":"RimRealms_Basilisk") &&
                wolf.Resolve(rules)==wolf.native,"Auto selects one compatible provider per species");
            var cat=Bestiary.Entries.Single(e=>e.concept=="Displacer beast");
            check(cat.Resolve(rules)?.defName==(external?"DND_DisplacerBeast":"RimRealms_DisplacerBeast"),
                "Displacer beast uses one provider");
            var mimic=Bestiary.Entries.Single(e=>e.concept=="Mimic");
            if(ModsConfig.IsActive("DankPyon.Medieval.Overhaul")){
                var troll=Bestiary.Entries.Single(e=>e.concept=="Troll").Resolve(rules);
                var other=mimic.Resolve(rules);
                foreach(var k in DefDatabase<PawnKindDef>.AllDefsListForReading.Where(p=>p.defName.Contains("Mimic")))
                    log($"Mimic kind {k.defName} / {k.race.defName} / {k.combatPower} / {k.RaceProps.Animal} / {Creatures.Mapping(k.race)?.concept}");
                log("Picked "+other?.defName);
                check(troll?.defName=="DankPyon_AncientTroll" && other?.defName=="DankPyon_RusticMimic_WoodLog",
                    "Medieval Overhaul provides trolls and chest mimics");
                var place=GenRadial.RadialCellsAround(Caster.Position,12,false).First(c=>c.InBounds(map) &&
                    c.Standable(map) && c.GetEdifice(map)==null && c.GetFirstPawn(map)==null && !c.Fogged(map));
                check(BestiaryTrickComp.TryPlaceDisguise(other,place,map),"Provider mimic can hide in a vault");
                var revealed=place.GetEdifice(map).GetComp<BestiaryTrickComp>().Reveal();
                check(revealed.kindDef==other && revealed.HostileTo(Caster) && revealed.GetComp<BestiaryTrickComp>()==null,
                    "Medieval Overhaul mimic keeps its original body and powers");
                revealed.Destroy();
            }
            var cube=Bestiary.Entries.Single(e=>e.concept=="Gelatinous cube");
            foreach(var e in Bestiary.Entries)rules.monsterChoices[e.defName]=2;
            check(!Bestiary.DungeonAvailable(forest,9999),"Dungeon roster respects species exclusions");
            foreach(var e in new[]{mimic,cube}){
                rules.monsterChoices[e.defName]=1;
                check(!Bestiary.Available(forest,9999) && Bestiary.PickDungeon(forest,9999)==e.native,
                    e.label+" only appears in dungeons");
                rules.monsterChoices[e.defName]=2;
            }
            rules.monsterChoices.Clear();
            bool Native()=>forest.AllWildAnimals.Contains(owl.native) && forest.CommonalityOfAnimal(owl.native)>0;
            check(Native()!=external && !desert.AllWildAnimals.Contains(owl.native),"Biome population respects the selected owlbear");
            check(Bestiary.Pick(tundra,150)==wolf.native && !Bestiary.Available(tundra,149) &&
                Bestiary.Pick(desert,500)==basilisk.Resolve(rules),"Biome and points constrain threats");
            if(external){
                var kind=owl.Resolve(rules);
                check(kind.race.GetCompProperties<BestiaryPowerProperties>()==null &&
                    Creatures.Mapping(kind.race)?.concept=="Owlbear","External owlbear keeps its own powers");
            }
            var draft=rules.Copy();
            draft.monsterChoices[owl.defName]=1;
            check(owl.Mode(rules)==0,"Unconfirmed settings do not affect spawns");
            rules.Use(draft);
            Bestiary.SyncWildlife();
            Bestiary.SyncWildlife();
            check(Native() && forest.AllWildAnimals.Count(p=>p==owl.native)==1,"Explicit native choice registers once");
            var site=GenRadial.RadialCellsAround(Caster.Position,25,false).First(c=>c.InBounds(map) && c.Standable(map) &&
                !c.Roofed(map) && c.GetFirstPawn(map)==null && !c.Fogged(map));
            var prior=map.mapPawns.AllPawnsSpawned.ToList();
            check(map.wildAnimalSpawner.SpawnRandomWildAnimalAt(site,false,owl.native),"Vanilla wildlife spawner accepts an owlbear");
            var residents=map.mapPawns.AllPawnsSpawned.Where(p=>p.kindDef==owl.native && !prior.Contains(p)).ToList();
            check(residents.Count>0 && residents.All(p=>p.Faction==null && p.mindState.exitMapAfterTick<=0 && TameUtility.CanTame(p)),
                "Resident owlbears use natural taming and have no departure timer");
            rules.monsterWildlife=false;
            Bestiary.SyncWildlife();
            check(!Native() && forest.CommonalityOfAnimal(owl.native)==0,"Removing wildlife invalidates cached biome weights");
            check(residents.All(p=>p.Spawned),"World rules leave existing animals in place");
            foreach(var p in residents)p.Destroy();
            rules.monsterChoices[wolf.defName]=2;
            check(!Bestiary.Available(tundra,500),"Species disabled for future encounters");
            rules.monsterChoices.Clear();
            var incident=DefDatabase<IncidentDef>.GetNamed("RimRealms_MonsterPassage");
            var parms=new IncidentParms{target=map,forced=true};
            log($"Passage · {map.Biome.defName} at {map.mapTemperature.OutdoorTemp}");
            rules.monsterVisitors=false;
            check(!incident.Worker.TryExecute(parms),"Visitor switch stops new groups");
            rules.monsterVisitors=true;
            check(incident.Worker.TryExecute(parms),"Visiting monsters enter the map");
            var pack=map.mapPawns.AllPawnsSpawned.Where(p=>p.kindDef==wolf.native).ToList();
            check(pack.Count is 2 or 3 && pack.All(p=>p.Faction==null && !p.HostileTo(Caster) &&
                p.mindState.exitMapAfterTick>GenTicks.TicksGame && TameUtility.CanTame(p)),
                "Neutral winter wolf pack can be tamed and will migrate");
            check(!incident.Worker.TryExecute(parms),"No duplicate wild pack");
            foreach(var p in pack)p.Destroy();
        }finally{
            rules.Use(before);
            Bestiary.SyncWildlife();
        }
    }
}
