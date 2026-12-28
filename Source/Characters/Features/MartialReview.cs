using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool critOn=true,survivorOn=true,dodgeOn=true,deathOn=true,fleetOn=true;
    int athleteUntil,heroicUntil,survivorReady,withdrawUntil,handHealReady;
    string cunningFirst="Off",cunningSecond="Off";
    void ExposeReview(){
        ExposeDisciplines();
        Scribe_Values.Look(ref critOn,"rrCritOn",true);
        Scribe_Values.Look(ref survivorOn,"rrSurvivorOn",true);
        Scribe_Values.Look(ref dodgeOn,"rrDodgeOn",true);
        Scribe_Values.Look(ref deathOn,"rrDeathOn",true);
        Scribe_Values.Look(ref fleetOn,"rrFleetOn",true);
        Scribe_Values.Look(ref athleteUntil,"rrAthleteUntil");
        Scribe_Values.Look(ref heroicUntil,"rrHeroicUntil");
        Scribe_Values.Look(ref survivorReady,"rrSurvivorReady");
        Scribe_Values.Look(ref withdrawUntil,"rrWithdrawUntil");
        Scribe_Values.Look(ref handHealReady,"rrHandHealReady");
        Scribe_Values.Look(ref cunningFirst,"rrCunningFirst","Off");
        Scribe_Values.Look(ref cunningSecond,"rrCunningSecond","Off");
    }
    int CritChance=>Fighter>=15?15:10;
    internal float CECriticalBonus=>critOn && Active && !LostTraining && PathIs(C.Fighter,3,"Champion")
        ?(Fighter>=15?.10f:.05f):0f;
    void ChampionHit(Pawn victim,ref DamageInfo hit,bool? critical=null){
        if(!critOn || !PathIs(C.Fighter,3,"Champion") || hit.Amount<=0 || ExtendedCritical.Owns(Caster) || !(critical??Rand.Chance(CritChance/100f)))return;
        hit.SetAmount(hit.Amount*2);
        ChampionMomentum(victim,true);
    }
    internal void ChampionMomentum(Pawn victim,bool announce){
        athleteUntil=PowerTick+180;
        if(Fighter>=10)heroicUntil=PowerTick+360;
        Invalidate();
        SpellBursts.AccentAt(Signature.Critical,victim,audible:announce);
        if(announce)victim.GetComp<OriginComp>()?.MartialLabel("Critical!");
    }
    double ReviewFactor(string stat,StatNotes notes=null){
        double Term(string name,double value){notes?.Multiply(name,value);return value;}
        if(LostTraining)return 1;
        if(stat=="AimingDelayFactor" && SteadyActive)return Term("Steady Aim",.70);
        if(stat=="MoveSpeed"){
            double move=athleteUntil>PowerTick && critOn?Term("Remarkable Athlete",1.5):1;
            if(withdrawUntil>PowerTick)move*=Term("Withdraw",1.5);
            if(fleetOn && MonkAgile && Running(C.Monk) && PathIs(C.Monk,11,"Warrior of the Open Hand") && stepReady<=PowerTick+180)
                move*=Term("Fleet Step",1.75);
            return move*(SteadyActive?Term("Steady Aim",.5):1);
        }
        double precision=heroicUntil>PowerTick && critOn && stat is "MeleeHitChance" or "ShootingAccuracyPawn"?Term("Heroic Warrior",1.30):1;
        return precision*(stat=="ShootingAccuracyPawn" && SteadyActive?Term("Steady Aim",1.35):1);
    }
    void TickReview(){
        TickDisciplines();
        bool Expire(ref int until){
            if(until<=0 || PowerTick<until)return false;
            until=0;
            return true;
        }
        if(Expire(ref athleteUntil) | Expire(ref heroicUntil) | Expire(ref withdrawUntil))Invalidate();
        if(!survivorOn || Fighter<18 || survivorReady>PowerTick || !Caster.IsHashIntervalTick(30) ||
            !PathIs(C.Fighter,18,"Champion") || !Ready || Caster.health.summaryHealth.SummaryHealthPercent>.5f)return;
        if(HealWounds(Caster,Math.Max(1,5+SaveMod(Ability.CON)))){
            survivorReady=PowerTick+360;
            SpellBursts.AccentAt(Signature.Wind,Caster);
        }
    }

    bool CanReadBlow(Pawn foe){
        if(foe.Position.Fogged(Caster.Map) || !GenSight.LineOfSight(Caster.Position,foe.Position,Caster.Map,true))return false;
        // Blind Fighting follows the existing adjacent reach. Even a special
        // sense cannot perceive someone removed from the battlefield.
        if(Caster.Position.AdjacentTo8WayOrInside(foe.Position) && Build.HasStyle("Blind Fighting"))
            return foe.GetComp<OriginComp>() is not ({ControlPhased:true} or {InRopeTrick:true});
        if(!CanPerceive(foe))return false;
        if(blindEnd<=PowerTick && Caster.health.capacities.CapableOf(PawnCapacityDefOf.Sight))return true;
        // See Invisibility alone is not a replacement for lost sight.
        return FeralSense(foe) || OraclePierces && InSight(Caster,foe,16);
    }
    void DodgeHit(ref DamageInfo hit){
        if(!dodgeOn || AutoPaused || reactionUntil>PowerTick || build.Rank(C.Rogue)<5 || !Ready ||
           hit.Amount<10 || hit.Def.isExplosive || hit.Def.armorCategory?.defName is not ("Sharp" or "Blunt") ||
           TypedResistance.IsSpellImpact(Caster,hit) || hit.Instigator is not Pawn foe || !foe.Spawned || foe.Map!=Caster.Map ||
           !foe.HostileTo(Caster) || Caster.stances.stunner.Stunned || !CanReadBlow(foe))return;
        reactionUntil=PowerTick+360;
        hit.SetAmount(hit.Amount*.5f);
        Respond(Motion.Slip,foe);
        MartialLabel("Uncanny Dodge");
    }
    bool RogueSave(Pawn target,Ability ability,string name)=>target.GetComp<OriginComp>()?.RollSave(
        Caster.thingIDNumber,Caster.LabelShort,ability,8+Proficiency+SaveMod(Ability.DEX),name)!=false;
    void DeathStrike(Pawn victim,ref DamageInfo hit){
        if(!deathOn || !PathIs(C.Rogue,17,"Assassin") || RogueSave(victim,Ability.CON,"Death Strike"))return;
        hit.SetAmount(hit.Amount*2);
        SpellBursts.AccentAt(Signature.Fatal,victim);
    }
    static readonly Dictionary<string,string> CunningModes=new(){
        ["Off"]="Keep your Sneak Attack damage.",
        ["Trip"]="2 damage · Knock prone for 1.5s, interrupting aim and stopping movement. Dexterity negates.",
        ["Poison"]="2 damage · Halve movement for 6s. Constitution negates.",
        ["Withdraw"]="2 damage · Move 50% faster for 3s.",
        ["Knock Out"]="6 damage · Stun for 6s. Constitution negates."
    };
    void CunningHit(Pawn victim,ref int extra){
        int rank=Build.Rank(C.Rogue);
        if(rank>=5 && HostileAdventurer){
            if(!AdventurerFoe(victim))return;
            // Aiming enemies can be interrupted now. Poison helps catch a
            // fleeing victim, but costs damage with no benefit against machines.
            if(victim.stances?.curStance is Stance_Warmup && victim.GetComp<OriginComp>()?.proneEnd<=PowerTick)
                extra+=CunningEffect(victim,"Trip");
            else if(victim.RaceProps.IsFlesh)extra+=CunningEffect(victim,"Poison");
            if(rank>=11 && Caster.pather.Moving)extra+=CunningEffect(victim,"Withdraw");
            return;
        }
        if(rank<5 || cunningFirst=="Off")return;
        extra+=CunningEffect(victim,cunningFirst);
        if(rank>=11 && cunningSecond!=cunningFirst)extra+=CunningEffect(victim,cunningSecond);
    }
    int CunningEffect(Pawn victim,string mode){
        switch(mode){
            case "Withdraw":
                withdrawUntil=PowerTick+180;
                Invalidate();
                return -2;
            case "Trip":
                if(!RogueSave(victim,Ability.DEX,"Trip"))victim.GetComp<OriginComp>()?.ApplyControl(Condition.Prone,90,Caster);
                return -2;
            case "Poison":
                if(!victim.RaceProps.IsFlesh || victim.GetComp<OriginComp>() is not OriginComp target)return 0;
                float scale=target.Protection().Factor(DamageFamily.Poison);
                if(scale<=0)return 0;
                if(RogueSave(victim,Ability.CON,"Poison"))return -2;
                victim.stances?.stagger.StaggerFor((int)(360*scale),.5f);
                return PathIs(C.Rogue,13,"Assassin")?(int)(8*scale)-2:-2;
            case "Knock Out" when Build.Rank(C.Rogue)>=14:
                if(!RogueSave(victim,Ability.CON,"Knock Out"))victim.GetComp<OriginComp>()?.ApplyControl(Condition.Stunned,360,Caster);
                return -6;
            default:return 0;
        }
    }
    CombatAction CunningChoice(bool second){
        string selected=second?cunningSecond:cunningFirst;
        return new CombatAction{
            Id=second?"cunningSecond":"cunningFirst",Name=second?"Second trick":"Cunning Strike",
            Kind=TrayKind.Martial,Icon=second?49:FeatureArt.Attack,CanAuto=false,Count=selected,
            Description="Trade Sneak Attack damage for an effect on each eligible hit. A successful save still costs damage.\n"+
                (second?"Requires the first trick. ":"")+CunningModes[selected]+(PathIs(C.Rogue,13,"Assassin")?" Poison also adds 8 damage on a failed save.":""),
            Use=()=>Find.WindowStack.Add(ChoiceMenu.Create(CunningModes.Where(pair=>
                (pair.Key!="Knock Out" || Build.Rank(C.Rogue)>=14) && (pair.Key=="Off" || !second || pair.Key!=cunningFirst))
                .Select(pair=>new FloatMenuOption(DisplayText.Get((selected==pair.Key?"✓ ":"")+pair.Key+" · "+pair.Value),()=>{
                    if(second)cunningSecond=pair.Key;
                    else{
                        cunningFirst=pair.Key;
                        if(cunningSecond==cunningFirst || cunningFirst=="Off")cunningSecond="Off";
                    }
                })).ToList()))
        };
    }

    bool MercyHand=>PathIs(C.Monk,3,"Warrior of Mercy");
    int HandCapacity=>MercyHand?HeroCapacity(C.Monk):Math.Max(1,SaveMod(Ability.WIS));
    string HandPool=>MercyHand?"focus":"wholeness";
    int HandAmount=>Math.Max(1,(MercyHand && Build.Rank(C.Monk)>=11?16:8)+SaveMod(Ability.WIS));
    bool Physician=>PathIs(C.Monk,6,"Warrior of Mercy");
    bool HandPatient(Pawn p)=>p!=null && Friendly(p) && (p==Caster || MercyHand && InSight(Caster,p,1.5f)) &&
        (WorstWound(p)!=null || Physician && p.GetComp<OriginComp>()?.TouchCondition(false)==true);
    bool UseHealingHand(Pawn p){
        if(!ValidMartialUser || CastingSpell || handHealReady>PowerTick || !MercyHand && !PathIs(C.Monk,6,"Warrior of the Open Hand") ||
           Charges(HandPool,HandCapacity)==0 || !HandPatient(p))return false;
        bool healed=HealWounds(p,HandAmount);
        if(!(Physician && p.GetComp<OriginComp>()?.CleanTouch(false)==true) && !healed)return false;
        SpendCharge(HandPool,HandCapacity);
        handHealReady=PowerTick+360;
        SpellBursts.AccentAt(Signature.Hands,p,Caster);
        return true;
    }
    bool AutoReview(){
        if(AutoBurst())return true;
        if(!MercyHand && !PathIs(C.Monk,6,"Warrior of the Open Hand"))return false;
        string id=MercyHand?"mercyHand":"wholeness";
        if(handHealReady>PowerTick || !Auto(id,1,Charges(HandPool,HandCapacity)<=1))return false;
        bool Eligible(Pawn p)=>HandPatient(p) && (p.Downed || p.health.summaryHealth.SummaryHealthPercent<=.25f+.2f*(int)Mode(id));
        if(!MercyHand)return Eligible(Caster) && UseHealingHand(Caster);
        var target=GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,1.5f,true).OfType<Pawn>()
            .Where(Eligible).OrderByDescending(p=>p.Downed).ThenBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
        return target!=null && UseHealingHand(target);
    }
    IEnumerable<CombatAction> ReviewActions(){
        foreach(var ability in Disciplines())yield return ability;
        CombatAction Passive(string id,string name,int icon,string desc,bool enabled,Action flip,int timer=0)=>new(){
            Id=id,Name=name,Description=desc,Icon=icon,CanAuto=false,Toggle=true,
            Kind=id is "uncannyDodge" or "opportunity" or "searing" or "undying"?TrayKind.Reactions:TrayKind.Martial,
            Count=!enabled?"Off":id is "undying" or "searing"?Charges(id,1)+"/1":timer>PowerTick?Remaining(timer):"On",Use=()=>{flip();Invalidate();}
        };
        yield return Passive("opportunity","Opportunity Attack",FeatureArt.Attack,"While drafted and free to strike, make a melee attack when a visible foe leaves your reach. Shares your 6s reaction.",opportunityOn,()=>opportunityOn=!opportunityOn,reactionUntil);
        if(Patron("Celestial",14))yield return Passive("searing","Searing Vengeance",46,"Once per day, heal up to 40 fresh injury points when you or an ally within 12 cells falls in combat.",searingOn,()=>searingOn=!searingOn);
        if(PathIs(C.Paladin,15,"Oath of the Ancients"))yield return Passive("undying","Undying Sentinel",FeatureArt.Armor,"Once per day, avert a fatal combat wound.",undyingOn,()=>undyingOn=!undyingOn);
        if(PathIs(C.Fighter,3,"Champion"))yield return Passive("critical","Critical hit",FeatureArt.Champion,
            (ExtendedCritical.Enabled?$"CE melee critical chance increases by {(Fighter>=15?10:5)} percentage points. Other physical hits have a {CritChance}% chance to deal double damage. Critical hits grant +50% movement for 3s.":
            $"Physical hits have a {CritChance}% chance to deal double damage and grant +50% movement for 3s.")+
            (Fighter>=10?" Critical hits also grant +30% accuracy for 6s.":""),critOn,()=>critOn=!critOn);
        if(PathIs(C.Fighter,18,"Champion"))yield return Passive("survivor","Survivor",46,
            $"While awake at half health or less, heal up to {Math.Max(1,5+SaveMod(Ability.CON))} injury points every 6s.",survivorOn,()=>survivorOn=!survivorOn,survivorReady);
        if(Build.Rank(C.Rogue)>=5){
            yield return Passive("uncannyDodge","Uncanny Dodge",FeatureArt.Haste,"Spend your reaction to halve a visible foe’s physical hit of 10 or more damage. Recharges in 6s.",dodgeOn,()=>dodgeOn=!dodgeOn,reactionUntil);
            yield return CunningChoice(false);
            if(Build.Rank(C.Rogue)>=11)yield return CunningChoice(true);
        }
        if(PathIs(C.Rogue,17,"Assassin"))yield return Passive("deathStrike","Death Strike",51,
            "Double your Assassinate opener on a failed Constitution save. Requires Assassinate.",deathOn,()=>deathOn=!deathOn,openerReady);
        if(PathIs(C.Monk,11,"Warrior of the Open Hand"))yield return Passive("fleetStep","Fleet Step",FeatureArt.Haste,
            "Move 75% faster during Flurry of Blows. Does not stack with Step of the Wind.",fleetOn,()=>fleetOn=!fleetOn);
        if(!MercyHand && !PathIs(C.Monk,6,"Warrior of the Open Hand"))yield break;
        int left=Charges(HandPool,HandCapacity);
        yield return new CombatAction{
            Id=MercyHand?"mercyHand":"wholeness",Name=MercyHand?"Hand of Healing":"Wholeness of Body",
            Kind=TrayKind.Martial,Icon=46,CanReserve=true,Count=$"{left}/{HandCapacity}",
            Description=$"Heal up to {HandAmount} injury points on yourself"+(MercyHand?" or an adjacent ally for 1 Focus.":".")+" Recharges in 6s.\n"+(Physician?PhysicianText+"\n":"")+ChargeForecast(HandPool),
            Disabled=!ValidMartialUser || CastingSpell?"Unavailable":left==0?"No uses left":handHealReady>PowerTick?"Ready in "+Remaining(handHealReady):
                !MercyHand && !HandPatient(Caster)?"No fresh injuries":null,
            Policy="Heal at or below 45 / 65 / 85% health."+(MercyHand?" Prioritize downed allies.":""),
            Use=()=>{
                if(!MercyHand){UseHealingHand(Caster);return;}
                Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,canTargetSelf=true,
                    validator=t=>HandPatient(t.Thing as Pawn)},t=>UseHealingHand(t.Thing as Pawn));
            }
        };
    }
}
