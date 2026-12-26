using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    Pawn formFocus;
    string formSpell;
    int formDeadline;
    static bool FormSpell(string id)=>id is "shapechange" or "alterSelf" or "poly" or "truePoly" or "mistForm";
    string FormSpellName=>FormSpell(formSpell)?Pages[DivineIndex(formSpell)].name:"Transformation";

    void ExposeFormFocus(){
        if(Scribe.mode==LoadSaveMode.Saving && formFocus==null)return;
        Scribe_References.Look(ref formFocus,"rrFormFocus");
        Scribe_Values.Look(ref formSpell,"rrFormSpell");
        Scribe_Values.Look(ref formDeadline,"rrFormDeadline");
    }

    // A creature can sustain its own transformation after losing access to its class.
    static bool OnMapOrFlying(Pawn p)=>p.Spawned || p.ParentHolder is PawnFlyer && p.MapHeld!=null;
    bool CanFocusOnBody=>Active && OnMapOrFlying(Caster) && !Caster.Dead && !Caster.Downed &&
        !Caster.InMentalState && Caster.Awake() && !Caster.IsPrisoner && !Raging;
    internal bool MaintainsForm(Pawn target)=>target!=null && target==formFocus && FormSpell(formSpell) &&
        target.GetComp<OriginComp>()?.form is BodyForm body && body.author==Caster && body.source==formSpell &&
        PowerTick<formDeadline && OnMapOrFlying(target) && target.MapHeld==Caster.MapHeld && !target.Dead &&
        (!target.Downed || body.source is "poly" or "truePoly" or "mistForm") && CanFocusOnBody;

    internal void ForgetForm(Pawn target){
        if(formFocus!=target)return;
        formFocus=null;
        formSpell=null;
        formDeadline=0;
    }
    internal void EndFormFocus(){
        var previous=formFocus;
        if(previous==null)return;
        ForgetForm(previous);
        if(previous.GetComp<OriginComp>() is OriginComp c && c.form?.author==Caster && c.form.Focused)c.EndForm();
    }
    void TickFormFocus(){
        if(formFocus==null)return;
        if(formFocus.GetComp<OriginComp>()?.HasForm!=true)ForgetForm(formFocus);
        else if(!MaintainsForm(formFocus))EndFormFocus();
    }

    bool FormCandidate(string id,Pawn target){
        if(!target.RaceProps.IsFlesh || !RimDndMod.Included(target) || target.GetComp<OriginComp>()==null)return false;
        if(id=="pwk")return OffensiveCandidate(target);
        if(target.Downed && id is not ("poly" or "truePoly" or "mistForm"))return false;
        if(id is "shapechange" or "alterSelf")return target==Caster;
        if(Friendly(target))return true;
        return id!="mistForm" && !Caster.WorkTagIsDisabled(WorkTags.Violent) && OffensiveCandidate(target);
    }
    static bool ValidForm(string id,Pawn target,string form)=>!string.IsNullOrEmpty(form) &&
        target?.GetComp<OriginComp>()?.CanTakeForm(id,form)==true;

    void AimForm(string id,int rank){
        void Select(string form){
            if(id is "shapechange" or "alterSelf"){
                if(!BeginSpell(id,rank,Caster,form:form))
                    Messages.Message(DisplayText.Get("You cannot assume that form now."),Caster,MessageTypeDefOf.RejectInput,false);
                return;
            }
            TargetSpell(id,new TargetingParameters{
                canTargetSelf=true,canTargetPawns=true,canTargetBuildings=false,
                validator=t=>t.Thing is Pawn p && ManualTarget(id,p) && ValidForm(id,p,form)
            },t=>OrderCast(id,rank,t.Thing,form:form));
        }
        if(id=="mistForm")Select("Mist");
        else if(id=="alterSelf")Select("Human");
        else ChooseForm(id,Select);
    }

    void AimOffensiveWord(string id,int rank){
        TargetSpell(id,new TargetingParameters{
            canTargetPawns=true,canTargetBuildings=false,validator=t=>ManualTarget(id,t.Thing)
        },t=>OrderCast(id,rank,t.Thing),t=>{
            if(t.Thing is not Pawn p || !ManualTarget(id,p))return;
            var c=p.GetComp<OriginComp>();
            int vitality=c.CurrentVitality;
            string outcome=id=="pws"?"RR_StunLimit".Translate(vitality<=150?24:6).ToString():
                vitality<=100 && c.deathEnd>PowerTick?DisplayText.Get("Death Ward"):
                vitality<=100?"RR_Execution".Translate().ToString():"RR_WordDamage".Translate(SpellBalance.Damage("pwk",45)).ToString();
            GenUI.DrawMouseAttachment(null,"RR_WordPreview".Translate(vitality,outcome));
        });
    }

    bool ResolveTransformation(string id,Pawn target,string form){
        var subject=target.GetComp<OriginComp>();
        if(id=="pwk"){
            subject.Contact(Caster);
            if(subject.CurrentVitality<=100 && subject.deathEnd>PowerTick){
                subject.deathEnd=0;
                subject.Cue(BattleCue.Block);
                MoteMaker.ThrowText(target.DrawPos,target.Map,DisplayText.Get("Death Ward"));
            }else if(subject.CurrentVitality<=100){
                target.Map.GetComponent<StillTime>().Condemn(target,Caster);
            }else{
                subject.Cue(BattleCue.Curse);
                SpellHit(target,id,new DamageInfo(NecroticDamage,45,0,-1,Caster));
            }
            return true;
        }
        EndConcentration();
        if(!Friendly(target)){
            subject.Contact(Caster);
            if(SpellSaved(id,target))return true;
        }
        int duration=id=="truePoly"?60000:2500;
        if(!subject.StartForm(id,form,Caster,duration))return false;
        formSpell=id;
        formDeadline=PowerTick+duration;
        formFocus=target;
        return true;
    }
}
