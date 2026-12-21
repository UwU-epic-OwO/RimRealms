using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed class CloneVessel : Building
{
    internal Pawn subject;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_References.Look(ref subject,"rrSubject",true);
    }
    public override string LabelNoCount=>subject==null?base.LabelNoCount:base.LabelNoCount+" · "+subject.LabelShort;
    internal static IntVec3 Site(Pawn caster){
        var map=caster.Map;
        if(map==null)return IntVec3.Invalid;
        // Prefer clear space outside the casting pair. Keep a nearby fallback for cramped rooms.
        var fallback=IntVec3.Invalid;
        foreach(var c in GenRadial.RadialCellsAround(caster.Position,4,false)){
            if(!c.InBounds(map) || !GenSight.LineOfSight(caster.Position,c,map))continue;
            bool clear=true;
            foreach(var tile in GenAdj.OccupiedRect(c,Rot4.North,new IntVec2(1,2))){
                if(!tile.InBounds(map) || tile.Fogged(map) || !tile.Standable(map) ||
                    !tile.GetTerrain(map).affordances.Contains(TerrainAffordanceDefOf.Light) ||
                    tile.GetThingList(map).Exists(t=>t is Building or Pawn or Blueprint or Frame or Plant or Fire ||
                        t.def.category==ThingCategory.Item)){clear=false;break;}
            }
            if(!clear)continue;
            if(!c.InHorDistOf(caster.Position,2))return c;
            if(!fallback.IsValid)fallback=c;
        }
        return fallback;
    }
    protected override void DrawAt(Vector3 drawLoc,bool flip=false){
        base.DrawAt(drawLoc,flip);
        if(!Spawned || Position.Fogged(Map) || subject==null || subject.Dead ||
            subject.GetComp<OriginComp>()?.LinkedTo(this)!=true)return;
        drawLoc.y=AltitudeLayer.BuildingOnTop.AltitudeFor();
        OriginComp.Stamp(drawLoc,OriginComp.StatusInk.Shield,1.02f,1.85f);
        SpellPortrait.Draw(subject,drawLoc.WithYOffset(.01f),Rot4.South,SpellPortrait.Echo,.84f);
    }
}
