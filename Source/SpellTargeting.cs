using System;
using System.Collections.Generic;
using System.Linq;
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
    static bool StrikeDirectional(string id)=>StrikeCone(id) && id!="dragonBreath" || id=="sunbeam";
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

    bool ValidAttackObject(string id,Thing target)=>Caster.Spawned && target!=null && target!=Caster &&
        target.Spawned && target.Map==Caster.Map && !target.Position.Fogged(Caster.Map) &&
        target is not (Pawn or Fire or Corpse) &&
        target.def.category is ThingCategory.Building or ThingCategory.Plant or ThingCategory.Item &&
        Caster.Position.InHorDistOf(target.Position,ManualRange(id)) &&
        GenSight.LineOfSight(Caster.Position,target.Position,Caster.Map,true);

    bool StrikePointValid(string id,IntVec3 cell){
        if(!Caster.Spawned || !StrikeGroundCast(id))return false;
        var map=Caster.Map;
        if(!cell.InBounds(map) || cell.Fogged(map) || cell==Caster.Position && !StrikeAreaPoint(id) ||
            !Caster.Position.InHorDistOf(cell,ManualRange(id)))return false;
        if(id=="callLightning" && cell.Roofed(map))return false;
        return GenSight.LineOfSight(Caster.Position,cell,map,true);
    }

    bool ValidAttackCell(string id,IntVec3 cell){
        if(!Caster.Spawned || cell==Caster.Position && !StrikeAreaPoint(id))return false;
        return StrikeProjectile(id) ? StrikePointValid(id,cell) :
            cell.InBounds(Caster.Map) && !cell.Fogged(Caster.Map) &&
            Caster.Position.InHorDistOf(cell,ManualRange(id)) &&
            GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true);
    }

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
    List<IntVec3> StrikeEffectCells(string id,Pawn primary,IntVec3 center){
        var map=Caster.Map;
        var rule=StrikeData.Info[id];
        if(AreaRule.For(id) is { } area)return area.Resolve(map,center).Cells;
        if(StrikeCone(id)){
            var direction=center-Caster.Position;
            var cells=new List<IntVec3>();
            foreach(var c in GenRadial.RadialCellsAround(Caster.Position,rule.range,false)){
                if(c==Caster.Position || !AreaReaches(Caster.Position,c,map))continue;
                var offset=c-Caster.Position;
                if(direction.x*offset.x+direction.z*offset.z>=Math.Abs(direction.x*offset.z-direction.z*offset.x))cells.Add(c);
            }
            return cells;
        }
        if(id=="sunbeam")return BlastCells("lightningBolt",center);
        if(rule.radius>0)
            return GenRadial.RadialCellsAround(center,rule.radius,true).Where(c=>AreaReaches(center,c,map)).ToList();
        return center.InBounds(map)?new List<IntVec3>{center}:new List<IntVec3>();
    }

    void PreviewStrikePoint(string id,IntVec3 cell){
        if(Find.CurrentMap!=Caster.Map)return;
        if(id=="dragonBreath" ? !CanExhaleAt(cell) : !StrikePointValid(id,cell))return;
        var rule=StrikeData.Info[id];
        var aim=cell;
        if(rule.radius<=0 && !StrikeDirectional(id))return;
        var cells=StrikeEffectCells(id,null,aim);
        bool danger=HazardousStrike(id) && cells.Any(c=>c.GetFirstPawn(Caster.Map) is Pawn q &&
            !q.HostileTo(Caster) && !(Pages[DivineIndex(id)].school=="Evocation" && Sculpted(q)));
        if(cells.Count>0)GenDraw.DrawFieldEdges(cells,danger?Color.red:Color.yellow);
    }
}
