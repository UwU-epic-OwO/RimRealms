using System;
using System.Linq;
using RimWorld;
using Verse;
namespace RimDND;

public sealed partial class OriginComp
{
    static Faction TestFormEnemy()=>Find.FactionManager.AllFactionsListForReading
        .Where(f=>f.HostileTo(Faction.OfPlayer)).OrderByDescending(f=>!f.def.hidden).First();
    // Disposable quicktest only. Physical powers need a caster with concentration.
    internal void ProbeFormPowers(Action<bool,string> check){
        build=AdventurerDraft(PathClass.Wizard,18,false,null,"Conjurer");
        Invalidate();
        ProbeBorrowed(check);
        ProbeAlphaPowers(check);
        ProbeMenageriePowers(check);
    }

    internal void ProbeBorrowed(Action<bool,string> check){
        if(!ModsConfig.IsActive("mooloh.dndmenagerie"))return;
        var p=Caster;
        var map=p.Map;
        var other=map.mapPawns.FreeColonistsSpawned.First(q=>q!=p && !q.DeadOrDowned);
        var origin=p.Position;
        var prior=other.Position;
        var second=other.GetComp<OriginComp>();
        bool draft=p.Drafted,allyDraft=other.Drafted;
        int ready=wyrmReady,flight=leapReady,otherFlight=second.leapReady;
        try{
            p.drafter.Drafted=other.drafter.Drafted=true;
            p.stances.CancelBusyStanceHard();
            other.stances.CancelBusyStanceHard();
            if(origin.Roofed(map))Transport(p,Arrivals(origin,20,false).First(c=>!c.Roofed(map)));
            Transport(other,Arrivals(p.Position,4,false).First(c=>!c.Roofed(map) && GenSight.LineOfSight(p.Position,c,map,true)));
            check(ResolveTransformation("shapechange",p,"DND_FaerieDragon") && FormFlightRange==12,"Faerie flight");
            form.vitality=1;
            var haze=HazeFor(FormRace);
            check(CanHaze(other) && !CanHaze(p),"Haze valid at one vitality");
            BreatheHaze(other);
            var effect=other.health.hediffSet.GetFirstHediffOfDef(haze);
            check(effect!=null && wyrmReady>PowerTick && !CanHaze(other),"Native euphoria and recharge");
            if(effect!=null)other.health.RemoveHediff(effect);
            void Fly(OriginComp subject){
                var pawn=subject.Caster;
                var dest=Arrivals(pawn.Position,10,false).First(c=>subject.LeapSite("borrowedFlight",12,c));
                subject.Leap("borrowedFlight",12,dest);
                var flyer=dest.GetThingList(map).OfType<PawnFlyer>().First(f=>f.FlyingPawn==pawn);
                TickFormFocus();
                check(MaintainsForm(pawn),"Concentration in flight "+subject.form?.source);
                for(int k=0;k<240 && flyer.Spawned;k++)flyer.DoTick();
                check(pawn.Spawned && pawn.Position==dest && MaintainsForm(pawn) && subject.leapReady>PowerTick,"Landing and cooldown");
            }
            Fly(this);
            EndForm();
            check(ResolveTransformation("truePoly",other,"DND_FaerieDragon"),"Polymorph ally");
            Fly(second);
        }finally{
            EndFormFocus();
            wyrmReady=ready;leapReady=flight;second.leapReady=otherFlight;
            if(p.Spawned){Transport(p,origin);p.drafter.Drafted=draft;p.stances.CancelBusyStanceHard();}
            if(other.Spawned){Transport(other,prior);other.drafter.Drafted=allyDraft;}
        }
    }
}
