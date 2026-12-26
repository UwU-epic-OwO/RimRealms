using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeControlGeometry(Action<bool,string> check){
        var capacities=Caster.health.capacities;
        float hearing=capacities.GetLevel(PawnCapacityDefOf.Hearing);
        check(!HasClassLevels && hearing>0,"Classless control recipient with normal hearing");
        RenewDeafness(PowerTick+12);
        CompTickInterval(1);
        check(Deafened && capacities.GetLevel(PawnCapacityDefOf.Hearing)==0,"Classless recipient keeps active deafness");
        deafUntil=PowerTick==0?-1:PowerTick;
        CompTickInterval(1);
        check(deafUntil==0 && capacities.GetLevel(PawnCapacityDefOf.Hearing)==hearing &&
            ControlFactor("MeleeDodgeChance")==1,"Classless tick restores hearing and dodge at expiry");

        var map=Caster.Map;
        var start=Caster.Position;
        foreach(var id in new[]{"fear","colorSpray","slow","antipathy","sleep","entangle","hypnoticPattern","confusion","synapticStatic","forcecage"}){
            bool cone=id=="fear" || id=="colorSpray";
            foreach(var d in new[]{IntVec3.East,IntVec3.South,new IntVec3(-3,0,2)}){
                var aim=start+d;
                var origin=cone?start:aim;
                float radius=cone?ControlRange(id):ControlRadius(id);
                var expected=GenRadial.RadialCellsAround(origin,radius,!cone).Where(c=>{
                    var v=c-origin;
                    if(cone && (c==origin || d.x*v.x+d.z*v.z<Math.Abs(d.x*v.z-d.z*v.x)))return false;
                    return c.InBounds(map) && !c.Fogged(map) && (origin==c || GenSight.LineOfSight(origin,c,map,true));
                });
                var cells=ControlCells(id,aim,map);
                check(cells.SequenceEqual(expected) && (cone || cells.All(c=>SpellGeometry.Contains(map,origin,c,radius))),
                    "Control preview and impact "+id+" "+d);
            }
        }
    }
}
