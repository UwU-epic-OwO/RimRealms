using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// A minimum skin rating in the native armor pass, evaluated for the struck
// part and damage channel. No implants, apparel or permanent stat changes.
internal static class Barkskin
{
    internal static float Rating(StatDef stat){
        bool ce=ModsConfig.IsActive("CETeam.CombatExtended");
        float fallback=stat==StatDefOf.ArmorRating_Sharp?(ce?3.5f:.52f):
            stat==StatDefOf.ArmorRating_Blunt?(ce?3.25f:.20f):
            stat==StatDefOf.ArmorRating_Heat?.40f:0f;
        if(fallback==0)return 0;
        // The mid-tier Royalty gland reads live patches, including CE ratings.
        var stages=DefDatabase<HediffDef>.GetNamedSilentFail("ArmorskinGland")?.stages;
        if(stages is {Count:>0} && stages[0].statOffsets is { } offsets)
            foreach(var entry in offsets)if(entry.stat==stat)return entry.value;
        return fallback;
    }

    internal static float Floor(Pawn pawn,BodyPartRecord part,StatDef stat,float natural,bool partial){
        if(part==null || pawn.GetComp<OriginComp>() is not { } recipient)return natural;
        float strength=recipient.SkinStrength;
        if(strength<=0)return natural;
        float rating=Rating(stat)*strength;
        if(rating<=natural || rating<=0)return natural;
        float Coverage(Apparel item)=>partial?ExtendedArmor.Coverage(item,stat,part):item.GetStatValue(stat);
        float outer=0;
        if(pawn.apparel!=null){
            foreach(var item in pawn.apparel.WornApparel)
                if(item.def.apparel.CoversBodyPart(part))
                    outer=Math.Max(outer,Coverage(item));
            if(recipient.PlateProtection && ThingDef.Named("Apparel_PlateArmor").apparel.CoversBodyPart(part))
                outer=Math.Max(outer,partial?Coverage(ExtendedArmor.Shell):MageArmor.Rating(stat));
        }
        // Only fill the gap. A weak shirt should never turn into a second
        // full armor layer and stronger kit must keep its native behavior.
        return Math.Max(natural,rating-outer);
    }

    static float Read(Thing thing,StatDef stat,bool postProcess,int cacheTicks,BodyPartRecord part){
        if(thing is PracticeTorso torso)return torso.Rating(stat);
        float value=thing.GetStatValue(stat,postProcess,cacheTicks);
        return thing is Pawn pawn?Floor(pawn,part,stat,value,false):value;
    }

    // CE uses per-part values for physical hits and full stat reads for heat.
    // Keep the original calls and their options inside the wrappers. Nothing
    // outside armor resolution, including any cached stat, is modified.
    internal static IEnumerable<CodeInstruction> ArmorPass(IEnumerable<CodeInstruction> instructions,
        int partArg,MethodInfo partial=null){
        var read=AccessTools.Method(typeof(StatExtension),nameof(StatExtension.GetStatValue),
            new[]{typeof(Thing),typeof(StatDef),typeof(bool),typeof(int)});
        var wrapped=AccessTools.Method(typeof(Barkskin),nameof(Read));
        foreach(var op in instructions){
            if(op.Calls(read)){
                yield return new CodeInstruction(OpCodes.Ldarg_S,(byte)partArg).MoveLabelsFrom(op);
                op.operand=wrapped;
            }else if(partial!=null && op.Calls(partial))
                op.operand=AccessTools.Method(typeof(ExtendedArmor),nameof(ExtendedArmor.Skin));
            yield return op;
        }
    }
}
