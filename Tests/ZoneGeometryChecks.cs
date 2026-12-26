using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeZoneGeometry(Action<bool,string> check){
        var map=Caster.Map;
        var center=Caster.Position;
        var wallCell=center+IntVec3.East*2;
        var behind=center+IntVec3.East*3;
        // Keep this reference independent of the shared collector and its adapters.
        bool Sight(IntVec3 c)=>c==center || GenSight.LineOfSight(center,c,map,true);
        bool Exposed(IntVec3 c)=>c.InBounds(map) && !c.Fogged(map) && Sight(c);
        bool Field(IntVec3 c)=>c.InBounds(map) && c.Walkable(map) && Sight(c);
        void Compare(string layout){
            foreach(var pair in ZoneData.Rules){
                var id=pair.Key;
                if(id=="prismWall")continue; // physical panels have separate coverage
                float radius=pair.Value.radius;
                bool rim=id is "wallFire" or "wallThorns";
                var previous=GenRadial.RadialCellsAround(center,radius,true)
                    .Where(c=>(!rim || !center.InHorDistOf(c,radius-1)) && Exposed(c));
                check(ZoneCells(id,map,center).SequenceEqual(previous),"Zone order and footprint "+layout+" "+id);
            }
            foreach(var (id,radius) in new[]{("fog",3.5f),("grease",2.5f),("web",3.5f),("tentacles",3.5f),
                ("daggers",1.5f),("cloudkill",4.5f)}){
                var previous=GenRadial.RadialCellsAround(center,radius,true).Where(Field).ToArray();
                var visible=SpellGeometry.Disc(map,center,radius,policy:CellPolicy.VisibleField);
                check(GroundSpell(id) && FieldRadius(id)==radius &&
                    SpellGeometry.Disc(map,center,radius,policy:CellPolicy.Field).SequenceEqual(previous) &&
                    visible.SequenceEqual(previous.Where(c=>!c.Fogged(map))) &&
                    GenRadial.RadialCellsAround(center,radius+1,true).All(c=>
                        SpellGeometry.Contains(map,center,c,radius,CellPolicy.Field)==(c.InHorDistOf(center,radius) && Field(c))),
                    "Conjured field preview, terrain and pawn membership "+layout+" "+id);
            }
        }
        Compare("open");
        var cloud=new SpellField{id="cloudkill",center=center+IntVec3.East,nextHit=int.MaxValue,nextVisual=int.MaxValue};
        var wall=GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel),wallCell,map);
        try{
            Compare("blocked");
            var quake=ZoneCells("earthquake",map,center);
            check(quake.Contains(wallCell) && !quake.Contains(behind) && !FieldReaches(center,wallCell,map),
                "An earthquake can hit a wall while a field stops before it");
            Pulse(cloud);
            check(cloud.center==center+IntVec3.East && cloud.nextMove==PowerTick+120,"Cover stops cloud drift");
        }finally{wall.Destroy();}
        cloud.nextMove=PowerTick;
        Pulse(cloud);
        check(cloud.center==wallCell && ZoneCells("earthquake",map,center).Contains(behind),
            "The next pulse and drift see newly open ground");
    }
}
