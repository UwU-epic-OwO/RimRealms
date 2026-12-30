using System;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;
using C=RimDND.PathClass;
namespace RimDND;
public sealed partial class GameProbe
{
    Pawn fleeing,charmed,walker;
    IntVec3 startWalk,startFear,startCharm;
    bool sawFlee,sawWait,shooting;
    void ConditionTest(bool reload,Action<bool,string> check,Action<string> report){
        var map=Find.CurrentMap;
        if(frames==12){
            Find.TickManager.Pause();
            if(!reload){
                subject=map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                subject.GetComp<OriginComp>().ProbeControl(check);
                GameDataSaveLoader.SaveGame("ConditionCheck");
                report("Conditions saved");UnityEngine.Application.Quit();return;
            }
            Pawn FindOne(Condition kind)=>map.mapPawns.AllPawnsSpawned.First(p=>p.GetComp<OriginComp>()?.Controlled(kind)==true);
            fleeing=FindOne(Condition.Frightened);
            charmed=FindOne(Condition.Charmed);
            walker=FindOne(Condition.Restrained);
            if(GenCommandLine.CommandLineArgPassed("rrstep"))FrameworkChecks.ObserveSteps(walker);
            subject=fleeing.MentalState.causedByPawn;
            startWalk=walker.Position;startFear=fleeing.Position;startCharm=charmed.Position;
            check(subject!=null && walker.pather.debugDisabled && charmed.MentalState.causedByPawn==subject,"State owners and restraint survive reload");
            Find.Selector.ClearSelection();Find.Selector.Select(walker);
            Find.CameraDriver.SetRootPosAndSize((subject.DrawPos+walker.DrawPos)*.5f,10f);
            startTick=GenTicks.TicksGame;
            Find.TickManager.CurTimeSpeed=TimeSpeed.Fast;
        }
        if(!reload || frames<=12)return;
        int age=GenTicks.TicksGame-startTick;
        if(frames>2400)throw new Exception("Condition probe timed out");
        if(shooting){
            var c=subject.GetComp<OriginComp>();
            if(c.RifleBurst || age>280){
                check(c.RifleBurst && c.Controlled(Condition.Restrained),"Live rifle burst while restrained");
                report("Control complete");UnityEngine.Application.Quit();
            }
            return;
        }
        if(frames==18)UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath,"Conditions.png"));
        if(age<155){
            sawFlee|=fleeing.CurJobDef==JobDefOf.Flee && fleeing.Position!=startFear;
            sawWait|=charmed.CurJobDef==JobDefOf.Wait;
            if(walker.Position!=startWalk)throw new Exception("Walked through restraint");
        }else if(age>240){
            report($"Flee {sawFlee} wait {sawWait} jobs {fleeing.CurJobDef}/{charmed.CurJobDef} walk {startWalk}->{walker.Position}");
            check(sawFlee && sawWait,"Fear moves away and charm waits");
            check(!walker.pather.debugDisabled && !walker.GetComp<OriginComp>().Controlled(Condition.Restrained),"Movement released");
            check(fleeing.MentalState is not CombatMind && charmed.MentalState is not CombatMind &&
                charmed.Faction==Faction.OfPirates,"Timed states expire without conversion");
            FrameworkChecks.VerifySteps(check);
            fleeing.Destroy();charmed.Destroy();
            subject.GetComp<OriginComp>().RootShot(check);
            shooting=true;startTick=GenTicks.TicksGame;
            Find.TickManager.CurTimeSpeed=TimeSpeed.Normal;
        }
    }
}

public sealed partial class OriginComp
{
    internal void RootShot(Action<bool,string> check){
        StartRanged(check);
        SetMode("bolt",AutoMode.Off);
        ApplyControl(Condition.Restrained,360,Caster);
    }
    internal void ProbeControl(Action<bool,string> check){
        var map=Caster.Map;
        Pawn Enemy(int radius){
            var cell=GenRadial.RadialCellsAround(Caster.Position,radius,false).Reverse().First(p=>SafeCell(p) && !p.Fogged(map) &&
                p.GetFirstPawn(map)==null && GenSight.LineOfSight(Caster.Position,p,map,true));
            var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(p,cell,map);
            return p;
        }
        var victim=Enemy(1);
        var v=victim.GetComp<OriginComp>();
        Caster.equipment.DropAllEquipment(Caster.Position,false);
        v.ApplyControl(Condition.Grappled,180,Caster);
        check(v.Controlled(Condition.Grappled) && victim.pather.debugDisabled,"Adjacent grapple");
        Caster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle")));
        v.TickConditions();
        check(!victim.pather.debugDisabled,"Equipping releases grapple");
        float before=victim.GetStatValue(StatDefOf.ShootingAccuracyPawn);
        v.ApplyControl(Condition.Restrained,180,Caster);
        v.ApplyControl(Condition.Prone,90,Caster);
        check(victim.pather.debugDisabled && !victim.stances.stunner.Stunned && v.Controlled(Condition.Prone) &&
              v.ControlPenalty==-4 && victim.GetStatValue(StatDefOf.ShootingAccuracyPawn)<before,"Root locks walking, not actions. Accuracy penalty applies once");
        v.proneEnd=PowerTick;v.TickConditions();
        check(victim.pather.debugDisabled && SneakOpening(victim),"Overlapping effects hold independently and expose Sneak Attack");
        RimDndMod.Settings.showSaveHistory=true;
        v.RollSave(Caster.thingIDNumber,"Probe",Ability.DEX,10,"Root test");
        check(SaveHistory.Current.Rows.Last().effect.Contains("/"),"Restrained Dexterity save uses two dice");
        v.build=new Progression{XP=355000};
        for(int i=1;i<=6;i++)v.build.Take(C.Barbarian,i==1?Progression.Trainings(C.Barbarian)[0]:"","",i==3?"Berserker":"");
        v.RollSave(Caster.thingIDNumber,"Probe",Ability.DEX,10,"Advantage cancels");
        check(!SaveHistory.Current.Rows.Last().effect.Contains("/"),"Danger Sense cancels restraint disadvantage");
        v.heroUntil=new(){[C.Barbarian]=PowerTick+360};
        check(v.MindImmune(true) && v.MindImmune(false),"Mindless Rage blocks both conditions");
        v.heroUntil=null;v.build=null;
        v.ClearConditions();
        check(!victim.pather.debugDisabled && v.ControlPenalty==0,"Explicit release clears penalties");
        victim.pather.debugDisabled=true;
        v.ApplyControl(Condition.Prone,90,Caster);v.ClearConditions();
        check(victim.pather.debugDisabled,"Unrelated movement lock preserved");
        victim.pather.debugDisabled=false;
        victim.Destroy();
        var fear=Enemy(5);var charm=Enemy(6);
        var a=fear.GetComp<OriginComp>();var b=charm.GetComp<OriginComp>();
        build=new Progression{XP=355000};
        for(int i=1;i<=7;i++)
            if(!build.Take(C.Ranger,build.NeedsTraining(C.Ranger)?build.AvailableTrainings(C.Ranger)[0]:"","",i==3?"Fey Wanderer":""))
                throw new Exception("Ranger "+i);
        Caster.drafter.Drafted=true;
        PersonalPaused=true;
        check(!a.AffectMind(Caster,false,180,-100,"Twist paused") && reactionUntil<=PowerTick,"Twist respects pause");
        PersonalPaused=false;
        check(!a.AffectMind(Caster,false,180,-100,"Twist test") && reactionUntil>PowerTick,"Resisted charm spends one Fey reaction");
        b.ClearConditions();
        build=new Progression{XP=355000};
        for(int i=1;i<=10;i++)build.Take(C.Paladin,i==1?Progression.Trainings(C.Paladin)[0]:"","",i==3?"Oath of Devotion":"");
        check(MindImmune(true) && MindImmune(false),"Courage and Devotion protect their Paladin");
        build=null;Caster.drafter.Drafted=false;
        check(a.AffectMind(Caster,true,180,100,"Frighten") && b.AffectMind(Caster,false,180,100,"Charm"),"Fear and charm start");
        check(!a.AffectMind(Caster,false,180,100,"Charm") && a.Controlled(Condition.Frightened),"Incompatible mental state preserved");
        var pawn=map.mapPawns.FreeColonistsSpawned.First(p=>p!=Caster && p.Awake() && !p.Downed);
        pawn.drafter.Drafted=true;
        var dest=GenRadial.RadialCellsAround(pawn.Position,12,false).Reverse().First(p=>SafeCell(p));
        pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto,dest),requestQueueing:false);
        pawn.GetComp<OriginComp>().ApplyControl(Condition.Restrained,180,Caster);
    }
}
