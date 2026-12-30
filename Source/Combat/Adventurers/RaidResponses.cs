using System;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool raidArmorPending;
    IntVec3 raidGunCell=IntVec3.Invalid;
    int raidGunUntil,raidRecoverUntil,nextRaidGuard;
    bool PreparedForArrival(C path)=>Array.IndexOf(RaidKit(path),"armor")>=0 &&
        EnemySpellAllowed("armor") && AvailablePage(SpellLists.Index("armor")) && Prepared("armor");

    // Simulate a spell cast during the approach. Incident generation can precede
    // spawning (including pods), so spend once at entry, never at every reload.
    void PrepareRaidArmor(){
        raidArmorPending=false;
        if(!HostileAdventurer || PlateProtection || CastingSpell || !RaidReady("armor"))return;
        StartSpellCooldown("armor",PayCast("armor",1));
        ApplyMageArmor();
    }

    bool ShelteredByMagic=>BoonInvisible || images>0 && imagesEnd>PowerTick || HasBoon("blur");
    bool RaidCover(bool gun){
        if(nextRaidGuard>PowerTick || ShelteredByMagic || StillTime.MovingInTime(Caster))return false;
        bool struck=recentCombat>=0 && PowerTick-recentCombat<210;
        bool pinned=raidRecoverUntil>PowerTick;
        // A gun with a firing solution is dangerous even before the first wound.
        if(!gun && !struck && !pinned)return false;
        if(!gun && FocusFree && PowerTick>=nextRaidVeil && RaidReady("greaterInvis") && RaidCast("greaterInvis",Caster)){
            nextRaidVeil=PowerTick+360;
            return true;
        }
        // A short disruption must not cause an endless string of interrupted wards.
        bool Defend(string id){
            if(!RaidReady(id) || !RaidCast(id,Caster))return false;
            nextRaidGuard=PowerTick+240;
            return true;
        }
        if(gun && !struck && !pinned && EnemyTuning.Activity==0)return false;
        // Blur can last through a long burst. Keep focus for control when
        // the party is advancing, prefer images if focus is already in use.
        bool blurFirst=FocusFree && (pinned || School("Bladesinger"));
        return blurFirst && Defend("blur") || Defend("mirror") ||
            !blurFirst && FocusFree && Defend("blur") || TempHP==0 && Defend("falseLife");
    }

    // Keep CE in charge while suppressed. Once free, look for a different
    // firing angle on a recently observed emplacement. No tracking through fog.
    bool RecoverGunPosition(){
        if(raidGunUntil<=PowerTick || !raidGunCell.InBounds(Caster.Map) || raidRecoverUntil<=PowerTick ||
            raidGunCell.Fogged(Caster.Map) || !GenSight.LineOfSight(Caster.Position,raidGunCell,Caster.Map,true) ||
            raidGunCell.GetEdifice(Caster.Map) is not Building_Turret gun || !gun.HostileTo(Caster))return false;
        if(RaidCover(true))return true;
        if(ExtendedSuppression.IsSuppressed(Caster) || !ShelteredByMagic || !RaidReady("misty") ||
            Caster.Position.InHorDistOf(raidGunCell,24) || !Caster.Position.InHorDistOf(raidGunCell,32) ||
            !RaidReady("magicMissile") && !RaidReady("eldritch"))return false;
        var best=IntVec3.Invalid;
        int score=-1;
        foreach(var dir in GenAdj.AdjacentCells){
            for(int distance=8;distance>=5;distance-=3){
                var step=Caster.Position+dir*distance;
                int range=step.DistanceToSquared(raidGunCell);
                if(range>23*23 || range<15*15 || !step.InBounds(Caster.Map) || !SafeRaidStep(step) ||
                    !GenSight.LineOfSight(step,raidGunCell,Caster.Map,true))continue;
                int value=range+(dir.x!=0 && dir.z!=0?80:0);
                if(value<=score)continue;
                best=step;score=value;
            }
        }
        if(!best.IsValid || !BeginGround("misty",2,best,adventurer:true))return false;
        raidRecoverUntil=0;
        return true;
    }

    static bool RaidField(string id)=>id is "fear" or "slow" or "entangle" or "colorSpray" or "hypnoticPattern" or "sleep" or "synapticStatic" or "confusion";
    static bool CanDisable(Pawn pawn)=>pawn.GetComp<OriginComp>() is OriginComp enemy &&
        !enemy.Controlled(Condition.Incapacitated|Condition.Fleeing|Condition.Stunned) &&
        !pawn.InMentalState && pawn.stances?.stunner?.Stunned!=true;

    bool SafeRaidControl(string id,IntVec3 aim)=>SafeTeamControl(id,aim,false);
    bool SafeTeamControl(string id,IntVec3 aim,bool player){
        if(!aim.IsValid || !ControlPointValid(id,aim))return false;
        int targets=0;
        using var scratch=SpellGeometry.Preview();
        foreach(var cell in ControlCells(id,aim,Caster.Map,scratch.Cells)){
            foreach(var thing in cell.GetThingList(Caster.Map)){
                if(thing is not Pawn p || p==Caster)continue;
                if(!TeamAreaFoe(p,player))return false;
                if(!CanDisable(p) || !ControlTarget(id,p))continue;
                var enemy=p.GetComp<OriginComp>();
                if(id=="slow" && enemy.slowEnd>PowerTick || id=="entangle" && enemy.Controlled(Condition.Restrained))continue;
                targets++;
            }
        }
        return targets>=TeamAreaMinimum(id,player);
    }

    // Score a visible threat only after each side establishes engagement.
    // Casting, holding concentration and charging into melee raise urgency.
    int SpellThreat(Pawn p,bool fighting){
        var enemy=p.GetComp<OriginComp>();
        return (enemy?.CastingSpell==true?8:0)+(enemy?.FocusFree==false?4:0)+
            (p.Position.InHorDistOf(Caster.Position,5)?5:0)+(fighting?3:0)+
            (p.Drafted && p.equipment?.Primary!=null?2:0);
    }

    bool RaidDisrupt(Pawn closest,int distance){
        if(!FocusFree || StillTime.MovingInTime(Caster) || RaidEscalated && FinisherTarget(closest) && RaidReady("pwk"))return false;
        var kit=RaidKit(Build.ClassAt(1));
        bool CanUse(string id)=>Array.IndexOf(kit,id)>=0 && RaidReady(id);
        var foes=RaidTargets();
        if(foes.Count>=2){
            bool Field(string id){
                if(!CanUse(id))return false;
                int tries=0;
                foreach(var p in foes){
                    if(!Caster.Position.InHorDistOf(p.Position,ControlRange(id)) || !VisibleRaidFoe(p))continue;
                    if(++tries>3)break;
                    if(!SafeRaidControl(id,p.Position))continue;
                    return BeginSpell(id,Pages[SpellLists.Index(id)].rank,adventurer:true,aimCell:p.Position);
                }
                return false;
            }
            if(distance<=144 && Field("fear") || Field("slow") || Field("entangle") || Field("hypnoticPattern") ||
                Field("synapticStatic") || Field("confusion") || Field("colorSpray") || Field("sleep"))return true;
        }
        if(!CanUse("hold"))return false;
        // Do not spend a control slot on every lone bystander just because
        // they are the nearest target. Pin fighters, dangerous casters and
        // charging melee pawns. Enchanters favor control as an opener.
        Pawn best=null;
        int highest=School("Enchantment") || Build.ClassAt(1)==C.Bard?0:1;
        foreach(var p in foes){
            if(!Caster.Position.InHorDistOf(p.Position,ManualRange("hold")) || !VisibleRaidFoe(p) ||
                !CanDisable(p) || !DivineTarget("hold",p,false))continue;
            int value=(p==closest?1:0)+SpellThreat(p,FightingUs(p));
            if(value<=highest || RaidReserved(p,"hold"))continue;
            highest=value;best=p;
        }
        return best!=null && RaidCast("hold",best);
    }
}
