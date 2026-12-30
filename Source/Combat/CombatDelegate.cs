using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Targets are observations, never forced attack jobs.
    int delegateLevel, nextDelegateScan, nextDelegateAction;
    Pawn delegateThreat;
    bool Delegated=>delegateLevel is >=1 and <=3 && Caster.Drafted && Active && CanCommandHero && !LostTraining;
    bool DelegateStationary=>CanAutomate && !Caster.pather.Moving && Caster.jobs.jobQueue.Count==0 &&
        (Caster.CurJob==null || Caster.CurJobDef==JobDefOf.Wait_Combat || Caster.CurJobDef==JobDefOf.Wait ||
         Caster.CurJobDef==JobDefOf.AttackStatic || Caster.CurJobDef==JobDefOf.AttackMelee);

    internal void SetDelegate(int level){
        if(level<0 || level>3 || !CanCommandHero || !Active || LostTraining || !Caster.Drafted)return;
        if(level!=delegateLevel){
            if(level==0 || delegateLevel==0)ResetDelegatePost();
            CancelAutoSpell();
            CancelAutoMartial();
            delegateLevel=level;
            delegateThreat=null;
            nextDelegateScan=nextDelegateAction=nextSpellCheck=0;
        }
        if(level!=0)AutoPaused=false;
    }

    // Use only spells with player automation and their normal safety checks.
    // No upcasting or spending material components on the player's behalf.
    AutoMode DelegatePolicy(string id){
        if(id==null || id=="firstAid" && delegateLevel==1)return AutoMode.Off;
        // Non-spell decisions are made by the same per-feature Auto handlers.
        // Ranked rays and reactions with separate spending gates stay explicit.
        if(SpellLists.Index(id)<0 && !id.StartsWith("ray",StringComparison.Ordinal) &&
            id is not ("paladinSmite" or "precision" or "over" or "contactPatron"))
            return (AutoMode)delegateLevel;
        if(!(id is "bolt" or "ray" or "armor" or "haste" or "shield" || AutomaticPrayer(id)))
            return AutoMode.Off;
        int i=SpellLists.Index(id);
        if(i<0 || SilverCost(id)>0 || !AvailablePage(i))return AutoMode.Off;
        int rank=Pages[i].rank;
        if(rank==0)return AutoMode.Eager;
        if(delegateLevel==1 || delegateLevel==2 && rank>3)return AutoMode.Off;
        return delegateLevel==2?AutoMode.Balanced:AutoMode.Eager;
    }

    bool DelegateEnemy(Pawn p)=>p!=null && p!=Caster && p.Spawned && p.Map==Caster.Map &&
        !p.Dead && !p.Downed && !p.IsPrisoner && p.Position.InHorDistOf(Caster.Position,24) &&
        OrderEnemy(p) && GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true);

    Pawn DelegateTarget(){
        if(OrderedTarget() is Pawn order)return DelegateEnemy(order)?order:null;
        if(PowerTick>=nextDelegateScan){
            nextDelegateScan=PowerTick+30;
            delegateThreat=null;
            int best=int.MinValue;
            foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
                if(!DelegateEnemy(p))continue;
                int d=Caster.Position.DistanceToSquared(p.Position);
                int score=DelegateScore(p,d);
                if(score<=best)continue;
                delegateThreat=p;
                best=score;
            }
        }
        return DelegateEnemy(delegateThreat)?delegateThreat:null;
    }

    void TickDelegate(){
        if(!DelegateStepReady())return;
        if(PowerTick<nextDelegateAction || CastingSpell || !DelegateStationary)return;
        if(BusyForStrike || delegateMovement!=0 && Caster.stances.FullBodyBusy)return;
        nextDelegateAction=PowerTick+30;
        var foe=DelegateTarget();
        if(TryDrink(foe!=null))return;
        if(delegateMovement!=0 && TryDelegateStep(foe))return;
        if(foe==null || Caster.WorkTagIsDisabled(WorkTags.Violent))return;
        if(DelegateMartial(foe,delegateLevel))return;
        // Keep native fire-at-will, CE magazines and explicit player orders.
        // A swing itself never initiates pursuit.
        if(!Caster.stances.FullBodyBusy && OrderedTarget()==null && Caster.Position.AdjacentTo8WayOrInside(foe.Position)
            && Caster.meleeVerbs.TryGetMeleeVerb(foe) is Verb verb)
            Caster.meleeVerbs.TryMeleeAttack(foe,verb,false);
    }
}
