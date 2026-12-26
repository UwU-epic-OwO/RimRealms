using System;
using RimWorld;
using Verse;

namespace RimDND;

// Convert the *remaining* hit after resistance, wards, temporary HP and borrowed
// bodies. Keep TakeDamage's notifications, including concentration and combat XP.
public sealed class PsychicTrauma : DamageWorker
{
    internal static void Route(ref DamageInfo hit){
        hit.Def=DefDatabase<DamageDef>.GetNamed("RimRealms_Psychic");
        hit.SetHitPart(null);
        hit.SetIgnoreArmor(true);
    }

    public override DamageResult Apply(DamageInfo dinfo,Thing victim){
        var result=new DamageResult();
        if(victim is not Pawn p || p.Dead || p.health?.hediffSet.GetBrain() is not {} brain)return result;
        // The ordinary mode scales incoming damage. Body HP mode instead scales
        // HealthScale. Each already includes the level and Constitution adjustment.
        float amount=dinfo.Amount*p.GetStatValue(StatDefOf.IncomingDamageFactor);
        if(!(amount>0))return result;
        float severity=amount/Math.Max(1f,OriginComp.BaseVitality*p.HealthScale);
        var trauma=def.hediff;
        var condition=p.health.hediffSet.GetFirstHediffOfDef(trauma);
        if(condition==null){
            condition=HediffMaker.MakeHediff(trauma,p,brain);
            condition.Severity=severity;
            // As with psychic shock, this capacity change must not roll the
            // storyteller's random death-on-down chance for an external wound.
            p.health.AddHediff(condition,brain);
        }else condition.Severity+=severity;
        result.AddPart(p,brain);
        result.AddHediff(condition);
        result.totalDamageDealt=amount;
        return result;
    }
}
