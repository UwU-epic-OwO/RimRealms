using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    const int YearTicks=3600000;
    int yearStart,yearEnd,yearLast;
    bool yearDone;
    static string YearFile(string file)=>Path.Combine(GenFilePaths.SaveDataFolderPath,file);
    static string[] YearRecords()=>Find.Maps.SelectMany(m=>m.mapPawns.AllPawnsSpawned
        .Where(p=>p.Faction==Faction.OfPlayer)
        .Select(p=>m.uniqueID+"|"+p.ThingID+"|"+p.Position+"|"+p.GetComp<OriginComp>()?.SoakRecord()))
        .OrderBy(s=>s,StringComparer.Ordinal).ToArray();
    static void OnYearSave(string __0){
        var path=YearFile(Path.Combine("Saves",__0+".rws"));
        if(!File.Exists(path))return;
        var now=Find.TickManager.TicksGame;
        File.WriteAllLines(path+".witness",new[]{now.ToString()}.Concat(YearRecords()));
        File.AppendAllText(YearFile("checkpoints.tsv"),$"{now}\t{__0}\t{new FileInfo(path).Length}\t{GC.GetTotalMemory(true)}\t{Find.Maps.Count}\t{Find.Maps.Sum(m=>m.mapPawns.FreeColonistsSpawnedCount)}\t{Find.Maps.Sum(m=>m.mapPawns.AllPawnsSpawned.Count)}\n");
    }
    void Years(bool reload,Action<bool,string> check,Action<string> log){
        if(yearDone || frames<12)return;
        var tm=Find.TickManager;
        if(frames==12){
            tm.Pause();
            DebugSettings.enablePlayerDamage=false;
            // Leave environmental damage enabled. Otherwise fires cannot
            // consume fuel and unrelated wildlife fights never resolve.
            DebugSettings.enableRandomMentalStates=false;
            DebugSettings.enableStoryteller=false;
            if(reload){
                var witness=File.ReadAllLines(YearFile("Saves/autostart.rws.witness"));
                check(witness[0]==tm.TicksGame.ToString(),"Autosave tick "+tm.TicksGame);
                check(YearRecords().SequenceEqual(witness.Skip(1)),"Autosave restores both maps and player pawn records");
                if(!GenCommandLine.CommandLineArgPassed("rrresume")){
                    yearDone=true;
                    log("Autosave verification complete");
                    UnityEngine.Application.Quit();
                    return;
                }
            }else{
                var home=Find.CurrentMap;
                var cells=new List<PlanetTile>();
                Find.WorldGrid.GetTileNeighbors(home.Tile,cells);
                var tile=cells.First(t=>Find.WorldPathGrid.Passable(t) && !Find.WorldObjects.AnyWorldObjectAt(t));
                var settlement=(Settlement)WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.Settlement);
                settlement.Tile=tile;
                settlement.SetFaction(Faction.OfPlayer);
                settlement.Name="Eastwatch";
                Find.WorldObjects.Add(settlement);
                var other=GetOrGenerateMapUtility.GetOrGenerateMap(tile,new IntVec3(120,1,120),WorldObjectDefOf.Settlement);
                foreach(var map in new[]{home,other}){
                    var team=map.mapPawns.FreeColonistsSpawned.ToList();
                    var center=team.FirstOrDefault()?.Position??CellFinder.RandomClosewalkCellNear(map.Center,map,25);
                    FloodFillerFog.FloodUnfog(center,map);
                    while(team.Count<15){
                        var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                            mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                        GenSpawn.Spawn(pawn,CellFinder.RandomClosewalkCellNear(center,map,12),map);
                        team.Add(pawn);
                    }
                    for(int i=0;i<team.Count;i++)team[i].GetComp<OriginComp>().YearClass(i,check);
                }
                File.WriteAllText(YearFile("start.txt"),tm.TicksGame.ToString());
            }
            yearStart=int.Parse(File.ReadAllText(YearFile("start.txt")));
            yearEnd=yearStart+2*YearTicks;
            yearLast=tm.TicksGame;
            check(Find.Maps.Count==2 && Find.Maps.All(m=>m.mapPawns.FreeColonistsSpawnedCount>=15),"Two settlements with 15 colonists each");
            new Harmony("rimrealms.tests.yearsave").Patch(AccessTools.Method(typeof(GameDataSaveLoader),"SaveGame",new[]{typeof(string)}),
                postfix:new HarmonyMethod(typeof(GameProbe),nameof(OnYearSave)));
            log($"Endurance start {yearLast} goal {yearEnd} autosave days {Prefs.AutosaveIntervalDays}");
            GameDataSaveLoader.SaveGame(reload?"YearResume":"YearInitial");
            return;
        }
        if(LongEventHandler.AnyEventNowOrWaiting)return;
        if(tm.TicksGame>=yearEnd || File.Exists(YearFile("stop-after-batch"))){
            GameDataSaveLoader.SaveGame("YearEnd");
            yearDone=true;
            log("Endurance finished at "+tm.TicksGame);
            UnityEngine.Application.Quit();
            return;
        }
        foreach(var map in Find.Maps)
            foreach(var p in map.mapPawns.FreeColonistsSpawned){
                if(p.needs?.food is {} food && food.CurLevelPercentage<.4f)food.CurLevelPercentage=.9f;
                // A quick-test colony has no hospital, shelter or heat. Keep the
                // load cohort alive while preserving real class and summon timers.
                var list=p.health.hediffSet.hediffs;
                for(int j=list.Count-1;j>=0;j--){
                    var condition=list[j];
                    if(condition.Severity>.2f && (condition.def.defName is "Hypothermia" or "Heatstroke" or "ToxicBuildup" or "BloodLoss" ||
                        condition.TryGetComp<HediffComp_Immunizable>()!=null))
                        condition.Severity=.05f;
                }
            }
        for(int i=0;i<300 && tm.TicksGame<yearEnd;i++){
            tm.DoSingleTick();
            if(LongEventHandler.AnyEventNowOrWaiting)break;
        }
        if(tm.TicksGame-yearLast>=15000){
            yearLast=tm.TicksGame;
            log($"Endurance {yearLast-yearStart} / {2*YearTicks} ticks, {Find.Maps.Count} maps, {Find.Maps.Sum(m=>m.mapPawns.FreeColonistsSpawnedCount)} colonists, {DateTime.UtcNow:O}");
        }
    }
}
public sealed partial class OriginComp
{
    internal void YearClass(int i,Action<bool,string> check){
        if(i==0){
            Caster.jobs.StopAll();
            Caster.stances.SetStance(new Stance_Mobile());
            SoakWizard(check);
            return;
        }
        var scores=GeneratedScores();
        build=AdventurerDraft((PathClass)(i%12),11,Caster.equipment.Primary?.def.IsRangedWeapon==true,scores?.Scores)
            ??throw new Exception("No class draft "+i);
        if(scores!=null)ApplySpent(scores);
        Invalidate();
    }
}