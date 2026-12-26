using System;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    int pursuitEnd,counterWindow;
    [ThreadStatic] static bool counteringVow;

    void StartVow(Pawn foe){
        vowedFoe=foe;
        counterWindow=0;
        if(pursuitEnd!=0){pursuitEnd=0;Invalidate();}
    }
    void PursueVow(Pawn target){
        if(target!=vowedFoe || pledgeEnd<=PowerTick || KnightRank<7 || Oath!=VengeanceOath)return;
        pursuitEnd=PowerTick+240;
        Invalidate();
    }
    bool CanCounterVow(Pawn foe)=>foe!=null && foe==vowedFoe && pledgeEnd>PowerTick &&
        KnightRank>=15 && Oath==VengeanceOath && reactionUntil<=PowerTick &&
        (CanAutomate || HostileAdventurer && Ready && !AutoPaused && !Caster.stances.stunner.Stunned) &&
        !Caster.stances.FullBodyBusy && !Caster.WorkTagIsDisabled(WorkTags.Violent) &&
        Caster.health.capacities.CapableOf(PawnCapacityDefOf.Sight) && MartialEnemy(foe,2) &&
        Caster.Position.AdjacentTo8WayOrInside(foe.Position) && !foe.IsPsychologicallyInvisible();

    // Let the original attack finish before starting a melee verb. Never react to our own counters.
    static void AlertAvengers(Pawn foe){
        if(counteringVow || !foe.Spawned)return;
        foreach(var offset in GenAdj.AdjacentCells){
            var cell=foe.Position+offset;
            if(!cell.InBounds(foe.Map))continue;
            foreach(var thing in cell.GetThingList(foe.Map))
                if(thing is Pawn p && p.GetComp<OriginComp>() is OriginComp c && c.CanCounterVow(foe))
                    c.counterWindow=PowerTick+1;
        }
    }
    void TickVengeance(int delta){
        if(pursuitEnd!=0 && pursuitEnd<=PowerTick){pursuitEnd=0;Invalidate();}
        if(counterWindow==0)return;
        int until=counterWindow;
        counterWindow=0;
        var foe=vowedFoe;
        if(counteringVow || until+delta<=PowerTick || !CanCounterVow(foe) || LegalSwing(foe) is not Verb verb)return;
        counteringVow=true;
        try{
            int before=CombatFeedback.SoundSequence;
            if(!Caster.meleeVerbs.TryMeleeAttack(foe,verb,false))return;
            reactionUntil=PowerTick+360;
            Respond(Motion.Counter,foe,before==CombatFeedback.SoundSequence);
            if(Caster.Spawned)MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Soul of Vengeance"));
        }finally{counteringVow=false;}
    }
}
