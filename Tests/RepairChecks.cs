using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal SummonedPawn RepairPatient(bool stone,IntVec3 spot){
        if(stone)return earth=SummonedPawn.CallEarth(Caster,spot);
        var p=SummonedPawn.BindSpirit(Caster,"construct",spot);
        spiritsBound=new(){p};
        return p;
    }
}

public sealed partial class GameProbe
{
    SummonedPawn patient;
    int phase,before;
    ThingDef material;
    void LiveRepair(Action<bool,string> check,Action<string> report){
        if(frames<12)return;
        var map=Find.CurrentMap;
        int Supply()=>map.listerThings.ThingsOfDef(material).Sum(t=>t.stackCount)+
            map.mapPawns.AllPawnsSpawned.Sum(p=>p.carryTracker?.CarriedThing is Thing t && t.def==material?t.stackCount:0);
        IntVec3 Spot()=>GenRadial.RadialCellsAround(subject.Position,22,false).First(c=>c.InBounds(map) &&
            c.Standable(map) && !c.Fogged(map) && !c.GetThingList(map).Any() && subject.CanReach(c,PathEndMode.OnCell,Danger.None));
        void Order(){
            var task=SpiritMechanic.Plan(subject,patient,true);
            check(task!=null,"Plan repair · "+patient.RepairCost);
            material=task.targetB.Thing.def;
            before=Supply();
            check(subject.jobs.TryTakeOrderedJob(task,JobTag.Misc),"Start repair");
            startTick=GenTicks.TicksGame;
        }
        void SupplyAndOrder(ThingDef item,int count){
            var t=GenSpawn.Spawn(item,Spot(),map);
            t.stackCount=count;
            t.SetForbidden(false,false);
            Order();
        }
        if(frames==12){
            subject=map.mapPawns.FreeColonistsSpawned.First(SpiritMechanic.Capable);
            subject.jobs.StopAll();
            patient=subject.GetComp<OriginComp>().RepairPatient(false,Spot());
            var arm=patient.RaceProps.body.AllParts.First(p=>p.def.defName=="MechanicalArm");
            patient.health.AddHediff(HediffDefOf.MissingBodyPart,arm);
            check(!patient.ConstructCanHaul && !patient.AutoRepair && SpiritMechanic.Plan(subject,patient,false)==null,"Manual by default");
            SupplyAndOrder(ThingDefOf.ComponentIndustrial,1);
        }
        Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
        if(phase==0 && subject.carryTracker.CarriedThing?.def==material){
            patient.drafter.Drafted=true;
            phase=1;
        }else if(phase==1 && subject.CurJobDef?.defName!=SpiritMechanic.Id){
            check(Supply()==before && patient.NeedsRepair,"Draft interruption returns material without repairing");
            patient.drafter.Drafted=false;
            phase=2;
            Order();
        }else if(phase>=2 && !patient.NeedsRepair){
            int cost=phase==3?5:1;
            check(before-Supply()==cost,"Consumed exactly "+cost+" "+material.defName);
            if(phase==2){
                check(patient.ConstructCanHaul && patient.SentinelParts=="","Replaced hammer restores hauling");
                var part=patient.RaceProps.body.AllParts.Single(p=>p.def.defName=="RR_WardCrystal");
                var damage=HediffMaker.MakeHediff(HediffDef.Named("Crush"),patient,part);
                damage.Severity=12;
                patient.health.AddHediff(damage);
                phase=3;
                patient.AutoRepair=true;
                subject.jobs.StopAll();
                foreach(var type in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                    if(!subject.WorkTypeIsDisabled(type))subject.workSettings.SetPriority(type,type==WorkTypeDefOf.Crafting?1:0);
                material=ThingDefOf.Steel;
                var stock=GenSpawn.Spawn(material,Spot(),map);
                stock.stackCount=12;
                stock.SetForbidden(false,false);
                before=Supply();
                var task=new JobGiver_Work().TryIssueJobPackage(subject,default).Job;
                check(task?.def.defName==SpiritMechanic.Id && !task.playerForced,"Crafting priority picks up automatic repair · "+task?.def);
                subject.jobs.StartJob(task,JobCondition.InterruptForced);
                startTick=GenTicks.TicksGame;
            }else if(phase==3){
                patient.Dissolve();
                patient=subject.GetComp<OriginComp>().RepairPatient(true,Spot());
                patient.health.AddHediff(HediffDefOf.MissingBodyPart,patient.RaceProps.body.AllParts.Single(p=>p.def.defName=="RR_TerraCore"));
                phase=4;
                SupplyAndOrder(ThingDef.Named("ChunkGranite"),1);
            }else{
                check(patient.EarthFunctional && patient.TerraParts=="","Rebuilt core restores mining");
                report("Field repairs complete");
                UnityEngine.Application.Quit();
            }
        }
        if(GenTicks.TicksGame-startTick>1600 || frames>3600)
            check(false,"Repair timeout "+phase+" · "+subject.CurJob+" · "+subject.jobs.curDriver?.CurToilString+" · "+patient.RepairStatus+" · "+patient.CurJob);
    }
}
