using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class WorkTune
{
    internal void FractionalUse(float n){
        fraction+=n;
        int used=(int)fraction;
        if(used>0){fraction-=used;Spend(used);}
    }
    internal bool Bearing(Adjustment test)=>mode==test && Works;
    internal CompProperties_Battery extraCapacity;
}

[StaticConstructorOnStartup]
internal static class ServiceEffects
{
    static ServiceEffects(){
        var h=new Harmony("rimrealms.industry.services");
        HarmonyMethod Hook(string id)=>new(typeof(ServiceEffects),id);
        void After(Type type,string method,string hook)=>h.Patch(AccessTools.Method(type,method),postfix:Hook(hook));
        After(typeof(Building_FermentingBarrel),"get_ProgressPerTickAtCurrentTemp",nameof(Ferment));
        After(typeof(Building_FermentingBarrel),"TakeOutBeer",nameof(Decant));
        h.Patch(AccessTools.Method(typeof(Building_Door),"DoorOpen"),prefix:Hook(nameof(Opening)),postfix:Hook(nameof(Opened)));
        After(typeof(TendUtility),"DoTend",nameof(Tended));
        After(typeof(Bill_Medical),"Notify_IterationCompleted",nameof(Operated));
        After(typeof(CompPowerBattery),"get_Props",nameof(Capacity));
        h.Patch(AccessTools.Method(typeof(CompPowerBattery),"CompTick"),transpiler:Hook(nameof(Leakage)));
        After(typeof(Building_TurretGun),"BurstComplete",nameof(Burst));
        After(typeof(JobDriver_Refuel),"MakeNewToils",nameof(FasterService));
        if(ModsConfig.BiotechActive){
            h.Patch(AccessTools.Method(typeof(Building_MechCharger),"Tick"),transpiler:Hook(nameof(BoostCharge)));
            After(typeof(JobDriver_RepairMech),"get_TicksPerHeal",nameof(Repair));
        }
        if(ModsConfig.AnomalyActive)After(typeof(CompMechPowerCell),"PostSpawnSetup",nameof(BatteryLife));
        foreach(var stat in new[]{StatDefOf.DoorOpenSpeed,StatDefOf.MedicalTendQualityOffset,StatDefOf.ShootingAccuracyTurret,
            StatDefOf.ArmorRating_Sharp,StatDefOf.ArmorRating_Blunt,StatDefOf.ResearchSpeed,StatDefOf.PlantWorkSpeed,
            StatDefOf.MedicalTendSpeed,StatDefOf.ConstructionSpeed,StatDefOf.CarryingCapacity,StatDefOf.WorkSpeedGlobal,
            StatDefOf.MoveSpeed,StatDefOf.AccuracyMedium,StatDefOf.AccuracyLong,StatDef.Named("MedicalOperationSpeed")}){
            stat.parts=stat.parts==null?new():new(stat.parts);
            stat.parts.Add(new ServiceStat{parentStat=stat});
        }
    }
    static void Ferment(Building_FermentingBarrel __instance,ref float __result){
        if(__result>0 && __instance.GetComp<WorkTune>()?.Bearing(Adjustment.Ferment)==true)__result*=1.2f;
    }
    static void Decant(Building_FermentingBarrel __instance,Thing __result){
        if(__result!=null && __instance.GetComp<WorkTune>() is {mode:Adjustment.Ferment} t)t.Spend(1);
    }
    static void Opening(Building_Door __instance,out bool __state)=>__state=__instance.Open;
    static void Opened(Building_Door __instance,bool __state){
        if(!__state && __instance.Open && __instance.GetComp<WorkTune>() is {mode:Adjustment.Door} t)t.Spend(1);
    }
    static void Tended(Pawn __1){
        if(__1?.CurrentBed()?.GetComp<WorkTune>() is {mode:Adjustment.Sterile} t)t.Spend(1);
    }
    static void Operated(Bill_Medical __instance){
        if((__instance.billStack?.billGiver as Pawn)?.CurrentBed()?.GetComp<WorkTune>() is {mode:Adjustment.Surgical} t)t.Spend(1);
    }
    // A battery loads storedPower before the tune comp reads its mode. Keep that energy through
    // the native clamp in PostExposeData, also when an expired setup still holds excess charge.
    static void Capacity(CompPowerBattery __instance,ref CompProperties_Battery __result,float ___storedEnergy){
        if(__instance.parent?.GetComp<WorkTune>() is not WorkTune t)return;
        bool deep=t.Bearing(Adjustment.Deep);
        if(!deep && ___storedEnergy<=__result.storedEnergyMax)return;
        var props=t.extraCapacity??=new CompProperties_Battery();
        props.efficiency=__result.efficiency;
        props.storedEnergyMax=Math.Max(___storedEnergy,__result.storedEnergyMax*(deep?1.25f:1));
        __result=props;
    }
    static IEnumerable<CodeInstruction> Leakage(IEnumerable<CodeInstruction> source){
        foreach(var ins in source){
            yield return ins;
            if(ins.opcode!=OpCodes.Ldc_R4 || (float)ins.operand!=5f)continue;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return CodeInstruction.Call(typeof(ServiceEffects),nameof(Leak));
        }
    }
    static float Leak(float watts,CompPowerBattery cell){
        if(cell.StoredEnergy<=0 || cell.parent.GetComp<WorkTune>() is not {mode:Adjustment.Leakage,left:>0} t)return watts;
        t.Spend(1);
        return watts*.4f;
    }
    // Modify both actual charge and the matching waste increment before vanilla checks its pack threshold.
    static IEnumerable<CodeInstruction> BoostCharge(IEnumerable<CodeInstruction> source){
        foreach(var ins in source){
            yield return ins;
            bool power=ins.opcode==OpCodes.Ldc_R4 && Math.Abs((float)ins.operand-50f/60000)<1e-9f;
            if(!power && !ins.Calls(AccessTools.PropertyGetter(typeof(Building_MechCharger),"WasteProducedPerTick")))continue;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return CodeInstruction.Call(typeof(ServiceEffects),power?nameof(Charge):nameof(Waste));
        }
    }
    static float Charge(float amount,Building_MechCharger charger){
        var t=charger.GetComp<WorkTune>();
        if(t?.Bearing(Adjustment.FastCharge)!=true || !t.Charging)return amount;
        t.chargeTick=GenTicks.TicksGame;
        t.Spend(1);
        return amount*1.2f;
    }
    static float Waste(float amount,Building_MechCharger charger)=>
        charger.GetComp<WorkTune>()?.chargeTick==GenTicks.TicksGame?amount*1.2f:amount;
    static void Repair(JobDriver_RepairMech __instance,ref int __result){
        var job=__instance.job;
        if(job?.targetA.Pawn?.GetComp<WorkTune>() is not WorkTune t || !WorkTune.Controlled(job.targetA.Pawn))return;
        if(t.repairUntil>GuildLedger.Now){
            t.repairJob=job.loadID;
            t.repairUntil=0;
        }
        if(t.repairJob==job.loadID)__result=Math.Max(1,(int)Math.Round(__result*.8));
    }
    static void Burst(Building_TurretGun __instance,ref int ___burstCooldownTicksLeft){
        var t=__instance.GetComp<WorkTune>();
        if(t==null || ___burstCooldownTicksLeft<=0)return;
        bool cover=t.coverUntil>GuildLedger.Now;
        bool cycle=t.Bearing(Adjustment.Cycle);
        if(!cycle && !cover)return;
        ___burstCooldownTicksLeft=Math.Max(1,(int)Math.Round(___burstCooldownTicksLeft*(cover?.75:.85)));
        if(cycle)t.Spend(1);
        t.coverUntil=0;
    }
    static void FasterService(JobDriver_Refuel __instance,ref IEnumerable<Toil> __result){
        if(__instance.job?.targetA.Thing is Building_TurretGun gun && gun.GetComp<WorkTune>()?.InstalledGun==true &&
            !ExtendedCombat.Enabled && WorkTune.Expert(__instance.pawn,"Artillerist",5))__result=ServiceToils(__result);
    }
    static IEnumerable<Toil> ServiceToils(IEnumerable<Toil> toils){
        foreach(var toil in toils){
            if(toil.defaultCompleteMode==ToilCompleteMode.Delay && toil.defaultDuration==240)toil.defaultDuration=168;
            yield return toil;
        }
    }
    static void BatteryLife(CompMechPowerCell __instance,bool __0,ref int ___powerTicksLeft){
        if(__0 || __instance.parent?.def.defName!="Turret_TacticalTurret")return;
        if(__instance.parent.GetComp<WorkTune>() is WorkTune transferred)GuildWeaponHit.TransferPack(transferred);
        if(__instance.parent.GetComp<WorkTune>() is {mode:Adjustment.PackLife,left:>0} t){
            ___powerTicksLeft+=___powerTicksLeft/2;
            t.Spend(1);
        }
    }
}

public sealed partial class WorkTune
{
    internal int chargeTick=-1;
}
