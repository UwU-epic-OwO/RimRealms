using System;
using System.Linq;
using RimWorld;
using HarmonyLib;
using Verse;

namespace RimDND;

public sealed class RegrowthProperties : CompProperties
{
    public RegrowthProperties(){compClass=typeof(RegrowthComp);}
}

public sealed class RegrowthComp : ThingComp
{
    Pawn Beast=>(Pawn)parent;
    bool Hydra=>parent.def.defName=="RimRealms_Hydra";
    internal bool Troll=>parent.def.defName=="RimRealms_Troll";
    const int Healing=24;
    public override void PostSpawnSetup(bool respawningAfterLoad){
        base.PostSpawnSetup(respawningAfterLoad);
        if(Troll)Beast.health.overrideDeathOnDownedChance=0f;
    }
    const string Head="RR_HydraHead";
    int pulse,regrowing,suppression;
    internal int Heads=>Beast.RaceProps.body.AllParts.Count(p=>p.def.defName==Head && !Beast.health.hediffSet.PartIsMissing(p));
    internal int Jaws=>Beast.RaceProps.body.AllParts.Count(p=>p.def.defName=="AnimalJaw" && !Beast.health.hediffSet.PartIsMissing(p));
    internal string PowerName=>Hydra?"Many heads":"Regeneration";
    internal string Status=>(Hydra?$"{Heads} heads · {Jaws} jaws · ":"")+
        (suppression>0?$"Regeneration suppressed for {(suppression+59)/60}s":
         regrowing>0?$"Regrowth in {(720-regrowing+59)/60}s":Hydra?"Fire slows regrowth":"Fire and acid halt healing");

    public override void PostExposeData(){
        Scribe_Values.Look(ref pulse,"rrRegenPulse");
        Scribe_Values.Look(ref suppression,"rrRegenBlocked");
        Scribe_Values.Look(ref regrowing,"rrRegrowthProgress");
    }
    public override void PostPostApplyDamage(DamageInfo dinfo,float totalDamageDealt){
        base.PostPostApplyDamage(dinfo,totalDamageDealt);
        var family=TypedResistance.Family(dinfo.Def);
        if(totalDamageDealt>0 && ((family&DamageFamily.Fire)!=0 || !Hydra && (family&DamageFamily.Acid)!=0)){
            regrowing=0;
            suppression=600;
        }
    }

    public override void CompTickInterval(int delta){
        var p=Beast;
        if(!p.Spawned || p.Dead || p.GetComp<OriginComp>()?.HasForm==true)return;
        if(Hydra){
            // A shared nerve center keeps the other heads alive after decapitation.
            if(Heads==0){p.Kill(null);return;}
        }
        int active=Math.Max(0,delta-suppression);
        suppression=Math.Max(0,suppression-delta);
        pulse+=active;
        if(pulse>=60){
            int seconds=pulse/60;
            pulse%=60;
            if(Troll){
                OriginComp.MendTroll(p,seconds*Healing);
                if(p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss) is {} loss)
                    loss.Severity=Math.Max(0,loss.Severity-.08f*seconds);
            }
            var set=p.health.hediffSet;
            var part=Hydra?set.GetMissingPartsCommonAncestors().Select(h=>h.Part)
                .FirstOrDefault(x=>(x?.def.defName==Head || x?.parent?.def.defName==Head) &&
                    !OriginComp.ProtectedBranch(set,x)):OriginComp.TrollLimb(p);
            if(part==null)regrowing=0;
            else if((regrowing+=seconds*60)>=720){
                regrowing=0;
                OriginComp.RegrowMonsterPart(p,part);
                CombatFeedback.Play(BattleCue.Heal,p.DrawPos,p.Map);
            }
            if(Troll && p.Downed && !OriginComp.RecoveringTroll(p))
                p.health.CheckForStateChange(null,null);
        }
    }

}

public sealed partial class OriginComp
{
    // Recovery depends on wounds present, even while healing is temporarily blocked.
    internal static bool RecoveringTroll(Pawn pawn)=>
        pawn.health.hediffSet.hediffs.Any(h=>h is Hediff_Injury injury && SafeInjury(injury)) || TrollLimb(pawn)!=null;
    internal static void MendTroll(Pawn pawn,int amount)=>HealWounds(pawn,amount);
    internal static BodyPartRecord TrollLimb(Pawn pawn){
        var set=pawn.health.hediffSet;
        return set.GetMissingPartsCommonAncestors().Select(h=>h.Part)
            .Where(part=>part?.parent!=null && NaturalPath(set,part.parent) && !ProtectedBranch(set,part))
            .OrderByDescending(part=>part.depth==BodyPartDepth.Inside).FirstOrDefault();
    }
    internal static void RegrowMonsterPart(Pawn pawn,BodyPartRecord part){
        var set=pawn.health.hediffSet;
        if(part.parent==null || !NaturalPath(set,part.parent) || ProtectedBranch(set,part))return;
        foreach(var marker in set.hediffs.OfType<Hediff_MissingPart>().Where(h=>WithinPart(h.Part,part)).ToArray())
            if(set.hediffs.Contains(marker))pawn.health.RemoveHediff(marker);
    }
}

// Follow the vanilla Deathless branch without adding a gene, hemogen or a
// Biotech coma. The ordinary health tracker stands the troll up after healing.
[StaticConstructorOnStartup]
internal static class TrollSurvival
{
    delegate void Down(Pawn_HealthTracker health,DamageInfo? damage,Hediff cause);
    static readonly Down down=AccessTools.MethodDelegate<Down>(AccessTools.Method(typeof(Pawn_HealthTracker),"MakeDowned"));
    static TrollSurvival(){
        var h=new Harmony("rimrealms.troll.survival");
        h.Patch(AccessTools.Method(typeof(Pawn_HealthTracker),"ShouldBeDowned"),
            postfix:new HarmonyMethod(typeof(TrollSurvival),nameof(Recover)));
        h.Patch(AccessTools.DeclaredMethod(typeof(Pawn),"PostApplyDamage"),
            postfix:new HarmonyMethod(typeof(TrollSurvival),nameof(Finish)));
        h.Patch(AccessTools.Method(typeof(Pawn_HealthTracker),"ShouldBeDeathrestingOrInComa"),
            postfix:new HarmonyMethod(typeof(TrollSurvival),nameof(Survives)));
        h.Patch(AccessTools.Method(typeof(Pawn_HealthTracker),"ForceDeathrestOrComa"),
            prefix:new HarmonyMethod(typeof(TrollSurvival),nameof(Collapse)));
    }
    static void Recover(Pawn ___pawn,ref bool __result){
        if(!__result && ___pawn.Downed && ___pawn.Spawned && ___pawn.GetComp<RegrowthComp>()?.Troll==true)
            __result=OriginComp.RecoveringTroll(___pawn);
    }
    // The pawn's health tracker still runs after the component damage callbacks.
    // Resolve the finisher only once that tracker has completed the downing.
    static void Finish(Pawn __instance,DamageInfo __0,float __1){
        if(__1>0 && __instance.Downed && __instance.GetComp<RegrowthComp>()?.Troll==true &&
            (TypedResistance.Family(__0.Def)&(DamageFamily.Fire|DamageFamily.Acid))!=0)
            __instance.Kill(__0);
    }
    static void Survives(Pawn ___pawn,ref bool __result){
        if(___pawn.GetComp<RegrowthComp>()?.Troll==true){
            var set=___pawn.health.hediffSet;
            __result=!___pawn.Dead && set.GetBrain() is {} brain && set.GetPartHealth(brain)>0;
        }
    }
    static bool Collapse(Pawn_HealthTracker __instance,Pawn ___pawn,DamageInfo? __0,Hediff __1){
        if(___pawn.GetComp<RegrowthComp>()?.Troll!=true)return true;
        if(!___pawn.Downed)down(__instance,__0,__1);
        return false;
    }
}
