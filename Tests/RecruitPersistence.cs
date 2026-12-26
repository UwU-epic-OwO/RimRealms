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
    // Use the untouched RecruitCheck and recruitCheck.txt from the pre-0.5
    // slave fixture. Keep its independent class packets as the oracle for
    // both the first load and the resaved colony.
    internal static void CheckLegacyMigration(bool reload,Action<bool,string> check){
        var records=File.ReadAllLines(Path.Combine(GenFilePaths.SaveDataFolderPath,"recruitCheck.txt"));
        check(records.Length==9 && RimDndMod.Settings.slaveClasses,"Three legacy records and slave classes enabled");
        OriginComp Resolve(int index){
            var p=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Single(q=>q.ThingID==records[index]);
            var c=p.GetComp<OriginComp>();
            check(c!=null && c.Active && c.Build.Pack()==records[index+1] &&
                string.Join(",",c.Read().Scores)==records[index+2],
                "Preserved identity, scores, XP and choices for "+p.ThingID);
            check(!c.HostileAdventurer && !c.raidSiege && !c.scoutedBuild && !c.FollowPlan && !c.HasPlan,
                "No raid, scouting or plan state invented for "+p.ThingID);
            return c;
        }
        var fighter=Resolve(0);
        var barbarian=Resolve(3);
        var wizard=Resolve(6);
        check(fighter.Caster.IsSlaveOfColony && fighter.CanAdvance && barbarian.Caster.IsFreeNonSlaveColonist &&
            wizard.Caster.IsSlaveOfColony && wizard.Prepared("hand") && wizard.AvailablePage(SpellLists.Index("hand")),
            "Slave status, recruitment and learned Mage Hand survive migration");
        check(fighter.CanRebuildAdventurer && barbarian.CanRebuildAdventurer,"Original rebuild rights preserved");
        var library=BuildPresets.Colony.entries;
        const string key="Legacy · 战士";
        if(!reload){
            check(library.Count==0,"Older colony starts with an empty build library");
            library.Add(key,new BuildPlan(Progression.Unpack(fighter.Build.Pack())).Pack());
        }
        check(library.Count==1 && library.TryGetValue(key,out var saved) &&
            BuildPlan.Read(saved)?.route.Pack()==records[1],"Multilingual preset preserves original Battle Master");
    }

    internal static void CheckRecruitSave(bool reload,bool rebuilt,Action<bool,string> check,bool scheduled=false){
        var map=Find.CurrentMap;
        bool slaves=GenCommandLine.CommandLineArgPassed("rrslave");
        var file=Path.Combine(GenFilePaths.SaveDataFolderPath,rebuilt?"recruitBuilt.txt":"recruitCheck.txt");
        string Scores(OriginComp c)=>string.Join(",",c.Read().Scores);
        string[] Record(OriginComp c)=>new[]{c.Caster.ThingID,c.Build.Pack(),Scores(c)};
        if(!reload){
            var warden=map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.Downed);
            OriginComp Capture(C path,int level,string subclass,bool enslave=false){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates ?? Find.FactionManager.AllFactions.First(f=>f.HostileTo(Faction.OfPlayer) && f.def.humanlikeFaction),
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                    mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                var cell=GenRadial.RadialCellsAround(warden.Position,8,false)
                    .First(t=>t.InBounds(map) && t.Standable(map) && t.GetFirstPawn(map)==null);
                GenSpawn.Spawn(p,cell,map);
                var c=p.GetComp<OriginComp>();
                if(level>0)check(c.MakeAdventurer(path,level,subclass) && c.HostileAdventurer && !c.CanRebuildAdventurer,
                    subclass+" begins as a hostile specialist "+p.Faction+" level="+c.Build.Level+" hostile="+c.HostileAdventurer);
                var before=c.Build.Pack();
                p.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Prisoner);
                check(p.IsPrisoner && !c.CanAdvance && !c.HostileAdventurer && !c.CanRebuildAdventurer && c.Build.Pack()==before,
                    subclass+" loses hostile AI while captive");
                p.guest.Recruitable=true;
                p.guest.resistance=0;
                if(enslave){
                    check(GenGuest.TryEnslavePrisoner(warden,p) && p.IsSlaveOfColony && c.CanAdvance &&
                        !c.HostileAdventurer && c.Build.Pack()==before,subclass+" keeps its build on enslavement");
                    if(level==0){
                        check(c.Advance(C.Wizard,"Scholarship","") && c.ChangePage(SpellLists.Index("hand")) &&
                            c.Actions().Any(a=>a.Id=="hand"),"Slave chooses first class and learns Mage Hand");
                    }else check(c.CanRebuildAdventurer && c.Ready,"Slave retains abilities and optional recruit rebuild");
                }else{
                    InteractionWorker_RecruitAttempt.DoRecruit(warden,p,true);
                    check(p.IsFreeNonSlaveColonist && c.CanRebuildAdventurer && !c.HostileAdventurer &&
                        c.Build.Pack()==before,subclass+" retains its entire build after vanilla recruitment");
                }
                c.Award(GenTicks.TicksGame,73,true);
                check(c.Build.XP==73,subclass+" gains partial XP before saving");
                return c;
            }
            var first=Capture(C.Fighter,8,"Battle Master",slaves);
            var second=Capture(C.Barbarian,4,"Berserker");
            var recordsBefore=Record(first).Concat(Record(second));
            if(slaves){
                var novice=Capture(C.Wizard,0,"Unclassed",true);
                novice.Award(GenTicks.TicksGame,novice.Build.Cost-73,true);
                check(novice.Earned && novice.Advance(C.Wizard,"","") && novice.Prepared("hand"),"Slave earns XP and levels up");
                recordsBefore=recordsBefore.Concat(Record(novice));
            }
            File.WriteAllLines(file,recordsBefore);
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
        if(slaves && !rebuilt){
            var novice=Resolve(6);
            check(fighter.Caster.IsSlaveOfColony && fighter.CanAdvance && !barbarian.Caster.IsSlave &&
                novice.Caster.IsSlaveOfColony && novice.Prepared("hand") && novice.Build.Level==2,"Slave status and spell choices persist");
        }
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
            if(slaves){
                var wizard=Resolve(6);
                var kept=barbarian.Build.Pack();
                RimDndMod.Settings.slaveClasses=false;
                ApplySlaveRule();
                check(!fighter.HasClassLevels && !fighter.CanAdvance && !wizard.CanAdvance &&
                    wizard.CanCommandHero && wizard.Build.Level==0 && wizard.Build.XP==0 && !wizard.AvailablePage(SpellLists.Index("hand")) &&
                    !wizard.Advance(C.Wizard,"Scholarship","") && barbarian.Build.Pack()==kept,
                    "Disabling slave classes clears both slave builds and leaves the recruit intact");
                var wardenPawn=map.mapPawns.FreeColonistsSpawned.First(p=>!p.IsSlave && p!=barbarian.Caster && p.Awake());
                barbarian.Caster.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Prisoner);
                check(barbarian.Build.Pack()==kept,"Prisoner retains class while slave classes are disabled");
                check(GenGuest.TryEnslavePrisoner(wardenPawn,barbarian.Caster) && !barbarian.HasClassLevels &&
                    !barbarian.CanAdvance,"New enslavement removes class immediately");
                RimDndMod.Settings.slaveClasses=true;
                check(wizard.CanAdvance && !wizard.HasClassLevels && wizard.Advance(C.Wizard,"Scholarship",""),
                    "Re-enabling permits a fresh class without restoring deleted progress");
            }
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
