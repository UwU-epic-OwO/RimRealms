using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// CE exposes one melee roll for a strike. LastAttackVerb spans each TakeDamage
// inside it, even when the strike causes multiple separate wounds.
[StaticConstructorOnStartup]
internal static class ExtendedCritical
{
    const string Owner="rimrealms.ce.critical";
    internal static readonly bool Enabled;
    static readonly Func<Verb> Current;
    static readonly System.Reflection.MethodInfo setCurrent;

    // CE converts blocked sharp damage into blunt trauma using the active
    // attack's ToolCE. Direct natural powers have no native attack scope.
    internal static void BorrowedStrike(Pawn actor,Pawn target,DamageInfo hit){
        if(!Enabled || setCurrent==null || Current()!=null){target.TakeDamage(hit);return;}
        foreach(var verb in actor.verbTracker.AllVerbs){
            if(verb.tool==null || !setCurrent.DeclaringType.IsInstanceOfType(verb))continue;
            hit.SetTool(verb.tool);
            setCurrent.Invoke(null,new object[]{verb});
            try{target.TakeDamage(hit);}
            finally{setCurrent.Invoke(null,new object[]{null});}
            return;
        }
        target.TakeDamage(hit);
    }
    static readonly StatDef Stat;
    [ThreadStatic] static bool nativeCrit;
    internal static bool IsCritical(Pawn p)=>nativeCrit && Owns(p);

    static ExtendedCritical(){
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        var type=AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE");
        Stat=DefDatabase<StatDef>.GetNamedSilentFail("MeleeCritChance");
        if(type==null || Stat==null)return;
        var chance=AccessTools.DeclaredMethod(type,"GetComparativeChanceAgainst",
            new[]{typeof(Pawn),typeof(Pawn),typeof(StatDef),typeof(float),typeof(float)});
        var strike=AccessTools.DeclaredMethod(type,"ApplyMeleeDamageToTarget",new[]{typeof(LocalTargetInfo)});
        var last=AccessTools.PropertyGetter(type,"LastAttackVerb");
        var field=AccessTools.Field(type,"isCrit");
        if(chance?.IsStatic!=true || chance.ReturnType!=typeof(float) || strike?.IsStatic!=false ||
            strike.ReturnType!=typeof(DamageWorker.DamageResult) || last?.IsStatic!=true ||
            last.ReturnType!=type || !typeof(Verb).IsAssignableFrom(type) || field?.FieldType!=typeof(bool))return;
        try{
            Current=last.CreateDelegate<Func<Verb>>();
            var setter=AccessTools.PropertySetter(type,"LastAttackVerb");
            if(setter?.IsStatic==true && setter.GetParameters() is [{ParameterType:var arg}] && arg==type)setCurrent=setter;
            var h=new Harmony(Owner);
            h.Patch(strike,prefix:new HarmonyMethod(typeof(ExtendedCritical),nameof(Begin)),
                postfix:new HarmonyMethod(typeof(ExtendedCritical),nameof(End)),finalizer:new HarmonyMethod(typeof(ExtendedCritical),nameof(Restore)));
            h.Patch(chance,postfix:new HarmonyMethod(typeof(ExtendedCritical),nameof(Chance)));
            Enabled=true;
        }catch(Exception ex){
            Log.Warning("[RimRealms] CE melee critical support unavailable. "+ex.Message);
        }
    }
    internal static bool Owns(Pawn attacker)=>Enabled && Current()?.CasterPawn==attacker;
    static void Chance(Pawn __0,Pawn __1,StatDef __2,ref float __result){
        if(!Enabled || __2!=Stat || __1==null)return;
        if(__1.GetComp<OriginComp>()?.Elusive==true || GuildArmor.Find(__1,"Adamantine")!=null){__result=0;return;}
        if(__0?.GetComp<OriginComp>() is OriginComp c && c.CECriticalBonus>0)
            __result=Math.Min(1f,__result+c.CECriticalBonus);
    }
    // CE clears isCrit before returning, so capture it at entry.
    static void Begin(bool ___isCrit,out bool __state){
        __state=nativeCrit;
        nativeCrit=Enabled && ___isCrit;
    }
    static void Restore(bool __state)=>nativeCrit=__state;
    static void End(Verb __instance,LocalTargetInfo __0,bool __state,DamageWorker.DamageResult __result){
        if(nativeCrit && __result?.totalDamageDealt>0 && __0.Thing is Pawn victim &&
            __instance.CasterPawn?.GetComp<OriginComp>() is OriginComp c && c.CECriticalBonus>0)
            c.ChampionMomentum(victim,false);
    }
}
