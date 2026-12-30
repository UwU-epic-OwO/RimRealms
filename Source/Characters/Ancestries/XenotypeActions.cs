using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Personal autocast, Delegate and hostile AI share the same effects and charges.
    // Standard xenotypes also occur on unclassed raiders.
    bool RaiderGiftReady=>Caster.Spawned && Caster.Faction!=null && Caster.HostileTo(Faction.OfPlayer) &&
        !Caster.IsPrisoner && !Caster.Downed && !Caster.Dead && !Caster.InMentalState && Caster.Awake() &&
        ClassAge && Caster.stances?.stunner?.Stunned!=true && !HasForm && !LostTraining &&
        Caster.CurJobDef!=JobDefOf.Flee && !Controlled(Condition.Fleeing) && !Caster.Position.Fogged(Caster.Map);

    double XenotypeFactor(string stat)=>folkEnd<=PowerTick || HasForm || !HasHeritage(folkForm)?1:(folkForm,stat) switch{
        ("Dirtmole","MoveSpeed")=>1.35,
        ("Hussar","AimingDelayFactor")=>.75,
        ("Hussar","RangedCooldownFactor")=>.8,
        ("Neanderthal","MoveSpeed")=>1.45,
        ("Neanderthal","MeleeCooldownFactor")=>.85,
        ("Sanguophage","MoveSpeed")=>1.5,
        ("Sanguophage","IncomingDamageFactor")=>.8,
        ("Pigskin","StaggerDurationFactor")=>.5,
        ("Impid","MoveSpeed")=>1.75,
        ("Impid","StaggerDurationFactor")=>0,
        ("Waster","MeleeCooldownFactor" or "RangedCooldownFactor")=>.8,
        ("Starjack","MoveSpeed")=>1.6,
        _=>1
    };
    CombatAction XenotypeAction(VanillaLineages.Gift gift){
        string problem=!HeritageReady || CastingSpell?"Unavailable.":PersonalFolk(gift.family)?"Already active.":
            Charges(gift.actionId,FolkUses)==0?"No uses left.":
            gift.family=="Genie" && ScreenTarget()==null?"No injured allies in range":
            gift.family=="Sanguophage" && WorstWound(Caster)==null?"No wounds":
            gift.family=="Pigskin" && TempHP>=16?"Already active.":null;
        var action=RacialAction(gift.actionId,gift.Power,gift.Effect,gift.icon,FolkUses,problem,
            ()=>UseXenotype(gift,false),"RR_XenoAuto".Translate());
        if(PersonalFolk(gift.family))action.Count=Remaining(folkEnd);
        return action;
    }
    bool WardAlly(Pawn p,int radius)=>p.Faction==Caster.Faction && !p.Dead && !p.IsPrisoner &&
        !p.InMentalState && p.Position.InHorDistOf(Caster.Position,radius) &&
        (p==Caster || GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map));
    OriginComp ScreenTarget(){
        OriginComp best=null;
        float health=1;
        foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(!WardAlly(p,6) || p.GetComp<OriginComp>() is not {} c || c.TempHP>0)continue;
            float hp=p.health.summaryHealth.SummaryHealthPercent;
            if(hp<health){best=c;health=hp;}
        }
        return best;
    }
    bool UseXenotype(VanillaLineages.Gift gift,bool raider){
        var family=gift.family;
        if(!(raider?RaiderGiftReady:HeritageReady) || !HasHeritage(family) || CastingSpell ||
            folkEnd>PowerTick || Charges(gift.actionId,FolkUses)<1)return false;
        var patient=family=="Genie"?ScreenTarget():null;
        if(family=="Genie" && patient==null || family=="Sanguophage" && WorstWound(Caster)==null ||
            family=="Pigskin" && TempHP>=16)return false;
        if(!SpendCharge(gift.actionId,FolkUses))return false;
        folkForm=family;
        folkEnd=PowerTick+60*(family switch{
            "Sanguophage"=>4,"Impid"=>5,"Genie" or "Yttakin"=>12,"Pigskin" or "Highmate"=>10,
            "Waster" when Caster.Position.IsPolluted(Caster.Map)=>10,_=>6
        });
        if(family=="Dirtmole"){
            SpellBursts.FolkSense(Caster,gift.actionId,8);
            SenseFoes(8,true,true);
        }else if(patient!=null)patient.GrantTemp(12,gift.Power,folkEnd);
        else if(family is "Pigskin" or "Starjack")GrantTemp(family=="Pigskin"?16:8,gift.Power,folkEnd);
        else if(family is "Yttakin" or "Highmate"){
            bool pack=family=="Yttakin";
            foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction))
                if((!pack || p==Caster || p.RaceProps.Animal) && WardAlly(p,pack?8:6))
                    p.GetComp<OriginComp>()?.GrantTemp(pack?10:8,gift.Power,folkEnd);
        }
        SpellBursts.AccentAt(Signature.Surge,Caster);
        Invalidate();
        return true;
    }
    bool TryXenotype(VanillaLineages.Gift gift,bool raider,Pawn enemy=null){
        if(folkEnd>PowerTick || CastingSpell || !(raider?RaiderGiftReady:CanAutomate))return false;
        int left=Charges(gift.actionId,FolkUses);
        if(left<=0 || !raider && !Auto(gift.actionId,last:left==1))return false;
        int mode=raider?2:(int)Mode(gift.actionId);
        float hp=Caster.health.summaryHealth.SummaryHealthPercent;
        int range=gift.family=="Hussar"?8+6*mode:3+3*mode;
        bool threat=raider?enemy!=null && enemy.Position.InHorDistOf(Caster.Position,range):VisibleFoe(range);
        bool trigger=gift.family switch{
            "Dirtmole"=>SenseFoes(8,true) || threat && Caster.pather.Moving,
            "Genie"=>threat && ScreenTarget()!=null,
            "Hussar"=>threat && Caster.equipment?.Primary?.def.IsRangedWeapon==true,
            "Sanguophage"=>threat && hp<.4f+.15f*mode,
            "Neanderthal"=>threat && (Caster.pather.Moving || (raider?enemy.Position.InHorDistOf(Caster.Position,2):VisibleFoe(2))),
            "Starjack" or "Impid"=>threat && (Caster.pather.Moving || hp<.9f),
            "Pigskin" or "Yttakin" or "Highmate"=>threat && TempHP==0,
            _=>threat
        };
        return trigger && UseXenotype(gift,raider);
    }
    int nextWildGift;
    void TickUnclassedGift(){
        if(PowerTick<nextWildGift || !Caster.Spawned || Caster.Faction==null || Caster.Faction.IsPlayer)return;
        nextWildGift=PowerTick+90;
        if(VanillaLineages.For(HeritageName) is not {} gift || !RaiderGiftReady || folkEnd>PowerTick)return;
        Pawn closest=null;
        int best=24*24+1;
        foreach(var foe in RaidTargets()){
            int distance=foe.Position.DistanceToSquared(Caster.Position);
            if(distance>=best || !VisibleRaidFoe(foe))continue;
            closest=foe;best=distance;
        }
        TryXenotype(gift,true,closest);
    }
}
