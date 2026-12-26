using System;
using System.Collections.Generic;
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
        var art=new List<IntVec3>();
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
                new FieldFrame(id,center,radius,PowerTick+100,PowerTick+120,0).Collect(map,art);
                check(art.SequenceEqual(previous) && (!rim || !art.Contains(center)) &&
                    DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(FieldCue(id)).sound)!=null,
                    "Zone art, rim safety and sound "+layout+" "+id);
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
                if(id!="fog"){
                    new FieldFrame(id,center,radius,PowerTick+100,PowerTick+60,0).Collect(map,art);
                    check(art.SequenceEqual(visible) &&
                        DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(FieldCue(id)).sound)!=null,
                        "Lingering field art and sound "+layout+" "+id);
                }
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
        var old=(zoneId,zoneCenter,zoneMap,zoneEnd,zoneNext,focusField,greaseField);
        try{
            var registry=new SpellBursts(map);
            zoneId="delayedFireball";zoneCenter=center;zoneMap=map.uniqueID;
            zoneEnd=PowerTick+360;zoneNext=PowerTick;
            registry.TrackField(this);
            registry.TrackField(this);
            check(ReadField(map,null,out var bead) && bead.End==PowerTick+360 && registry.FieldCount()==1,
                "Delayed Blast registers once with the actual detonation deadline");
            zoneId=null;
            check(registry.FieldCount()==0,"Dropped concentration immediately disarms the visual");
            focusField=cloud;
            cloud.end=PowerTick+240;
            greaseField=new SpellField{id="grease",center=center,end=PowerTick+70};
            registry.TrackField(this,cloud);
            registry.TrackField(this,greaseField);
            cloud.center=behind;
            check(registry.FieldCount()==2 && ReadField(map,cloud,out var moved) && moved.Center==behind,
                "Grease coexists with a drifting field and its centre follows live state");
            focusField=null;
            check(registry.FieldCount()==1 && !ReadField(map,cloud,out _),"A replaced field cannot leave a stale trail");
            greaseField.end=PowerTick;
            check(registry.FieldCount()==0,"Expired fields leave the registry even off camera");
        }finally{(zoneId,zoneCenter,zoneMap,zoneEnd,zoneNext,focusField,greaseField)=old;}
    }
}

public sealed partial class SpellBursts
{
    internal int FieldCount(){
        DrawFields(false);
        return fields.Count;
    }
}
