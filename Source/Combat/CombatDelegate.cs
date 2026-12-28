using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Save the preference alone. Targets are observations, never forced jobs.
    int delegateLevel, nextDelegateScan, nextDelegateAction;
    Pawn delegateThreat;
    bool Delegated=>delegateLevel is >=1 and <=3 && Caster.Drafted && Active && CanCommandHero && !LostTraining;
    bool DelegateStationary=>CanAutomate && !Caster.pather.Moving && Caster.jobs.jobQueue.Count==0 &&
        (Caster.CurJob==null || Caster.CurJobDef==JobDefOf.Wait_Combat || Caster.CurJobDef==JobDefOf.Wait ||
         Caster.CurJobDef==JobDefOf.AttackStatic || Caster.CurJobDef==JobDefOf.AttackMelee);

    internal void SetDelegate(int level){
        if(level<0 || level>3 || !CanCommandHero || !Active || LostTraining || !Caster.Drafted)return;
        if(level!=delegateLevel){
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
        if(id==null || !(id is "bolt" or "ray" or "armor" or "haste" or "shield" || AutomaticPrayer(id)))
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
                int score=(d<=2?20000:0)+SpellThreat(p,FightingUs(p))*600-d;
                if(score<=best)continue;
                delegateThreat=p;
                best=score;
            }
        }
        return DelegateEnemy(delegateThreat)?delegateThreat:null;
    }

    void TickDelegate(){
        if(PowerTick<nextDelegateAction || CastingSpell || !DelegateStationary)return;
        nextDelegateAction=PowerTick+30;
        var foe=DelegateTarget();
        if(foe==null || BusyForStrike || Caster.WorkTagIsDisabled(WorkTags.Violent))return;
        if(DelegateMartial(foe,delegateLevel))return;
        // Keep native fire-at-will, CE magazines and explicit player orders.
        // A melee defender can strike from this tile but cannot chase a decoy.
        if(!Caster.stances.FullBodyBusy && OrderedTarget()==null && Caster.Position.AdjacentTo8WayOrInside(foe.Position)
            && Caster.meleeVerbs.TryGetMeleeVerb(foe) is Verb verb)
            Caster.meleeVerbs.TryMeleeAttack(foe,verb,false);
    }
}
