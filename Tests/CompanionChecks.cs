using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;
public sealed partial class OriginComp
{
    Pawn sample;
    void TrainRanger(int rank){
        build=new Progression{XP=355000};
        for(int i=1;i<=rank;i++)
            if(!build.Take(C.Ranger,build.NeedsTraining(C.Ranger)?build.AvailableTrainings(C.Ranger)[0]:"",
                "",i==3?"Beast Master":""))throw new Exception("Training "+i);
        Caster.drafter.Drafted=false;
        Caster.jobs.StopAll();
        Caster.stances.SetStance(new Stance_Mobile());
    }
    internal void CheckPrimal(Action<bool,string> check,Action<string> log){
        TrainRanger(15);
        var map=Caster.Map;
        var def=GenCommandLine.CommandLineArgPassed("rrmedieval")?"DankPyon_Direwolf":"Wolf_Timber";
        var kind=PawnKindDef.Named(def);
        sample=PawnGenerator.GeneratePawn(kind,Faction.OfPlayer,map.Tile);
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(SafeCell);
        GenSpawn.Spawn(sample,cell,map);
        log("Animal "+sample.def.defName+" from "+sample.def.modContentPack.Name);
        check(CanBond(sample) && !CanBond(Caster),"Select friendly animal by native race metadata");
        check(CompanionCost==0 && CallProblem==null,"First spirit call free "+CallProblem);
    }
    internal void CheckBond(Action<bool,string> check,Action<string> log){
        var p=sample;
        var c=p.GetComp<OriginComp>();
        float before=p.GetStatValue(StatDefOf.MoveSpeed);
        check(BondAnimal(p) && Companion==p && c.CompanionOwner==this,"Bidirectional bond");
        check(!CallCompanion() && !BondAnimal(p),"One active bond");
        var other=Caster.Map.mapPawns.FreeColonistsSpawned.First(t=>t!=Caster && t.Awake()).GetComp<OriginComp>();
        var old=other.build;
        other.TrainRanger(3);
        check(!other.BondAnimal(p),"No stealing another Ranger's companion");
        other.build=old;
        check(c.GuardedCompanion && c.AllyProtection()==.8f,"Nearby protection");
        check(c.CompanionFactor("MeleeDamageFactor")==1.45 && c.CompanionFactor("MeleeCooldownFactor")==.5 &&
            p.GetStatValue(StatDefOf.MoveSpeed)>before,"Companion scaling and cooldown");
        var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,p,p.RaceProps.body.corePart);
        wound.Severity=3;
        p.health.AddHediff(wound);
        ShareCompanionSpell("cure");
        check(WorstWound(p)==null,"Shared healing mends injury");
        ShareCompanionSpell("deathWard");
        check(c.deathEnd>PowerTick,"Shared Death Ward");
        c.deathEnd=0;
        check(DirectCompanion() && p.CurJobDef==JobDefOf.Goto,"Heel orders native movement");
        p.jobs.StopAll();
        var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
        GenSpawn.Spawn(foe,GenRadial.RadialCellsAround(Caster.Position,5,false).Reverse().First(SafeCell),Caster.Map);
        check(!DirectCompanion(Caster) && DirectCompanion(foe) && p.CurJobDef==JobDefOf.AttackMelee,"Only hostile attack orders");
        p.jobs.StopAll();
        foe.DeSpawn();
    }
    internal void CheckReturn(Action<bool,string> check,Action<string> log){
        var p=Companion;
        check(p!=null && p.GetComp<OriginComp>().CompanionOwner==this,"Bond survives reload");
        var map=Caster.Map;
        var tile=map.Tile;
        var cells=new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(tile,cells);
        var dest=cells.First(t=>Find.WorldPathGrid.Passable(t) && !Find.WorldObjects.AnyWorldObjectAt(t));
        void RoundTrip(Pawn animal){
            animal.DeSpawn();
            Caster.DeSpawn();
            var party=CaravanMaker.MakeCaravan(new[]{Caster,animal},Faction.OfPlayer,tile,true);
            TravelArrival.Move(party,dest);
            check(animal.GetCaravan()==party && Companion==animal,"Bond survives caravan departure");
            TravelArrival.Move(party,tile);
            check(Caster.Spawned && animal.Spawned && Companion==animal,"Bond survives return to map");
        }
        RoundTrip(p);
        Transport(p,GenAdj.CellsAdjacent8Way(Caster).First(SafeCell));
        int slots=SlotsLeft(1);
        p.Kill(null);
        log($"Revival {ReviveProblem}, dead {p.Dead}, destroyed {p.Destroyed}, discarded {p.Discarded}, linked {Companion==p}, handler {p.GetComp<OriginComp>()?.handler==Caster}, faction {p.Faction==Caster.Faction}, corpse {p.Corpse?.Spawned}, same map {p.Corpse?.Map==Caster.Map}");
        check(p.Dead && Companion==p && ReviveCompanion() && !p.Dead && SlotsLeft(1)==slots-1,"One slot restores the original animal");
        check(ReleaseCompanion(p) && !p.Destroyed && p.Faction==Caster.Faction && p.GetComp<OriginComp>().CompanionOwner==null,
            "Release preserves original colony animal");
        slots=SlotsLeft(1);
        check(CallCompanion() && Companion is SummonedPawn && SlotsLeft(1)==slots,"First spirit free after animal release");
        var wolf=(SummonedPawn)Companion;
        check(CallSpirit("beast") && Spirit("beast")!=wolf,"Separate spell and primal wolves");
        Spirit("beast").Dissolve();
        check(Companion==wolf && !wolf.Destroyed,"Dismissing Summon Beast preserves primal wolf");
        RoundTrip(wolf);
        wolf.Kill(null);
        check(wolf.Destroyed && Companion==null && CallCompanion() && SlotsLeft(1)==slots-1,"Defeat and paid spirit recall");
        check(!CallCompanion() && SlotsLeft(1)==slots-1,"No duplicate payment");
        var hit=new DamageInfo(DamageDefOf.Bullet,20);
        bool blocked=false;
        Companion.GetComp<OriginComp>().HeroDamage(ref hit,ref blocked);
        check(hit.Amount==16,"Primal wolf receives nearby Ranger protection");
    }
}

public sealed partial class OriginComp
{
    internal Pawn BeginAssistTrial(Action<bool,string> check){
        var wolf=Companion;
        var map=Caster.Map;
        var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(foe,GenRadial.RadialCellsAround(Caster.Position,6,false).Reverse().First(c=>SafeCell(c) && GenSight.LineOfSight(Caster.Position,c,map,true)),map);
        foe.stances.stunner.StunFor(900,Caster);
        Caster.drafter.Drafted=true;
        Caster.jobs.StopAll();
        Caster.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,foe),requestQueueing:false);
        wolf.jobs.StopAll();
        PersonalPaused=true;
        nextOrder=0;
        TickCompanion();
        check(wolf.CurJobDef!=JobDefOf.AttackMelee,"Pause suppresses companion AI");
        PersonalPaused=false;
        nextOrder=0;
        TickCompanion();
        check(wolf.CurJobDef==JobDefOf.AttackMelee && wolf.CurJob.targetA.Thing==foe,"Assist targets the Ranger's foe");
        return foe;
    }
    internal void TestFallen(Action<bool,string> check){
        var p=Companion;
        check(p is {Dead:true} && p.Corpse?.Spawned==true,"Fallen bond survives reload");
        var before=SlotsLeft(1);
        check(ReviveCompanion() && Companion==p && !p.Dead && SlotsLeft(1)==before-1,"Saved corpse revives in place");
        check(ReleaseCompanion(p) && CallCompanion(),"Switch from restored companion to permanent spirit");
    }
}

public sealed partial class GameProbe
{
    Pawn assistTarget;
    IntVec3 startBeast;
    void BeastTrial(Action<bool,string> check,Action<string> log){
        if(frames==12){
            Find.TickManager.Pause();
            subject=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.GetComp<OriginComp>().BeastMaster);
            var owner=subject.GetComp<OriginComp>();
            if(GenCommandLine.CommandLineArgPassed("rrfallen")){
                owner.TestFallen(check);
                GameDataSaveLoader.SaveGame("SpiritBond");
                log("Spirit saved");UnityEngine.Application.Quit();return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrprimalwolf")){
                check(owner.Companion is SummonedPawn && owner.Spirit("beast")==null,"Permanent wolf survives reload without a held slot");
                CharacterSheet.Open(subject,SheetPage.Companion);
                return;
            }
            startBeast=owner.Companion.Position;
            assistTarget=owner.BeginAssistTrial(check);
            subject.jobs.StopAll();
            subject.drafter.FireAtWill=false;
            startTick=GenTicks.TicksGame;
            Find.TickManager.CurTimeSpeed=TimeSpeed.Fast;
        }
        if(frames<=12)return;
        if(GenCommandLine.CommandLineArgPassed("rrprimalwolf")){
            if(frames==26)UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath,"SpiritBond.png"));
            if(frames==32)UnityEngine.Application.Quit();
            return;
        }
        if(assistTarget==null)return;
        int ticks=GenTicks.TicksGame-startTick;
        var beast=subject.GetComp<OriginComp>().Companion;
        if(ticks<400 && frames<1000 && assistTarget.health.summaryHealth.SummaryHealthPercent>=.999f)return;
        Find.TickManager.Pause();
        check(beast.Position!=startBeast && beast.Position.AdjacentTo8WayOrInside(assistTarget.Position),"Live animal closed to melee reach");
        check(assistTarget.health.summaryHealth.SummaryHealthPercent<.999f,"Live companion dealt damage");
        assistTarget.Destroy();
        subject.drafter.Drafted=false;
        subject.Position=GenAdj.CellsAdjacent8Way(beast).First(c=>c.Standable(beast.Map) && c.GetFirstPawn(beast.Map)==null);
        subject.Notify_Teleported();
        beast.Kill(null);
        GameDataSaveLoader.SaveGame("FallenBond");
        log("Fallen bond saved");
        UnityEngine.Application.Quit();
    }
}
