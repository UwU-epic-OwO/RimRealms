using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    void PlanJourney(bool circle){
        bool drafted=Caster.Drafted;
        var map=Caster.Map;
        if(map==null)return;
        WorldDestinations.Choose(map.Tile,circle,tile=>{
            if(Caster.Map!=map || Caster.Drafted!=drafted || Caster.Dead || Caster.Downed || !Find.Selector.IsSelected(Caster)){RejectSpell();return;}
            AimWithCaster(new TargetingParameters{
                canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,
                validator=t=>t.Map==map && TransitCircle.CanPlace(Caster,t.Cell)
            },t=>StartJourney(circle,tile,t.Cell),onUpdateAction:t=>{
                if(Caster.Map!=map || Find.CurrentMap!=map)return;
                GenDraw.DrawRadiusRing(Caster.Position,6);
                TransitCircle.Preview(Caster,UI.MouseCell());
            });
        },PawnStyle);
    }
    bool StartJourney(bool circle,PlanetTile tile,IntVec3 cell){
        if(!TransitCircle.CanPlace(Caster,cell) || WorldDestinations.Problem(Caster.Map.Tile,tile,circle)!=null)return false;
        if(!circle){
            if(CastProblem("teleport",7)!=null)return false;
            TransitCircle.Place(Caster,cell,tile,true);
            return true;
        }
        if(!BeginGround("circle",5,cell))return false;
        Ledger.worldTile=tile;
        return true;
    }
    bool ReleaseCircle(IntVec3 cell){
        var tile=spells.worldTile;
        bool valid=TransitCircle.CanPlace(Caster,cell) && WorldDestinations.Problem(Caster.Map.Tile,tile,true)==null &&
            CastProblem("circle",5,true)==null;
        CancelCast(valid);
        if(!valid)return false;
        TransitCircle.Place(Caster,cell,tile,false);
        SpendPassage("circle",5);
        return true;
    }
    void SpendPassage(string id,int rank){
        PayMaterial(id);
        PayCast(id,rank);
        (divineReady??=new())[id]=PowerTick+360;
    }
    internal string InscriptionProblem(bool bind){
        if(!Ready || Raging || CastingSpell || !AvailablePage(DivineIndex("circle")) || !Prepared("circle"))return "Requires a caster with Teleportation Circle prepared.";
        if(!bind && CastSlots("circle",5)==0)return "Requires a rank 5 slot.";
        if(!bind && divineReady?.TryGetValue("circle",out var end)==true && end>PowerTick)return "Ready in "+Remaining(end);
        return ComponentProblem("circle")??MaterialProblem(bind?"bindCircle":"circle");
    }
    internal void Inscribe(bool bind){
        if(bind)PayMaterial("bindCircle");
        else SpendPassage("circle",5);
    }
    internal int JourneyTime=>Warmup("teleport");
    internal string JourneyProblem(){
        if(!Active || !AvailablePage(DivineIndex("teleport")) || !Prepared("teleport") || Caster.Faction!=Faction.OfPlayer || Caster.IsPrisoner ||
           Caster.Dead || Caster.Downed || !Caster.Awake() || Caster.InMentalState || Raging || CastingSpell)return "A conscious caster must have Teleport prepared.";
        if(CastSlots("teleport",7)==0)return "Requires a rank 7 slot.";
        if(divineReady?.TryGetValue("teleport",out var end)==true && end>PowerTick)return "Ready in "+Remaining(end);
        return ComponentProblem("teleport");
    }
    internal void SpendJourney()=>SpendPassage("teleport",7);
}

public sealed class CaravanMagic : WorldObjectComp
{
    Pawn wizard;
    PlanetTile destination=PlanetTile.Invalid;
    int due;
    Caravan Party=>(Caravan)parent;
    public override void PostExposeData(){
        base.PostExposeData();
        Scribe_References.Look(ref wizard,"rrTraveler");
        Scribe_Values.Look(ref destination,"rrJourneyTile",PlanetTile.Invalid);
        Scribe_Values.Look(ref due,"rrJourneyEnd");
    }
    string Problem(Pawn p){
        if(!Party.Spawned || !Party.IsPlayerControlled || p==null || !Party.ContainsPawn(p))return "Caster unavailable.";
        if(Party.PawnsListForReading.Count>9)return "Split the caravan to take up to eight companions.";
        if(Party.ImmobilizedByMass)return "The caravan is over capacity.";
        return p.GetComp<OriginComp>().JourneyProblem();
    }
    internal bool Start(Pawn p,PlanetTile tile){
        if(due!=0 || Problem(p)!=null || WorldDestinations.Problem(Party.Tile,tile,false)!=null)return false;
        Party.pather.StopDead();
        wizard=p;
        destination=tile;
        due=GenTicks.TicksGame+p.GetComp<OriginComp>().JourneyTime;
        return true;
    }
    internal void RefreshSteeds(){
        var members=Party.PawnsListForReading;
        for(int i=members.Count-1;i>=0;i--)
            if(members[i] is SummonedPawn steed && steed.SteedLost)steed.Dissolve();
    }
    public override void CompTick(){
        base.CompTick();
        if(GenTicks.TicksGame%250==0)RefreshSteeds();
        if(!Party.IsPlayerControlled)return;
        if(GenTicks.TicksGame%250==0)
            foreach(var p in Party.PawnsListForReading)p.GetComp<OriginComp>()?.CheckRest();
        if(due==0)return;
        if(Party.pather.Moving || Problem(wizard)!=null || WorldDestinations.Problem(Party.Tile,destination,false)!=null){
            Cancel();
            Messages.Message(DisplayText.Get("Teleport interrupted. No slot spent."),MessageTypeDefOf.RejectInput,false);
        }else if(GenTicks.TicksGame>=due){
            wizard.GetComp<OriginComp>().SpendJourney();
            var tile=destination;
            Cancel();
            TravelArrival.Jump(Party,tile,false);
        }
    }
    void Cancel(){due=0;wizard=null;destination=PlanetTile.Invalid;}
    public override IEnumerable<Gizmo> GetGizmos(){
        if(!Party.IsPlayerControlled)yield break;
        if(due>0){
            yield return TransitCircle.Button("Cancel Teleport","Stop casting and keep the slot.",Cancel);
            yield break;
        }
        foreach(var p in Party.PawnsListForReading){
            if(p.GetComp<OriginComp>() is not OriginComp c || !c.AvailablePage(SpellLists.Index("teleport")) || !c.Prepared("teleport"))continue;
            yield return TransitCircle.Button("Teleport · "+p.LabelShort,
                "Move this caravan and its inventory to another tile on the same layer. Costs one rank 7 slot.",
                ()=>WorldDestinations.Choose(Party.Tile,false,t=>Start(p,t),c.PawnStyle),Problem(p));
        }
    }
}
