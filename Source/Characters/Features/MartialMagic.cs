using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int steedEnd,markedFoe,markEnd,handDistractionEnd,feyGiftDue,smiteEnd,spellThiefDue;
    // Keep the physical summon cooldown separate from the legacy movement
    // effect so disabling Giddy-Up cannot turn a cooldown into a second mount.
    int steedCallDue;

    void ExposeMartialMagic(){
        Scribe_Values.Look(ref oathEnd,"rrOathEnd");
        Scribe_Values.Look(ref oathPulse,"rrOathPulse");
        Scribe_Values.Look(ref steedEnd,"rrSteedEnd");
        Scribe_Values.Look(ref steedCallDue,"rrSteedCallDue");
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
        SpellBursts.AccentAt(Signature.SpellThief,target,Caster);
        thief.MartialLabel("Spell Thief");
        return true;
    }

    string SteedProblem(out IntVec3 cell){
        cell=IntVec3.Invalid;
        if(build?.Rank(C.Paladin) is not >=5 || !SpellReady || CastingSpell)return "Caster unavailable";
        if(DragonRiding.Available && Spirit("steed")!=null)return "You already have a spirit steed.";
        int wait=Math.Max(steedCallDue,steedEnd)-PowerTick;
        if(wait>0)return "Ready in "+SlotTime(wait);
        if(!DragonRiding.Available)return null;
        foreach(var c in GenRadial.RadialCellsAround(Caster.Position,3,false))
            if(CallAim("findSteed",c) && !c.IsForbidden(Caster)){
                cell=c;
                return null;
            }
        return "You need a clear cell within 3 tiles.";
    }
    void CallFaithfulSteed(){
        if(SteedProblem(out var cell)!=null)return;
        if(DragonRiding.Available){
            CastCall("findSteed",cell,2);
            if(Spirit("steed")?.Spawned!=true)return;
            steedCallDue=PowerTick+SlotDay;
        }else{
            steedEnd=PowerTick+SlotDay;
            Invalidate();
            Cue(BattleCue.Haste);
        }
    }
    IEnumerable<CombatAction> MartialMagicActions(){
        if(build?.Rank(C.Paladin)>=20)yield return OathAction();
        if(build?.Rank(C.Paladin)>=5){
            int wait=Math.Max(steedCallDue,steedEnd)-PowerTick;
            yield return new CombatAction{
                Id="faithfulSteed",Name="Faithful Steed",Kind=TrayKind.Martial,Icon=13,CanAuto=false,
                Count=DragonRiding.Available && Spirit("steed")!=null?"Bound":wait>0?SlotTime(wait):"Ready",
                Disabled=SteedProblem(out _),
                Description=DragonRiding.Available?
                    "Once per colony day, summon a spirit horse without spending a spell slot. Use Giddy-Up to mount it. The horse stays until dismissed or lost and counts as your Find Steed companion.":
                    "Call a spirit mount for 24 colony hours. Gain 35% movement speed and 50% carrying capacity.",
                Use=CallFaithfulSteed
            };
        }
        if(build?.Rank(C.Paladin)>=2){
            bool armed=smiteEnd>PowerTick;
            yield return new CombatAction{
                Id="paladinSmite",Name=armed?"Cancel Smite":"Paladin's Smite",Kind=TrayKind.Martial,
                Icon=127,CanAuto=true,CanReserve=true,Policy="Smite on melee hits with 3 / 2 / 1 slots left.",
                Count=armed?Remaining(smiteEnd):$"R1  {SlotsLeft(1)}/{Capacity(1)}",
                Disabled=armed?null:SmiteProblem(),
                Description="Arm for 30 seconds. The next damaging melee weapon hit against a hostile pawn spends a rank 1 slot to deal 18 extra radiant damage, or 27 against Fiends and Undead.",
                Use=()=>{if(smiteEnd>PowerTick)smiteEnd=0;else if(SmiteProblem()==null)smiteEnd=PowerTick+1800;}
            };
        }
    }

    string SmiteProblem()=>!SpellReady || CastingSpell?"Caster unavailable":
        Caster.WorkTagIsDisabled(WorkTags.Violent)?"Incapable of violence":
        SlotsLeft(1)<1?"Requires a rank 1 slot":null;

    bool RadiantStrikeEnabled=>radiantStrikes && build?.Rank(C.Paladin)>=11;
    void RadiantContact(Pawn target,float damage){
        if(damage>0)Contact(Motion.Radiant,target);
    }
    void WeaponMagic(Pawn target,bool melee){
        if(echoLevel>0){EchoHit(target,melee);return;}
        if(!Active || LostTraining || !Caster.Spawned || !target.Spawned || target.Dead || !target.HostileTo(Caster))return;
        if(melee && !target.Downed && DrainWithBlade(target))return;
        if(!target.Downed)WeaponSpellHit(target,melee);
        if(!target.Spawned || target.Dead || target.Downed)return;
        ReviewStrike(target);
        if(!target.Spawned || target.Dead || target.Downed)return;
        ExpansionWeaponHit(target,melee);
        if(!target.Spawned || target.Dead || target.Downed)return;
        if(melee && !target.Downed){
            PathStrike(target);
            if(!target.Spawned || target.Dead || target.Downed)return;
        }
        PsiHit(target,melee);
        if(!target.Spawned || target.Dead || target.Downed)return;
        int before=CombatFeedback.SoundSequence;
        if(melee && RadiantStrikeEnabled && !target.Downed){
            var result=SpellHit(target,"radiantStrike",new DamageInfo(RadiantDamage,8,.5f,-1,Caster));
            RadiantContact(target,result.totalDamageDealt);
            if(!target.Spawned || target.Dead || target.Downed)return;
        }
        if(eldritchRider && ArcaneFighter>=10){
            markedFoe=target.thingIDNumber;
            markEnd=PowerTick+600;
        }
        if(!melee || build.Rank(C.Paladin)<2 || SmiteProblem()!=null)return;
        if(smiteEnd<=PowerTick){
            int slots=SlotsLeft(1);
            if(target.Downed || !(HostileAdventurer && AdventurerFoe(target)) &&
                !Auto("paladinSmite",Math.Max(1,4-slots),slots==1))return;
        }
        smiteEnd=0;
        PaySlot(1);
        if(build.Rank(C.Paladin)>=15 && build.Subclass(C.Paladin)=="Oath of Devotion")
            foreach(var ally in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction))
                if(ally.Position.InHorDistOf(Caster.Position,4f) && ally.GetComp<OriginComp>() is OriginComp c)
                    c.holyEnd=Math.Max(c.holyEnd,PowerTick+360);
        SpellBursts.AccentAt(Signature.Smite,target,audible:before==CombatFeedback.SoundSequence);
        SpellHit(target,"smite",new DamageInfo(RadiantDamage,SmitePower(target),.5f,-1,Caster));
    }
}
