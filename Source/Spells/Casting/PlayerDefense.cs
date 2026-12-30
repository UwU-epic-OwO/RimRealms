using System;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Armor and Haste are basic casts and have their own target validator.
    static readonly string[] CoverSpells={"mirror","greaterInvis","blur","falseLife","bless","holyAura","bladeWard","faithShield","barkskin","heroism","fireShield","divineFavor","magicWeapon","freedom","aid"};
    static readonly string[] CloseSpells={"spirits","blade","weapon"};
    static bool AutoDefense(string id)=>Array.IndexOf(CoverSpells,id)>=0 || Array.IndexOf(CloseSpells,id)>=0;
    string WardPolicy(string id)=>id=="haste"?"RR_AutoPartyHastePolicy".Translate(ManualRange("bolt")).ToString():
        "RR_AutoWardPolicy".Translate(ManualRange("bolt")).ToString();
    static string DefensePolicy(string id)=>id switch{
        "spirits"=>"Visible hostile within 2 / 3 / 4 cells.",
        "blade"=>"Visible hostile within 1 / 2 / 3 cells.",
        "weapon"=>"Visible hostile within 4 / 6 / 8 cells.",
        "bless" or "holyAura"=>"RR_AutoPartyWard".Translate(Radius(id)).ToString(),
        "falseLife"=>"RR_AutoFalseLifePolicy".Translate().ToString(),
        "blur" or "mirror" or "greaterInvis"=>"RR_AutoCoverPolicy".Translate().ToString(),
        _=>"RR_AutoSelfBoon".Translate().ToString()
    };
    bool DefensiveThreat(string id,Pawn foe){
        int mode=(int)Mode(id);
        int range=id switch{"spirits"=>mode+1,"blade"=>mode,"weapon"=>mode*2+2,_=>mode*6};
        return mode>0 && foe!=null && foe.HostileTo(Caster) && !foe.Downed && foe.Position.InHorDistOf(Caster.Position,range);
    }
    // Share the raider's cover rule. Only inspect the *current* protection
    // here, so protection supplied by a friend during warmup also cancels.
    bool NeedsDefense(string id,Pawn p)=>id switch{
        "bless" or "holyAura"=>NeedsPartyWard(id),
        "falseLife"=>TempHP<=0 && !ShelteredByMagic && GraveCandidate(id,p),
        "mirror"=>!ShelteredByMagic && PrayerCandidate(id,p),
        "blur" or "greaterInvis"=>!ShelteredByMagic && FocusFree && BoonTarget(id,p),
        _ when BoonSpell(id)=>!HasBoon(id) && (!BoonConcentration(id) || FocusFree) && BoonTarget(id,p) &&
            (id is not ("magicWeapon" or "divineFavor") || p.equipment?.Primary!=null),
        _=>PrayerCandidate(id,p)
    };
    bool AutoDefenseCandidate(string id,Pawn p)=>p==Caster && DefensiveThreat(id,EngagedTarget()) && NeedsDefense(id,p);

    bool NeedsPartyWard(string id){
        if(!Eligible(id,Caster) || RaidReserved(Caster,id))return false;
        foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(p!=Caster && p.Drafted && !p.Downed && InSight(Caster,p,Radius(id)) &&
                Friendly(p) && Eligible(id,p) && !RaidReserved(p,id))return true;
        }
        return false;
    }
    bool SecondPatient(Pawn patient,bool player){
        const string id="massWord";
        foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(p==patient || p.IsPrisoner || !p.Position.InHorDistOf(patient.Position,Radius(id)) ||
                !Friendly(p) || !Eligible(id,p) || !InSight(patient,p,Radius(id)) ||
                !InSight(Caster,p,Reach(id)+Radius(id)) || RaidReserved(p,id))continue;
            if(player?MendPriority(p)>=4-(int)Mode(id):WorstWound(p)?.Severity>=4)return true;
        }
        return false;
    }

    // Both sides prefer a martial ally who has already engaged. The player
    // can withdraw a recipient by undrafting them, even during warmup.
    static bool MartialPartner(OriginComp partner)=>partner is {Active:true,Raging:false,Surging:false} &&
        partner.Build.ClassAt(1) is C.Barbarian or C.Fighter or C.Monk or C.Ranger or C.Paladin or C.Rogue;
    bool AutoHasteRecipient(Pawn p)=>p==Caster?!Surging:p is {Spawned:true,Drafted:true,Downed:false,InMentalState:false} &&
        p.Faction==Caster.Faction && p.Awake() && MartialPartner(p.GetComp<OriginComp>());
    Pawn PartyHasteTarget(bool automatic){
        Pawn best=null;
        int score=0;
        float range=ManualRange("haste");
        foreach(var ally in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(ally==Caster || ally.Downed || !ally.Position.InHorDistOf(Caster.Position,range) ||
                ally.GetComp<OriginComp>() is not OriginComp partner || !MartialPartner(partner) ||
                !automatic && !partner.HostileAdventurer)continue;
            int next=partner.Build.Level+(ally.mindState?.enemyTarget!=null?10:0);
            if(next<=score || !ValidBuffRecipient("haste",ally,automatic) || RaidReserved(ally,"haste"))continue;
            score=next;best=ally;
        }
        return best;
    }

    // Briefly leave room for attacks between protective casts. This only
    // paces decisions, never player commands, reactions or active warmups.
    int nextPlayerGuard;
    bool TryAutoDefense(Pawn enemy){
        if(enemy==null || CastingSpell || Approaching || Caster.pather.Moving || !CanAutomate)return false;
        if(PowerTick>=nextPlayerGuard && TryPlayerGuard(enemy)){
            nextPlayerGuard=spells.release+120;
            return true;
        }
        return TryDefensivePrayer(enemy,CloseSpells);
    }
    bool TryPlayerGuard(Pawn enemy){
        int danger=enemy.Position.InHorDistOf(Caster.Position,8f)?1:enemy.Position.InHorDistOf(Caster.Position,16f)?2:3;
        if(Auto("armor",danger) && !PlateProtection && (!Reserve("armor") || !LastCastUse("armor",1)) &&
            BeginSpell("armor",1,Caster,true))return true;
        if(TryDefensivePrayer(enemy,CoverSpells))return true;
        // Check concentration, slot reserve and availability before looking
        // through a potentially large colony for a recipient.
        if(!Auto("haste",danger) || !FocusFree || Reserve("haste") && LastCastUse("haste",3) ||
            CastProblem("haste",3,automatic:true)!=null)return false;
        var target=PartyHasteTarget(true);
        if(target==null && (Hasted || Surging || RaidReserved(Caster,"haste")))return false;
        return BeginSpell("haste",3,target??Caster,true);
    }
    bool TryDefensivePrayer(Pawn enemy,string[] choices){
        foreach(string id in choices){
            if(!DefensiveThreat(id,enemy) || !NeedsDefense(id,Caster))continue;
            int rank=Pages[DivineIndex(id)].rank;
            if(Auto(id,1,LastCastUse(id,rank)) && BeginSpell(id,rank,Caster,true))return true;
        }
        return false;
    }
}
