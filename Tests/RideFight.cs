using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void RideFight(Action<bool,string> check,Action<string> log){
        RideEdges(check,log);
        var map=Caster.Map;
        // A previous rider in the next cone correctly blocks automatic fire.
        IntVec3 ClearLane()=>GenRadial.RadialCellsAround(Caster.Position,65,false).First(c=>c.DistanceToSquared(Caster.Position)>144 &&
            !map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.InHorDistOf(c,14)) &&
            Enumerable.Range(0,10).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Roofed(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null && cell.GetCover(map)==null && !cell.ContainsStaticFire(map);
            }));
        var origin=ClearLane();
        Pawn Spawn(PawnKindDef k,Faction faction,int offset,float age=6f){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(k,faction,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:age));
            GenSpawn.Spawn(p,origin+IntVec3.East*offset,map);
            return p;
        }
        Pawn Train(string kind,float age=6){
            var p=Spawn(PawnKindDef.Named(kind),Faction.OfPlayer,0,age);
            foreach(var skill in new[]{TrainableDefOf.Tameness,TrainableDefOf.Obedience,TrainableDefOf.Release})
                p.training.Train(skill,Caster,true);
            return p;
        }
        var rider=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,0,28);
        rider.drafter.Drafted=true;
        var dragon=Train(SkywyrmComp.Race);
        var d=dragon.GetComp<SkywyrmComp>();
        d.manualOnly=true;
        check(d.FlightBlock==null && d.BreathBlock==null,"Healthy skywyrm ready");
        var gu=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="GiddyUpCore");
        var eligibility=gu.GetType("GiddyUp.IsMountableUtility").GetMethod("IsMountable");
        bool Eligible(Pawn p){
            object[] args={p,null,rider,true,true,true,null};
            bool result=(bool)eligibility.Invoke(null,args);
            log(p.def.defName+" rider eligibility "+args[1]);
            return result;
        }
        check(Eligible(dragon),"Giddy-Up accepts a trained adult skywyrm");
        var mount=gu.GetType("GiddyUp.MountUtility");
        var go=mount.GetMethod("GoMount");
        go.Invoke(null,new object[]{rider,dragon,Enum.Parse(go.GetParameters()[2].ParameterType,"Instant"),null,null});
        for(int i=0;i<10;i++)Find.TickManager.DoSingleTick();
        log($"Ride {rider.CurJobDef} {dragon.CurJobDef} {dragon.CurJobDef?.modContentPack?.PackageIdPlayerFacing} {dragon.Position} {rider.Position}");
        check(DragonRiding.Rider(dragon)==rider && DragonRiding.Mount(rider)==d,"Giddy-Up mounted pair");
        check(d.FlightBlock==null && !d.Fly(origin) && dragon.Spawned,"Mounted soar requires an empty destination "+d.FlightBlock);
        var landing=origin+IntVec3.East*9;
        check(d.Fly(landing,rider),"Rider orders flight");
        for(int i=0;i<15;i++)Find.TickManager.DoSingleTick();
        log($"Midflight {rider.CurJobDef} {rider.Position} {dragon.Position} {dragon.DrawPos}");
        check(rider.jobs.curDriver is MountedFlight && dragon.Position==rider.Position && dragon.Position!=origin &&
            dragon.DrawPos.z>dragon.Position.z+1 && !d.Fly(origin),"Airborne pair follows the same arc and cannot relaunch");
        for(int i=0;i<36;i++)Find.TickManager.DoSingleTick();
        check(dragon.Position==landing && rider.Position==landing && DragonRiding.Mount(rider)==d &&
            d.FlightBlock?.StartsWith("Ready")==true,"Mounted landing preserves bond and cooldown");
        check(rider.GetGizmos().OfType<Command_Action>().Count(g=>g.defaultLabel=="Fire breath")==1,"Rider has one breath control");
        var goal=origin+IntVec3.East*2;
        check(rider.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto,goal),requestQueueing:false),"Mounted travel order");
        for(int i=0;i<250 && rider.Position!=goal;i++)Find.TickManager.DoSingleTick();
        for(int i=0;i<3;i++)Find.TickManager.DoSingleTick();
        check(rider.Position==goal && dragon.Position==goal && DragonRiding.Mount(rider)==d,"Rider and dragon move together");
        var target=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,5,31);
        target.apparel.DestroyAll();
        var ally=Spawn(PawnKindDef.Named("Muffalo"),Faction.OfPlayer,3);
        // A severed part can replace the injury outright.
        float Damage(Pawn p)=>p.health.hediffSet.hediffs.Sum(h=>h is Hediff_Injury?h.Severity:
            h is Hediff_MissingPart && h.Part!=null?h.Part.def.GetMaxHealth(p):0f);
        var before=(Damage(target),Damage(rider),Damage(ally));
        check(!d.Fire(target) && d.Fire(target.Position) && (target.Dead || Damage(target)>before.Item1) && Damage(rider)==before.Item2 &&
            (ally.Dead || Damage(ally)>before.Item3) && !d.Fire(target.Position),"Mounted fire breath damages enemy, hits ally but spares rider, respects cooldown");
        if(target.Spawned)target.Destroy();
        mount.GetMethod("Dismount").Invoke(null,new object[]{rider,dragon,null,true,default(IntVec3),false,false});
        check(!DragonRiding.Riding(rider) && DragonRiding.Mount(rider)==null,"Dismount immediately removes rider controls");
        int elapsed=0;
        while(DragonRiding.Occupied(dragon) && elapsed<90){
            Find.TickManager.DoSingleTick();
            elapsed++;
        }
        log($"Mount job released after {elapsed} ticks, job {dragon.CurJobDef}");
        check(!DragonRiding.Riding(rider) && DragonRiding.Mount(rider)==null && !DragonRiding.Occupied(dragon),"Dismount releases controls and mount");
        check(!Eligible(Train(SkywyrmComp.Frost,1.5f)),"Juveniles cannot be ridden");
        foreach(string kind in new[]{SkywyrmComp.Frost,SkywyrmComp.Storm,SkywyrmComp.Venom,"AA_Behemoth","AA_DecayDrake","DND_FaerieDragon"}){
            if((kind is "AA_Behemoth" or "AA_DecayDrake" or "DND_FaerieDragon") &&
                DefDatabase<PawnKindDef>.GetNamedSilentFail(kind)==null)continue;
            var animal=Train(kind);
            bool allowed=Eligible(animal);
            if(SkywyrmComp.IsNative(animal))check(allowed,"Adult mount "+kind);
            animal.Destroy();
        }
        origin=ClearLane();
        var friend=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,0,28);
        var body=friend.GetComp<OriginComp>();
        check(body.StartForm("truePoly",SkywyrmComp.Race,rider,30) && body.HasForm && !Eligible(friend),
            "A dragon-shaped colonist is not a mount");
        for(int i=0;i<40;i++)Find.TickManager.DoSingleTick();
        check(!body.HasForm && !DragonRiding.Occupied(friend),"Reversion leaves no mounted job");
        var storm=Train(SkywyrmComp.Storm);
        var comp=storm.GetComp<SkywyrmComp>();
        comp.manualOnly=true;
        Hediff Hit(string part,float fraction){
            var b=storm.RaceProps.body.AllParts.First(x=>x.def.defName==part);
            var h=HediffMaker.MakeHediff(HediffDef.Named("Bruise"),storm,b);
            h.Severity=b.def.GetMaxHealth(storm)*fraction;
            storm.health.AddHediff(h);
            return h;
        }
        var wing=Hit("RR_DrakeWing",.35f);
        check(comp.FlightBlock==null,"Light wing damage permits flight");
        wing.Severity=wing.Part.def.GetMaxHealth(storm)*.65f;
        check(!comp.Wings && !comp.Fly(origin+IntVec3.East) && comp.BreathBlock==null,"Severe wing damage grounds without disabling breath");
        storm.health.RemoveHediff(wing);
        check(comp.Wings && comp.FlightBlock==null,"Healing a wing restores flight");
        foreach(var part in new[]{"AnimalJaw","RR_FlameSac"}){
            var wound=Hit(part,.65f);
            check(!comp.BreathOrgans && comp.BreathBlock!=null && comp.Wings,part+" blocks breath independently");
            storm.health.RemoveHediff(wound);
        }
        storm.health.AddHediff(HediffDefOf.MissingBodyPart,wing.Part);
        var enemy=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,5,30);
        enemy.apparel.DestroyAll();
        float damage=Damage(enemy);
        check(!comp.Wings && comp.Fire(enemy.Position) && (enemy.Dead || Damage(enemy)>damage),"Grounded storm dragon hits with lightning");
        Eligible(storm);
        if(enemy.Spawned)enemy.Destroy();
        storm.Destroy();
        var green=Train(SkywyrmComp.Venom);
        var venom=green.GetComp<SkywyrmComp>();
        var hero=friend.GetComp<OriginComp>();
        var stats=hero.GeneratedScores();
        hero.build=AdventurerDraft(PathClass.Fighter,3,false,stats.Scores);
        hero.ApplySpent(stats);
        hero.Invalidate();
        friend.drafter.Drafted=true;
        go.Invoke(null,new object[]{friend,green,Enum.Parse(go.GetParameters()[2].ParameterType,"Instant"),null,null});
        var threat=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,7,30);
        threat.stances.stunner.StunFor(300,friend);
        hero.SetDelegate(2);
        hero.SetMovement(0);
        venom.manualOnly=true;
        for(int i=0;i<35;i++)Find.TickManager.DoSingleTick();
        check(hero.DelegatedMountTarget==threat && venom.BreathBlock==null,"Delegation respects manual breath");
        venom.manualOnly=false;
        for(int i=0;i<35 && venom.BreathBlock==null;i++)Find.TickManager.DoSingleTick();
        check(venom.BreathBlock?.StartsWith("Ready")==true && DragonRiding.Rider(green)==friend,
            "Delegated rider shares a target with automatic breath");
        hero.SetDelegate(0);
        if(threat.Spawned)threat.Destroy();
        origin=ClearLane();
        var frost=Train(SkywyrmComp.Frost);
        var ice=frost.GetComp<SkywyrmComp>();
        var knight=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,0,25);
        knight.drafter.Drafted=true;
        check(Eligible(frost),"Frost dragon eligible for mounted orders");
        go.Invoke(null,new object[]{knight,frost,Enum.Parse(go.GetParameters()[2].ParameterType,"Try"),null,null});
        for(int i=0;i<1200 && !DragonRiding.Riding(knight);i++)Find.TickManager.DoSingleTick();
        log($"Mount job {knight.CurJobDef} {frost.CurJobDef}");
        check(DragonRiding.Rider(frost)==knight,"Giddy-Up completes the ordinary mount job");
        var foe=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,7,30);
        foe.apparel.DestroyAll();
        foe.stances.stunner.StunFor(360,knight);
        float first=Damage(foe);
        check(knight.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,foe),requestQueueing:false),"Mounted attack order");
        for(int i=0;i<32 && ice.BreathBlock==null;i++)Find.TickManager.DoSingleTick();
        log($"Rider targeting {knight.CurJobDef} {ice.BreathBlock} range {foe.Position.DistanceTo(knight.Position)} damage {first} -> {Damage(foe)}");
        check(ice.BreathBlock?.StartsWith("Ready")==true && (foe.Dead || Damage(foe)>first),"Mounted automatic frost breath follows rider");
        if(foe.Spawned)foe.Destroy();
        for(int i=0;i<4;i++)Find.TickManager.DoSingleTick();
        check(DragonRiding.Mount(knight)==ice,"Riding continues after breath");
        Find.Selector.ClearSelection();
        Find.Selector.Select(knight);
        Find.CameraDriver.SetRootPosAndSize(knight.DrawPos,7f);
    }
    internal void RideReload(Action<bool,string> check,Action<string> log){
        var frost=Caster.Map.mapPawns.AllPawnsSpawned.Single(p=>p.def.defName==SkywyrmComp.Frost && p.ageTracker.Adult);
        var rider=DragonRiding.Rider(frost);
        var ice=frost.GetComp<SkywyrmComp>();
        Find.Selector.ClearSelection();
        Find.Selector.Select(rider);
        Find.CameraDriver.SetRootPosAndSize(rider.DrawPos,7f);
        log($"Reload {rider} {frost.CurJobDef} {ice.BreathBlock} flight {ice.FlightBlock} stance {frost.stances.curStance}");
        check(rider!=null && DragonRiding.Mount(rider)==ice && ice.BreathBlock?.StartsWith("Ready")==true,
            "Reload immediately restores mounted controls and breath cooldown");
        // The save is made four ticks into a 50-tick frost breath.
        for(int i=0;i<50 && frost.stances.FullBodyBusy;i++)Find.TickManager.DoSingleTick();
        log($"After breath pose {ice.FlightBlock} stance {frost.stances.curStance}");
        check(rider!=null && DragonRiding.Mount(rider)==ice && ice.FlightBlock==null &&
            ice.BreathBlock?.StartsWith("Ready")==true,"Reload restores pairing, flight guard and breath cooldown");
    }
}
