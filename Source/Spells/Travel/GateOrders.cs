using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    void ClearFocusField(){
        var field=focusField;
        if(field?.id=="silence")Caster.Map?.GetComponent<SilenceFields>().Forget(this);
        focusField=null;
        if(field?.id!="gate")return;
        if(Caster.Spawned && field.entrance?.Spawned==true && field.exit?.Spawned==true)
            SpellBursts.GatePair(Caster.Map,field.entrance.Position,field.exit.Position,closing:true);
        if(field.entrance?.Spawned==true)field.entrance.Destroy();
        if(field.exit?.Spawned==true)field.exit.Destroy();
    }

    void EnsurePortals(SpellField field,Map map){
        // Also materialize gates from saves made before portals were order targets.
        field.entrance=Ensure(field.entrance,field.gateOrigin);
        field.exit=Ensure(field.exit,field.center);
        ArcanePortal Ensure(ArcanePortal portal,IntVec3 cell){
            if(portal?.Spawned==true)return portal;
            if(!cell.InBounds(map))return null;
            var thing=(ArcanePortal)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("RimRealms_ArcanePortal"));
            thing.caster=Caster;
            return (ArcanePortal)GenSpawn.Spawn(thing,cell,map);
        }
    }

    internal bool Linked(ArcanePortal portal)=>focusField?.id=="gate" && Ready && Active &&
        PowerTick<focusField.end && portal.Spawned && portal.Map==Caster.Map &&
        (focusField.entrance==portal || focusField.exit==portal);

    internal bool MayEnter(ArcanePortal portal,Pawn pawn)=>Linked(portal) &&
        Friendly(pawn) && !pawn.Downed && pawn.TryGetComp<OriginComp>()?.CastingSpell!=true &&
        portal.Position.Standable(portal.Map);

    internal bool EnterPortal(ArcanePortal portal,Pawn pawn){
        if(!MayEnter(portal,pawn) || pawn.Position!=portal.Position)return false;
        var destination=GateExit(focusField,pawn);
        if(!destination.IsValid)return false;
        TravelBySpell("gate",pawn,destination,endJob:false);
        return true;
    }
}

public sealed class ArcanePortal : Thing
{
    internal Pawn caster;
    internal OriginComp Source=>caster?.TryGetComp<OriginComp>();
    public override void ExposeData(){
        base.ExposeData();
        Scribe_References.Look(ref caster,"caster");
    }
    protected override void Tick(){
        base.Tick();
        if(Spawned && Source?.Linked(this)!=true)Destroy();
    }
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        if(Source?.MayEnter(this,pawn)!=true)yield break;
        if(!pawn.CanReach(Position,PathEndMode.OnCell,Danger.Deadly)){
            yield return new FloatMenuOption(DisplayText.Get("Use arcane gate (no path)"),null);
            yield break;
        }
        yield return new FloatMenuOption(DisplayText.Get("Use arcane gate"),()=>Order(pawn));
    }
    internal void Order(Pawn pawn){
        if(Source?.MayEnter(this,pawn)!=true)return;
        var order=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RimRealms_UseGate"),Position,this);
        if(pawn.carryTracker.CarriedThing==null){
            pawn.jobs.TryTakeOrderedJob(order);
            return;
        }
        // Ending a haul or rescue normally drops its load before the next job starts.
        if(!pawn.jobs.IsCurrentJobPlayerInterruptible())return;
        order.playerForced=true;
        pawn.jobs.StartJob(order,JobCondition.InterruptForced,resumeCurJobAfterwards:true,
            keepCarryingThingOverride:true);
    }
}

public sealed class GateDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>true;
    protected override IEnumerable<Toil> MakeNewToils(){
        var portal=job.targetB.Thing as ArcanePortal;
        this.FailOn(()=>portal?.Source?.MayEnter(portal,pawn)!=true);
        yield return Toils_Goto.GotoCell(TargetIndex.A,PathEndMode.OnCell);
        var cross=ToilMaker.MakeToil();
        cross.initAction=()=>{
            if(portal?.Source?.EnterPortal(portal,pawn)!=true)EndJobWith(JobCondition.Incompletable);
        };
        cross.defaultCompleteMode=ToilCompleteMode.Instant;
        yield return cross;
    }
}
