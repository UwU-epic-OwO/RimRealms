using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// Substitute only the apparel pass. VEF resolves off-hand shields before this
// method and RimWorld still applies the pawn's own natural armor afterward.
internal static class MageArmor
{
    internal delegate void ArmorRoll(ref float amount,float penetration,float rating,Thing armor,
        ref DamageDef damage,Pawn pawn,out bool metal);
    internal static readonly ArmorRoll Roll=AccessTools.MethodDelegate<ArmorRoll>(
        AccessTools.Method(typeof(ArmorUtility),"ApplyArmor"));
    static readonly ThingDef Plate=ThingDef.Named("Apparel_PlateArmor");

    internal static float Rating(StatDef stat)=>Plate.GetStatValueAbstract(stat,ThingDefOf.Steel);
    internal static string Ratings {
        get {
            string format=ExtendedArmor.Enabled?"0.##":"P0";
            return (ExtendedArmor.Enabled?"CE · ":"")+"RR_MageArmorRatings".Translate(
                Rating(StatDefOf.ArmorRating_Sharp).ToString(format),
                Rating(StatDefOf.ArmorRating_Blunt).ToString(format),
                Rating(StatDefOf.ArmorRating_Heat).ToString("P0"));
        }
    }

    internal static bool UsePlate(Pawn pawn,BodyPartRecord part,StatDef stat,out float rating){
        rating=0;
        if(pawn.GetComp<OriginComp>()?.PlateProtection!=true || part==null || !Plate.apparel.CoversBodyPart(part))return false;
        rating=Rating(stat);
        if(rating<=0)return false;
        // Ties favor the actual kit, including the normal wear and layering rules.
        foreach(var item in pawn.apparel.WornApparel)
            if(item.def.apparel.CoversBodyPart(part) && item.GetStatValue(stat)>=rating)return false;
        return true;
    }

    static bool Resolve(Pawn pawn,ref float amount,float penetration,BodyPartRecord part,
        ref DamageDef damage,ref bool deflected,ref bool diminished){
        if(!UsePlate(pawn,part,damage.armorCategory.armorRatingStat,out float rating))return false;
        float before=amount;
        // A null armor item runs the native roll without damaging an inventory item.
        Roll(ref amount,penetration,rating,null,ref damage,pawn,out _);
        if(amount<.001f)deflected=true;
        else if(amount<before)diminished=true;
        if(amount<before)pawn.GetComp<OriginComp>()?.PlateContact();
        return true;
    }

    internal static IEnumerable<CodeInstruction> ApparelPass(IEnumerable<CodeInstruction> instructions,ILGenerator generator){
        var code=new List<CodeInstruction>(instructions);
        var field=AccessTools.Field(typeof(Pawn),"apparel");
        int i=code.FindIndex(x=>x.LoadsField(field))+1;
        if(i==0 || !(code[i].opcode==OpCodes.Brfalse_S || code[i].opcode==OpCodes.Brfalse)){
            Log.Error("[RimRealms] Cannot locate the apparel pass. Mage Armor is unavailable.");
            return code;
        }
        var original=generator.DefineLabel();
        code[i+1].labels.Add(original);
        object natural=code[i].operand;
        code[i].opcode=OpCodes.Brfalse;
        code.InsertRange(i+1,new[]{
            new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldarga_S,(byte)1),
            new CodeInstruction(OpCodes.Ldarg_2),new CodeInstruction(OpCodes.Ldarg_3),
            new CodeInstruction(OpCodes.Ldarg_S,(byte)4),new CodeInstruction(OpCodes.Ldarg_S,(byte)5),
            new CodeInstruction(OpCodes.Ldarg_S,(byte)6),
            new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(MageArmor),nameof(Resolve))),
            new CodeInstruction(OpCodes.Brfalse,original),
            new CodeInstruction(OpCodes.Ldarg_1),new CodeInstruction(OpCodes.Ldc_R4,.001f),
            new CodeInstruction(OpCodes.Bge_Un,natural),new CodeInstruction(OpCodes.Ldc_R4,0f),new CodeInstruction(OpCodes.Ret)
        });
        return Barkskin.ArmorPass(code,3);
    }
}
