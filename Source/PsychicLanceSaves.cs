using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

[StaticConstructorOnStartup]
static partial class PsychicLanceSaves
{
    // Vanilla runs independent target comps, then spends a charge. Only skip
    // harmful effects from this cast, keeping goodwill and visuals intact.
    sealed class Cast
    {
        internal Thing item;
        internal Pawn user,target;
    }
    [ThreadStatic] static Cast resisted;

    static PsychicLanceSaves(){
        var harmony=new Harmony("rimrealms.psychiclances");
        HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(PsychicLanceSaves),name);
        harmony.Patch(AccessTools.Method(typeof(Verb_CastTargetEffect),"TryCastShot"),
            prefix:Hook(nameof(Begin)),finalizer:Hook(nameof(Restore)));
        foreach(var type in new[]{typeof(CompTargetEffect_PsychicShock),typeof(CompTargetEffect_Berserk),
                                  typeof(CompTargetEffect_BrainDamageChance)})
            harmony.Patch(AccessTools.Method(type,"DoEffectOn"),prefix:Hook(nameof(Apply)));
    }

    static void Begin(Verb_CastTargetEffect __instance,out Cast __state){
        __state=resisted;
        resisted=null;
        if(!SetupControls.HazardsEnabled || !RimDndMod.Settings.lanceSaves ||
           __instance is not Verb_CastTargetEffectLances lance ||
           lance.EquipmentSource is not ThingWithComps item)return;
        bool insanity=item.def.defName=="Apparel_PsychicInsanityLance";
        if(!insanity && item.def.defName!="Apparel_PsychicShockLance")return;
        var target=lance.CurrentTarget.Pawn;
        var user=lance.CasterPawn;
        if(user==null || target==null || target.Dead || target.kindDef.isBoss ||
           target.GetStatValue(StatDefOf.PsychicSensitivity)<=0f ||
           target.TryGetComp<OriginComp>() is not OriginComp defender)return;
        foreach(var effect in item.GetComps<CompTargetEffect>())
            if(!effect.CanApplyOn(target))return;
        bool saved=defender.TryLanceSave(user,insanity);
        ProbeOutcome(item,insanity,ref saved);
        if(saved)resisted=new Cast{item=item,user=user,target=target};
    }

    static partial void ProbeOutcome(Thing item,bool insanity,ref bool saved);
    static bool Apply(CompTargetEffect __instance,Pawn user,Thing target)=>
        resisted==null || resisted.item!=__instance.parent || resisted.user!=user || resisted.target!=target;
    static void Restore(Cast __state)=>resisted=__state;
}
