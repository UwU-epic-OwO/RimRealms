using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    string constellation="starsArcher";
    bool StarDragon=>circleEnd>PowerTick && constellation=="starsDragon" && PathIs(C.Druid,3,"Stars");
    int devotionLock,cloakEnd,circleEnd,circlePulse,pledgeEnd;
    int blessedNext,furyNext,dreadNext,hunterNext;
    bool blessedOn=true,elementalFuryOn=true,dreadOn=true,hunterOn=true;
    Pawn vowedFoe;
    int Ordained=>build?.Rank(C.Cleric)??0;
    int GroveRank=>build?.Rank(C.Druid)??0;
    int KnightRank=>build?.Rank(C.Paladin)??0;
    int PledgeMax=>KnightRank>=11?3:2;
    int VeilMax=>Math.Max(1,SaveMod(Ability.WIS));
    int SacredAccuracy=>10*Math.Max(1,SaveMod(Ability.CHA));
    int SacredDamage=>2*Math.Max(1,SaveMod(Ability.CHA));
    int SeaDamage=>4*Math.Max(1,SaveMod(Ability.WIS));
    int ArcherDamage=>Math.Max(1,(GroveRank>=10?13:5)+SaveMod(Ability.WIS));
    int ChaliceHealing=>Math.Max(1,(GroveRank>=10?5:1)+SaveMod(Ability.WIS));

    void ExposeDivineReview(){
        ExposeDivineFinish();
        Scribe_Values.Look(ref devotionLock,"rrDevotionLock");
        Scribe_Values.Look(ref cloakEnd,"rrCloakEnd");
        Scribe_Values.Look(ref constellation,"rrConstellation","starsArcher");
        Scribe_Values.Look(ref circleEnd,"rrCircleEnd");
        Scribe_Values.Look(ref circlePulse,"rrCirclePulse");
        Scribe_Values.Look(ref pledgeEnd,"rrPledgeEnd");
        Scribe_References.Look(ref vowedFoe,"rrVowedFoe");
        Scribe_Values.Look(ref pursuitEnd,"rrPursuitEnd");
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
        "preserveLife"=>PathIs(C.Cleric,3,"Life"),
        "duplicity"=>PathIs(C.Cleric,3,"Trickery"),
        "dawnBurst"=>PathIs(C.Cleric,3,"Light"),
        "seaWrath"=>PathIs(C.Druid,3,"Sea"),
        "starsArcher" or "starsChalice" or "starsDragon"=>PathIs(C.Druid,3,"Stars"),
        "natureVeil"=>RangerLevel>=14,
        "abjureFoes"=>KnightRank>=9,
        "sacredBlade"=>KnightRank>=3 && Oath==DevotionOath,
        "peerless"=>KnightRank>=3 && Oath==GloryOath,
        "xmEfreet"=>KnightRank>=3 && Oath==GenieOath,
        "rootsOath"=>KnightRank>=3 && Oath==AncientsOath,
        "vowFoe"=>KnightRank>=3 && Oath==VengeanceOath,
        _=>false
    };
    (string pool,int max) ReviewPool(string id)=>id switch{
        "divineSpark" or "turnDead" or "dawnBurst" or "preserveLife" or "duplicity"=>("channel",ChannelMax),
        "seaWrath" or "starsArcher" or "starsChalice" or "starsDragon"=>("shape",HeroCapacity(C.Druid)),
        "natureVeil"=>("natureVeil",VeilMax),
        _=>("paladinChannel",PledgeMax)
    };
    int ReviewEnd(string id)=>id switch{
        "sacredBlade" or "peerless" or "vowFoe" or "xmEfreet"=>pledgeEnd,
        "duplicity"=>doubleEnd,
        "natureVeil"=>cloakEnd,
        "seaWrath" or "starsArcher" or "starsChalice" or "starsDragon"=>circleEnd,
        _=>0
    };
    const CreatureType Otherworldly=CreatureType.Aberration|CreatureType.Celestial|CreatureType.Elemental|
        CreatureType.Fey|CreatureType.Fiend|CreatureType.Undead;
    static bool WardedFoe(Pawn p,bool circle=false)=>circle && p is SummonedPawn || Creatures.Of(p).Is(Otherworldly);
    static string DetectNature(Pawn p){
        var tags=Creatures.Of(p).type&Otherworldly;
        return tags!=0?tags.ToString():p is SummonedPawn?"Summoned":null;
    }
    static int SmitePower(Pawn p)=>Creatures.Of(p).Is(CreatureType.Fiend|CreatureType.Undead)?27:18;
    static bool Unliving(Pawn p)=>Creatures.Of(p).Is(CreatureType.Undead);
    bool ReviewTarget(string id,Pawn p)=>p!=null && p.Spawned && !p.Dead && p.Map==Caster.Map && !p.Position.Fogged(p.Map) &&
        (p==Caster || InSight(Caster,p,12)) && (p.HostileTo(Caster)?
            !p.Downed && !Caster.WorkTagIsDisabled(WorkTags.Violent):id=="divineSpark" && p.Faction==Caster.Faction && WorstWound(p)!=null);
    bool ReviewPass(Pawn p,string name,Ability ability,bool oath=false)=>p.GetComp<OriginComp>()?.RollSave(
        Caster.thingIDNumber,Caster.LabelShort,ability,8+Proficiency+SaveMod(oath?Ability.CHA:Ability.WIS),name)!=false;
    static int ReviewRadius(string id)=>id=="rootsOath"?4:8;
    Pawn[] ReviewArea(string id){
        var targets=PrayerEnemies(Caster,ReviewRadius(id));
        if(id=="abjureFoes")return targets.Where(p=>p.GetComp<OriginComp>()?.CanInfluence(true)==true).ToArray();
        return id=="turnDead"?targets.Where(Unliving).ToArray():targets;
    }
    string ReviewProblem(string id){
        if(!Ready || !ReviewKnown(id) || CastingSpell || Caster.stances.stunner.Stunned)return "Unavailable.";
        if(HasForm && id.StartsWith("stars"))return "Leave your current form first.";
        if(ReviewEnd(id)>PowerTick)return "Active for "+Remaining(ReviewEnd(id));
        if(devotionLock>PowerTick)return "Ready in "+Remaining(devotionLock);
        if(id=="sacredBlade" && Caster.equipment?.Primary==null)return "Equip a weapon first.";
        if(id=="preserveLife" && !LifeTriage().Any())return "No wounded allies below half health.";
        if(id is not ("preserveLife" or "divineSpark" or "peerless" or "natureVeil") && Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence.";
        var (pool,max)=ReviewPool(id);
        return Charges(pool,max)==0?"No uses remaining.":null;
    }
    bool ReviewUse(string id,Pawn target=null,Pawn[] area=null){
        if(ReviewProblem(id)!=null)return false;
        if(id is "divineSpark" or "vowFoe" && !ReviewTarget(id,target))return false;
        bool burst=id is "turnDead" or "dawnBurst" or "abjureFoes" or "rootsOath";
        if(burst){
            area??=ReviewArea(id);
            if(area.Length==0)return false;
        }
        var (pool,max)=ReviewPool(id);
        if(!SpendCharge(pool,max))return false;
        devotionLock=PowerTick+360;
        if(burst)SpellBursts.TechniqueArea(Caster,id,Caster.Position,ReviewRadius(id));
        switch(id){
            case "preserveLife":PreserveLife();break;
            case "xmEfreet":
                pledgeEnd=PowerTick+1800;
                if(KnightRank>=15)GrantTemp(20,"Dao's Shelter",pledgeEnd);
                break;
            case "duplicity":StartDouble();break;
            case "sacredBlade":sacredWeapon=Caster.equipment.Primary;pledgeEnd=PowerTick+1800;break;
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
            case "natureVeil":
                cloakEnd=PowerTick+360;
                CancelEnemyAim();
                break;
            case "seaWrath":case "starsArcher":case "starsChalice":case "starsDragon":constellation=id;circleEnd=PowerTick+1800;circlePulse=PowerTick;break;
            default:StartVow(target);pledgeEnd=PowerTick+1800;break;
        }
        Invalidate();
        if(!burst)Cue(BattleCue.Grace);
        return true;
    }

    void TickDivineReview(int delta=1){
        TickDivineFinish();
        if(pledgeEnd>PowerTick && Oath==VengeanceOath && (vowedFoe==null || vowedFoe.Dead || vowedFoe.Downed || vowedFoe.Destroyed)){
            StartVow(PrayerEnemies(Caster,12).FirstOrDefault());
            if(vowedFoe!=null)MoteMaker.ThrowText(vowedFoe.DrawPos,Caster.Map,DisplayText.Get("Vow of Enmity"));
            else pledgeEnd=PowerTick;
        }
        if(pledgeEnd>0 && (pledgeEnd<=PowerTick || Oath==DevotionOath && !BladeHeld)){
            pledgeEnd=0;StartVow(null);sacredWeapon=null;Invalidate();
        }
        TickVengeance(delta);
        if(cloakEnd>0 && cloakEnd<=PowerTick){cloakEnd=0;Invalidate();}
        if(circleEnd<=PowerTick || circlePulse>PowerTick)return;
        circlePulse=PowerTick+180;
        if(!Ready || !Caster.Drafted || Caster.stances.stunner.Stunned || Caster.WorkTagIsDisabled(WorkTags.Violent))return;
        bool sea=PathIs(C.Druid,3,"Sea");
        if(!sea && !PathIs(C.Druid,3,"Stars"))return;
        if(!sea && constellation=="starsDragon")return;
        if(!sea && constellation=="starsChalice"){
            var ally=NearbyInjured().OrderBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
            if(ally!=null)HealWounds(ally,ChaliceHealing);
            return;
        }
        int count=sea && GroveRank>=14?2:1;
        foreach(var p in PrayerEnemies(Caster,sea?(GroveRank>=6?5:3):16).Take(count)){
            if(sea){
                var cold=DefDatabase<DamageDef>.GetNamed("Frostbite");
                bool saved=ReviewPass(p,"Wrath of the Sea",Ability.CON);
                PrayerHit(p,"seaWrath",cold,saved?SeaDamage/2:SeaDamage);
                if(!saved && p.Spawned && !p.Downed && p.GetComp<OriginComp>() is OriginComp victim)ApplyBlow(victim,"Push");
            }else PrayerHit(p,"starsArcher",RadiantDamage,ArcherDamage);
        }
    }

    double DivineReviewFactor(string stat,StatNotes notes=null){
        double Term(string name,double factor){notes?.Multiply(name,factor);return factor;}
        if(stat=="HuntingStealth" && cloakEnd>PowerTick)return Term("Cloak of Shadows",1.6);
        if(pledgeEnd<=PowerTick)return 1;
        return Oath switch{
            GloryOath when stat=="MoveSpeed"=>Term("Peerless Athlete",1.4),
            VengeanceOath when stat=="MoveSpeed" && pursuitEnd>PowerTick && KnightRank>=7 &&
                vowedFoe is {Spawned:true,Dead:false,Downed:false} && vowedFoe.Map==Caster.Map=>Term("Relentless Avenger",1.3),
            GloryOath when stat=="CarryingCapacity"=>Term("Peerless Athlete",2),
            DevotionOath when BladeHeld && stat is "MeleeHitChance" or "ShootingAccuracyPawn"=>Term("Sacred Weapon",1+SacredAccuracy/100d),
            _=>1
        };
    }
    void ReviewDefense(ref DamageInfo hit){
        if(hit.Amount<=0 || hit.Instigator is not Pawn foe || !foe.HostileTo(Caster) || !Active || LostTraining)return;
        GraveSentinel(ref hit);
        if(cloakEnd>PowerTick && RangerLevel>=14 && hit.Def.isRanged && !hit.Def.isExplosive)hit.SetAmount(hit.Amount*.25f);
        if(circleEnd>PowerTick && PathIs(C.Druid,14,"Stars") && hit.Def.armorCategory?.defName is "Sharp" or "Blunt")
            hit.SetAmount(hit.Amount*.5f);
        if(hunterOn && hunterNext<=PowerTick && PathIs(C.Ranger,15,"Gloom Stalker") && hit.Amount>=12 && Ready){
            hunterNext=PowerTick+360;
            hit.SetAmount(hit.Amount*.5f);
            Respond(Motion.Slip,foe);
        }
    }
    [ThreadStatic] static bool divineRider;
    void ReviewStrike(Pawn target){
        if(divineRider || target.Downed || !Ready)return;
        PursueVow(target);
        divineRider=true;
        try{
            if(blessedOn && Ordained>=7 && blessedNext<=PowerTick){
                blessedNext=PowerTick+360;
                PrayerHit(target,"blessedStrike",RadiantDamage,Ordained>=14?16:8);
            }
            if(elementalFuryOn && GroveRank>=7 && furyNext<=PowerTick && !target.Downed && !target.Dead){
                furyNext=PowerTick+360;
                bool frost=Build.Selected("Winter Strike"),storm=Build.Selected("Storm Strike");
                PrayerHit(target,frost?"furyCold":storm?"furyStorm":"elementalFury",
                    frost?DefDatabase<DamageDef>.GetNamed("Frostbite"):DamageDefOf.Burn,GroveRank>=15?16:8);
            }
            if(dreadOn && PathIs(C.Ranger,3,"Fey Wanderer") && dreadNext<=PowerTick && !target.Downed && !target.Dead){
                dreadNext=PowerTick+360;
                PrayerHit(target,"mindLash",DamageDefOf.Blunt,RangerLevel>=11?10:6);
            }
            if(pledgeEnd>PowerTick && target.Spawned && !target.Dead && !target.Downed && (Oath==DevotionOath && BladeHeld || target==vowedFoe))
                PrayerHit(target,"pledgedStrike",RadiantDamage,target==vowedFoe?12:SacredDamage);
        }finally{divineRider=false;}
    }

    static readonly (string id,string title,int icon,string text)[] reviewPowers={
        ("preserveLife","Preserve Life",28,"Distribute 5 injury points per Cleric level among visible allies within 8 cells. Treat the downed and bleeding first. Stop healing each ally at half health."),
        ("duplicity","Invoke Duplicity",62,"Conjure a fighting illusion for 30s. Every 2s it strikes a visible foe for 8 radiant damage. Allies within 4 cells gain 20% melee and shooting accuracy. Both bonuses double at level 17."),
        ("divineSpark","Divine Spark",46,"Within 12 cells, heal an ally's injuries or deal radiant damage to a foe. Constitution halves. Power starts at 9 + positive Wisdom modifier and increases by 4 at Cleric levels 7, 13 and 18. Auto targets foes."),
        ("turnDead","Turn Undead",FeatureArt.Boon,"Stun hostile undead within 8 cells for 6s. This includes undead colonists fighting against you. Warforged are unaffected. At Cleric 5, also deal 10 + Cleric level radiant damage. Wisdom negates."),
        ("dawnBurst","Radiance of the Dawn",FeatureArt.Fireball,"Deal 12 + Cleric level radiant damage to visible foes within 8 cells. Constitution halves."),
        ("seaWrath","Wrath of the Sea",31,"For 30s while drafted, strike a nearby foe every 3s for {0} cold damage. A Constitution save halves damage and prevents the push. Reach 3 cells, rising to 5 at level 6. Strike a second foe at level 14."),
        ("starsChalice","Starry Form · Chalice",28,"For 30s while drafted, heal {0} injury points every 3s on the most wounded visible ally within 5 cells."),
        ("starsDragon","Starry Form · Dragon",49,"For 30s, reduce the difficulty of concentration saves by 5, or 10 from level 10."),
        ("starsArcher","Starry Form · Archer",51,"For 30s while drafted, strike the nearest visible foe within 16 cells every 3s for {0} radiant damage. From level 14, halve hostile sharp and blunt damage while active."),
        ("natureVeil","Nature's Veil",62,"Interrupt foes aiming at you. For 6s gain 60% hunting stealth and take 75% less direct ranged damage from foes. Uses equal Wisdom modifier, minimum one."),
        ("abjureFoes","Abjure Foes",FeatureArt.Boon,"Frighten the closest visible foes within 8 cells for 5s. Affect up to your Charisma modifier, minimum one. Wisdom negates."),
        ("sacredBlade","Sacred Weapon",FeatureArt.Attack,"For 30s, gain {0}% melee and shooting accuracy. Weapon hits deal {1} extra radiant damage. Putting the weapon away ends the effect."),
        ("peerless","Peerless Athlete",41,"For 30s move 40% faster and carry twice as much."),
        ("xmEfreet","Efreeti's Gift",FeatureArt.Fireball,"Spend Channel Divinity to add 8 fire damage to weapon hits for 30 seconds, at most once every 3 seconds."),
        ("rootsOath","Nature's Wrath",31,"Restrain visible foes within 4 cells for 3s. They can attack at −4 accuracy and have disadvantage on Dexterity saves. Strength negates."),
        ("vowFoe","Vow of Enmity",49,"Choose a foe within 12 cells. For 30s your weapon hits deal 12 extra radiant damage against it. When it falls, the vow passes to the nearest visible foe in range for the remaining duration.")
    };
    string ReviewDescription(string id,string text)=>id switch{
        "seaWrath"=>string.Format(text,SeaDamage),
        "starsArcher"=>string.Format(text,ArcherDamage),
        "starsChalice"=>string.Format(text,ChaliceHealing),
        "sacredBlade"=>string.Format(text,SacredAccuracy,SacredDamage),
        _=>text
    };
    IEnumerable<CombatAction> DivineReviewActions(){
        foreach(var action in DivineFinishActions())yield return action;
        CombatAction Passive(string id,string name,int icon,string text,bool enabled,Action flip)=>new(){
            Id=id,Name=name,Kind=TrayKind.Martial,Icon=icon,Description=text,Count=enabled?"On":"Off",
            Toggle=true,CanAuto=false,Use=flip
        };
        if(PathIs(C.Ranger,3,"Hunter"))yield return new CombatAction{
            Id="hunterPrey",Name="Hunter’s Prey",Kind=TrayKind.Martial,Icon=FeatureArt.Attack,
            Count=Build.Selected("Horde Breaker")?"Horde":"Slayer",CanAuto=false,Use=SwitchPrey,
            Disabled=CanRetrain?null:"Undraft and leave combat for one minute to change tactics.",
            Description="Switch between Colossus Slayer and Horde Breaker. The first adds damage to wounded prey. The second strikes a nearby foe instead. Both use Hunter’s Mark and deal "+(RangerLevel>=11?6:3)+" bonus damage."
        };
        if(Ordained>=7)yield return Passive("blessedStrike","Blessed Strikes",FeatureArt.Attack,"Every 6s, add "+(Ordained>=14?16:8)+" radiant damage to a weapon hit.",blessedOn,()=>blessedOn=!blessedOn);
        if(GroveRank>=7)yield return Passive("elementalFury","Elemental Fury",FeatureArt.Fireball,"Every 6s, add "+(GroveRank>=15?16:8)+(Build.Selected("Winter Strike")?" cold":Build.Selected("Storm Strike")?" lightning":" fire")+" damage to a weapon hit.",elementalFuryOn,()=>elementalFuryOn=!elementalFuryOn);
        if(PathIs(C.Ranger,3,"Fey Wanderer"))yield return Passive("dreadfulStrikes","Dreadful Strikes",49,"Every 6s, add "+(RangerLevel>=11?10:6)+" psychic damage to a weapon hit.",dreadOn,()=>dreadOn=!dreadOn);
        if(PathIs(C.Ranger,15,"Gloom Stalker"))yield return Passive("shadowDodge","Shadowy Dodge",62,"Every 6s, halve a hostile pawn's hit of at least 12 damage.",hunterOn,()=>hunterOn=!hunterOn);
        foreach(var (id,name,icon,text) in reviewPowers){
            if(!ReviewKnown(id))continue;
            var (pool,max)=ReviewPool(id);
            string cost=pool switch{"shape"=>"Wild Shape","channel"=>"Cleric Channel Divinity","paladinChannel"=>"Paladin Channel Divinity",_=>"Nature's Veil"};
            yield return new CombatAction{
                Id=id,Name=name,Kind=TrayKind.Martial,Icon=icon,CanReserve=true,
                Description=ReviewDescription(id,text)+"\nCost   ·   1 "+cost+"   ·   "+(ChargeDelay(pool)==SlotDay?"24":"6")+"h recovery\nShared 6s cooldown with other invocations.",
                Count=ReviewEnd(id)>PowerTick?Remaining(ReviewEnd(id)):$"{Charges(pool,max)}/{max}",
                Disabled=ReviewProblem(id)??(id is "turnDead" or "abjureFoes" or "dawnBurst" or "rootsOath" && ReviewArea(id).Length==0?"No eligible foes in reach.":null),
                Policy=id=="preserveLife"?"Treat downed / bleeding or downed / any eligible allies.":"Engaged enemy within 4 / 8 / 16 cells. Area powers require 3 / 2 / 1 eligible foes.",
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
            if(id=="preserveLife"){
                if(Auto(id,1,Charges(pool,max)<=1) && LifeTriage().Any(p=>p.Downed || Mode(id)==AutoMode.Eager ||
                    Mode(id)==AutoMode.Balanced && BleedingPatient(p)) && ReviewUse(id))return true;
                continue;
            }
            var foe=EngagedTarget();
            if(foe==null || !foe.HostileTo(Caster))continue;
            int range=id=="seaWrath"?(GroveRank>=6?5:3):16;
            if(!foe.Position.InHorDistOf(Caster.Position,range))continue;
            int urgency=foe.Position.InHorDistOf(Caster.Position,4)?1:foe.Position.InHorDistOf(Caster.Position,8)?2:3;
            if(!Auto(id,urgency,Charges(pool,max)<=1))continue;
            Pawn[] area=null;
            if(id is "turnDead" or "dawnBurst" or "abjureFoes" or "rootsOath"){
                area=ReviewArea(id);
                if(area.Length<4-(int)Mode(id))continue;
                // Avoid spending a control charge on an entirely affected group.
                if(id=="turnDead" && !area.Any(p=>p.GetComp<OriginComp>()?.Controlled(Condition.Stunned)!=true) ||
                   id=="abjureFoes" && !area.Any(p=>p.GetComp<OriginComp>()?.Controlled(Condition.Frightened)!=true) ||
                   id=="rootsOath" && !area.Any(p=>p.GetComp<OriginComp>()?.Controlled(Condition.Restrained)!=true))continue;
            }
            if(ReviewUse(id,id is "divineSpark" or "vowFoe"?foe:null,area))return true;
        }
        return false;
    }
}
