using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Run both halves paused. The caller saves the disposable map after setup.
    internal void GeometryPersistence(bool reload,Action<bool,string> check){
        const string storm="fireStorm",guardian="guardianFaith";
        var map=Caster.Map;
        var origin=Caster.Position;
        if(!reload){
            CancelCast();
            EndConcentration();
            build=AdventurerDraft(PathClass.Cleric,20,false,GeneratedScores().Scores);
            usedCharges=null;spells=new SpellState();divineReady=null;toLearn=new();policies=new();
            unprepared=new(Pages.Select(p=>p.id));Invalidate();ResetPreparation();
            ProbeLoadout(storm,guardian);
            Caster.drafter.Drafted=true;
            Caster.stances.SetStance(new Stance_Mobile());
        }
        // Recompute independent expected locations after loading, without saving
        // any fixture-only fields or relying on pawn enumeration order.
        var anchor=GenRadial.RadialCellsAround(origin,4,false).First(c=>
            c.InBounds(map) && c.Walkable(map) && GroundTarget(guardian,c));
        var aim=GenRadial.RadialCellsAround(origin,16,false).First(c=>
            c.DistanceToSquared(origin)>=100 && StrikePointValid(storm,c) &&
            !map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.InHorDistOf(c,7)));
        if(!reload){
            check(BeginGround(guardian,4,anchor) && ReleaseSpell(),"Guardian cast and released");
            check(BeginSpell(storm,7,aimCell:aim),"Fire Storm began during Guardian concentration");
        }
        check(zoneId==guardian && zoneMap==map.uniqueID && zoneCenter==anchor &&
            zoneEnd>PowerTick && zoneNext>PowerTick && ZoneCells(guardian,map,anchor).Contains(anchor),
            "Guardian retained its map, center, pulse and expiry");
        check(spells?.cast==storm && spells.rank==7 && spells.origin==origin &&
            spells.destination==aim && spells.target==null && spells.release>PowerTick &&
            Caster.stances.curStance is SpellWarmup && Prepared(storm),
            "Pending ground cast retained its warmup, target and preparation");
        check(spells.Used(4)==1 && SlotsLeft(4)==Capacity(4)-1 && spells.Used(7)==0 &&
            SlotsLeft(7)==Capacity(7)-1,"Guardian slot spent once and Fire Storm slot only reserved");
        if(!reload)return;

        int deadline=spells.release,expiry=zoneEnd,pulse=zoneNext;
        CompTickInterval(1);
        check(spells.cast==storm && spells.release==deadline && spells.Used(7)==0 &&
            zoneId==guardian && zoneNext==pulse,"Reload did not release or pulse early");
        // Move just the deadlines while paused. Use normal pawn tick dispatch for
        // release, the next pulse and cleanup, including the inactive-tick guards.
        spells.release=PowerTick;
        CompTickInterval(1);
        check(!CastingSpell && spells.destination==IntVec3.Invalid && spells.rank==0 &&
            Caster.stances.curStance is not SpellWarmup && divineReady?[storm]>PowerTick &&
            spells.Used(7)==1 && spells.returns[7][0]==PowerTick+SlotDay && SlotsLeft(7)==Capacity(7)-1,
            "Reloaded Fire Storm released once and converted its reservation into one recovery timer");
        check(zoneId==guardian && zoneCenter==anchor && zoneEnd==expiry,
            "An instantaneous blast preserved the existing concentration");
        zoneNext=PowerTick;
        CompTickInterval(1);
        check(zoneNext==PowerTick+120 && zoneCenter==anchor && zoneEnd==expiry,
            "Guardian continued pulsing at its original center");
        zoneEnd=PowerTick;
        CompTickInterval(1);
        check(!ZoneFocused && !CastingSpell && !ReleaseSpell() && spells.Used(7)==1 && spells.Used(4)==1,
            "Expired zone cleared and neither spell charged again");
    }
}
