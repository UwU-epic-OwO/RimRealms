using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal static (string id,string name,int rank,int icon,string school,string detail)[] WayPages=>new (string,string,int,int,string,string)[]{
        ("astralScout","Astral Projection",9,700,"Necromancy","Send your spirit to a known point on this map. For 60 seconds it pierces illusions and invisibility within 24 cells, even through walls. Your body remains behind. Each pulse marks the nearest hostile creature."),
        ("refugePlane","Demiplane",8,701,"Conjuration","Choose a nearby point. You and up to eight drafted or downed allies within 4 cells of you withdraw into a pocket of space for 12 seconds. You cannot act or take damage there. Existing wounds still bleed."),
        ("greatGate","Gate",9,702,"Conjuration","Call one drafted or downed ally from anywhere on this map. The gate sets them down beside you, even through walls. If your ally leaves the chosen cell during casting, the gate closes without charge."),
        ("planarShift","Plane Shift",7,703,"Conjuration","Step outside the world and return on clear ground anywhere on this map. Up to eight drafted or downed allies within 4 cells travel with you. The wounded come first."),
        ("treeStride","Tree Stride",5,650,"Conjuration","Stand beside a tree and choose a clear space beside another tree up to 48 cells away. You step through the wood and emerge there, even beyond walls."),
        ("viaPlants","Transport via Plants",6,651,"Conjuration","Stand beside a tree and choose a clear space beside another tree on this map. You bring up to 8 nearby drafted or downed allies within 4 cells. The wounded come first."),
        ("recallWord","Word of Recall",6,652,"Conjuration","Choose a clear cell within 3 cells of a friendly, non-prisoner bed anywhere on this map. You and up to 5 drafted or downed allies within 4 cells return there. Downed allies come first."),
        ("passwall","Passwall",5,653,"Transmutation","Choose clear ground beyond a wall or rock face in a straight cardinal line, up to 6 cells away. You step through a momentary passage. The wall closes intact behind you."),
        ("telekinesis","Telekinesis",5,654,"Transmutation","Pull a visible drafted or downed ally to safety beside you. Alternatively, draw one loose stack weighing up to 450 kg to your feet. Reserved, forbidden and burning items cannot move."),
        ("instantSummons","Instant Summons",6,655,"Conjuration","Summon one loose stack weighing up to 10 kg from anywhere on this map. Choose its cell, even through walls. Reserved, forbidden and burning items cannot move."),
        ("ropeTrick","Rope Trick",2,656,"Transmutation","Step into a hidden refuge on a clear cell within sight up to 4 cells away. Enemies lose aim and cannot easily target you for up to 30 seconds. Moving, attacking or casting ends the concealment. Area damage can still reach you.")
    };
    internal static string WayClasses(string id)=>id switch{
        "astralScout"=>"Cleric Warlock Wizard","refugePlane"=>"Warlock Wizard",
        "greatGate"=>"Cleric Sorcerer Wizard","planarShift"=>"Cleric Druid Sorcerer Warlock Wizard",
        "treeStride"=>"Druid Ranger","viaPlants"=>"Druid","recallWord"=>"Cleric",
        "instantSummons" or "ropeTrick" or "passwall"=>"Wizard","telekinesis"=>"Sorcerer Wizard",_=>""
    };
    internal static bool WaySpell(string id)=>WayClasses(id).Length>0;
    static int WayRange(string id)=>id switch{
        "treeStride"=>48,"refugePlane"=>4,"astralScout" or "planarShift" or "greatGate"=>600,"viaPlants" or "instantSummons" or "recallWord"=>600,"passwall"=>6,"ropeTrick"=>4,_=>24
    };

    int ropeEnd,ropeAttack,ropeMap;
    IntVec3 ropeCell;
    int astralEnd,astralMap,astralNext;
    IntVec3 astralCell;
    void ExposeWays(){
        Scribe_Values.Look(ref astralEnd,"rrAstralEnd");
        Scribe_Values.Look(ref astralMap,"rrAstralMap");
        Scribe_Values.Look(ref astralCell,"rrAstralCell");
        Scribe_Values.Look(ref ropeEnd,"rrRopeEnd");
        Scribe_Values.Look(ref ropeAttack,"rrRopeAttack");
        Scribe_Values.Look(ref ropeMap,"rrRopeMap");
        Scribe_Values.Look(ref ropeCell,"rrRopeCell");
    }
    internal bool InRopeTrick=>ropeEnd>PowerTick && Caster.Spawned && Caster.Map.uniqueID==ropeMap &&
        Caster.Position==ropeCell && !CastingSpell && Caster.LastAttackTargetTick<=ropeAttack && Ready;
    void TickWays(){
        if(ropeEnd>0 && !InRopeTrick)ropeEnd=0;
        if(astralEnd<=PowerTick || PowerTick<astralNext || !Caster.Spawned || Caster.Map.uniqueID!=astralMap)return;
        astralNext=PowerTick+180;
        RevealHidden(false,astralCell);
        var enemy=Caster.Map.mapPawns.AllPawnsSpawned.Where(p=>p.HostileTo(Caster) && !p.Downed &&
            !p.Position.Fogged(Caster.Map) && p.Position.InHorDistOf(astralCell,24))
            .OrderBy(p=>p.Position.DistanceToSquared(astralCell)).FirstOrDefault();
        if(enemy!=null){
            if(SpellBursts.VisibleTraveller(enemy))
                Caster.Map.GetComponent<SpellBursts>().Reveal("astralScout",enemy.DrawPos,found:true);
            MoteMaker.ThrowText(enemy.DrawPos,Caster.Map,DisplayText.Get("Astral sight"));
        }
    }

    bool TreeBeside(IntVec3 cell){
        var map=Caster.Map;
        return GenRadial.RadialCellsAround(cell,1.5f,true).Any(c=>c.InBounds(map) && !c.Fogged(map) &&
            (cell==c || GenSight.LineOfSight(cell,c,map,true)) &&
            c.GetThingList(map).Any(t=>t is Plant p && p.def.plant.IsTree && !p.Blighted && !p.IsBurning()));
    }
    bool SanctuaryAt(IntVec3 cell){
        var map=Caster.Map;
        return GenRadial.RadialCellsAround(cell,3,true).Any(c=>c.InBounds(map) && !c.Fogged(map) &&
            (cell==c || GenSight.LineOfSight(cell,c,map,true)) &&
            c.GetThingList(map).Any(t=>t is Building_Bed bed && bed.Faction==Caster.Faction && !bed.ForPrisoners && !bed.IsBurning()));
    }
    internal static bool PasswallBarrier(Building b)=>b!=null && (b.def.building?.isNaturalRock==true || b.def.defName=="Wall");
    bool Passage(IntVec3 cell){
        var map=Caster.Map;
        var delta=cell-Caster.Position;
        if(delta.x!=0 && delta.z!=0)return false;
        var step=new IntVec3(Math.Sign(delta.x),0,Math.Sign(delta.z));
        bool wall=false;
        for(var c=Caster.Position+step;c!=cell;c+=step){
            if(PasswallBarrier(c.GetEdifice(map)))wall=true;
            else if(!c.Walkable(map))return false;
        }
        return wall;
    }
    Thing WayParcel(string id,IntVec3 cell){
        var map=Caster.Map;
        float limit=id=="instantSummons"?10:450;
        return cell.GetThingList(map).FirstOrDefault(t=>t.def.category==ThingCategory.Item && t.def.EverHaulable &&
            t is not Corpse && !t.IsForbidden(Caster) && !t.IsForbidden(Faction.OfPlayer) && !t.IsBurning() &&
            !map.reservationManager.IsReserved(t) && t.GetStatValue(StatDefOf.Mass)*t.stackCount<=limit && HandLanding(t).IsValid);
    }
    Pawn[] WayGroup(string id)=>Caster.Map.mapPawns.AllPawnsSpawned.Where(p=>Traveller(p) &&
        p.GetComp<OriginComp>()?.CastingSpell!=true).OrderByDescending(p=>p.Downed)
        .ThenBy(p=>p.Position.DistanceToSquared(Caster.Position)).ThenBy(p=>p.thingIDNumber)
        .Take(id=="recallWord"?5:8).ToArray();
    bool WayAim(string id,IntVec3 cell){
        if(!Caster.Spawned || !WaySpell(id))return false;
        var map=Caster.Map;
        var from=Caster.Position;
        if(!cell.InBounds(map) || cell==from || cell.Fogged(map) || !from.InHorDistOf(cell,WayRange(id)))return false;
        if(id=="astralScout")return true;
        if(id=="refugePlane")return GenSight.LineOfSight(from,cell,map,true);
        if(id=="greatGate"){
            var p=cell.GetFirstPawn(map);
            return Friendly(p) && (p.Drafted || p.Downed) && p.GetComp<OriginComp>()?.CastingSpell!=true &&
                Arrivals(from,1.5f,false).Any();
        }
        if(id is "instantSummons" or "telekinesis"){
            if(id=="telekinesis"){
                if(!GenSight.LineOfSight(from,cell,map,true))return false;
                var ally=cell.GetFirstPawn(map);
                if(ally!=null)return Friendly(ally) && (ally.Drafted || ally.Downed) &&
                    ally.GetComp<OriginComp>()?.CastingSpell!=true && Arrivals(from,1.5f,false).Any();
            }
            return WayParcel(id,cell)!=null;
        }
        if(!cell.Standable(map) || cell.GetFirstPawn(map)!=null || cell.ContainsStaticFire(map))return false;
        if(id=="passwall")return Passage(cell);
        if(id=="ropeTrick")return GenSight.LineOfSight(from,cell,map,true);
        if(id=="recallWord"){
            if(!SanctuaryAt(cell))return false;
        }else if(id!="planarShift" && (!TreeBeside(from) || !TreeBeside(cell)))return false;
        if(id=="treeStride")return true;
        var group=WayGroup(id);
        return group.Length==0 || PartyLandings(group,cell)!=null;
    }
    void CastWay(string id,IntVec3 cell,int rank){
        if(!WayAim(id,cell))return;
        var map=Caster.Map;
        if(id=="astralScout"){
            astralCell=cell;astralMap=map.uniqueID;astralEnd=PowerTick+3600;astralNext=0;
            CameraJumper.TryJump(new GlobalTargetInfo(cell,map));
            map.GetComponent<SpellBursts>().Reveal(id,cell.ToVector3Shifted(),24);
            TickWays();
            return;
        }
        if(id=="refugePlane"){
            foreach(var p in WayGroup(id).Append(Caster)){
                if(p.GetComp<OriginComp>() is not OriginComp target || p.stances?.stunner==null)continue;
                bool visible=SpellBursts.VisibleTraveller(p);
                p.stances.stunner.StunFor(720,Caster,false,false);
                target.phaseEnd=Math.Max(target.phaseEnd,PowerTick+720);
                target.CancelEnemyAim();
                if(visible)SpellBursts.PhaseOut(map,p.Position,p==Caster);
            }
            return;
        }
        if(id=="greatGate"){
            TravelBySpell(id,cell.GetFirstPawn(map),Arrivals(Caster.Position,1.5f,false).First());
            return;
        }
        if(id is "instantSummons" or "telekinesis"){
            if(id=="telekinesis" && cell.GetFirstPawn(map) is Pawn ally){
                TravelBySpell(id,ally,Arrivals(Caster.Position,1.5f,false).First());
                return;
            }
            var item=WayParcel(id,cell);
            var landing=HandLanding(item);
            item.DeSpawn();
            if(!GenPlace.TryPlaceThing(item,landing,map,ThingPlaceMode.Direct)){
                GenSpawn.Spawn(item,cell,map);
                return;
            }
            SpellBursts.Cross(map,cell,landing,id,true);
            return;
        }
        if(id is "viaPlants" or "recallWord" or "planarShift"){
            var group=WayGroup(id);
            if(group.Length>0){
                var landings=PartyLandings(group,cell);
                if(landings==null)return;
                for(int i=0;i<group.Length;i++)TravelBySpell(id,group[i],landings[i],audible:false);
            }
        }
        TravelBySpell(id,Caster,cell);
        if(id=="ropeTrick"){
            ropeEnd=PowerTick+1800;
            ropeCell=cell;
            ropeMap=map.uniqueID;
            ropeAttack=Caster.LastAttackTargetTick;
            CancelEnemyAim();
        }
    }
}
