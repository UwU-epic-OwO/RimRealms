using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int devotionLock,cloakEnd,circleEnd,circlePulse,pledgeEnd;
    int blessedNext,furyNext,dreadNext,hunterNext;
    bool blessedOn=true,elementalFuryOn=true,dreadOn=true,hunterOn=true;
    Pawn vowedFoe;
    int Ordained=>build?.Rank(C.Cleric)??0;
    int GroveRank=>build?.Rank(C.Druid)??0;
    int KnightRank=>build?.Rank(C.Paladin)??0;
    int PledgeMax=>KnightRank>=11?3:2;
    int VeilMax=>Math.Max(1,SaveMod(Ability.WIS));

    void ExposeDivineReview(){
        Scribe_Values.Look(ref devotionLock,"rrDevotionLock");
        Scribe_Values.Look(ref cloakEnd,"rrCloakEnd");
        Scribe_Values.Look(ref circleEnd,"rrCircleEnd");
        Scribe_Values.Look(ref circlePulse,"rrCirclePulse");
        Scribe_Values.Look(ref pledgeEnd,"rrPledgeEnd");
        Scribe_References.Look(ref vowedFoe,"rrVowedFoe");
        Scribe_Values.Look(ref blessedNext,"rrBlessedNext");
        Scribe_Values.Look(ref furyNext,"rrFuryNext");
        Scribe_Values.Look(ref dreadNext,"rrDreadNext");
        Scribe_Values.Look(ref hunterNext,"rrHunterNext");
        Scribe_Values.Look(ref blessedOn,"rrBlessedOn",true);
        Scribe_Values.Look(ref elementalFuryOn,"rrElementalFuryOn",true);
        Scribe_Values.Look(ref dreadOn,"rrDreadOn",true);
        Scribe_Values.Look(ref hunterOn,"rrHunterOn",true);
    }

    bool ReviewKnown(string id)=>id switch{
        "divineSpark" or "turnDead"=>Ordained>=2,
        "dawnBurst"=>PathIs(C.Cleric,3,"Light"),
        "seaWrath"=>PathIs(C.Druid,3,"Sea"),
        "starsArcher"=>PathIs(C.Druid,3,"Stars"),
        "natureVeil"=>RangerLevel>=14,
        "abjureFoes"=>KnightRank>=9,
        "sacredBlade"=>KnightRank>=3 && Oath==DevotionOath,
        "peerless"=>KnightRank>=3 && Oath==GloryOath,
        "rootsOath"=>KnightRank>=3 && Oath==AncientsOath,
        "vowFoe"=>KnightRank>=3 && Oath==VengeanceOath,
        _=>false
    };
    (string pool,int max) ReviewPool(string id)=>id switch{
        "divineSpark" or "turnDead" or "dawnBurst"=>("channel",ChannelMax),
        "seaWrath" or "starsArcher"=>("shape",HeroCapacity(C.Druid)),
        "natureVeil"=>("natureVeil",VeilMax),
        _=>("paladinChannel",PledgeMax)
    };
    int ReviewEnd(string id)=>id switch{
        "sacredBlade" or "peerless" or "vowFoe"=>pledgeEnd,
        "natureVeil"=>cloakEnd,
        "seaWrath" or "starsArcher"=>circleEnd,
        _=>0
    };
    static bool Unliving(Pawn p)=>p.def.defName=="RimRealms_BoundDead" ||
        p.health.hediffSet.hediffs.Any(h=>h.def.defName is "Shambler" or "Ghoul");
    bool ReviewTarget(string id,Pawn p)=>p!=null && p.Spawned && !p.Dead && p.Map==Caster.Map && !p.Position.Fogged(p.Map) &&
        (p==Caster || InSight(Caster,p,12)) && (p.HostileTo(Caster)?
            !p.Downed && !Caster.WorkTagIsDisabled(WorkTags.Violent):id=="divineSpark" && p.Faction==Caster.Faction && WorstWound(p)!=null);
    bool ReviewPass(Pawn p,string name,Ability ability,bool oath=false)=>p.GetComp<OriginComp>()?.RollSave(
        Caster.thingIDNumber,Caster.LabelShort,ability,8+Proficiency+SaveMod(oath?Ability.CHA:Ability.WIS),name)!=false;
    Pawn[] ReviewArea(string id){
        var targets=PrayerEnemies(Caster,id=="rootsOath"?4:8);
        if(id=="abjureFoes")return targets.Where(p=>p.GetComp<OriginComp>()?.CanInfluence(true)==true).ToArray();
        return id=="turnDead"?targets.Where(Unliving).ToArray():targets;
    }
    string ReviewProblem(string id){
        if(!Ready || !ReviewKnown(id) || CastingSpell || Caster.stances.stunner.Stunned)return "Unavailable.";
        if(ReviewEnd(id)>PowerTick)return "Active for "+Remaining(ReviewEnd(id));
        if(devotionLock>PowerTick)return "Ready in "+Remaining(devotionLock);
        if(id is not ("divineSpark" or "peerless" or "natureVeil") && Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence.";
        var (pool,max)=ReviewPool(id);
        return Charges(pool,max)==0?"No uses remaining.":null;
    }
    bool ReviewUse(string id,Pawn target=null){
        if(ReviewProblem(id)!=null)return false;
        if(id is "divineSpark" or "vowFoe" && !ReviewTarget(id,target))return false;
        Pawn[] area=null;
        if(id is "turnDead" or "dawnBurst" or "abjureFoes" or "rootsOath"){
            area=ReviewArea(id);
            if(area.Length==0)return false;
        }
        var (pool,max)=ReviewPool(id);
        if(!SpendCharge(pool,max))return false;
        devotionLock=PowerTick+360;
        switch(id){
            case "divineSpark":
                int amount=9+Math.Max(0,SaveMod(Ability.WIS))+(Ordained>=18?12:Ordained>=13?8:Ordained>=7?4:0);
                if(target.HostileTo(Caster))PrayerHit(target,id,RadiantDamage,ReviewPass(target,"Divine Spark",Ability.CON)?amount/2:amount);
                else HealWounds(target,amount);
                break;
            case "turnDead":
                foreach(var p in area)if(!ReviewPass(p,"Turn Undead",Ability.WIS)){
                    p.GetComp<OriginComp>()?.ApplyControl(Condition.Stunned,360,Caster);
                    if(Ordained>=5)PrayerHit(p,id,RadiantDamage,10+Ordained);
                }
                break;
            case "dawnBurst":
                foreach(var p in area)PrayerHit(p,id,RadiantDamage,ReviewPass(p,"Radiance of the Dawn",Ability.CON)?(12+Ordained)/2:12+Ordained);
                break;
            case "abjureFoes":
            case "rootsOath":
                bool roots=id=="rootsOath";
                foreach(var p in area.Take(roots?area.Length:Math.Max(1,SaveMod(Ability.CHA))))
                    if(p.GetComp<OriginComp>() is OriginComp foe){
                        if(!roots)foe.AffectMind(Caster,true,300,8+Proficiency+SaveMod(Ability.CHA),"Abjure Foes");
                        else if(!ReviewPass(p,"Nature's Wrath",Ability.STR,true))foe.ApplyControl(Condition.Restrained,180,Caster);
                    }
                break;
            case "natureVeil":cloakEnd=PowerTick+360;break;
            case "seaWrath":case "starsArcher":circleEnd=PowerTick+1800;circlePulse=PowerTick;break;
            default:vowedFoe=target;pledgeEnd=PowerTick+1800;break;
        }
        Invalidate();
        Cue(BattleCue.Grace);
        return true;
    }

    void TickDivineReview(){
        if(pledgeEnd>0 && pledgeEnd<=PowerTick){pledgeEnd=0;vowedFoe=null;Invalidate();}
        if(cloakEnd>0 && cloakEnd<=PowerTick){cloakEnd=0;Invalidate();}
        if(circleEnd<=PowerTick || circlePulse>PowerTick)return;
        circlePulse=PowerTick+180;
        if(!Ready || !Caster.Drafted || Caster.stances.stunner.Stunned || Caster.WorkTagIsDisabled(WorkTags.Violent))return;
        bool sea=PathIs(C.Druid,3,"Sea");
        if(!sea && !PathIs(C.Druid,3,"Stars"))return;
        int count=sea && GroveRank>=14?2:1;
        foreach(var p in PrayerEnemies(Caster,sea?(GroveRank>=6?5:3):16).Take(count)){
            if(sea){
                var cold=DefDatabase<DamageDef>.GetNamed("Frostbite");
                PrayerHit(p,"seaWrath",cold,ReviewPass(p,"Wrath of the Sea",Ability.CON)?6:12);
            }else PrayerHit(p,"starsArcher",RadiantDamage,GroveRank>=10?16:8);
        }
    }

    double DivineReviewFactor(string stat){
        if(stat=="HuntingStealth" && cloakEnd>PowerTick)return 1.6;
        if(pledgeEnd<=PowerTick)return 1;
        return Oath switch{
            GloryOath when stat=="MoveSpeed"=>1.4,
            GloryOath when stat=="CarryingCapacity"=>2,
            DevotionOath when stat=="MeleeHitChance"=>1.3,
            _=>1
        };
    }
    void ReviewDefense(ref DamageInfo hit){
        if(hit.Amount<=0 || hit.Instigator is not Pawn foe || !foe.HostileTo(Caster) || !Active || LostTraining)return;
        if(cloakEnd>PowerTick && RangerLevel>=14 && hit.Def.isRanged && !hit.Def.isExplosive)hit.SetAmount(hit.Amount*.25f);
        if(circleEnd>PowerTick && PathIs(C.Druid,14,"Stars") && hit.Def.armorCategory?.defName is "Sharp" or "Blunt")
            hit.SetAmount(hit.Amount*.5f);
        if(hunterOn && hunterNext<=PowerTick && PathIs(C.Ranger,15,"Gloom Stalker") && hit.Amount>=12 && Ready){
            hunterNext=PowerTick+360;
            hit.SetAmount(hit.Amount*.5f);
            Cue(BattleCue.Dash);
        }
    }
    [ThreadStatic] static bool divineRider;
    void ReviewStrike(Pawn target){
        if(divineRider || target.Downed || !Ready)return;
        divineRider=true;
        try{
            if(blessedOn && Ordained>=7 && blessedNext<=PowerTick){
                blessedNext=PowerTick+360;
                PrayerHit(target,"blessedStrike",RadiantDamage,Ordained>=14?16:8);
            }
            if(elementalFuryOn && GroveRank>=7 && furyNext<=PowerTick && !target.Downed && !target.Dead){
                furyNext=PowerTick+360;
                PrayerHit(target,"elementalFury",DamageDefOf.Burn,GroveRank>=15?16:8);
            }
            if(dreadOn && PathIs(C.Ranger,3,"Fey Wanderer") && dreadNext<=PowerTick && !target.Downed && !target.Dead){
                dreadNext=PowerTick+360;
                PrayerHit(target,"mindLash",DamageDefOf.Blunt,RangerLevel>=11?10:6);
            }
            if(pledgeEnd>PowerTick && target.Spawned && !target.Dead && !target.Downed && (Oath==DevotionOath || target==vowedFoe))
                PrayerHit(target,"pledgedStrike",RadiantDamage,target==vowedFoe?12:6);
        }finally{divineRider=false;}
    }

    static readonly (string id,string title,int icon,string text)[] reviewPowers={
        ("divineSpark","Divine Spark",46,"Within 12 cells, heal an ally's injuries or deal radiant damage to a foe. Constitution halves. Power starts at 9 + positive Wisdom modifier and increases by 4 at Cleric levels 7, 13 and 18. Auto targets foes."),
        ("turnDead","Turn Undead",FeatureArt.Boon,"Stun hostile shamblers, ghouls and bound dead within 8 cells for 6s. At Cleric 5, also deal 10 + Cleric level radiant damage. Wisdom negates."),
        ("dawnBurst","Radiance of the Dawn",FeatureArt.Fireball,"Deal 12 + Cleric level radiant damage to visible foes within 8 cells. Constitution halves."),
        ("seaWrath","Wrath of the Sea",31,"For 30s while drafted, strike a nearby foe every 3s for 12 cold damage. Constitution halves. Reach 3 cells, rising to 5 at level 6. Strike a second foe at level 14."),
        ("starsArcher","Starry Form · Archer",51,"For 30s while drafted, strike the nearest visible foe within 16 cells every 3s for 8 radiant damage, or 16 from level 10. From level 14 halve hostile sharp and blunt damage while active."),
        ("natureVeil","Nature's Veil",62,"For 6s gain 60% hunting stealth and take 75% less direct ranged damage from foes. Uses equal Wisdom modifier, minimum one."),
        ("abjureFoes","Abjure Foes",FeatureArt.Boon,"Frighten the closest visible foes within 8 cells for 5s. Affect up to your Charisma modifier, minimum one. Wisdom negates."),
        ("sacredBlade","Sacred Weapon",FeatureArt.Attack,"For 30s gain 30% melee hit chance and add 6 radiant damage to weapon hits."),
        ("peerless","Peerless Athlete",41,"For 30s move 40% faster and carry twice as much."),
        ("rootsOath","Nature's Wrath",31,"Restrain visible foes within 4 cells for 3s. They can attack at −4 accuracy and have disadvantage on Dexterity saves. Strength negates."),
        ("vowFoe","Vow of Enmity",49,"Choose a foe within 12 cells. For 30s your weapon hits deal 12 extra radiant damage against it.")
    };
    IEnumerable<CombatAction> DivineReviewActions(){
        CombatAction Passive(string id,string name,int icon,string text,bool enabled,Action flip)=>new(){
            Id=id,Name=name,Kind=TrayKind.Martial,Icon=icon,Description=text,Count=enabled?"On":"Off",
            Toggle=true,CanAuto=false,Use=flip
        };
        if(Ordained>=7)yield return Passive("blessedStrike","Blessed Strikes",FeatureArt.Attack,"Every 6s, add "+(Ordained>=14?16:8)+" radiant damage to a weapon hit.",blessedOn,()=>blessedOn=!blessedOn);
        if(GroveRank>=7)yield return Passive("elementalFury","Elemental Fury",FeatureArt.Fireball,"Every 6s, add "+(GroveRank>=15?16:8)+" fire damage to a weapon hit.",elementalFuryOn,()=>elementalFuryOn=!elementalFuryOn);
        if(PathIs(C.Ranger,3,"Fey Wanderer"))yield return Passive("dreadfulStrikes","Dreadful Strikes",49,"Every 6s, add "+(RangerLevel>=11?10:6)+" psychic damage to a weapon hit.",dreadOn,()=>dreadOn=!dreadOn);
        if(PathIs(C.Ranger,15,"Gloom Stalker"))yield return Passive("shadowDodge","Shadowy Dodge",62,"Every 6s, halve a hostile pawn's hit of at least 12 damage.",hunterOn,()=>hunterOn=!hunterOn);
        foreach(var (id,name,icon,text) in reviewPowers){
            if(!ReviewKnown(id))continue;
            var (pool,max)=ReviewPool(id);
            string cost=pool switch{"shape"=>"Wild Shape","channel"=>"Cleric Channel Divinity","paladinChannel"=>"Paladin Channel Divinity",_=>"Nature's Veil"};
            yield return new CombatAction{
                Id=id,Name=name,Kind=TrayKind.Martial,Icon=icon,CanReserve=true,
                Description=text+"\nCost   ·   1 "+cost+"   ·   "+(ChargeDelay(pool)==SlotDay?"24":"6")+"h recovery\nShared 6s cooldown with other invocations.",
                Count=ReviewEnd(id)>PowerTick?Remaining(ReviewEnd(id)):$"{Charges(pool,max)}/{max}",
                Disabled=ReviewProblem(id)??(id is "turnDead" or "abjureFoes" or "dawnBurst" or "rootsOath" && ReviewArea(id).Length==0?"No eligible foes in reach.":null),
                Policy="Engaged enemy within 4 / 8 / 16 cells. Area powers require 3 / 2 / 1 eligible foes.",
                Use=()=>{
                    if(id is "divineSpark" or "vowFoe")
                        Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetSelf=id=="divineSpark",
                            canTargetBuildings=false,validator=t=>ReviewTarget(id,t.Thing as Pawn)},t=>ReviewUse(id,t.Thing as Pawn));
                    else ReviewUse(id);
                }
            };
        }
    }
    bool AutoDivineReview(){
        if(!CanAutomate || devotionLock>PowerTick || CastingSpell)return false;
        foreach(var (id,_,_,_) in reviewPowers){
            if(Mode(id)==AutoMode.Off || ReviewProblem(id)!=null)continue;
            var (pool,max)=ReviewPool(id);
            var foe=EngagedTarget();
            if(foe==null || !foe.HostileTo(Caster))return false;
            int range=id=="seaWrath"?(GroveRank>=6?5:3):16;
            if(!foe.Position.InHorDistOf(Caster.Position,range))continue;
            int urgency=foe.Position.InHorDistOf(Caster.Position,4)?1:foe.Position.InHorDistOf(Caster.Position,8)?2:3;
            if(!Auto(id,urgency,Charges(pool,max)<=1))continue;
            if(id is "turnDead" or "dawnBurst" or "abjureFoes" or "rootsOath" && ReviewArea(id).Length<4-(int)Mode(id))continue;
            if(ReviewUse(id,id is "divineSpark" or "vowFoe"?foe:null))return true;
        }
        return false;
    }
}
