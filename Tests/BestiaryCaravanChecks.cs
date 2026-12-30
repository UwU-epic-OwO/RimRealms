using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    Pawn testTraveler;
    PlanetTile testEncounterTile;
    const float EncounterPoints=600f;

    internal void BestiaryCaravanChecks(Action<bool,string> check,Action<string> log){
        var home=Caster.Map;
        var incident=DefDatabase<IncidentDef>.GetNamed("RimRealms_MonsterAmbush");
        var nearby=new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(home.Tile,nearby);
        testEncounterTile=nearby.First(t=>Find.WorldPathGrid.Passable(t) && !Find.WorldObjects.AnyWorldObjectAt(t) &&
            Bestiary.Available(t.Tile.PrimaryBiome,BestiaryCaravan.Budget(EncounterPoints)));
        check(incident.mtbDaysByBiome.Any(r=>r.biome==testEncounterTile.Tile.PrimaryBiome && r.mtbDays>0),
            "Storyteller can roll monster ambushes on the chosen route");
        testTraveler=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:home.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
            mustBeCapableOfViolence:true,fixedBiologicalAge:28));
        GenSpawn.Spawn(testTraveler,Arrivals(Caster.Position,12,false).First(c=>c.GetFirstPawn(home)==null),home);
        var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{testTraveler},Faction.OfPlayer,
            home.Tile,testEncounterTile,testEncounterTile,false);
        caravan.Tile=testEncounterTile;
        caravan.Notify_Teleported();
        var parms=new IncidentParms{target=caravan,points=EncounterPoints,forced=true};
        var options=RimDndMod.Settings;
        var colony=Current.Game.GetComponent<SetupControls>();
        bool saved=options.caravanMonsters,encounters=colony.bestiaryEncounters;
        try{
            options.caravanMonsters=true;
            colony.bestiaryEncounters=false;
            check(!BestiaryCaravan.Suitable(parms),"Colony opt-out blocks ambushes with the global switch on");
            colony.bestiaryEncounters=true;
            options.caravanMonsters=false;
            // Vanilla caches CanFireNow for a whole tick, so probe the changing filters directly.
            check(!BestiaryCaravan.Suitable(parms),"Monster ambush opt-out protects caravans");
            options.caravanMonsters=true;
            parms.points=1;
            check(!BestiaryCaravan.Suitable(parms),"Tiny caravan threat cannot buy a monster");
            parms.points=EncounterPoints;
            log("Ambush route · "+testEncounterTile.Tile.PrimaryBiome.defName+" · "+testEncounterTile);
            check(incident.Worker.CanFireNow(parms) && incident.Worker.TryExecute(parms),
                "Vanilla ambush queues an encounter map");
        }finally{options.caravanMonsters=saved;colony.bestiaryEncounters=encounters;}
    }

    internal void FinishBestiaryCaravanChecks(Action<bool,string> check,Action<string> log){
        var home=Caster.Map;
        var camp=Current.Game.FindMap(testEncounterTile);
        check(camp!=null && camp!=home && testTraveler.Map==camp && camp.Parent.def==WorldObjectDefOf.Ambush,
            "Caravan enters a temporary vanilla ambush map");
        var pack=camp.mapPawns.AllPawnsSpawned.Where(p=>p.MentalStateDef==MentalStateDefOf.ManhunterPermanent).ToList();
        log("Ambush pack · "+string.Join(", ",pack.Select(p=>p.kindDef.defName)));
        check(pack.Count is >=1 and <=8 && pack.All(p=>p.Faction==null && p.HostileTo(testTraveler)) &&
            pack.Sum(p=>p.kindDef.combatPower)<=BestiaryCaravan.Budget(EncounterPoints),
            "Factionless monsters attack within the discounted caravan budget");
        var expected=DefDatabase<IncidentDef>.GetNamed("RimRealms_MonsterAmbush").letterLabel;
        check(Find.LetterStack.LettersListForReading.Any(l=>l.Label.ToString().Contains(expected)),
            "Monster ambush sends the standard danger letter");
        foreach(var animal in pack)animal.Destroy();
        var parent=camp.Parent;
        var back=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{testTraveler},Faction.OfPlayer,
            camp.Tile,home.Tile,home.Tile,false);
        TravelArrival.Move(back,home.Tile);
        check(testTraveler.Map==home && (parent.Destroyed || parent.ShouldRemoveMapNow(out _)),
            "Traveler returns home and the empty encounter map can be removed");
    }
}
