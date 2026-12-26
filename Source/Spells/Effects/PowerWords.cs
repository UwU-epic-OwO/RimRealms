using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Victim-owned, so the word survives loss of sight, concentration or the caster.
    int wordEnd,wordNext,wordDC,wordSpeaker;
    string wordName;

    void ExposeWord(){
        if(Scribe.mode==LoadSaveMode.Saving && wordEnd==0)return;
        Scribe_Values.Look(ref wordEnd,"rrWordEnd");
        Scribe_Values.Look(ref wordNext,"rrWordRetry");
        Scribe_Values.Look(ref wordDC,"rrWordDC");
        Scribe_Values.Look(ref wordSpeaker,"rrWordSpeaker");
        Scribe_Values.Look(ref wordName,"rrWordSpeakerName");
    }
    static bool WordBloodLoss(Hediff h)=>h.def.defName=="BloodLoss" && Remedy("heal",h);
    bool WordCandidate(string id,Pawn p){
        if(p.GetComp<OriginComp>() is not OriginComp c || !RimDndMod.Included(p))return false;
        if(id=="pws")return OffensiveCandidate(p) && p.stances?.stunner!=null && c.wordEnd<=PowerTick;
        return Patient(p) && !c.HealingBlocked && (c.wordEnd>PowerTick || WorstWound(p)!=null ||
            p.health.hediffSet.hediffs.Any(WordBloodLoss));
    }
    void ResolveWord(string id,Pawn target){
        var c=target.GetComp<OriginComp>();
        if(id=="pwh"){
            c.ClearWord();
            foreach(var h in target.health.hediffSet.hediffs.Where(WordBloodLoss).ToArray())
                target.health.RemoveHediff(h);
            foreach(var wound in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToArray())
                if(SafeInjury(wound))wound.Heal(wound.Severity);
            SpellBursts.RestoreAt(target,id,Caster);
            return;
        }
        c.Contact(Caster);
        c.wordEnd=PowerTick+(c.CurrentVitality<=150?1440:360);
        c.wordNext=PowerTick+c.RetryTicks;
        c.wordDC=SpellDC(id)+MartialSpellDC(target)+PatronDC(target);
        c.wordSpeaker=Caster.thingIDNumber;
        c.wordName=Caster.LabelShort;
        c.CancelCast();
        c.TickWord();
        c.Cue(BattleCue.Impact);
    }
    void ClearWord(){
        wordEnd=wordNext=wordDC=wordSpeaker=0;
        wordName=null;
    }
    void TickWord(){
        if(PowerTick>=wordEnd || Caster.Dead || Caster.Downed || !Caster.Spawned){
            ClearWord();return;
        }
        if(PowerTick>=wordNext){
            if(RollSave(wordSpeaker,wordName,Ability.CON,wordDC,"Power Word Stun",true)){
                ClearWord();return;
            }
            wordNext=PowerTick+RetryTicks;
        }
        // Small pulses avoid clearing a longer stun supplied by another effect.
        var stunner=Caster.stances.stunner;
        if(stunner.StunTicksLeft<=4)
            stunner.StunFor(Math.Min(12,Math.Min(wordEnd,wordNext)-PowerTick),null,false,false);
    }
}
