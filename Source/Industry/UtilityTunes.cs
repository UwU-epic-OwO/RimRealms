using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class UtilityTunes
{
    static UtilityTunes(){
        var h=new Harmony("rimrealms.industry.utilities");
        HarmonyMethod Hook(string name)=>new(typeof(UtilityTunes),name);
        h.Patch(AccessTools.PropertyGetter(typeof(CompPowerTrader),"PowerOutput"),postfix:Hook(nameof(Output)));
        h.Patch(AccessTools.Method(typeof(FertilityGrid),"CalculateFertilityAt"),postfix:Hook(nameof(Fertility)));
        h.Patch(AccessTools.PropertyGetter(typeof(CompPowerBattery),"AmountCanAccept"),postfix:Hook(nameof(Room)));
        h.Patch(AccessTools.Method(typeof(CompPowerBattery),"AddEnergy"),prefix:Hook(nameof(BeforeCharge)),postfix:Hook(nameof(Charge)));
        if(ModsConfig.IsActive("CETeam.CombatExtended"))return;
        h.Patch(AccessTools.Method(typeof(Verb),"TryCastNextBurstShot"),prefix:Hook(nameof(Start)),finalizer:Hook(nameof(Finish)));
        h.Patch(AccessTools.Method(typeof(VerbProperties),"AdjustedArmorPenetration",new[]{typeof(Verb),typeof(Pawn)}),
            postfix:Hook(nameof(Penetration)));
        h.Patch(AccessTools.Method(typeof(VerbProperties),"AdjustedCooldownTicks"),postfix:Hook(nameof(Cooldown)));
        h.Patch(AccessTools.Method(typeof(Verb_MeleeAttack),"GetDodgeChance"),postfix:Hook(nameof(Dodge)));
        h.Patch(AccessTools.Method(typeof(Verb_Shoot),"TryCastShot"),postfix:Hook(nameof(Launch)));
        h.Patch(AccessTools.Method(typeof(Verb_MeleeAttack),"GetNonMissChance"),postfix:Hook(nameof(HitChance)));
        h.Patch(AccessTools.Method(typeof(Verb_MeleeAttack),"TryCastShot"),postfix:Hook(nameof(Swing)));
    }
    static void Output(CompPowerTrader __instance,ref float __result){
        if(__result==0 || __instance.parent?.GetComp<WorkTune>() is not {left:>0} tune)return;
        float watts=__result;
        __result=tune.mode switch{
            Adjustment.Draft when watts>0=>watts*1.25f,
            Adjustment.Solar when watts>0 && watts<1700=>Math.Min(1700,watts*1.15f),
            Adjustment.Wind when watts>0 && watts<2300=>Math.Min(2300,watts*1.2f),
            Adjustment.Turbine when watts>0=>watts*1.1f,
            Adjustment.Standby when watts<0 && tune.IdleGun=>watts*.6f,
            Adjustment.Compression when watts<0 && tune.Compressing=>watts*1.15f,
            Adjustment.Emergency when watts<0 && tune.buffer<__instance.Props.PowerConsumption*5000=>watts-14,
            Adjustment.Economy when watts<0=>watts*.75f,
            Adjustment.FastCharge when watts<0 && tune.Charging=>watts*1.25f,
            Adjustment.Pumps when watts<0=>watts*.8f,
            Adjustment.Nutrients when watts<0=>watts*1.3f,
            _=>watts
        };
    }
    static void Fertility(Map ___map,IntVec3 __0,ref float __result){
        if(__0.GetEdifice(___map) is Building b && b.def.defName=="HydroponicsBasin" &&
            b.GetComp<WorkTune>() is {mode:Adjustment.Nutrients,left:>0} && b.GetComp<CompPowerTrader>().PowerOn)
            __result*=1.15f;
    }

    // Reduce the input ceiling by the same ratio used to increase stored charge.
    // Account for fractional Wd across ticks without altering shared battery properties.
    static float Ratio(CompPowerBattery cell){
        float rate=cell.Props.efficiency;
        return rate>0 && rate<1?Math.Min(1,rate+.15f)/rate:1;
    }
    static void Room(CompPowerBattery __instance,ref float __result){
        if(__result>0 && __instance.parent.GetComp<WorkTune>() is {mode:Adjustment.Charging,left:>0})
            __result/=Ratio(__instance);
    }
    static void BeforeCharge(float ___storedEnergy,out float __state)=>__state=___storedEnergy;
    static void Charge(CompPowerBattery __instance,float __state,ref float ___storedEnergy){
        if(___storedEnergy<=__state || __instance.parent.GetComp<WorkTune>() is not {left:>0} tune)return;
        if(tune.mode==Adjustment.Deep){tune.FractionalUse(___storedEnergy-__state);return;}
        if(tune.mode!=Adjustment.Charging)return;
        float rate=Ratio(__instance);
        float paid=Math.Min(tune.left-tune.fraction,(___storedEnergy-__state)*rate);
        ___storedEnergy=Math.Min(__instance.Props.storedEnergyMax,___storedEnergy+paid*(1-1/rate));
        tune.fraction+=paid;
        int units=(int)tune.fraction;
        tune.fraction-=units;
        tune.Spend(units);
    }
    static WorkTune Held(Verb v)=>v.CasterIsPawn && v.EquipmentSource is ThingWithComps gear &&
        v.CasterPawn.equipment?.Primary==gear?gear.GetComp<WorkTune>():null;
    static void Start(Verb __instance,int ___burstShotsLeft){
        if(___burstShotsLeft==__instance.BurstShotCount && Held(__instance) is WorkTune t)
            t.volley=t.Works?t.mode:Adjustment.None;
    }
    static void Finish(Verb __instance,int ___burstShotsLeft){
        if((___burstShotsLeft<=0 || !__instance.Bursting) && Held(__instance) is WorkTune t)t.volley=Adjustment.None;
    }
    static void Penetration(Verb __0,ref float __result){
        if(__0?.verbProps.meleeDamageDef?.armorCategory?.defName=="Sharp" && Held(__0)?.WeaponMode==Adjustment.Edge)
            __result*=1.1f;
    }
    static void Cooldown(Verb __0,ref int __result){
        if(__0==null || __result<=0)return;
        float factor=Held(__0)?.WeaponMode switch{
            Adjustment.Smooth or Adjustment.Quick=>.88f,Adjustment.Weighted=>1.15f,Adjustment.Edge=>1.1f,_=>1
        };
        if(factor!=1)__result=Math.Max(1,(int)Math.Round(__result*factor));
    }
    static WorkTune Guard(LocalTargetInfo target)=>target.Pawn?.equipment?.Primary?.GetComp<WorkTune>()
        is {mode:Adjustment.Guard,left:>0} t?t:null;
    static void Dodge(LocalTargetInfo __0,ref float __result){
        if(__result>0 && Guard(__0)!=null)__result=Math.Min(1,__result+.03f);
    }
    static void Launch(Verb_Shoot __instance,int ___burstShotsLeft,bool __result){
        if(__result && ___burstShotsLeft==__instance.BurstShotCount && Held(__instance) is {mode:Adjustment.Shoulder or
            Adjustment.Align or Adjustment.Smooth or Adjustment.Heavy} tune)
            tune.Spend(1);
    }
    static void HitChance(Verb_MeleeAttack __instance,ref float __result){
        if(Held(__instance) is {mode:Adjustment.Grip,left:>0})__result=Math.Min(1,__result*1.1f);
    }
    static void Swing(Verb_MeleeAttack __instance){
        if(Held(__instance) is {mode:Adjustment.Grip or Adjustment.Quick or Adjustment.Weighted or Adjustment.Edge} tune)tune.Spend(1);
        Guard(__instance.CurrentTarget)?.Spend(1);
    }
}
