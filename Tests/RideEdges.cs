using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CheckDragonOrders(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        void Tick(int n){for(int i=0;i<n;i++)Find.TickManager.DoSingleTick();}
        if(GenCommandLine.CommandLineArgPassed("rimdndreload")){
            var saved=map.mapPawns.AllPawnsSpawned.Single(a=>SkywyrmComp.IsNative(a) && a.Faction==Faction.OfPlayer &&
                a.def.defName==SkywyrmComp.Race && !DragonRiding.Occupied(a));
            Tick(40);
            log($"Reload drafted={saved.Drafted} job={saved.CurJobDef} drafter={saved.drafter!=null}");
            check(saved.Drafted && saved.CanTakeOrder && saved.CurJobDef==JobDefOf.Wait_Combat,"Draft survives reload");
            return;
        }
        var start=GenRadial.RadialCellsAround(Caster.Position,65,false).First(c=>
            c.DistanceToSquared(Caster.Position)>625 && Enumerable.Range(0,13).All(i=>{
                var x=c+IntVec3.East*i;
                return x.InBounds(map) && x.Standable(map) && !x.Roofed(map) && !x.Fogged(map) &&
                    x.GetEdifice(map)==null && x.GetFirstPawn(map)==null && x.GetCover(map)==null;
            }));
        Pawn Spawn(PawnKindDef kind,Faction faction,IntVec3 where,float age){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,
                forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:age));
            GenSpawn.Spawn(p,where,map);
            return p;
        }
        var near=GenAdj.CellsAdjacent8Way(Caster).First(x=>x.Standable(map) && x.GetFirstPawn(map)==null);
        var wild=Spawn(PawnKindDef.Named("Muffalo"),null,near,5);
        var prayer=AnimalTargets(a=>ManualTarget("friendship",a));
        var talk=AnimalTargets(a=>CanAsk(Caster,a));
        var tile=new TargetInfo(near,map);
        log($"Wild {Creatures.Of(wild).type} comp={wild.GetComp<OriginComp>()!=null} awake={wild.Awake()} hostile={wild.HostileTo(Caster)} tameable={TameUtility.CanTame(wild)} visible={VisiblePawn(wild)} manual={ManualTarget("friendship",wild)} ask={CanAsk(Caster,wild)} target={prayer.CanTarget(wild)}");
        bool friendship=prayer.CanTarget(wild) && talk.CanTarget(wild) && prayer.CanTarget(tile) && talk.CanTarget(tile);
        wild.SetFaction(Faction.OfPlayer);
        bool tame=!prayer.CanTarget(wild) && !prayer.CanTarget(tile) && talk.CanTarget(wild) && talk.CanTarget(tile);
        wild.Destroy();
        var p=Spawn(PawnKindDef.Named(SkywyrmComp.Race),Faction.OfPlayer,start,6);
        var d=p.GetComp<SkywyrmComp>();
        foreach(var skill in new[]{TrainableDefOf.Tameness,TrainableDefOf.Obedience,TrainableDefOf.Release})
            p.training.Train(skill,Caster,true);
        void Draft()=>p.GetGizmos().OfType<Command_Toggle>().Single(g=>g.hotKey==KeyBindingDefOf.Command_ColonistDraft).toggleAction();
        Draft();
        Tick(40);
        log($"Dragon drafted={p.Drafted} job={p.CurJobDef} order={p.CanTakeOrder}");
        check(p.Drafted && p.CanTakeOrder && p.CurJobDef==JobDefOf.Wait_Combat,"Trained dragon holds position");
        var dest=start+IntVec3.East*2;
        Find.Selector.ClearSelection();
        Find.Selector.Select(p);
        var moves=FloatMenuMakerMap.GetOptions(new(){p},dest.ToVector3Shifted(),out _);
        log("Dragon menu "+string.Join(", ",moves.Select(m=>m.Label)));
        check(moves.Any(m=>!m.Disabled),"Dragon has right-click move order");
        moves.First(m=>!m.Disabled).action();
        for(int i=0;i<180 && (p.Position!=dest || p.CurJobDef!=JobDefOf.Wait_Combat);i++){
            Tick(1);
            if(i%30==0)log($"Movement {i} {p.CurJobDef} {p.Position} dest {dest} drafted {p.Drafted} progress {p.pather.Moving}");
        }
        check(p.Position==dest && p.Drafted && p.CurJobDef==JobDefOf.Wait_Combat,"Dragon follows order then holds");
        GameDataSaveLoader.SaveGame("SkyOrders");
        Find.Selector.ClearSelection();
        Find.Selector.Select(p);
        d.BreathCommands().OfType<Command_Action>().First().action();
        var aim=Find.Targeter;
        var click=(Action<LocalTargetInfo>)HarmonyLib.AccessTools.Field(typeof(Targeter),"action").GetValue(aim);
        var tiles=(TargetingParameters)HarmonyLib.AccessTools.Field(typeof(Targeter),"targetParams").GetValue(aim);
        check(tiles.CanTarget(new TargetInfo(start+IntVec3.East*12,map)) && !tiles.CanTarget(new TargetInfo(dest,map)),
            "Direction accepts empty ground and rejects the source");
        var ally=Spawn(PawnKindDef.Named("Muffalo"),Faction.OfPlayer,dest+IntVec3.East*2,5);
        var hostile=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,dest+IntVec3.East*5,28);
        check(!d.Fire(hostile) && d.BreathBlock==null,"Automatic breath holds for friendly in cone");
        float Wounds()=>ally.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h=>h.Severity);
        float before=Wounds();
        click(start+IntVec3.East*12);
        check(ally.Dead || Wounds()>before,"Manual breath can injure friendly in cone");
        if(ally.Spawned)ally.Destroy();
        if(hostile.Spawned)hostile.Destroy();
        aim.StopTargeting();
        check(d.BreathBlock!=null,"Empty tile beyond reach sets direction");
        Draft();
        Tick(370);
        check(!p.Drafted && d.BreathBlock==null,"Undraft and recharge");
        // During recharge animals roam. Pick an unobstructed lane for the positive control.
        var open=GenRadial.RadialCellsAround(p.Position,4,false).First(x=>x.InBounds(map) &&
            x.DistanceToSquared(p.Position)>=9 && x.Standable(map) && x.GetFirstPawn(map)==null &&
            GenSight.LineOfSight(p.Position,x,map,true) && DragonBody.Safe(p,x,9,false));
        var enemy=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,open,27);
        check(MonsterCombat.VisibleEnemy(p,enemy,9),"Clear hostile target after recharge");
        enemy.stances.stunner.StunFor(300,p);
        p.mindState.enemyTarget=null;
        Tick(32);
        log($"Idle defense {p.CurJobDef} breath {d.BreathBlock} safe {DragonBody.Safe(p,open,9,false)} from {p.Position} to {open}");
        check(d.BreathBlock!=null,"Auto breath independently finds nearby attacker");
        if(enemy.Spawned)enemy.Destroy();
        p.Destroy();
        check(friendship && tame,"Wild and tame animal targeting");
        var beast=Spawn(PawnKindDef.Named("RimRealms_WinterWolf"),Faction.OfPlayer,start,6);
        foreach(var skill in new[]{TrainableDefOf.Tameness,TrainableDefOf.Obedience,TrainableDefOf.Release})
            beast.training.Train(skill,Caster,true);
        var intruder=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,start+IntVec3.East*6,32);
        intruder.stances.stunner.StunFor(300,beast);
        beast.jobs.StartJob(JobMaker.MakeJob(JobDefOf.GotoWander,start+IntVec3.East),JobCondition.InterruptForced);
        for(int i=0;i<65 && beast.CurJobDef!=JobDefOf.AttackMelee;i++)Tick(1);
        log($"Guard job {beast.CurJobDef} monster {beast.GetComp<MonsterCombat>()?.Ready}");
        check(beast.CurJobDef==JobDefOf.AttackMelee && beast.CurJob.targetA.Thing==intruder,"Idle trained Bestiary animal defends");
        if(intruder.Spawned)intruder.Destroy();
        beast.Destroy();
        if(!DragonRiding.Available)return;
        var mount=Spawn(PawnKindDef.Named(SkywyrmComp.Storm),Faction.OfPlayer,start,6);
        var hero=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,start,25);
        var c=hero.GetComp<OriginComp>();
        var stats=c.GeneratedScores();
        c.build=AdventurerDraft(PathClass.Fighter,4,false,stats.Scores);
        c.ApplySpent(stats);
        c.Invalidate();
        hero.equipment.DestroyAllEquipment();
        hero.drafter.Drafted=true;
        foreach(var skill in new[]{TrainableDefOf.Tameness,TrainableDefOf.Obedience,TrainableDefOf.Release})
            mount.training.Train(skill,hero,true);
        check(DragonRiding.TryMount(hero,mount),"Mounted for pursuit");
        Tick(10);
        var foe=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,start+IntVec3.East*11,31);
        foe.stances.stunner.StunFor(400,hero);
        var dragon=mount.GetComp<SkywyrmComp>();
        dragon.manualOnly=true;
        c.SetDelegate(2);
        c.SetMovement(0);
        Tick(40);
        check(hero.Position==start && dragon.BreathBlock==null,"Hold post with manual breath");
        c.SetMovement(-1);
        for(int i=0;i<90 && hero.jobs.curDriver is not MountedFlight;i++)Tick(1);
        log($"Pursuit job {hero.CurJobDef} position {hero.Position} flight {dragon.FlightBlock} target {c.DelegatedMountTarget}");
        check(hero.jobs.curDriver is MountedFlight,"Delegated pursuit uses flight");
        Tick(56);
        check(DragonRiding.Mount(hero)==dragon && hero.Position!=start,"Landing retains pair");
    }

    void RideEdges(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        void Tick(int n){for(int i=0;i<n;i++)Find.TickManager.DoSingleTick();}
        bool Clear(IntVec3 c)=>c.InBounds(map) && c.Standable(map) && !c.Roofed(map) && !c.Fogged(map) &&
            c.GetEdifice(map)==null && c.GetFirstPawn(map)==null && c.GetCover(map)==null && !c.ContainsStaticFire(map);
        IntVec3 Lane()=>GenRadial.RadialCellsAround(Caster.Position,55,false).First(c=>
            c.DistanceToSquared(Caster.Position)>484 && Enumerable.Range(0,12).All(i=>Clear(c+IntVec3.East*i)));
        Pawn Spawn(PawnKindDef kind,Faction faction,IntVec3 cell,float age){
            var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,
                forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:age));
            GenSpawn.Spawn(pawn,cell,map);
            return pawn;
        }
        Pawn Seat(Pawn animal,bool wizard){
            var hero=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,animal.Position,27);
            if(wizard){
                var c=hero.GetComp<OriginComp>();
                c.build=new Progression{XP=355000};
                c.spells=new SpellState();
                for(int i=1;i<=3;i++)check(c.build.Take(PathClass.Wizard,i==1?"Scholarship":"","",i==3?"Evocation":""),"Mounted wizard "+i);
                c.ProbeLoadout("misty");
            }
            hero.drafter.Drafted=true;
            foreach(var skill in new[]{TrainableDefOf.Tameness,TrainableDefOf.Obedience,TrainableDefOf.Release})
                animal.training.Train(skill,hero,true);
            check(DragonRiding.TryMount(hero,animal),"Mount "+animal.def.defName);
            Tick(10);
            check(DragonRiding.Rider(animal)==hero,"Saddled "+animal.def.defName);
            return hero;
        }
        var start=Lane();
        var drake=Spawn(PawnKindDef.Named(SkywyrmComp.Storm),Faction.OfPlayer,start,6);
        var wyrm=drake.GetComp<SkywyrmComp>();
        wyrm.manualOnly=true;
        var wizard=Seat(drake,true);
        var magic=wizard.GetComp<OriginComp>();
        check(!magic.DoorPassenger(drake),"The rider's own mount cannot consume the second passenger slot");
        var dest=start+IntVec3.East*8;
        check(magic.BeginGround("misty",2,dest) && magic.ReleaseSpell(),"Mounted Misty Step");
        check(wizard.Position==dest && drake.Position==dest && DragonRiding.Mount(wizard)==wyrm,"Same-tick teleport keeps mount and controls");
        Tick(5);
        Transport(wizard,start);
        check(drake.Position==start && DragonRiding.Mount(wizard)==wyrm,"Shared spell transport returns both");
        Tick(5);
        var pirate=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,start+IntVec3.East*11,30);
        pirate.equipment.DestroyAllEquipment();
        pirate.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,wizard),requestQueueing:false);
        check(wyrm.Fly(dest,wizard),"Soar under attack");
        Tick(12);
        var safe=wizard.Position;
        check(wizard.jobs.curDriver is MountedFlight && safe!=start && safe!=dest,"Rider is airborne");
        wizard.health.AddHediff(HediffDefOf.Anesthetic);
        check(wizard.Downed && DragonRiding.Mount(wizard)==null,"Downing immediately removes mounted controls");
        Tick(12);
        log($"Interrupted flight {wizard.Position} {drake.Position} {drake.CurJobDef} {DragonRiding.Riding(wizard)}");
        check(wizard.Spawned && drake.Spawned && safe==wizard.Position && safe.Standable(map) &&
            wizard.jobs.curDriver is not MountedFlight && !DragonRiding.Riding(wizard) && !DragonRiding.Occupied(drake),
            "Incapacitated rider stops on safe ground and releases the dragon");
        if(pirate.Spawned)pirate.Destroy();
        if(!ModsConfig.IsActive("sarg.alphaanimals"))return;
        var lane=Lane();
        var beast=Spawn(PawnKindDef.Named("AA_Behemoth"),Faction.OfPlayer,lane,6);
        beast.AllComps.Single(c=>c.GetType().FullName=="VEF.AnimalBehaviours.CompInitialAbility").CompTickRare();
        var rider=Seat(beast,false);
        var fire=beast.abilities.AllAbilitiesForReading.Single(a=>a.def.defName=="AA_FlameBreathAnimated");
        var targets=new[]{5,8,11}.Select(i=>Spawn(PawnKindDef.Named("Muffalo"),null,lane+IntVec3.East*i,6)).ToArray();
        foreach(var p in targets)p.stances.stunner.StunFor(900,beast);
        check(DragonRiding.Mount(rider)==null && fire.CanCast && fire.verb.CanHitTarget(targets.Last()),
            "Only the provider owns the mounted behemoth breath");
        // Directly exercise the provider verb without replacing the Mounted job.
        check(fire.verb.TryStartCastOn(targets.Last()),"Start mounted provider warmup");
        Tick(340);
        log($"Mounted provider {beast.CurJobDef} cooldown {fire.CooldownTicksRemaining} rider {DragonRiding.Rider(beast)}");
        check(DragonRiding.Rider(beast)==rider && fire.OnCooldown && targets.Any(p=>
            (p.Spawned && p.IsBurning()) || p.health.hediffSet.hediffs.Any(h=>h.def.defName=="Burn")),
            "Provider verb burns a target while preserving mounted job");
    }
}
