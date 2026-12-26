using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// The engine deduplicates blast victims before calling TakeDamage. A spike trap
// instead calls TakeDamage five times in one SpringSub. Scope the roll to that
// operation and restore the outer context even when a nested hit throws.
[StaticConstructorOnStartup]
internal static class HazardSaves
{
    struct Impact {
        internal Pawn target;
        internal Thing instigator,source;
        internal DamageDef damage;
        internal bool trap,resolved;
        internal float factor;
    }
    [ThreadStatic] static Impact current;
    static HazardSaves(){
        var harmony=new Harmony("rimrealms.hazards");
        void Hook(Type type,string method,string start){
            var original=AccessTools.DeclaredMethod(type,method);
            if(original==null){Log.Warning("[RimRealms] Missing hazard hook "+method);return;}
            harmony.Patch(original,prefix:new HarmonyMethod(typeof(HazardSaves),start),
                finalizer:new HarmonyMethod(typeof(HazardSaves),nameof(Restore)));
        }
        Hook(typeof(DamageWorker),"ExplosionDamageThing",nameof(Blast));
        Hook(typeof(Building_TrapDamager),"SpringSub",nameof(Trap));
    }
    static void Restore(Impact __state)=>current=__state;
    static void Blast(Explosion __0,Thing __1,out Impact __state){
        __state=current;
        current=__1 is Pawn p && RimDndMod.Settings.blastSaves && SetupControls.HazardsEnabled &&
            __0.damType is {harmsHealth:true,isExplosive:true} ?
            new Impact{target=p,source=__0,instigator=__0.instigator,damage=__0.damType}:default;
    }
    static void Trap(Building_TrapDamager __instance,Pawn __0,out Impact __state){
        __state=current;
        current=__0!=null && RimDndMod.Settings.trapSaves && SetupControls.HazardsEnabled?
            new Impact{target=__0,source=__instance,instigator=__instance,damage=DamageDefOf.Stab,trap=true}:default;
    }
    internal static bool Apply(OriginComp defender,Pawn target,ref DamageInfo hit){
        if(current.target!=target || current.damage!=hit.Def || current.instigator!=hit.Instigator ||
           hit.Amount<=0 || TypedResistance.IsSpellImpact(target,hit))return false;
        if(!current.resolved){
            current.resolved=true;
            current.factor=1;
            current.factor=defender.HazardFactor(current.source,current.trap,hit.Amount);
        }else if(!current.trap)return false;
        if(current.factor<1)hit.SetAmount(hit.Amount*current.factor);
        return true;
    }
}

public sealed partial class OriginComp
{
    bool HazardEligible=>Caster.Spawned && !Caster.Dead && Caster.RaceProps.IsFlesh && RimDndMod.Enabled(Caster);
    internal static int BlastDC(float amount)=>Math.Clamp(12+(int)(Math.Sqrt(amount)*.5),12,24);
    internal float HazardFactor(Thing hazard,bool trap,float amount){
        if(!HazardEligible || Controlled(Condition.Incapacitated) ||
            !Caster.health.capacities.CapableOf(PawnCapacityDefOf.Moving))return 1;
        string name=trap?"Spike trap":"Explosion";
        bool passed=RollSave(hazard.thingIDNumber,trap?hazard.LabelShort:((Explosion)hazard).weapon?.label??name,Ability.DEX,trap?14:BlastDC(amount),name,showResult:false);
        int result=SaveDamage(Caster,Ability.DEX,2,passed);
        ShowHazard(name,passed,result==0?"Evaded":result==1?(passed?"Saved · ½ damage":"Evasion · ½ damage"):"Failed save");
        return result*.5f;
    }
    static bool ForceSaves=>SetupControls.HazardsEnabled && RimDndMod.Settings.forceSaves;
    bool ResistsForce(OriginComp attacker,string effect){
        if(!ForceSaves || !HazardEligible || Controlled(Condition.Incapacitated))return false;
        var source=attacker.Caster;
        int dc=8+attacker.HeritageBonus+attacker.SaveMod(Ability.STR);
        bool passed=RollSave(source.thingIDNumber,source.LabelShort,Ability.STR,dc,effect,showResult:false);
        ShowHazard(effect,passed,passed?"Resisted":"Failed save");
        return passed;
    }
    internal bool TryLanceSave(Pawn user,bool insanity){
        if(!SetupControls.HazardsEnabled || !RimDndMod.Settings.lanceSaves || !HazardEligible || user==null)return false;
        string name=insanity?"Insanity lance":"Shock lance";
        bool passed=RollSave(user.thingIDNumber,user.LabelShort,insanity?Ability.CHA:Ability.WIS,16,name,showResult:false);
        ShowHazard(name,passed,passed?"Resisted":"Failed save");
        return passed;
    }
    void ShowHazard(string name,bool passed,string outcome){
        if(!RimDndMod.Settings.showSaveText || !Caster.Spawned || Caster.Map!=Find.CurrentMap || Caster.Position.Fogged(Caster.Map))return;
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get(name)+" · "+DisplayText.Get(outcome),
            passed?new Color(.53f,1f,.76f):new Color(1f,.7f,.45f),.95f);
    }
}
