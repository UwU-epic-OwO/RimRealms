using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

[StaticConstructorOnStartup]
static class RogueHooks
{
    static RogueHooks(){
        var h=new Harmony("rimdnd.attributes.rogue");
        HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(RogueHooks),name);
        h.Patch(AccessTools.Method(typeof(AttackTargetFinder),"BestAttackTarget"),prefix:Hook(nameof(Disguise)));
        h.Patch(AccessTools.Method(typeof(AttackTargetFinder),"BestShootTargetFromCurrentPosition"),prefix:Hook(nameof(Disguise)));
        h.Patch(AccessTools.Method(typeof(StatPart_Glow),"FactorFromGlow"),postfix:Hook(nameof(SeeInDarkness)));
        h.Patch(AccessTools.Method(typeof(JobDriver),"DriverTickInterval"),prefix:Hook(nameof(HandleItems)));
        h.Patch(AccessTools.PropertyGetter(typeof(Verb),"WarmupTime"),postfix:Hook(nameof(Consumable)));
    }
    // Keep map illumination and bonuses intact. Only negate the personal penalty.
    static void SeeInDarkness(Thing __0,ref float __result){
        if(__result<1f && __0 is Pawn pawn && pawn.GetComp<OriginComp>()?.DevilSight==true)__result=1f;
    }
    // Preserve existing predicates so an attacker can select another valid target.
    static void Disguise(IAttackTargetSearcher searcher,ref Predicate<Thing> validator){
        var observer=searcher?.Thing;
        if(observer==null)return;
        if(validator==null && observer is Pawn pawn && pawn.GetComp<OriginComp>() is OriginComp comp){
            validator=comp.DisguiseValidator;
            return;
        }
        validator=Combine(observer,validator);
    }
    // Keep closures off the common path. A caller-supplied predicate may
    // contain per-search state and must never be retained by the pawn.
    static Predicate<Thing> Combine(Thing observer,Predicate<Thing> prior)=>
        t=>(prior==null || prior(t)) && SearchVisible(observer,t);
    internal static bool SearchVisible(Thing observer,Thing t)=>
        t is not Pawn p || p.GetComp<OriginComp>()?.HiddenFromSearch!=true || !p.HostileTo(observer) ||
        observer is Pawn viewer && viewer.GetComp<OriginComp>()?.SeesDisguise(p)==true;
    // Only reduce a timed delay. Movement, reservations, charges and finish
    // actions still run in the game's original job driver.
    internal static bool TimedHandling(string job)=>job is "Equip" or "Wear" or "RemoveApparel" or "DropEquipment" or
        "TakeInventory" or "PickupToHold" or "Reload" or "UnloadInventory" or "UnloadYourInventory" or
        "UseArtifact" or "UseItem" or "TakeCountToInventory" or "TakeFromOtherInventory" or "UseVerbOnThing"
        or "UseVerbOnThingStatic" or "UseVerbOnThingStaticReserve";
    static void HandleItems(JobDriver __instance,int delta){
        if(__instance.ticksLeftThisToil<=1 || !TimedHandling(__instance.job?.def?.defName) ||
           __instance.pawn?.GetComp<OriginComp>()?.FastHandsActive!=true)return;
        __instance.ticksLeftThisToil=Math.Max(1,__instance.ticksLeftThisToil-delta);
    }
    static void Consumable(Verb __instance,ref float __result){
        if(__result<=0 || !__instance.CasterIsPawn || __instance.CasterPawn?.GetComp<OriginComp>()?.FastHandsActive!=true)return;
        if(__instance.EquipmentSource?.def.defName is "Gun_DoomsdayRocket" or "Gun_TripleRocket" or
           "Apparel_PsychicShockLance" or "Apparel_PsychicInsanityLance")__result*=.5f;
    }
}

public sealed partial class OriginComp
{
    Predicate<Thing> disguiseValidator;
    internal Predicate<Thing> DisguiseValidator=>disguiseValidator??=t=>RogueHooks.SearchVisible(Caster,t);
    internal bool HiddenFromSearch =>FeigningDeath || InRopeTrick || ControlPhased || ThiefHidden || ConcealedAssassin || PsychicHidden || ShadowHidden || BoonInvisible || cloakEnd>PowerTick && Active && !LostTraining;
    internal bool CanPerceive(Pawn p){
        if(p==null)return false;
        if(p==Caster)return true;
        var target=p.GetComp<OriginComp>();
        if(target!=null && (target.ControlPhased || target.InRopeTrick))return false;
        return (target?.HiddenFromSearch!=true && !p.IsPsychologicallyInvisible()) || !p.HostileTo(Caster) || SeesDisguise(p);
    }
    void CancelEnemyAim(){
        foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned)
            if(p.HostileTo(Caster) && p.stances?.curStance is Stance_Warmup aim && aim.focusTarg.Thing==Caster && p.GetComp<OriginComp>()?.CanPerceive(Caster)!=true)
                p.stances.CancelBusyStanceSoft();
    }
    internal bool DevilSight=>UtilityActive("darkvision") || Active && !LostTraining &&
        (build?.Selected("Devil's Sight")==true || PathIs(PathClass.Sorcerer,3,"Shadow") || PathIs(PathClass.Ranger,3,"Gloom Stalker"));
    bool FeralSense(Pawn p)=>Active && !LostTraining && RangerLevel>=18 && Caster.Spawned && p?.Spawned==true &&
        Caster.Map==p.Map && p.GetComp<OriginComp>() is {InRopeTrick:false,ControlPhased:false} &&
        !Controlled(Condition.Incapacitated) && InSight(Caster,p,6);
    internal bool SeesDisguise(Pawn p)=>FeralSense(p) || (ThirdEyeOpen || UtilityActive("seeInvisible") || UtilityActive("trueSeeing") || FeatOn("Boon of Truesight") || build?.Selected("Witch Sight")==true) && InSight(Caster,p,16);
}
