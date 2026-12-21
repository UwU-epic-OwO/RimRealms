using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    int soulDue;
    bool soulPrepared,soulFinished;
    Pawn soulCaster,soulHost;
    static string soulSlot;
    static void ObserveSoulSave(string __0)=>soulSlot=__0;

    // Read the real autosaver deadline without changing it. A Clone is pending
    // for just 60 ticks, so place the death shortly before the scheduled save.
    void SoulAutosave(bool reload,Action<bool,string> check,Action<string> log){
        if(frames<12 || soulFinished)return;
        var tm=Find.TickManager;
        var map=Find.CurrentMap;
        string root=GenFilePaths.SaveDataFolderPath;
        string witness=Path.Combine(root,"soul-slot.txt");
        if(frames==12){
            tm.Pause();
            if(reload){
                var slot=File.ReadAllLines(witness);
                check(tm.TicksGame.ToString()==slot[1],"Scheduled soul save "+slot[0]+" restored at tick "+slot[1]);
                var id=File.ReadLines(Path.Combine(root,"soulWitness.txt")).First();
                map.mapPawns.AllPawnsSpawned.Single(p=>p.ThingID==id).GetComp<OriginComp>().SoulPersistence(true,check,log);
                soulFinished=true;
                log("Soul autosave reload complete");
                UnityEngine.Application.Quit();
                return;
            }
            var autosaver=Find.Autosaver;
            int interval=(int)AccessTools.Property(typeof(Autosaver),"AutosaveIntervalTicks").GetValue(autosaver);
            int elapsed=(int)AccessTools.Field(typeof(Autosaver),"ticksSinceSave").GetValue(autosaver);
            soulDue=tm.TicksGame+interval-elapsed;
            check(interval>0 && soulDue>tm.TicksGame+12,"Vanilla autosave due at tick "+soulDue);
            soulSlot=null;
            new Harmony("rimrealms.test.soulauto").Patch(AccessTools.Method(typeof(GameDataSaveLoader),"SaveGame",new[]{typeof(string)}),
                postfix:new HarmonyMethod(typeof(GameProbe),nameof(ObserveSoulSave)));
        }
        if(LongEventHandler.AnyEventNowOrWaiting)return;
        if(soulSlot!=null){
            check(soulPrepared && tm.TicksGame==soulDue &&
                File.Exists(Path.Combine(root,"Saves",soulSlot+".rws")),"Scheduled slot written with pending Clone and possessed host");
            File.WriteAllLines(witness,new[]{soulSlot,soulDue.ToString()});
            soulFinished=true;
            log("Soul slot "+soulSlot);
            log("Soul autosave complete");
            UnityEngine.Application.Quit();
            return;
        }
        for(int n=0;n<300;n++){
            if(tm.TicksGame>=soulDue)throw new InvalidOperationException("Missed scheduled soul autosave");
            if(tm.TicksGame==soulDue-12){
                var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                    mustBeCapableOfViolence:true,developmentalStages:DevelopmentalStage.Adult));
                var near=map.mapPawns.FreeColonistsSpawned.First().Position;
                GenSpawn.Spawn(pawn,CellFinder.RandomClosewalkCellNear(near,map,8),map);
                pawn.GetComp<OriginComp>().SoulPersistence(false,check,log);
                soulCaster=pawn;
                var hostId=File.ReadLines(Path.Combine(root,"soulWitness.txt")).Skip(1).First();
                soulHost=map.mapPawns.AllPawnsSpawned.Single(p=>p.ThingID==hostId);
                soulPrepared=true;
            }
            tm.DoSingleTick();
            if(soulPrepared && (!soulCaster.GetComp<OriginComp>().Directed(soulHost) ||
                soulHost.LastAttackedTarget.Thing==soulCaster))
                throw new InvalidOperationException($"Possession interrupted before save at tick {tm.TicksGame}, host job {soulHost.CurJobDef}, caster job {soulCaster.CurJobDef}");
            if(LongEventHandler.AnyEventNowOrWaiting || tm.TicksGame==soulDue)break;
        }
    }
}
