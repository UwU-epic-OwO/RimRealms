using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // A fresh pair per scene. Drive the ordinary book, warmup, save and
    // payment paths. Seed only the release frame to capture a failed save.
    int sceneConditionSlots;
    internal void ConditionScene(string id,Pawn other,int frame,Action<bool,string> check){
        var recipient=other.GetComp<OriginComp>();
        int i=SpellLists.Index(id),rank=Pages[i].rank;
        if(frame==0){
            var path=id is "bless" or "bane"?PathClass.Cleric:PathClass.Wizard;
            build=AdventurerDraft(path,9,false,GeneratedScores().Scores);
            if(id is "haste" or "bless"){
                recipient.build=AdventurerDraft(PathClass.Fighter,5,false,recipient.GeneratedScores().Scores);
                recipient.Invalidate();
            }
            if(id=="bless" && MaterialProblem(id)!=null)StockTestMetal(ThingDefOf.Silver,5,9);
            usedCharges=null;spells=new SpellState();divineReady=null;toLearn=new();policies=new();
            pausedAutomation=true;recipient.pausedAutomation=true;
            unprepared=new(Pages.Select(p=>p.id));Invalidate();ResetPreparation();
            Caster.stances.SetStance(new Stance_Mobile());
            check(AlwaysReady(i) || PlanFor(i).Fit(i,true),"Prepared "+id);
            unprepared.Remove(id);
            sceneConditionSlots=CastSlots(id,rank);
            check(FocusFree && recipient.FocusFree && sceneConditionSlots>0,"Fresh spell scene "+id);
            bool started=id=="slow"?BeginSpell(id,rank,aimCell:other.Position):BeginSpell(id,rank,other);
            check(started,"Begin "+id+(started?"":" "+CastProblem(id,rank)));
            check(FocusFree && recipient.FocusFree,"Warmup alone has no focus marker "+id);
        }
        if(CastingSpell && spells.release-PowerTick<=3){
            int before=CombatFeedback.SoundSequence;
            WithDie(1,()=>check(ReleaseSpell(),"Release "+id));
            check(CombatFeedback.SoundSequence==before+1,"One sound on release "+id);
        }
        if(frame==43){
            check(!CastingSpell && CastSlots(id,rank)==sceneConditionSlots-1,"One slot paid "+id);
            check(recipient.FocusFree && FocusFree==(id=="bless"),"Focus owner "+id);
            bool applied=id switch{
                "bless"=>recipient.BlessBonus==3,
                "haste"=>!Hasted && recipient.Hasted && recipient.spells.hasteSource==Caster,
                "hold"=>held==other && recipient.heldSignUntil>PowerTick && other.stances.stunner.Stunned,
                "slow"=>IsControlling(other) && recipient.slowEnd>PowerTick && slowEnd<=PowerTick,
                "bane"=>IsControlling(other) && recipient.baneEnd>PowerTick && baneEnd<=PowerTick,
                _=>false
            };
            check(applied,"Live effect on intended recipient "+id);
        }
        if(frame==68){
            int before=CombatFeedback.SoundSequence;
            if(id is "haste" or "hold"){
                WithDie(1,()=>CheckConcentration(60));
                check(focusShatterUntil>PowerTick && CombatFeedback.SoundSequence==before+1,
                    "Broken concentration gives one cue on caster "+id);
            }else{
                EndConcentration();
                check(focusShatterUntil<=PowerTick && CombatFeedback.SoundSequence==before,
                    "Normal release has no failed-save cue "+id);
            }
            check(FocusFree && !recipient.Hasted,"Concentration cleared "+id);
        }
        if(frame==90){
            check(focusShatterUntil<=PowerTick && recipient.heldSignUntil<=PowerTick &&
                recipient.slowEnd<=PowerTick && recipient.baneEnd<=PowerTick &&
                (id!="bless" || recipient.BlessBonus==3),"Ended marks disappear and independent benefits remain "+id);
            check(CastSlots(id,rank)==sceneConditionSlots-1,"No second payment "+id);
        }
    }
}
