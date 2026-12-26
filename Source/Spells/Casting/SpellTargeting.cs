using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // These spells make an attack or burst and can be aimed at a world cell.
    static bool StrikeProjectile(string id)=>id is
        "starryWisp" or "thornWhip" or "iceKnife" or "chainLightning" or "eldritch" or "frostRay" or "acidSplash" or "poisonSpray" or "produceFlame" or
        "magicMissile" or "chromaticOrb" or "acidArrow" or "sorcerousBurst" or "sicknessRay";
    static bool StrikeAreaPoint(string id)=>id is
        "divineWord" or "eruptEarth" or "tidalWave" or "vitriolicSphere" or "circleDeath" or "freezingSphere" or
        "moonbeam" or "callLightning" or "fireStorm" or "tsunami" or "meteorSwarm" or "weird" or "stormVengeance";
    // Dragon's Breath grants a pawn an action. Only the later exhale aims its cone.
    static bool StrikeConeOrLine(string id)=>StrikeCone(id) || id=="sunbeam";
    static bool StrikeDirectional(string id)=>id!="dragonBreath" && StrikeConeOrLine(id);
    static bool StrikeGroundCast(string id)=>StrikeProjectile(id) || StrikeAreaPoint(id) || StrikeDirectional(id);
    static bool ProjectileAttack(string id)=>id is "bolt" or "ray" || StrikeProjectile(id);
    static bool AreaGroundSpell(string id)=>Blast(id) || ZoneSpell(id) ||
        id is "fog" or "grease" or "web" or "daggers" or "tentacles" or "cloudkill";

    // Point spells must use the tile under the cursor, even beside a pawn or over
    // the edge of a multi-cell building. Only projectiles need object selection.
    internal static TargetingParameters PointTargets()=>new(){
        canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false
    };

    internal static TargetingParameters CellTargets()=>new(){
        canTargetLocations=true,canTargetSelf=true,canTargetPawns=true,canTargetAnimals=true,
        canTargetHumans=true,canTargetMechs=true,canTargetSubhumans=true,canTargetEntities=true,
        canTargetBuildings=true,canTargetItems=true,canTargetPlants=true,canTargetFires=true,canTargetCorpses=true,
        mapObjectTargetsMustBeAutoAttackable=false
    };

    // Use the same sight and range test at hover, start and release.
    // Doors, teleportation and scripted destinations have separate rules.
    bool VisibleAim(IntVec3 cell,float range,bool allowSelf){
        if(!Caster.Spawned)return false;
        var start=Caster.Position;
        return (allowSelf || start!=cell) && SpellGeometry.Contains(Caster.Map,start,cell,range);
    }

    bool ValidAttackObject(string id,Thing target)=>target!=null && target!=Caster &&
        target.Spawned && target.Map==Caster.Map && target is not (Pawn or Fire or Corpse) &&
        target.def.category is ThingCategory.Building or ThingCategory.Plant or ThingCategory.Item &&
        VisibleAim(target.Position,ManualRange(id),true);

    bool StrikePointValid(string id,IntVec3 cell)=>StrikeGroundCast(id) &&
        VisibleAim(cell,ManualRange(id),StrikeAreaPoint(id)) && (id!="callLightning" || !cell.Roofed(Caster.Map));

    bool ValidAttackCell(string id,IntVec3 cell)=>StrikeGroundCast(id)
        ? StrikePointValid(id,cell) : VisibleAim(cell,ManualRange(id),false);

    void AimAttackSpell(string id,int rank){
        var targets=ProjectileAttack(id)?CellTargets():PointTargets();
        targets.validator=t=>{
            if(!Caster.Spawned || !t.IsValid || t.Map!=Caster.Map)return false;
            if(ProjectileAttack(id) && t.Thing is Pawn p)return ManualTarget(id,p);
            return ValidAttackCell(id,t.Cell);
        };
        TargetSpell(id,targets,t=>{
            bool projectile=ProjectileAttack(id);
            Pawn pawn=projectile ? t.Thing as Pawn : null;
            if(pawn!=null){OrderCast(id,rank,pawn);return;}
            Thing thing=projectile && t.Thing!=null && ValidAttackObject(id,t.Thing)?t.Thing:null;
            if(!BeginSpell(id,rank,aimCell:t.Cell,objectTarget:thing))RejectSpell(id,rank);
        },preview:t=>{
            if(!t.IsValid || !Caster.Spawned)return;
            if(StrikeGroundCast(id))PreviewStrikePoint(id,t.Cell);
        });
    }

    // The aim cell is both the centre of point areas and the direction of cones/beams.
    List<IntVec3> StrikeEffectCells(string id,IntVec3 center,List<IntVec3> buffer=null){
        var map=Caster.Map;
        var rule=StrikeData.Info[id];
        if(id=="meteorSwarm")return MeteorPattern.Footprint(map,center,buffer);
        if(StrikeCone(id))return SpellGeometry.Cone(map,Caster.Position,center,rule.range,buffer);
        if(id=="sunbeam")return SpellGeometry.Beam(map,Caster.Position,center,ManualRange(id),buffer);
        if(rule.radius>0)return SpellGeometry.Disc(map,center,rule.radius,buffer:buffer);
        buffer?.Clear();
        var cells=buffer??new List<IntVec3>(1);
        if(center.InBounds(map))cells.Add(center);
        return cells;
    }

    void PreviewStrike(string id,Pawn target){
        if(id=="dragonBreath" || !Caster.Spawned || target?.Spawned!=true || target.Map!=Caster.Map || Find.CurrentMap!=Caster.Map)return;
        DrawStrikePreview(id,target.Position);
    }

    void PreviewStrikePoint(string id,IntVec3 cell){
        if(!Caster.Spawned || Find.CurrentMap!=Caster.Map)return;
        if(id=="dragonBreath" ? !CanExhaleAt(cell) : !StrikePointValid(id,cell))return;
        if(StrikeData.Info[id].radius>0 || StrikeConeOrLine(id))DrawStrikePreview(id,cell);
    }

    void DrawStrikePreview(string id,IntVec3 center){
        using var preview=SpellGeometry.Preview();
        var cells=StrikeEffectCells(id,center,preview.Cells);
        if(cells.Count==0)return;
        bool danger=HazardousStrike(id) && PreviewRisk(cells,Pages[DivineIndex(id)].school=="Evocation");
        GenDraw.DrawFieldEdges(cells,danger?Color.red:Color.yellow);
    }

    // Check everyone in the tile, including downed allies under a standing pawn.
    bool PreviewRisk(List<IntVec3> cells,bool sculpt=false){
        var map=Caster.Map;
        foreach(var cell in cells)
            foreach(var thing in cell.GetThingList(map))
                if(thing is Pawn p && !p.HostileTo(Caster) && !(sculpt && Sculpted(p)))return true;
        return false;
    }
}
