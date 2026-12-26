using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// CE has its own apparel, partial coverage, natural armor and deflection passes.
// Replace only its local apparel list for a covered impact. The pawn never
// equips an item. Do not mutate its apparel tracker or affect unrelated queries.
[StaticConstructorOnStartup]
internal static class ExtendedArmor
{
    static readonly Type Shield;
    static readonly Func<Apparel,StatDef,BodyPartRecord,float> Partial;
    static readonly Func<Pawn,StatDef,BodyPartRecord,float> Natural;
    static Apparel shell;
    internal static readonly bool Enabled;
    const string Owner="rimrealms.ce.armor";
    static ExtendedArmor(){
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        try{
            var type=AccessTools.TypeByName("CombatExtended.ArmorUtilityCE");
            Shield=AccessTools.TypeByName("CombatExtended.Apparel_Shield");
            if(type==null || Shield==null)throw new InvalidOperationException("missing armor API");
            var partial=AccessTools.DeclaredMethod(type,"PartialStat",new[]{typeof(Apparel),typeof(StatDef),typeof(BodyPartRecord)});
            Partial=AccessTools.MethodDelegate<Func<Apparel,StatDef,BodyPartRecord,float>>(partial);
            var skin=AccessTools.DeclaredMethod(type,"PartialStat",new[]{typeof(Pawn),typeof(StatDef),typeof(BodyPartRecord)});
            if(skin?.ReturnType==typeof(float) && skin.IsStatic)
                Natural=skin.CreateDelegate<Func<Pawn,StatDef,BodyPartRecord,float>>();
            var direct=AccessTools.DeclaredMethod(type,"GetAfterArmorDamage");
            var ambient=AccessTools.DeclaredMethod(type,"GetAmbientPostArmorDamage");
            var wear=AccessTools.DeclaredMethod(type,"TryDamageArmor");
            var deflect=AccessTools.DeclaredMethod(type,"GetDeflectDamageInfo");
            if(direct?.ReturnType!=typeof(DamageInfo) || ambient?.ReturnType!=typeof(float) ||
               wear?.ReturnType!=typeof(bool) || deflect?.ReturnType!=typeof(DamageInfo))
                throw new InvalidOperationException("unexpected armor method");
            var h=new Harmony(Owner);
            HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(ExtendedArmor),name);
            h.Patch(wear,prefix:Hook(nameof(ProtectShell)));
            h.Patch(deflect,transpiler:Hook(nameof(BluntFallback)));
            h.Patch(ambient,transpiler:Hook(nameof(ApparelPass)));
            h.Patch(direct,transpiler:Hook(nameof(ApparelPass)));
            Enabled=true;
        }catch(Exception ex){
            Log.Warning("[RimRealms] CE armor integration unavailable. "+ex.Message);
        }
    }

    // CE's shield vetoes incompatible primary weapons through its apparel verb check.
    internal static bool UsableShield(Apparel item)=>Shield?.IsInstanceOfType(item)==true &&
        item.Wearer!=null && item.AllowVerbCast(item.Wearer.equipment?.PrimaryEq?.PrimaryVerb);

    internal static Apparel Shell=>shell??=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),ThingDefOf.Steel);
    static bool ProtectShell(Thing __4)=>shell==null || !ReferenceEquals(__4,shell);
    internal static float Skin(Pawn pawn,StatDef stat,BodyPartRecord part)=>
        pawn is PracticeTorso torso?torso.Rating(stat):Barkskin.Floor(pawn,part,stat,Natural(pawn,stat,part),true);
    internal static float Coverage(Apparel item,StatDef stat,BodyPartRecord part)=>Partial(item,stat,part);
    internal static List<Apparel> Kit(List<Apparel> worn,Pawn pawn,BodyPartRecord part,StatDef stat,bool ambient){
        if(!Enabled || part==null || stat==null || pawn?.GetComp<OriginComp>()?.PlateProtection!=true ||
            !Shell.def.apparel.CoversBodyPart(part))return worn;
        float Rating(Apparel item)=>ambient?item.GetStatValue(stat):Partial(item,stat,part);
        float plate=Rating(Shell);
        if(plate<=0)return worn;
        foreach(var item in worn)
            if(!Shield.IsInstanceOfType(item) && item.def.apparel.CoversBodyPart(part) && Rating(item)>=plate)return worn;
        var result=new List<Apparel>(2){Shell};
        foreach(var item in worn)if(Shield.IsInstanceOfType(item))result.Add(item);
        return result;
    }
    static List<Apparel> Direct(List<Apparel> worn,Pawn pawn,BodyPartRecord part,DamageInfo hit)=>
        Kit(worn,pawn,part,hit.Def.armorCategory?.armorRatingStat,false);
    static List<Apparel> Ambient(List<Apparel> worn,Pawn pawn,BodyPartRecord part,StatDef stat)=>Kit(worn,pawn,part,stat,true);

    static float Scale(float ap,Pawn pawn,DamageInfo hit){
        if(!Enabled || hit.Weapon!=null || !TypedResistance.IsSpellImpact(pawn,hit))return ap;
        var stat=hit.Def.armorCategory?.armorRatingStat;
        return stat==StatDefOf.ArmorRating_Sharp || stat==StatDefOf.ArmorRating_Blunt?
            Math.Max(0,ap)*MageArmor.Rating(stat):ap;
    }
    static float Blunt(float fallback,DamageInfo hit){
        if(!Enabled || hit.Weapon!=null || !TypedResistance.SpellDeflection(hit))return fallback;
        return Math.Max(.01f,hit.ArmorPenetrationInt*MageArmor.Rating(StatDefOf.ArmorRating_Blunt));
    }

    static IEnumerable<CodeInstruction> BluntFallback(IEnumerable<CodeInstruction> instructions){
        int found=0;
        foreach(var op in instructions){
            yield return op;
            if(op.opcode!=OpCodes.Ldfld || op.operand is not FieldInfo {Name:"defaultArmorPenetration"})continue;
            found++;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return CodeInstruction.Call(typeof(ExtendedArmor),nameof(Blunt));
        }
        if(found!=2)throw new InvalidOperationException("CE deflection pattern changed");
    }
    static IEnumerable<CodeInstruction> ApparelPass(IEnumerable<CodeInstruction> instructions,MethodBase original){
        bool direct=original.Name=="GetAfterArmorDamage";
        var worn=AccessTools.PropertyGetter(typeof(Pawn_ApparelTracker),nameof(Pawn_ApparelTracker.WornApparel));
        var penetration=AccessTools.PropertyGetter(typeof(DamageInfo),nameof(DamageInfo.ArmorPenetrationInt));
        var damage=AccessTools.Method(typeof(Thing),nameof(Thing.TakeDamage),new[]{typeof(DamageInfo)});
        int lists=0;
        bool scaled=false;
        foreach(var op in Barkskin.ArmorPass(instructions,direct?2:4,direct?Natural?.Method:null)){
            if(direct && op.Calls(damage)){
                op.opcode=OpCodes.Call;
                op.operand=AccessTools.Method(typeof(PracticeTorso),nameof(PracticeTorso.Secondary));
            }
            yield return op;
            if(op.Calls(worn)){
                lists++;
                yield return new CodeInstruction(direct?OpCodes.Ldarg_1:OpCodes.Ldarg_3);
                yield return direct?new CodeInstruction(OpCodes.Ldarg_2):new CodeInstruction(OpCodes.Ldarg_S,(byte)4);
                yield return new CodeInstruction(direct?OpCodes.Ldarg_0:OpCodes.Ldarg_2);
                yield return CodeInstruction.Call(typeof(ExtendedArmor),direct?nameof(Direct):nameof(Ambient));
            }else if(direct && !scaled && op.Calls(penetration)){
                yield return new CodeInstruction(OpCodes.Ldarg_1);
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return CodeInstruction.Call(typeof(ExtendedArmor),nameof(Scale));
                scaled=true;
            }
        }
        if(lists!=2 || direct && !scaled)throw new InvalidOperationException("CE apparel pattern changed");
    }
}
