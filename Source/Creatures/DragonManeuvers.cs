using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class MonsterCombat
{
    void Push(Pawn victim,int distance){
        if(DragonRiding.Riding(victim) || DragonRiding.Occupied(victim))return;
        var cell=victim.Position;
        var delta=cell-Actor.Position;
        if(delta==IntVec3.Zero)return;
        var step=new IntVec3(Math.Sign(delta.x),0,Math.Sign(delta.z));
        if(!DragonRecoil.Free(victim,step))return;
        victim.stances.SetStance(new DragonRecoil(victim,Actor.Position,step,distance));
        pushes++;
    }

    bool Leap(){
        var p=Actor;
        if(!p.GetComp<SkywyrmComp>().Wings || p.Position.Roofed(p.Map) ||
            !p.health.capacities.CapableOf(PawnCapacityDefOf.Moving) || DragonRiding.Occupied(p))return false;
        var foes=p.Map.mapPawns.AllPawnsSpawned.Where(q=>Enemy(q,9)).ToArray();
        if(foes.Length==0)return false;
        var landing=IntVec3.Invalid;
        int best=0;
        // Sample the outer ring. Stay in breath range, with an unobstructed approach.
        foreach(var cell in GenRadial.RadialCellsAround(p.Position,6,false)){
            if(cell.InHorDistOf(p.Position,4) || !DragonBody.Landing(p,cell))continue;
            int nearest=foes.Min(q=>q.Position.DistanceToSquared(cell));
            if(nearest<16 || nearest>81)continue;
            int score=foes.Count(q=>q.Position.InHorDistOf(cell,9) &&
                GenSight.LineOfSight(cell,q.Position,p.Map,true))*100+nearest;
            if(score<=best || score<100)continue;
            best=score;
            landing=cell;
        }
        if(!landing.IsValid)return false;
        pending=0;
        focus=null;
        flights++;
        DragonBody.Launch(p,landing);
        return true;
    }
}

// Keep the pawn on the map. Resolve one cell at a time so doors, pawns and
// corners that block the route during an impact also stop the slide.
public sealed class DragonRecoil : Stance_Busy
{
    const int StepTicks=5;
    IntVec3 step,expected;
    int remaining;
    public DragonRecoil(){}
    internal DragonRecoil(Pawn p,IntVec3 from,IntVec3 direction,int distance):base(
        Math.Max(distance*StepTicks+3,(p.stances.curStance as Stance_Cooldown)?.ticksLeft??0)){
        focusTarg=from;
        neverAimWeapon=true;
        step=direction;
        expected=p.Position;
        remaining=distance;
    }
    internal static bool Free(Pawn p,IntVec3 step){
        var cell=p.Position;
        var dest=cell+step;
        var map=p.Map;
        return dest.InBounds(map) && dest.Standable(map) && dest.GetEdifice(map)==null &&
            dest.GetFirstPawn(map)==null && (step.x==0 || step.z==0 ||
            (cell+new IntVec3(step.x,0,0)).Walkable(map) && (cell+new IntVec3(0,0,step.z)).Walkable(map));
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref step,"rrPushStep");
        Scribe_Values.Look(ref expected,"rrPushCell");
        Scribe_Values.Look(ref remaining,"rrPushLeft");
    }
    public override void StanceTick(){
        var p=stanceTracker.pawn;
        if(remaining>0 && (GenTicks.TicksGame-startedTick)%StepTicks==1){
            if(!p.Spawned || p.Downed || p.Position!=expected || !Free(p,step))remaining=0;
            else{
                expected+=step;
                p.Position=expected;
                p.Notify_Teleported(false,false);
                remaining--;
            }
        }
        base.StanceTick();
    }
}
