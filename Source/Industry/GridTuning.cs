using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class WorkTune
{
    internal bool released;
    // Watt-ticks. One full vanilla reserve is 70 W for 5,000 ticks.
    internal float buffer;
    internal int pumpTick=-1;
    internal bool Compressing=>parent.GetComp<CompTempControl>()?.operatingAtHighPower==true;
    internal void TrackPower(){
        if(mode==Adjustment.Emergency && parent.Spawned && left>0)
            Current.Game.GetComponent<PumpReserves>().Track(this);
    }
    internal string PumpInfo(){
        var power=parent.GetComp<CompPowerTrader>();
        float watts=Math.Max(1,power.Props.PowerConsumption);
        string status=power.PowerOn?buffer<5000*watts?"ChargingPump":"FullPump":pumpTick>=GenTicks.TicksGame-1?"UsingPump":"StoppedPump";
        return "RR_PumpInfo".Translate((buffer/watts/2500).ToString("0.00"),("RR_"+status).Translate());
    }
}

public sealed class PumpReserves : GameComponent
{
    public PumpReserves(Game game){}
    readonly HashSet<WorkTune> active=new();
    internal void Track(WorkTune t)=>active.Add(t);
    public override void GameComponentTick(){
        if(active.Count>0)active.RemoveWhere(TickPump);
    }
    static bool TickPump(WorkTune t){
        var b=t.parent;
        if(!b.Spawned || !t.Bearing(Adjustment.Emergency))return true;
        var power=b.GetComp<CompPowerTrader>();
        if(power.PowerNet==null || b.IsBrokenDown() || !FlickUtility.WantsToBeOn(b) ||
            b.Map.gameConditionManager.ElectricityDisabled(b.Map))return false;
        float watts=power.Props.PowerConsumption;
        if(watts<=0)return false;
        if(power.PowerOn){
            if(power.PowerOutput<0)t.buffer=Math.Min(5000*watts,t.buffer+14);
        }else if(t.buffer>=watts){
            t.buffer-=watts;
            t.pumpTick=GenTicks.TicksGame;
        }
        return false;
    }
}

[StaticConstructorOnStartup]
internal static class GridTuning
{
    // Reserve only affects ordinary network dispatch. Shorts, explosions, leakage,
    // the battery inspector and direct scripted drains still see all stored energy.
    [ThreadStatic] static int dispatch;
    static GridTuning(){
        var h=new Harmony("rimrealms.industry.grid");
        HarmonyMethod Hook(string name)=>new(typeof(GridTuning),name);
        foreach(string name in new[]{"PowerNetTick","CanPowerNow"})
            h.Patch(AccessTools.Method(typeof(PowerNet),name),prefix:Hook(nameof(Begin)),finalizer:Hook(nameof(End)));
        foreach(string name in new[]{"CurrentStoredEnergy","ChangeStoredEnergy"})
            h.Patch(AccessTools.Method(typeof(PowerNet),name),transpiler:Hook(nameof(Dispatch)));
        h.Patch(AccessTools.Method(typeof(Building_PlantGrower),"TickRare"),transpiler:Hook(nameof(Pumps)));
        h.Patch(AccessTools.Method(typeof(Building_Cooler),"TickRare"),transpiler:Hook(nameof(Cooling)));
    }
    static void Begin()=>dispatch++;
    static void End()=>dispatch--;
    internal static float Available(CompPowerBattery cell){
        if(cell.parent.GetComp<WorkTune>() is not {mode:Adjustment.Reserve,left:>0,released:false})return cell.StoredEnergy;
        return Math.Max(0,cell.StoredEnergy-.2f*cell.Props.storedEnergyMax);
    }
    static float Supply(CompPowerBattery cell)=>dispatch>0?Available(cell):cell.StoredEnergy;
    static IEnumerable<CodeInstruction> Dispatch(IEnumerable<CodeInstruction> code)=>
        code.MethodReplacer(AccessTools.PropertyGetter(typeof(CompPowerBattery),"StoredEnergy"),
            AccessTools.Method(typeof(GridTuning),nameof(Supply)));

    // Replace just the basin's rot check. The power trader, lamps and fertility are unchanged.
    static IEnumerable<CodeInstruction> Pumps(IEnumerable<CodeInstruction> code)=>
        code.MethodReplacer(AccessTools.PropertyGetter(typeof(CompPowerTrader),"PowerOn"),
            AccessTools.Method(typeof(GridTuning),nameof(PumpPower)));
    static bool PumpPower(CompPowerTrader power){
        if(power.PowerOn)return true;
        if(power.parent.GetComp<WorkTune>() is not {mode:Adjustment.Emergency,left:>0} t ||
            t.pumpTick<GenTicks.TicksGame-1)return false;
        var b=power.parent;
        return b.Spawned && !b.IsBrokenDown() && FlickUtility.WantsToBeOn(b) &&
            !b.Map.gameConditionManager.ElectricityDisabled(b.Map);
    }
    static IEnumerable<CodeInstruction> Cooling(IEnumerable<CodeInstruction> code){
        var field=AccessTools.Field(typeof(CompProperties_TempControl),"energyPerSecond");
        foreach(var ins in code){
            yield return ins;
            if(!ins.LoadsField(field))continue;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return CodeInstruction.Call(typeof(GridTuning),nameof(Compress));
        }
    }
    static float Compress(float energy,Building_Cooler b)=>
        b.GetComp<WorkTune>()?.Bearing(Adjustment.Compression)==true?energy*1.2f:energy;
}
