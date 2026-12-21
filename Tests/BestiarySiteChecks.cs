using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void BestiarySiteChecks(Action<bool,string> check,Action<string> log){
        var script=DefDatabase<QuestScriptDef>.GetNamed("RR_TheGuardedHoard");
        var home=Caster.Map;
        var rules=RimDndMod.Settings;
        var difficulty=Find.Storyteller.difficulty;
        bool violence=difficulty.allowViolentQuests,enabled=rules.monsterSites;
        var choices=rules.monsterChoices;
        int frequency=rules.raiderFrequency;
        bool pirates=GenCommandLine.CommandLineArgPassed("rrcamp");
        Slate Fresh(){
            var test=new Slate();
            test.Set("points",5000f);
            test.Set("map",home);
            return test;
        }
        try{
            var slate=Fresh();
            rules.monsterChoices=Bestiary.Entries.ToDictionary(e=>e.defName,e=>pirates?2:1);
            rules.raiderFrequency=pirates?2:0;
            difficulty.allowViolentQuests=true;
            rules.monsterSites=false;
            check(!script.root.TestRun(slate),"Disabled guarded hoards stay out of quest pool");
            rules.monsterSites=true;
            difficulty.allowViolentQuests=false;
            check(!script.root.TestRun(slate),"Peaceful settings block guarded hoards");
            difficulty.allowViolentQuests=true;
            check(script.root.TestRun(slate),"Guarded hoard script has a reachable destination");
            var quest=QuestUtility.GenerateQuestAndMakeAvailable(script,Fresh());
            log(quest.name+" · "+quest.State+" · "+quest.description.ToString().Replace("\n"," "));
            var site=Find.WorldObjects.Sites.Single(s=>s.parts.Any(p=>p.def.workerClass==typeof(BestiaryGuards)));
            var part=site.parts.Single(p=>p.def.workerClass==typeof(BestiaryGuards));
            var stash=site.parts.First(p=>p.def.defName=="ItemStash");
            check(quest.State==QuestState.Ongoing && site.Spawned && !site.HasMap && stash.things?.Count>0,
                "Live quest with physical loot and a world site");
            check(quest.description.ToString().Contains(BestiaryGuards.Opposition(part)) &&
                part.expectedEnemyCount>0 && !script.root.TestRun(slate),"Guardians disclosed and duplicate sites blocked");
            log("Budget "+part.parms.threatPoints+" · tile "+site.Tile.Tile.PrimaryBiome.defName);
            check((part.parms.animalKind==null)==pirates,"Site honors enabled defenders");
            var timer=quest.PartsListForReading.OfType<QuestPart_WorldObjectTimeout>().Single();
            check(timer.State==QuestPartState.Enabled && timer.TicksLeft==1080000,"Unvisited hoard has an 18 day timeout");
            var camp=GetOrGenerateMapUtility.GetOrGenerateMap(site.Tile,new IntVec3(100,1,100),WorldObjectDefOf.Site);
            var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{Caster},Faction.OfPlayer,home.Tile,site.Tile,site.Tile,false);
            caravan.Tile=site.Tile;
            caravan.Notify_Teleported();
            CaravanEnterMapUtility.Enter(caravan,camp,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
            check(Caster.Spawned && Caster.Map==camp,"Caravan enters the hoard map at the edge");
            var kind=part.parms.animalKind;
            log("Site pawns "+string.Join(", ",camp.mapPawns.AllPawnsSpawned.Select(p=>p.kindDef.defName+" "+p.MentalStateDef?.defName)));
            var defenders=camp.mapPawns.AllPawnsSpawned.Where(p=>kind==null?
                p.GetComp<OriginComp>()?.HostileAdventurer==true:p.kindDef==kind && p.MentalStateDef==MentalStateDefOf.ManhunterPermanent).ToList();
            log("Guardians spawned "+defenders.Count+" / "+BestiaryGuards.Opposition(part));
            check(defenders.Count==part.expectedEnemyCount && defenders.All(p=>p.HostileTo(Faction.OfPlayer)),
                "Generated destination has the promised hostile defenders");
            check(timer.State!=QuestPartState.Enabled,"Map generation cancels expiry");
        }finally{
            rules.monsterChoices=choices;
            rules.raiderFrequency=frequency;
            rules.monsterSites=enabled;
            difficulty.allowViolentQuests=violence;
        }
    }
}
