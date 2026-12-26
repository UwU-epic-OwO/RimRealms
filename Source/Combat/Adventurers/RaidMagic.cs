using RimWorld;
using Verse;
using UnityEngine;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool raidSiege;
    int raidContact=-1,raidLastSeen=-1,nextStructureCheck;
    int lastRaidEscape=-1,nextRaidVeil;
    void ExposeRaidTactics(){
        Scribe_Values.Look(ref raidSiege,"rrSiegeCaster");
        Scribe_Values.Look(ref raidArmorPending,"rrArrivalArmor");
        Scribe_Values.Look(ref raidGunCell,"rrObservedGun",IntVec3.Invalid);
        Scribe_Values.Look(ref raidGunUntil,"rrObservedGunUntil");
        Scribe_Values.Look(ref raidRecoverUntil,"rrRecoverUntil");
        Scribe_Values.Look(ref nextRaidGuard,"rrGuardDecision");
        Scribe_Values.Look(ref preparedRaidCap,"rrPreparedRaidCap",-1);
        // The contact clock participates in release validation. Resetting it
        // during a warmup would silently cancel a legal ninth-rank cast.
        Scribe_Values.Look(ref raidContact,"rrRaidContact",-1);
        Scribe_Values.Look(ref raidLastSeen,"rrRaidLastSeen",-1);
        Scribe_Values.Look(ref lastRaidEscape,"rrLastRaidEscape",-1);
        Scribe_Values.Look(ref nextRaidVeil,"rrNextRaidVeil");
        Scribe_Values.Look(ref nextAdventurerDecision,"rrRaidDecision");
        Scribe_Values.Look(ref nextStructureCheck,"rrRaidStructureCheck");
    }
    // Give a newly arrived party time to establish contact. In particular a drop
    // pod landing in a room is not a licence to open with a ninth-level spell.
    bool RaidEscalated=>raidContact>=0 && PowerTick-raidContact>=180;
    void ContactRaid(){
        int now=PowerTick;
        if(raidLastSeen<0 || now-raidLastSeen>360 || now<raidLastSeen)raidContact=now;
        raidLastSeen=now;
    }
    static bool RaidSelf(string id)=>id is "greaterInvis" or "invisibility" or "ethereal" or "stopTime";
    bool RaidReady(string id){
        int i=SpellLists.Index(id);
        return i>=0 && EnemySpellAllowed(id) && Prepared(id) && AvailablePage(i) &&
            CastProblem(id,Pages[i].rank,automatic:true)==null;
    }
    // AdventurerFoe already establishes perception. Check the observer's
    // distance and sight line once, including for each occupant of an area.
    bool VisibleRaidFoe(Pawn p)=>p!=null && AdventurerFoe(p) && InRaidSight(p);
    bool InRaidSight(Pawn p)=>p!=Caster && p.Spawned && p.Map==Caster.Map &&
        p.Position!=Caster.Position && Caster.Position.InHorDistOf(p.Position,ManualRange("bolt")) &&
        !p.Position.Fogged(Caster.Map) && GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true);

    bool SafeRaidStep(IntVec3 cell){
        if(!cell.IsValid || !GroundTarget("misty",cell) || cell.GetEdifice(Caster.Map)!=null ||
            cell.GetThingList(Caster.Map).Exists(t=>t is Building_Trap))return false;
        foreach(var foe in Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            if(cell.InHorDistOf(foe.Position,4) && VisibleRaidFoe(foe))return false;
        return true;
    }
    bool EscapeMelee(Pawn threat){
        // After one retreat, stand and fight if pursued. A badly wounded or
        // aggressively configured caster may spend another slot to disengage.
        if(lastRaidEscape>=0 && PowerTick-lastRaidEscape<600 && EnemyTuning.Activity<2 &&
            Caster.health.summaryHealth.SummaryHealthPercent>=.5f)return false;
        if(!RaidReady("misty"))return false;
        var from=Caster.Position;
        var best=IntVec3.Invalid;
        int score=0;
        // A bounded fan of destinations. Misty Step still needs real sight,
        // which can pass through an embrasure, never through a solid wall.
        foreach(var dir in GenAdj.AdjacentCells){
            for(int distance=8;distance>=5;distance-=3){
                var step=from+dir*distance;
                int value=step.DistanceToSquared(threat.Position);
                if(value<=score || !SafeRaidStep(step))continue;
                best=step;score=value;
            }
        }
        return best.IsValid && BeginGround("misty",2,best,adventurer:true);
    }

    bool PartyHaste(){
        if(!FocusFree || !RaidReady("haste"))return false;
        Pawn best=null;
        int score=0;
        foreach(var ally in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(ally==Caster || ally.Downed || !ally.Position.InHorDistOf(Caster.Position,ManualRange("haste")) ||
                ally.GetComp<OriginComp>() is not {HostileAdventurer:true} partner ||
                partner.Build.ClassAt(1) is not (C.Barbarian or C.Fighter or C.Monk or C.Ranger or C.Paladin or C.Rogue))continue;
            int next=partner.Build.Level+(ally.mindState?.enemyTarget!=null?10:0);
            if(next<=score || !ValidBuffRecipient("haste",ally,false) || RaidReserved(ally,"haste"))continue;
            score=next;best=ally;
        }
        return best!=null && RaidCast("haste",best);
    }

    // Do not target a store room, bed, power grid or a lone bystander.
    // Evaluate the actual seven impact discs again when the cast releases.
    bool SafeMeteor(IntVec3 aim){
        var map=Caster.Map;
        if(!aim.IsValid || !StrikePointValid("meteorSwarm",aim) || aim.Roofed(map))return false;
        int threats=0;
        using var scratch=SpellGeometry.Preview();
        foreach(var cell in MeteorPattern.Footprint(map,aim,scratch.Cells)){
            if(cell.Roofed(map))return false;
            foreach(var thing in cell.GetThingList(map)){
                if(thing is Pawn p){
                    if(!VisibleRaidFoe(p))return false;
                    if(p.Drafted || p.IsColonyMech || FightingUs(p))threats++;
                }else if(thing is Building b){
                    if(b is not Building_Turret || !b.HostileTo(Caster))return false;
                }else if(thing.def.category==ThingCategory.Item && !thing.def.IsWithinCategory(ThingCategoryDefOf.Chunks) ||
                    thing.def.GetCompProperties<CompProperties_Explosive>()!=null)return false;
            }
        }
        return threats>=3;
    }
    bool Archmage(Pawn closest,int distance){
        if(!RaidEscalated || distance<81 || EnemyTuning.SpellCap<9 || StillTime.MovingInTime(Caster))return false;
        bool meteor=RaidReady("meteorSwarm"), stop=RaidReady("stopTime");
        if(!meteor && !stop)return false;
        int threats=0,checkedAims=0;
        foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)){
            if(!p.Position.InHorDistOf(Caster.Position,24) || !(p.Drafted || p.IsColonyMech || FightingUs(p)) || !VisibleRaidFoe(p))continue;
            threats++;
            if(!meteor || checkedAims>=3 || !p.Position.InHorDistOf(closest.Position,12))continue;
            int nearby=0;
            foreach(var q in Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)){
                if(q!=p && q.Position.InHorDistOf(p.Position,7) && VisibleRaidFoe(q) && ++nearby>=2)break;
            }
            if(nearby<2)continue;
            checkedAims++;
            if(SafeMeteor(p.Position) && BeginSpell("meteorSwarm",9,adventurer:true,aimCell:p.Position))return true;
        }
        return stop && threats>=2 && recentCombat>=0 && PowerTick-recentCombat<240 && RaidCast("stopTime",Caster);
    }

    bool TurretShot(string id,Building_Turret turret)=>id is "magicMissile" or "acidArrow" or "eldritch" &&
        turret?.Spawned==true && turret.Map==Caster.Map && turret.Faction==Faction.OfPlayer &&
        turret.HostileTo(Caster) && (turret is not Building_TurretGun gun || gun.Active) && ValidAttackObject(id,turret) &&
        StrikePointValid(id,turret.Position) && turret.Position.GetFirstPawn(Caster.Map)==null;
    bool SiegeTarget(Building b)=>raidSiege && b?.Spawned==true && b.Map==Caster.Map &&
        b.Faction==Faction.OfPlayer && b.HostileTo(Caster) && SpecialSite("disintegrate","breach",b.Position);
    Building SiegeWall(){
        if(!raidSiege)return null;
        // Follow a real attack/breach order where possible. Otherwise, only
        // engage the first obstruction on a line towards colony defenses.
        if(Caster.CurJob?.targetA.Thing is Building order && SiegeTarget(order))return order;
        var from=Caster.Position;
        Building nearest=null;
        int best=25*25;
        foreach(var b in Caster.Map.listerBuildings.allBuildingsColonistCombatTargets){
            if(b is not Building_Turret || b.Position.Fogged(Caster.Map))continue;
            int d=from.DistanceToSquared(b.Position);
            if(d>=best)continue;
            best=d;nearest=b;
        }
        if(nearest!=null){
            foreach(var cell in GenSight.PointsOnLineOfSight(from,nearest.Position)){
                var wall=cell.GetEdifice(Caster.Map);
                if(wall!=null && SiegeTarget(wall))return wall;
            }
        }
        return null;
    }
    IntVec3 PhaseExit(Building wall){
        var dir=wall.Position-Caster.Position;
        var unit=Mathf.Abs(dir.x)>Mathf.Abs(dir.z)?IntVec3.East*(dir.x<0?-1:1):IntVec3.North*(dir.z<0?-1:1);
        for(int depth=1;depth<=5;depth++){
            var landing=wall.Position+unit*depth;
            if(!Caster.Position.InHorDistOf(landing,8))break;
            if(!PhaseDestination(landing))continue;
            // A gap between two rings of walls may be a sealed one-cell pocket.
            // A phased raider must have at least one usable onward step.
            foreach(var offset in GenAdj.CardinalDirections){
                var next=landing+offset;
                if(next.InBounds(Caster.Map) && next.Walkable(Caster.Map) && !next.ContainsStaticFire(Caster.Map) &&
                    !next.Fogged(Caster.Map) && !next.GetThingList(Caster.Map).Exists(t=>t is Building_Trap))return landing;
            }
        }
        return IntVec3.Invalid;
    }
    bool RaidStructures(bool engaged){
        if(PowerTick<nextStructureCheck)return false;
        nextStructureCheck=PowerTick+(EnemyTuning.Activity==0?75:EnemyTuning.Activity==2?30:45);
        Building_Turret turret=null;
        int best=24*24+1;
        foreach(var b in Caster.Map.listerBuildings.allBuildingsColonistCombatTargets){
            if(b is not Building_Turret t)continue;
            int d=Caster.Position.DistanceToSquared(t.Position);
            if(d>=best || t is Building_TurretGun gun && !gun.Active || t.Position.GetFirstPawn(Caster.Map)!=null ||
                !VisibleAim(t.Position,24,false))continue;
            best=d;turret=t;
        }
        if(turret!=null){
            ContactRaid();
            raidGunCell=turret.Position;
            raidGunUntil=PowerTick+540;
            if(turret.HitPoints>turret.MaxHitPoints/2 && RaidCover(true))return true;
            bool Fire(string id)=>TurretShot(id,turret) && RaidReady(id) &&
                BeginSpell(id,Pages[SpellLists.Index(id)].rank,adventurer:true,objectTarget:turret,aimCell:turret.Position);
            if(Build.ClassAt(1)==C.Warlock?Fire("eldritch"):Fire("acidArrow") || Fire("magicMissile"))return true;
        }
        if(engaged || !raidSiege || SiegeWall() is not Building wall)return false;
        bool phased=HasBoon("ethereal");
        if(phased || RaidReady("ethereal") && (!RaidReady("disintegrate") || School("Illusion"))){
            var landing=PhaseExit(wall);
            if(landing.IsValid){
                if(!phased)return RaidCast("ethereal",Caster);
                if(CanPhaseTo(landing)){PhaseTo(landing);return true;}
            }
        }
        return RaidReady("disintegrate") && BeginSpecialStrike("disintegrate",6,"breach",wall.Position,adventurer:true);
    }

    bool MageDecision(Pawn closest,int distance){
        var path=build.ClassAt(1);
        if(closest!=null)ContactRaid();
        if(path is not (C.Wizard or C.Sorcerer or C.Warlock) || !SpellReady ||
            Caster.stances.FullBodyBusy && !WeaponRecovery || spells?.nextRaidCast>PowerTick)return false;
        if(closest!=null && distance<=16 && !School("Bladesinger") && EscapeMelee(closest))return true;
        if(ExtendedSuppression.IsSuppressed(Caster))raidRecoverUntil=PowerTick+300;
        if(closest!=null && Archmage(closest,distance))return true;
        if(closest!=null && distance>16 && RaidCover(false))return true;
        if((closest==null || distance>64) && RaidStructures(closest!=null))return true;
        if(closest==null)return RecoverGunPosition();
        if(distance<36)return false;
        return path!=C.Warlock && PartyHaste();
    }
}
