using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool UseMagicDeviceOwnership=>Active && !LostTraining && PathIs(PathClass.Rogue,13,"Thief");
}

[StaticConstructorOnStartup]
static class WeaponOwnershipHooks
{
    static WeaponOwnershipHooks(){
        var h=new Harmony("rimrealms.usemagicdeviceweapons");
        h.Patch(AccessTools.Method(typeof(EquipmentUtility),nameof(EquipmentUtility.CanEquip),new[]
            {typeof(Thing),typeof(Pawn),typeof(string).MakeByRefType(),typeof(bool)}),
            postfix:new HarmonyMethod(typeof(WeaponOwnershipHooks),nameof(AllowOwnedWeapon)));
        h.Patch(AccessTools.DeclaredMethod(typeof(CompBiocodable),nameof(CompBiocodable.Notify_Equipped)),
            prefix:new HarmonyMethod(typeof(WeaponOwnershipHooks),nameof(KeepPersonaUnbound)));
    }
    static bool Umd(Pawn pawn,Thing weapon)=>weapon?.def?.IsWeapon==true && pawn?.GetComp<OriginComp>()?.UseMagicDeviceOwnership==true;
    static bool OtherOwner(Thing weapon,Pawn pawn){
        var persona=weapon.TryGetComp<CompBladelinkWeapon>();
        if(persona!=null && persona.Biocodable && persona.CodedPawn!=null && persona.CodedPawn!=pawn)return true;
        return CompBiocodable.IsBiocoded(weapon) && !CompBiocodable.IsBiocodedFor(weapon,pawn);
    }
    // Vanilla stops at an ownership refusal before checking the remaining rules. Only lift
    // that refusal, and only when every later vanilla rule would have allowed the equip.
    static void AllowOwnedWeapon(bool checkBonded,Thing thing,Pawn pawn,ref string cantReason,ref bool __result){
        if(__result || !Umd(pawn,thing) || !OtherOwner(thing,pawn))return;
        if(cantReason!="BladelinkBondedToSomeoneElse".Translate().ToString() &&
           cantReason!="BiocodedCodedForSomeoneElse".Translate().ToString())return;
        if(checkBonded && EquipmentUtility.AlreadyBondedToWeapon(thing,pawn))return;
        if(EquipmentUtility.RolePreventsFromUsing(pawn,thing,out _))return;
        if(thing.def.IsApparel && !thing.def.apparel.developmentalStageFilter.Has(pawn.DevelopmentalStage))return;
        cantReason=null;
        __result=true;
    }
    // Persona bonding is a write performed by CompBladelinkWeapon.Notify_Equipped through
    // this base method. Skip only that write; the subclass still notifies its equipped traits.
    static bool KeepPersonaUnbound(CompBiocodable __instance,Pawn pawn)=>!
        (__instance is CompBladelinkWeapon persona && persona.CodedPawn!=pawn &&
         persona.parent is Thing weapon && Umd(pawn,weapon));
}
