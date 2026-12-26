using RimWorld;
using System;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeStrikeGeometry(Action<bool,string> check){
        var origin=Caster.Position;
        var map=Caster.Map;
        var aims=new[]{new IntVec3(4,0,0),new IntVec3(0,0,-4),new IntVec3(-3,0,3),new IntVec3(3,0,-2)};
        bool Visible(IntVec3 from,IntVec3 c)=>c.InBounds(map) && !c.Fogged(map) &&
            (c==from || GenSight.LineOfSight(from,c,map,true));

        // Preserve both order (terrain rolls) and membership (affected pawns).
        foreach(var id in new[]{"burningHands","coneCold","prismSpray","gustWind","dragonBreath"}){
            foreach(var d in aims){
                var old=GenRadial.RadialCellsAround(origin,StrikeRange(id),false).Where(c=>{
                    var off=c-origin;
                    return c!=origin && Visible(origin,c) &&
                        d.x*off.x+d.z*off.z>=Math.Abs(d.x*off.z-d.z*off.x);
                });
                check(old.SequenceEqual(StrikeEffectCells(id,origin+d)),"Strike cone parity "+id+" "+d);
            }
        }
        foreach(var d in aims){
            var old=GenSight.PointsOnLineOfSight(origin,origin+d).Append(origin+d)
                .Where(c=>c!=origin && c.InBounds(map)).Distinct();
            check(old.SequenceEqual(StrikeEffectCells("sunbeam",origin+d)),"Sunbeam parity "+d);
        }
        // The same aim persists between pulses. If a door closes or the caster
        // retreats, clip this pulse without losing the original destination.
        var beamAim=origin+IntVec3.East*6;
        var door=GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel),origin+IntVec3.East*3,map);
        var stopped=StrikeEffectCells("sunbeam",beamAim);
        door.Destroy();
        var reopened=StrikeEffectCells("sunbeam",beamAim);
        check(stopped.Count==3 && stopped.Last()==origin+IntVec3.East*3 && reopened.Count==6 && reopened.Last()==beamAim,
            "Sunbeam stops at the first obstruction, then resumes after it clears");
        var shortened=SpellGeometry.Beam(map,origin,beamAim,3);
        check(shortened.SequenceEqual(reopened.Take(3)) && StrikeEffectCells("sunbeam",origin).Count==0 &&
            StrikeEffectCells("sunbeam",origin+IntVec3.East*24).All(c=>origin.InHorDistOf(c,18)),
            "A displaced Sunbeam caster retains the range limit and cannot shoot through itself");
        var center=origin+new IntVec3(1,0,0);
        foreach(var (id,rule) in StrikeData.Info){
            if(rule.radius<=0 || id=="meteorSwarm")continue;
            var cells=StrikeEffectCells(id,center);
            var old=GenRadial.RadialCellsAround(center,rule.radius,true).Where(c=>Visible(center,c));
            var oldVictims=GenRadial.RadialCellsAround(center,rule.radius+1,true)
                .Where(c=>c.InHorDistOf(center,rule.radius) && Visible(center,c));
            check(cells.SequenceEqual(old) && cells.ToHashSet().SetEquals(oldVictims),"Strike explosion and victim parity "+id);
            if(StrikeAreaPoint(id) && AreaRule.For(id)==null)
                check(new SpellBursts(map).DiscTest(id,center,rule.radius,cells),
                    "Resolved strike burst reaches the edge without a pawn "+id);
        }
        check(StrikeEffectCells("fireStorm",center).SequenceEqual(AreaRule.FireStorm.Resolve(map,center).Cells),
            "Fire Storm preview matches impact");
        check(StrikeEffectCells("frostRay",center).SequenceEqual(new[]{center}),"Single target stays one cell");
        var breath=StrikeEffectCells("dragonBreath",origin+new IntVec3(1,0,0));
        check(!StrikeGroundCast("dragonBreath") && StrikeConeOrLine("dragonBreath") &&
            breath.Contains(origin+new IntVec3(6,0,0)) && breath.Contains(origin+new IntVec3(3,0,3)) &&
            !breath.Contains(origin+new IntVec3(7,0,0)) && !breath.Contains(origin+new IntVec3(2,0,3)),
            "Dragon's Breath grants a pawn action and previews a six-cell cone on exhale");

        // Reuse only the backing storage. A nested preview and a real cast
        // must never mutate a list currently being drawn.
        var released=BlastCells("fireball",origin);
        var snapshot=released.ToArray();
        System.Collections.Generic.List<IntVec3> first;
        using(var preview=SpellGeometry.Preview()){
            first=preview.Cells;
            var burst=BlastCells("fireball",origin,first);
            using(var nested=SpellGeometry.Preview()){
                var line=StrikeEffectCells("sunbeam",center,nested.Cells);
                check(ReferenceEquals(burst,first) && !ReferenceEquals(first,line) &&
                    !ReferenceEquals(first,released) && line.SequenceEqual(new[]{center}) &&
                    burst.SequenceEqual(snapshot),"Nested previews isolate draw and release lists");
            }
        }
        using(var preview=SpellGeometry.Preview()){
            check(ReferenceEquals(preview.Cells,first) && first.Count==0,"Preview recycles empty storage");
            var cone=StrikeEffectCells("dragonBreath",center,first);
            check(ReferenceEquals(cone,first) && cone.SequenceEqual(breath),"Reused preview recomputes cone");
            var line=BlastCells("lightningBolt",center,first);
            check(ReferenceEquals(line,first) && line.SequenceEqual(new[]{center}) &&
                released.SequenceEqual(snapshot),"Switching to a beam clears cone and preserves released cells");
        }
    }
}
