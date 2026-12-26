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
        check(ControlCue("slow",false,true)==BattleCue.Refraction &&
            ControlCue("slow",true,true)==BattleCue.Block &&
            ControlCue("slow",true,false)==BattleCue.Drag &&
            ControlCue("holdMonster",true,false)==BattleCue.Shackle &&
            ControlCue("bane",true,false)==BattleCue.Curse &&
            ControlCue("sequester",true,false)==BattleCue.Refraction,
            "Empty control, resisted cast, affected target and friendly sequester have appropriate cues");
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
                if(!cone && d==IntVec3.East)
                    check(new SpellBursts(map).ControlTest(id,aim,(int)radius,cells),
                        "Bounded control wave stays in visible footprint and reaches edge "+id);
            }
        }
    }
}

public sealed partial class SpellBursts
{
    internal bool DiscTest(string id,IntVec3 center,float radius,System.Collections.Generic.List<IntVec3> cells){
        var (mark,cue)=DiscStyle(id,id=="stormVengeance"?"shatter":id);
        if(cue==BattleCue.Strike || cells.Count==0)return false;
        if(id=="stormVengeance" && new[]{"shatter","acidArrow","shockGrasp","frostRay"}
            .Select(element=>DiscStyle(id,element).mark).Distinct().Count()!=4)return false;
        SeedDisc(mark,center,radius,cells,56,32,18,true);
        return parts.Count>0 && parts.Count<=56 && parts.All(p=>p.Type==mark && cells.Contains(p.Point.ToIntVec3())) &&
            parts.Any(p=>p.Point.ToIntVec3()==center) && parts.Any(p=>p.Point.ToIntVec3()==cells.Last());
    }

    internal bool ControlTest(string id,IntVec3 center,int radius,System.Collections.Generic.List<IntVec3> expected){
        SeedControlRipple(id,center,radius);
        return parts.Count<=40 && parts.All(p=>expected.Contains(p.Point.ToIntVec3())) &&
            (expected.Count<=1 || parts.Any(p=>p.Point.ToIntVec3()==expected.Last()));
    }
}
