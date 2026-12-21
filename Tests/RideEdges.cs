using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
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
