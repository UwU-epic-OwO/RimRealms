using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool hewEnabled=true,deadeyeEnabled=true,skirmishEnabled=true;
    int hewReady,deadeyeReady,skirmishReady,skirmishUntil;
    // Only the hit being resolved can refresh Hew. No defeat credit for a later bleed-out.
    int hewVictim,hewTick;

    void ExposeFeatTriggers(){
        ExposeFeatEffects();
        Scribe_Values.Look(ref hewEnabled,"rrHewEnabled",true);
        Scribe_Values.Look(ref deadeyeEnabled,"rrDeadeyeEnabled",true);
        Scribe_Values.Look(ref skirmishEnabled,"rrSkirmishEnabled",true);
        Scribe_Values.Look(ref hewReady,"rrHewReady");
        Scribe_Values.Look(ref deadeyeReady,"rrDeadeyeReady");
        Scribe_Values.Look(ref skirmishReady,"rrSkirmishReady");
        Scribe_Values.Look(ref skirmishUntil,"rrSkirmishUntil");
    }
    void TickFeatTriggers(){
        TickFeatEffects();
        if(skirmishUntil==0 || PowerTick<skirmishUntil)return;
        skirmishUntil=0;
        Invalidate();
    }
    double FeatFactor(string stat,StatNotes notes=null){
        double result=ExtraFeatFactor(stat);
        if(notes!=null && result!=1)notes.Multiply(stat switch{
            "MentalBreakThreshold"=>"Musician","MeleeCooldownFactor"=>"Dual Wielder",
            _=>FeatArmorTier==1?"Lightly Armored":"Medium Armor Master"
        },result);
        if(stat=="MoveSpeed" && skirmishEnabled && skirmishUntil>PowerTick && !LostTraining && build?.HasFeat("Speedy")==true){
            notes?.Multiply("Speedy",1.5);
            return 1.5*result;
        }
        return result;
    }
    int HewDamage=>2*(1+Progression.Tier(Build.Level));

    IEnumerable<CombatAction> FeatActions(){
        foreach(var entry in ExtraFeatCommands())yield return entry;
        CombatAction Trigger(string id,string feat,string text,bool enabled,int ready,Action flip)=>new(){
            Id=id,Name=feat,Description=text,Icon=FeatureArt.FeatIcon(feat),Kind=TrayKind.Martial,
            Toggle=true,CanAuto=false,Count=!enabled?"Off":ready>PowerTick?Remaining(ready):"On",
            Use=()=>{flip();Invalidate();}
        };
        if(Build.HasFeat("Great Weapon Master"))
            yield return Trigger("featHew","Great Weapon Master",$"An equipped melee weapon adds {HewDamage} damage every 6s. Down or kill a foe with that weapon to refresh the bonus immediately.",hewEnabled,hewReady,()=>hewEnabled=!hewEnabled);
        if(Build.HasFeat("Sharpshooter"))
            yield return Trigger("featDeadeye","Sharpshooter","Every 6s, a ranged weapon hit from at least 12 cells away bypasses armor and deals 35% more damage.",deadeyeEnabled,deadeyeReady,()=>deadeyeEnabled=!deadeyeEnabled);
        if(Build.HasFeat("Speedy"))
            yield return Trigger("featSkirmish","Speedy","A melee hit increases your movement speed by another 50% for 3s, once every 6s. The usual 25% movement bonus always applies.",skirmishEnabled,skirmishReady,()=>skirmishEnabled=!skirmishEnabled);
    }

    // ApplyOpeningStrike already excludes explosions, spells and friendly targets.
    void FeatStrike(Pawn victim,ref DamageInfo hit,bool melee){
        if(!Ready || victim.Downed || victim.Dead)return;
        ExtraFeatHit(victim,ref hit,melee);
        ResolveFeatStrike(victim.thingIDNumber,ref hit,melee,(Caster.Position-victim.Position).LengthHorizontalSquared);
    }
    void ResolveFeatStrike(int target,ref DamageInfo hit,bool melee,int distanceSquared){
        int tick=PowerTick;
        if(!melee){
            if(deadeyeEnabled && deadeyeReady<=tick && distanceSquared>=144 && hit.Weapon?.IsRangedWeapon==true &&
                Build.HasFeat("Sharpshooter")){
                deadeyeReady=tick+360;
                hit.SetIgnoreArmor(true);
                hit.SetAmount(hit.Amount*1.35f);
                MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Sharpshooter"));
            }
            return;
        }
        if(skirmishEnabled && skirmishReady<=tick && Build.HasFeat("Speedy")){
            skirmishReady=tick+360;
            skirmishUntil=tick+180;
            Invalidate();
            Cue(BattleCue.Dash);
        }
        if(!hewEnabled || hit.Weapon?.IsMeleeWeapon!=true || !Build.HasFeat("Great Weapon Master"))return;
        hewVictim=target;
        hewTick=tick;
        if(hewReady>tick)return;
        hewReady=tick+360;
        hit.SetAmount(hit.Amount+HewDamage);
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Hew +"+HewDamage));
    }
    void FeatDefeat(Pawn victim){
        if(hewVictim!=victim.thingIDNumber || hewTick!=PowerTick || !hewEnabled)return;
        hewVictim=0;
        hewReady=0;
    }
}
