using System;
using System.Collections.Generic;
using Verse;

namespace RimDND;

// A visible wall can take damage, a cloud needs walkable ground, and a
// concealed field can still drift. These policies do not choose victims.
internal enum CellPolicy { Exposed, Field, VisibleField }

internal static class SpellGeometry
{
    // DrawFieldEdges consumes cells synchronously. Only lend storage to an
    // immediate preview, never to a pending cast, effect or pulse. A nested
    // draw gets its own list. No map, pawn or previous geometry is cached.
    [ThreadStatic] static List<IntVec3> spare;
    internal readonly ref struct PreviewBuffer
    {
        internal readonly List<IntVec3> Cells;
        internal PreviewBuffer(List<IntVec3> cells)=>Cells=cells;
        public void Dispose(){
            Cells.Clear();
            spare=Cells;
        }
    }
    internal static PreviewBuffer Preview(){
        var cells=spare??new List<IntVec3>(64);
        spare=null;
        return new PreviewBuffer(cells);
    }

    internal static bool Reaches(Map map,IntVec3 center,IntVec3 cell,CellPolicy policy=CellPolicy.Exposed){
        if(!cell.InBounds(map))return false;
        if(policy!=CellPolicy.Field && cell.Fogged(map))return false;
        if(policy!=CellPolicy.Exposed && !cell.Walkable(map))return false;
        return cell==center || GenSight.LineOfSight(center,cell,map,true);
    }

    // Use a point query for sparse polls instead of materializing a whole area.
    internal static bool Contains(Map map,IntVec3 center,IntVec3 cell,float radius,CellPolicy policy=CellPolicy.Exposed)
        => center.InHorDistOf(cell,radius) && Reaches(map,center,cell,policy);

    internal static List<IntVec3> Disc(Map map,IntVec3 center,float radius,bool rim=false,CellPolicy policy=CellPolicy.Exposed,List<IntVec3> buffer=null)
        => Radial(map,center,radius,rim,policy,false,default,buffer);

    // Safety polls only inspect things. Empty cells cannot contribute an
    // occupant, so defer the expensive sight ray until after the grid query.
    internal static List<IntVec3> OccupiedDisc(Map map,IntVec3 center,float radius,List<IntVec3> buffer)
        => Radial(map,center,radius,false,CellPolicy.Exposed,false,default,buffer,true);

    internal static List<IntVec3> Cone(Map map,IntVec3 start,IntVec3 aim,float radius,List<IntVec3> buffer=null)
        => Radial(map,start,radius,false,CellPolicy.Exposed,true,aim-start,buffer);

    // Preserve RimWorld's radial order for saves, fire rolls and target caps.
    static List<IntVec3> Radial(Map map,IntVec3 origin,float radius,bool rim,CellPolicy policy,bool cone,IntVec3 direction,List<IntVec3> buffer,bool occupiedOnly=false){
        int count=GenRadial.NumCellsInRadius(radius);
        buffer?.Clear();
        var cells=buffer??new List<IntVec3>(cone?count/4+4:count);
        for(int i=0;i<count;i++){
            var offset=GenRadial.RadialPattern[i];
            if(cone && (offset==IntVec3.Zero || direction.x*offset.x+direction.z*offset.z <
                Math.Abs(direction.x*offset.z-direction.z*offset.x)))continue;
            var cell=origin+offset;
            if(occupiedOnly && (!cell.InBounds(map) || cell.GetThingList(map).Count==0))continue;
            if(rim && origin.InHorDistOf(cell,radius-1))continue;
            if(Reaches(map,origin,cell,policy))cells.Add(cell);
        }
        return cells;
    }

    // The cast validator checks sight. Keep the engine's exact rasterization,
    // excluding the caster and including the endpoint exactly once.
    internal static List<IntVec3> Line(Map map,IntVec3 start,IntVec3 aim,List<IntVec3> buffer=null){
        buffer?.Clear();
        var cells=buffer??new List<IntVec3>();
        if(start==aim)return cells;
        foreach(var cell in GenSight.PointsOnLineOfSight(start,aim))
            if(cell!=start && cell.InBounds(map) && (cells.Count==0 || cells[cells.Count-1]!=cell))cells.Add(cell);
        if(aim.InBounds(map) && (cells.Count==0 || cells[cells.Count-1]!=aim))cells.Add(aim);
        return cells;
    }

    // A sustained beam remembers its aim even as the caster moves. Keep the
    // first opaque cell as the surface struck, and resume when it opens.
    internal static List<IntVec3> Beam(Map map,IntVec3 start,IntVec3 aim,float range,List<IntVec3> buffer=null){
        var cells=Line(map,start,aim,buffer);
        for(int i=0;i<cells.Count;i++){
            var cell=cells[i];
            if(!start.InHorDistOf(cell,range) || cell.Fogged(map)){
                cells.RemoveRange(i,cells.Count-i);
                break;
            }
            if(!cell.CanBeSeenOverFast(map)){
                cells.RemoveRange(i+1,cells.Count-i-1);
                break;
            }
        }
        return cells;
    }
}

public sealed partial class OriginComp
{
    internal static bool AreaReaches(IntVec3 center,IntVec3 cell,Map map)
        => SpellGeometry.Reaches(map,center,cell);
    static bool FieldReaches(IntVec3 center,IntVec3 cell,Map map)
        => SpellGeometry.Reaches(map,center,cell,CellPolicy.Field);
}
