using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeBlastGeometry(Action<bool,string> check){
        var map=Caster.Map;
        var start=Caster.Position;
        // Freeze the former rules independently of SpellGeometry and FieldRadius.
        // Traversal order matters for applying damage and rolling ignition.
        IEnumerable<IntVec3> Legacy(string id,IntVec3 aim){
            if(id=="lightningBolt")
                return GenSight.PointsOnLineOfSight(start,aim).Append(aim)
                    .Where(c=>c!=start && c.InBounds(map)).Distinct();
            bool cone=id=="thunderwave";
            float radius=id switch{"shatter"=>2.5f,"iceStorm"=>5f,_=>4f};
            var center=cone?start:aim;
            var direction=aim-start;
            return GenRadial.RadialCellsAround(center,radius,!cone).Where(c=>{
                if(!c.InBounds(map) || c.Fogged(map) || c!=center && !GenSight.LineOfSight(center,c,map,true))return false;
                if(!cone)return true;
                var d=c-start;
                return c!=start && direction.x*d.x+direction.z*d.z>=Math.Abs(direction.x*d.z-direction.z*d.x);
            });
        }
        void Compare(string id,IntVec3 aim){
            var cells=BlastCells(id,aim);
            check(cells.SequenceEqual(Legacy(id,aim)) && cells.Distinct().Count()==cells.Count,
                $"Ordered blast geometry {id} at {aim}");
        }

        foreach(var id in new[]{"shatter","fireball","iceStorm"}){
            Compare(id,start);
            Compare(id,new IntVec3(0,0,0));
            Compare(id,new IntVec3(map.Size.x-1,0,map.Size.z-1));
        }
        foreach(var offset in new[]{new IntVec3(1,0,0),new IntVec3(0,0,-4),new IntVec3(2,0,2),
            new IntVec3(-3,0,1),new IntVec3(1,0,-3),new IntVec3(-2,0,-2)}){
            Compare("thunderwave",start+offset);
            Compare("lightningBolt",start+offset);
        }
        var side=GenAdj.CardinalDirections.First(d=>(start+d+d).GetThingList(map).All(t=>t is Plant or Filth));
        var slot=start+side+side;
        var behind=slot+side;
        var wall=GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel),slot,map);
        List<IntVec3> snapshot;
        try{
            Compare("shatter",start);
            Compare("fireball",start);
            Compare("iceStorm",start);
            Compare("thunderwave",slot);
            Compare("lightningBolt",slot);
            snapshot=BlastCells("fireball",start);
            check(snapshot.Contains(slot) && !snapshot.Contains(behind),"Fireball reaches the wall but stops behind it");
        }finally{wall.Destroy();}
        check(!snapshot.Contains(behind) && BlastCells("fireball",start).Contains(behind),
            "Cover is fixed within one blast and reevaluated on the next");
    }
}
