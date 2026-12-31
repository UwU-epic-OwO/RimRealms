using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class MonsterCombat
{
    void Push(Pawn victim,int distance){
        var cell=victim.Position;
        var delta=cell-Actor.Position;
        if(delta==IntVec3.Zero)return;
        var step=new IntVec3(Math.Sign(delta.x),0,Math.Sign(delta.z));
        for(int i=0;i<distance;i++){
            var dest=cell+step;
            var map=Actor.Map;
            if(!dest.InBounds(map) || !dest.Standable(map) || dest.GetEdifice(map)!=null ||
                dest.GetFirstPawn(map)!=null || !GenSight.LineOfSight(victim.Position,dest,map,true))break;
            if(step.x!=0 && step.z!=0 && (!(cell+new IntVec3(step.x,0,0)).Walkable(map) ||
                !(cell+new IntVec3(0,0,step.z)).Walkable(map)))break;
            cell=dest;
        }
        if(cell==victim.Position)return;
        DragonRiding.Teleport(victim,cell,false);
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
