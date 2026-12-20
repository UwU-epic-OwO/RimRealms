using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeWays(Action<bool,string> check){
        foreach(var page in WayPages){
            int i=DivineIndex(page.id);
            check(i>=0 && WaySpell(page.id) && GroundSpell(page.id) && GroundRange(page.id)==WayRange(page.id) &&
                WayClasses(page.id).Split(' ').All(c=>SpellLists.Required(Enum.Parse<PathClass>(c),"",i)>0),
                "Travel spell · "+page.name);
        }
        var map=Caster.Map;
        var original=Caster.Position;
        var start=original;
        var old=(ropeEnd,ropeMap,ropeCell,ropeAttack);
        Thing cargo=null;
        try{
            check(!WayAim("passwall",start) && !WayAim("treeStride",IntVec3.Invalid),"Travel rejects invalid destinations");
            var to=GenRadial.RadialCellsAround(start,4,false).First(c=>WayAim("ropeTrick",c));
            CastWay("ropeTrick",to,2);
            check(Caster.Position==to && InRopeTrick,"Rope Trick conceals after arrival");
            Transport(Caster,start);
            TickWays();
            check(!InRopeTrick && ropeEnd==0,"Movement ends Rope Trick");
            check(WayAim("astralScout",to) && WayAim("refugePlane",to) && !WayAim("greatGate",to),"Astral and refuge targeting require no passenger, Gate requires one");
            check(WayAim("planarShift",to),"Plane Shift needs no trees or sanctuary");
            if(WayGroup("planarShift").Length==0){
                CastWay("planarShift",to,7);
                check(Caster.Position==to,"Plane Shift lands on the chosen ground");
                Transport(Caster,start);
            }
            // Other probes drop original equipment. Reserve a clear landing for this cargo test.
            if(!GenRadial.RadialCellsAround(start,1.5f,true).Any(c=>c.InBounds(map) && c.Standable(map) &&
                c.GetEdifice(map)==null && !c.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item))){
                start=Arrivals(start,9,false).First(c=>!c.GetThingList(map).Any());
                Transport(Caster,start);
            }
            var itemCell=Arrivals(start,9,false).First(c=>!c.InHorDistOf(start,3) && !c.GetThingList(map).Any());
            cargo=ThingMaker.MakeThing(ThingDefOf.Steel);
            cargo.stackCount=50;
            GenSpawn.Spawn(cargo,itemCell,map);
            cargo.SetForbidden(false,false);
            check(!WayAim("instantSummons",itemCell) && WayAim("telekinesis",itemCell),"Telekinesis carries heavier cargo · landing "+HandLanding(cargo)+" · mass "+cargo.GetStatValue(StatDefOf.Mass)*cargo.stackCount+" · forbidden "+cargo.IsForbidden(Caster));
            cargo.stackCount=1;
            check(WayAim("instantSummons",itemCell),"Instant Summons accepts a light stack");
            CastWay("instantSummons",itemCell,6);
            check(cargo.Spawned && cargo.Position.InHorDistOf(start,1.5f),"Instant Summons moves the same item");
        }finally{
            if(cargo?.Spawned==true)cargo.Destroy();
            if(Caster.Spawned && Caster.Position!=original)Transport(Caster,original);
            (ropeEnd,ropeMap,ropeCell,ropeAttack)=old;
        }
    }
}
