using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class GameProbe
{
    void RecruitPersistence(bool reload,Action<bool,string> check,Action<string> log){
        if(frames==1)Find.TickManager.Pause();
        if(frames==12)OriginComp.CheckRecruitSave(reload,GenCommandLine.CommandLineArgPassed("rrrebuilt"),check);
        if(frames==28){
            log("Recruit persistence complete");
            UnityEngine.Application.Quit();
        }
    }
}

public sealed partial class OriginComp
{
    internal static void CheckRecruitSave(bool reload,bool rebuilt,Action<bool,string> check,bool scheduled=false){
        var map=Find.CurrentMap;
        var file=Path.Combine(GenFilePaths.SaveDataFolderPath,rebuilt?"recruitBuilt.txt":"recruitCheck.txt");
        string Scores(OriginComp c)=>string.Join(",",c.Read().Scores);
        string[] Record(OriginComp c)=>new[]{c.Caster.ThingID,c.Build.Pack(),Scores(c)};
        if(!reload){
            var warden=map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.Downed);
            OriginComp Capture(C path,int level,string subclass){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                    mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                var cell=GenRadial.RadialCellsAround(warden.Position,8,false)
                    .First(t=>t.InBounds(map) && t.Standable(map) && t.GetFirstPawn(map)==null);
                GenSpawn.Spawn(p,cell,map);
                var c=p.GetComp<OriginComp>();
                check(c.MakeAdventurer(path,level,subclass) && c.HostileAdventurer && !c.CanRebuildAdventurer,
                    subclass+" begins as a hostile specialist");
                var before=c.Build.Pack();
                p.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Prisoner);
                check(p.IsPrisoner && !c.HostileAdventurer && !c.CanRebuildAdventurer,
                    subclass+" loses hostile AI while captive");
                p.guest.Recruitable=true;
                p.guest.resistance=0;
                InteractionWorker_RecruitAttempt.DoRecruit(warden,p,true);
                check(p.IsFreeNonSlaveColonist && c.CanRebuildAdventurer && !c.HostileAdventurer &&
                    c.Build.Pack()==before,subclass+" retains its entire build after vanilla recruitment");
                c.Award(GenTicks.TicksGame,73,true);
                check(c.Build.XP==73,subclass+" gains partial XP before saving");
                return c;
            }
            var first=Capture(C.Fighter,8,"Battle Master");
            var second=Capture(C.Barbarian,4,"Berserker");
            File.WriteAllLines(file,Record(first).Concat(Record(second)));
            if(!scheduled)GameDataSaveLoader.SaveGame("RecruitCheck");
            return;
        }
        var records=File.ReadAllLines(file);
        OriginComp Resolve(int i){
            var p=map.mapPawns.FreeColonistsSpawned.Single(q=>q.ThingID==records[i]);
            var c=p.GetComp<OriginComp>();
            check(!c.HostileAdventurer && c.Build.Pack()==records[i+1] && Scores(c)==records[i+2],
                "Reload preserves identity, faction, class choices, scores and XP for "+records[i]);
            return c;
        }
        var fighter=Resolve(0);
        var barbarian=Resolve(3);
        var replacement=AdventurerDraft(C.Wizard,8,true,null);
        if(!rebuilt){
            check(fighter.CanRebuildAdventurer && barbarian.CanRebuildAdventurer,
                "Both unused rebuilds survive reload");
            check(!fighter.CommitRecruit(new Progression()) && fighter.CanRebuildAdventurer &&
                fighter.Build.Pack()==records[1],"Invalid draft preserves the build and token");
            var preview=Enumerable.Range(0,6).Select(i=>fighter.ChoiceScore(replacement,i)).ToArray();
            check(fighter.CommitRecruit(replacement) && fighter.Build.Rank(C.Wizard)==8 && fighter.Build.XP==73 &&
                !fighter.HasRecruitRebuild && fighter.extraTechniques==null && preview.SequenceEqual(fighter.Read().Scores),
                "Rebuilt wizard keeps levels and XP, clears maneuvers and applies previewed scores once");
            barbarian.Award(GenTicks.TicksGame,barbarian.Build.Cost-73,true);
            check(barbarian.Earned && barbarian.CanRebuildAdventurer && barbarian.Advance(C.Barbarian,"","") &&
                !barbarian.HasRecruitRebuild,"Taking the next level expires an unused rebuild");
            File.WriteAllLines(Path.Combine(GenFilePaths.SaveDataFolderPath,"recruitBuilt.txt"),
                Record(fighter).Concat(Record(barbarian)));
            if(!scheduled)GameDataSaveLoader.SaveGame("RecruitBuilt");
            return;
        }
        check(!fighter.HasRecruitRebuild && !fighter.CommitRecruit(replacement) && fighter.Build.Rank(C.Wizard)==8 &&
            fighter.Build.XP==73 && fighter.extraTechniques?.Count is not >0,
            "Spent rebuild stays spent and prior Battle Master techniques stay cleared after reload");
        check(!barbarian.HasRecruitRebuild && barbarian.Build.Rank(C.Barbarian)==5 &&
            !barbarian.CommitRecruit(AdventurerDraft(C.Fighter,5,false,null)),
            "Expired rebuild remains unavailable after reload");
    }
}
