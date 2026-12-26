using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

// Vanilla chooses when to roll a caravan incident, taking visibility into account.
// Register the same base rate for modded surface biomes. The roster makes the
// final habitat decision, including whether the local provider supports ambushes.
[StaticConstructorOnStartup]
static class BestiaryRoutes
{
    static BestiaryRoutes(){
        var def=DefDatabase<IncidentDef>.GetNamedSilentFail("RimRealms_MonsterAmbush");
        if(def==null || !ModsConfig.IsActive("rimrealms.bestiary"))return;
        var rates=def.mtbDaysByBiome;
        foreach(var biome in DefDatabase<BiomeDef>.AllDefsListForReading)
            if(biome.implemented && !biome.inVacuum && !rates.Any(r=>r.biome==biome))
                rates.Add(new MTBByBiome{biome=biome,mtbDays=40f});
    }
}

public sealed class BestiaryCaravan : IncidentWorker_Ambush
{
    // Match the caravan manhunter discount. Vanilla's count helper always
    // generates at least two, which would overspend on a solitary large beast.
    internal static float Budget(float points)=>points*.75f;
    internal static bool Suitable(IncidentParms parms)=>ModsConfig.IsActive("rimrealms.bestiary") &&
        RimDndMod.Settings.caravanMonsters && parms.target is Caravan c && c.Spawned &&
        c.IsPlayerControlled && c.Tile.Valid && c.Tile.LayerDef==PlanetLayerDefOf.Surface &&
        !c.Tile.Tile.PrimaryBiome.inVacuum && parms.points>0 &&
        Bestiary.Available(c.Tile.Tile.PrimaryBiome,Budget(parms.points));

    protected override bool CanFireNowSub(IncidentParms parms)=>Suitable(parms) && base.CanFireNowSub(parms);

    protected override bool TryExecuteWorker(IncidentParms parms)=>
        CanFireNowSub(parms) && base.TryExecuteWorker(parms);

    protected override List<Pawn> GeneratePawns(IncidentParms parms){
        var tile=parms.target.Tile;
        float budget=Budget(parms.points);
        var kind=Bestiary.Pick(tile.Tile.PrimaryBiome,budget);
        if(kind==null || !kind.RaceProps.Animal || !(kind.combatPower>0) || kind.combatPower>budget)return new();
        int count=(int)Math.Min(8f,budget/kind.combatPower);
        return AggressiveAnimalIncidentUtility.GenerateAnimals(kind,tile,budget,count);
    }

    protected override void PostProcessGeneratedPawnsAfterSpawning(List<Pawn> pawns){
        foreach(var p in pawns)
            p.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,
                forced:true,forceWake:true,transitionSilently:true);
    }

    protected override string GetLetterText(Pawn enemy,IncidentParms parms)=>
        def.letterText.Formatted(((Caravan)parms.target).Name,enemy.kindDef.label).CapitalizeFirst();
}
