using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public enum CombatScope { Off, Classes, All }

public sealed partial class OriginComp
{
    // Keep the underlying body stable during temporary form changes.
    internal float BodyMultiplier=>Active && SetupControls.BodyHealth?(50f+build.HitPoints)/50f:1f;
    internal static float BodyMultiplierFor(Pawn p)=>p?.GetComp<OriginComp>()?.BodyMultiplier??1f;

    bool Applies(CombatScope scope)=>scope!=CombatScope.Off && RimDndMod.Enabled(Caster) &&
        (scope==CombatScope.All || Active) && Caster.RaceProps.IsFlesh;
    internal int AgileDefense=>!Active || LostTraining?0:
        (Hasted?5:0)+(Singing?Math.Max(1,SaveMod(Ability.INT)):0);
    internal bool UsesEvasion=>Applies(RimDndMod.Settings.evasion);
    internal static int DexDodge(int score,int baseline)=>2*Math.Max(0,Effects.Mod(score)-Effects.Mod(baseline));
    internal int ShotEvasion {
        get {
            if(!UsesEvasion || Read() is not Block data)return 0;
            return Math.Min(35,DexDodge(data.Scores[(int)Ability.DEX],data.Baseline[(int)Ability.DEX])+2*AgileDefense);
        }
    }
    internal bool AvoidProjectile(int id){
        int percent=ShotEvasion;
        if(percent<=0 || Controlled(Condition.Incapacitated|Condition.Prone|Condition.Grappled|
           Condition.Restrained|Condition.Halted) || !Caster.health.capacities.CapableOf(PawnCapacityDefOf.Moving))return false;
        // Both engines can test the same pawn repeatedly during one flight.
        return Rand.ChanceSeeded(percent*.01f,Gen.HashCombineInt(id,Caster.thingIDNumber));
    }

    internal int BasicCriticalChance=>Applies(RimDndMod.Settings.criticals) &&
        !(Active && !LostTraining && PathIs(PathClass.Fighter,3,"Champion"))?5:0;
    void BasicCritical(Pawn target,ref DamageInfo hit){
        if(hit.Amount<=0 || target.Downed || target.Dead || ExtendedCritical.Owns(Caster))return;
        int chance=BasicCriticalChance;
        if(chance==0 || !Rand.Chance(chance*.01f))return;
        hit.SetAmount(hit.Amount*2);
        MoteMaker.ThrowText(target.DrawPos,target.Map,DisplayText.Get("Critical!"));
    }
}

[StaticConstructorOnStartup]
internal static class CombatConversions
{
    internal static readonly bool CEFlight;
    static CombatConversions(){
        var h=new Harmony("rimrealms.combatconversion");
        HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(CombatConversions),name);
        h.Patch(AccessTools.PropertyGetter(typeof(Pawn),nameof(Pawn.HealthScale)),postfix:Hook(nameof(Health)));
        h.Patch(AccessTools.Method(typeof(Projectile),"CanHit",new[]{typeof(Thing)}),postfix:Hook(nameof(Vanilla)));
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        var type=AccessTools.TypeByName("CombatExtended.ProjectileCE");
        var check=type==null?null:AccessTools.DeclaredMethod(type,"CanCollideWith",new[]{typeof(Thing),typeof(float).MakeByRefType()});
        if(check?.ReturnType!=typeof(bool) || AccessTools.Field(type,"launcher")?.FieldType!=typeof(Thing) ||
           AccessTools.Field(type,"equipmentDef")?.FieldType!=typeof(ThingDef)){
            Log.Warning("[RimRealms] CE collision API changed. CE ranged evasion disabled.");return;
        }
        try{
            h.Patch(check,postfix:Hook(nameof(Extended)));
            CEFlight=true;
        }catch(Exception e){Log.Warning("[RimRealms] CE ranged evasion unavailable. "+e.Message);}
    }
    static void Health(Pawn __instance,ref float __result){
        if(SetupControls.BodyHealth)__result*=OriginComp.BodyMultiplierFor(__instance);
    }
    static void Vanilla(Projectile __instance,Thing __0,ref bool __result){
        if(__result && __instance is not ArcaneBolt && __0 is Pawn p)
            __result=!Miss(__instance,p,__instance.Launcher,__instance.EquipmentDef);
    }
    static void Extended(Thing __instance,Thing __0,Thing ___launcher,ThingDef ___equipmentDef,ref bool __result){
        if(__result && __0 is Pawn p)__result=!Miss(__instance,p,___launcher,___equipmentDef);
    }
    internal static bool Miss(Thing shot,Pawn target,Thing launcher,ThingDef weapon){
        if(RimDndMod.Settings?.evasion is not (CombatScope.All or CombatScope.Classes) ||
           weapon?.IsRangedWeapon!=true || launcher is not Pawn attacker || attacker==target ||
           !target.Spawned || !attacker.HostileTo(target) || shot.def.projectile is not {explosionRadius:<=0} props ||
           props.damageDef?.isExplosive!=false || props.damageDef.armorCategory?.defName is not ("Sharp" or "Blunt"))return false;
        return target.GetComp<OriginComp>()?.AvoidProjectile(shot.thingIDNumber)==true;
    }
}
