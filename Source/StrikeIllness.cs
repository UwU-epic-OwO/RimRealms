using Verse;
using RimWorld;
using UnityEngine;

namespace RimDND;

public sealed class SpellFever : HediffWithComps
{
    public override string TipStringExtra=>base.TipStringExtra+"\n"+pawn?.GetComp<OriginComp>()?.FeverProgress(CurStageIndex);
}

public sealed partial class OriginComp
{
    // Keep the saves on the victim so losing the caster cannot strand an illness.
    int feverEnd,feverNext,feverDC,feverSource,feverSuccess;
    string feverName;
    static HediffDef FeverDef=>DefDatabase<HediffDef>.GetNamed("RR_Contagion");
    internal string FeverProgress(int stage)=>stage>=2
        ?"The fever must run its course unless cured. Remaining time  "+Remaining(feverEnd)
        :$"Successful saves  {feverSuccess}/3   ·   Failures  {stage+1}/3\nNext save  {Remaining(feverNext)}   ·   Fever ends in  {Remaining(feverEnd)}";
    float FeverExposure=>Mathf.Clamp01(Mathf.Clamp01(1-Caster.GetStatValue(StatDefOf.ToxicResistance))*CloudkillFactor);
    bool CanInfect=>!Caster.health.hediffSet.HasHediff(FeverDef) && FeverExposure>0;
    void ExposeContagion(){
        Scribe_Values.Look(ref feverEnd,"rrFeverEnd");
        Scribe_Values.Look(ref feverNext,"rrFeverNext");
        Scribe_Values.Look(ref feverDC,"rrFeverDC");
        Scribe_Values.Look(ref feverSource,"rrFeverSource");
        Scribe_Values.Look(ref feverSuccess,"rrFeverSuccess");
        Scribe_Values.Look(ref feverName,"rrFeverName");
    }
    void ContractFever(Pawn source,int dc){
        if(!CanInfect)return;
        feverEnd=PowerTick+Mathf.Max(1,Mathf.RoundToInt(3600*FeverExposure));
        feverNext=PowerTick+RetryTicks;
        feverDC=dc;
        feverSource=source.thingIDNumber;
        feverName=source.LabelShort;
        feverSuccess=0;
        Caster.health.AddHediff(FeverDef);
    }
    void TickContagion(){
        if(feverEnd==0 || PowerTick<feverNext && PowerTick<feverEnd)return;
        var illness=Caster.health.hediffSet.GetFirstHediffOfDef(FeverDef);
        if(illness==null || PowerTick>=feverEnd || Caster.Dead || FeverExposure<=0){
            feverEnd=0;
            if(illness!=null)Caster.health.RemoveHediff(illness);
            return;
        }
        bool saved=RollSave(feverSource,feverName,Ability.CON,feverDC,"Contagion",true);
        if(saved && ++feverSuccess>=3){
            feverEnd=0;
            Caster.health.RemoveHediff(illness);
            return;
        }
        if(!saved)illness.Severity+=.25f;
        feverNext=illness.Severity>=.75f?feverEnd:PowerTick+RetryTicks;
    }
}
