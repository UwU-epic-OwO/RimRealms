using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int steedEnd,markedFoe,markEnd,handDistractionEnd,feyGiftDue,smiteEnd,spellThiefDue;

    void ExposeMartialMagic(){
        Scribe_Values.Look(ref oathEnd,"rrOathEnd");
        Scribe_Values.Look(ref oathPulse,"rrOathPulse");
        Scribe_Values.Look(ref steedEnd,"rrSteedEnd");
        Scribe_Values.Look(ref markedFoe,"rrEldritchFoe");
        Scribe_Values.Look(ref markEnd,"rrEldritchEnd");
        Scribe_Values.Look(ref handDistractionEnd,"rrTricksterEnd");
        Scribe_Values.Look(ref feyGiftDue,"rrFeyGiftDue");
        Scribe_Values.Look(ref smiteEnd,"rrSmiteEnd");
        Scribe_Values.Look(ref spellThiefDue,"rrSpellThiefDue");
    }

    bool Trickster(int n)=>ArcaneRogue>=n;
    bool CanWeave(string id)=>id=="bolt" && ArcaneFighter>=7 || id=="ray" && ArcaneFighter>=18;
    bool CanCarryPassenger(string id)=>id=="door" ||
        id=="misty" && build?.Rank(C.Ranger)>=15 && build.Subclass(C.Ranger)=="Fey Wanderer";

    bool FeyGift(bool spend){
        if(build==null || build.Rank(C.Ranger)<11 || build.Subclass(C.Ranger)!="Fey Wanderer" ||
            feyGiftDue>0)return false;
        if(spend)feyGiftDue=PowerTick+SlotDay;
        return true;
    }

    int MartialSpellDC(Pawn victim){
        int bonus=0;
        if(markEnd>PowerTick && markedFoe==victim.thingIDNumber){
            markEnd=0;
            bonus+=3;
        }
        if(Trickster(9) && (victim.LastAttackTargetTick<=0 || PowerTick-victim.LastAttackTargetTick>300))
            bonus+=2;
        if(handDistractionEnd>PowerTick){
            handDistractionEnd=0;
            bonus+=2;
        }
        return bonus;
    }

    // Only a spell aimed directly at this pawn can trigger the reaction.
    bool StolenBy(Pawn target,int rank){
        if(target==null || target==Caster || rank is <1 or >4 || !target.HostileTo(Caster) ||
           target.GetComp<OriginComp>() is not OriginComp thief || !thief.Trickster(17) ||
           !thief.Active || !thief.SpellReady || thief.reactionUntil>PowerTick || thief.AutoPaused || thief.spellThiefDue>0)
            return false;
        thief.reactionUntil=PowerTick+360;
        thief.spellThiefDue=PowerTick+SlotDay;
        if(thief.spells?.Used(rank)>0)thief.spells.returns[rank].RemoveAt(0);
        thief.Cue(BattleCue.Block);
        MoteMaker.ThrowText(target.DrawPos,target.Map,"Spell Thief");
        return true;
    }

    IEnumerable<CombatAction> MartialMagicActions(){
        if(build?.Rank(C.Paladin)>=20)yield return OathAction();
        if(build?.Rank(C.Paladin)>=5){
            yield return new CombatAction{
                Id="faithfulSteed",Name="Faithful Steed",Kind=TrayKind.Martial,Icon=13,CanAuto=false,
                Count=steedEnd>PowerTick?SlotTime(steedEnd-PowerTick):"Ready",
                Disabled=steedEnd>PowerTick?"Already mounted":!SpellReady || CastingSpell?"Caster unavailable":null,
                Description="Call a spirit mount for 24 colony hours. Gain 35% movement speed and 50% carrying capacity.",
                Use=()=>{
                    if(!SpellReady || CastingSpell || steedEnd>PowerTick)return;
                    steedEnd=PowerTick+SlotDay;
                    Invalidate();
                    Cue(BattleCue.Haste);
                }
            };
        }
        if(build?.Rank(C.Paladin)>=2){
            bool armed=smiteEnd>PowerTick;
            yield return new CombatAction{
                Id="paladinSmite",Name=armed?"Cancel Smite":"Paladin's Smite",Kind=TrayKind.Martial,
                Icon=127,CanAuto=true,CanReserve=true,Policy="Smite on melee hits with 3 / 2 / 1 slots left.",
                Count=armed?Remaining(smiteEnd):$"R1  {SlotsLeft(1)}/{Capacity(1)}",
                Disabled=armed?null:SmiteProblem(),
                Description="Arm for 30 seconds. The next damaging melee weapon hit against a hostile pawn spends a rank 1 slot to deal 18 extra radiant damage.",
                Use=()=>{if(smiteEnd>PowerTick)smiteEnd=0;else if(SmiteProblem()==null)smiteEnd=PowerTick+1800;}
            };
        }
    }

    void ShareCure(){
        if(!shareCure || build?.Rank(C.Ranger)<15 || build?.Subclass(C.Ranger)!="Beast Master" || Caster.relations==null)return;
        foreach(var bond in Caster.relations.DirectRelations){
            var animal=bond.otherPawn;
            if(bond.def!=PawnRelationDefOf.Bond || animal?.Spawned!=true || !animal.RaceProps.Animal ||
                animal.Map!=Caster.Map || animal.Faction!=Caster.Faction ||
                !animal.Position.InHorDistOf(Caster.Position,12f) || !CanMend("cure",animal))continue;
            Mend("cure",animal);
            CombatFeedback.Play(BattleCue.Heal,animal.DrawPos,animal.Map);
            break;
        }
    }

    string SmiteProblem()=>!SpellReady || CastingSpell?"Caster unavailable":
        Caster.WorkTagIsDisabled(WorkTags.Violent)?"Incapable of violence":
        SlotsLeft(1)<1?"Requires a rank 1 slot":null;

    bool RadiantStrikeEnabled=>radiantStrikes && build?.Rank(C.Paladin)>=11;
    void WeaponMagic(Pawn target,bool melee){
        if(!Active || LostTraining || !Caster.Spawned || !target.Spawned || target.Dead || !target.HostileTo(Caster))return;
        if(!target.Downed)ReviewStrike(target);
        if(!target.Spawned || target.Dead || target.Downed)return;
        if(melee && !target.Downed){
            PathStrike(target);
            if(!target.Spawned || target.Dead || target.Downed)return;
        }
        PsiHit(target,melee);
        if(!target.Spawned || target.Dead || target.Downed)return;
        if(melee && RadiantStrikeEnabled && !target.Downed){
            SpellHit(target,"radiantStrike",new DamageInfo(RadiantDamage,8,.5f,-1,Caster));
            if(!target.Spawned || target.Dead || target.Downed)return;
        }
        if(eldritchRider && ArcaneFighter>=10){
            markedFoe=target.thingIDNumber;
            markEnd=PowerTick+600;
        }
        if(!melee || build.Rank(C.Paladin)<2 || SmiteProblem()!=null)return;
        if(smiteEnd<=PowerTick){
            int slots=SlotsLeft(1);
            if(target.Downed || !Auto("paladinSmite",Math.Max(1,4-slots),slots==1))return;
        }
        smiteEnd=0;
        PaySlot(1);
        if(build.Rank(C.Paladin)>=15 && build.Subclass(C.Paladin)=="Oath of Devotion")
            foreach(var ally in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction))
                if(ally.Position.InHorDistOf(Caster.Position,4f) && ally.GetComp<OriginComp>() is OriginComp c)
                    c.holyEnd=Math.Max(c.holyEnd,PowerTick+360);
        Cue(BattleCue.Strike);
        SpellHit(target,"smite",new DamageInfo(RadiantDamage,18,.5f,-1,Caster));
    }
}
