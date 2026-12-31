using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    const string GiantGift="rrGiantGift",GiantSize="rrGiantSize",SkyFlight="rrSkyFlight",
        Revelation="rrRevelation",AngelicTouch="rrAngelicTouch",BreathWeapon="rrBreathWeapon";
    int giantReady,giantEnd,angelEnd,angelNext,breathReadyAt,flightReady;
    string revealed;
    void ExposeGiants(){
        Scribe_Values.Look(ref giantReady,"rrGiantReady");
        Scribe_Values.Look(ref giantEnd,"rrGiantEnd");
        Scribe_Values.Look(ref angelEnd,"rrAngelEnd");
        Scribe_Values.Look(ref angelNext,"rrAngelNext");
        Scribe_Values.Look(ref revealed,"rrRevealed");
        Scribe_Values.Look(ref breathReadyAt,"rrBreathAt");
        Scribe_Values.Look(ref flightReady,"rrFlightAt");
    }
    int HeritageBonus=>Math.Max(2,Proficiency);
    int HeritageLevel=>build?.Level??0;
    bool GiantBody=>giantEnd>PowerTick && HasHeritage("Goliath") && !HasForm;
    bool Revealing=>angelEnd>PowerTick && HasHeritage("Aasimar") && !HasForm;
    internal float GiantScale=>GiantBody?1.22f:1f;
    internal double GiantFactor(string stat)=>stat switch{
        "MeleeDamageFactor" when GiantBody=>1.4,
        "MoveSpeed" when GiantBody=>1.25,
        "CarryingCapacity" when GiantBody=>1.5,
        _=>1
    };
    static D DragonElement(string choice)=>choice switch{
        "Blue" or "Bronze"=>D.Lightning,"White" or "Silver"=>D.Cold,
        "Black" or "Copper"=>D.Acid,"Green"=>D.Poison,_=>D.Fire
    };
    internal D GiantResistance=>!ExternalHeritage && HasHeritage("Dragonborn")?DragonElement(Lineage("Dragonborn")):D.Unknown;
    static string GiantName(string lineage)=>lineage switch{
        "Cloud"=>"Cloud’s Jaunt","Stone"=>"Stone’s Endurance","Hill"=>"Hill’s Tumble",
        "Fire"=>"Fire’s Burn","Frost"=>"Frost’s Chill",_=>"Storm’s Thunder"
    };
    internal static string GiantDescription(string name,string lineage)=>name switch{
        "Goliath"=>GiantName(lineage)+" · "+(lineage switch{
            "Cloud"=>"Teleport up to 12 cells in sight.",
            "Fire"=>"Ignite your next weapon strike for 20 extra fire damage.",
            "Frost"=>"Your next weapon strike deals 14 cold damage and slows the target for 4 seconds.",
            "Hill"=>"Your next weapon strike staggers and stuns its target for 2 seconds."+(ForceSaves?" Strength negates.":""),
            "Stone"=>"Reduce an incoming attack by 24 plus twice your Constitution modifier.",
            _=>"Strike an attacker within 12 cells for 20 thunder damage."
        }),
        "Aasimar"=>"Light illuminates an area. Healing Hands mends wounds by touch. At level 3, Celestial Revelation grants a bonus strike every 6 seconds and "+
            (lineage switch{"Heavenly Wings"=>"short outdoor flights.","Inner Radiance"=>"a burst of radiant damage.","Necrotic Shroud"=>"a wave of fear.",_=>"a celestial transformation."}),
        "Dragonborn"=>"Ember scales resist "+DragonElement(lineage).ToString().ToLowerInvariant()+". With the breath gene, exhale the same element.\n"+
            (lineage=="Red"?"RR_BreathSpew":LineBreath(lineage)?"RR_BreathLine":"RR_BreathCone").Translate(),
        _=>""
    };
    string GiantProblem(string id,int max,int ready=0,bool violent=false){
        if(!Caster.Spawned || !HeritageReady || HasForm || Caster.stances?.stunner?.Stunned==true)return "Unavailable in this state.";
        if(violent && Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence.";
        if(ready>PowerTick)return "Ready in "+Remaining(ready);
        return Charges(id,max)>0?null:"No uses left.";
    }
    static bool ViolentGift(string gift)=>gift is not ("Cloud" or "Stone");
    bool GiantEnemy(Pawn foe,int range)=>foe!=null && foe!=Caster && Caster.Spawned && foe.Spawned && !foe.Dead && !foe.Downed &&
        foe.Map==Caster.Map && foe.HostileTo(Caster) && !foe.Position.Fogged(foe.Map) && InSight(Caster,foe,range);
    CombatAction RacialAction(string id,string name,string text,int icon,int max,string problem,Action cast,string policy=null, bool reaction=false)
        =>new CombatAction{
            Id=id,Name=name,Kind=reaction?TrayKind.Reactions:TrayKind.Martial,Icon=icon,
            Count=$"{Charges(id,max)}/{max}",Description=text+"\n"+ChargeForecast(id),Use=cast,
            Disabled=problem,CanAuto=policy!=null,Policy=policy,CanReserve=policy!=null && max>1
        };
    bool EnlargeGiant(){
        if(!HasHeritage("Goliath") || HeritageLevel<5 || GiantProblem(GiantSize,1)!=null || !SpendCharge(GiantSize,1))return false;
        giantEnd=PowerTick+3600;
        Invalidate();SpellBursts.AncestryAt(Caster,"Goliath");
        return true;
    }
    bool SkyBound=>Revealing && revealed=="Heavenly Wings";
    bool CanSkyMove(bool cloud,IntVec3 c){
        var map=Caster.Map;
        if(map==null || !HeritageReady || HasForm || Caster.carryTracker?.CarriedThing!=null || Caster.stances.FullBodyBusy ||
            !c.InBounds(map) || c.IsForbidden(Caster))return false;
        if(cloud)return HasHeritage("Goliath") && Lineage("Goliath")=="Cloud" &&
            GiantProblem(GiantGift,HeritageBonus,giantReady)==null && Caster.Position.InHorDistOf(c,12) &&
            c.Standable(map) && !c.Fogged(map) && c.GetFirstPawn(map)==null && !c.ContainsStaticFire(map) &&
            GenSight.LineOfSight(Caster.Position,c,map,true) && !SealedArrival(map,c);
        return (SkyBound || HasHeritage("Dragonborn") && HeritageLevel>=5 && Charges(SkyFlight,HeritageBonus)>0) &&
            !DragonRiding.Riding(Caster) && flightReady<=PowerTick && !Caster.Position.Roofed(map) && DragonBody.Landing(Caster,c);
    }
    void SkyMove(bool cloud){
        Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
            validator=t=>t.Map==Caster.Map && CanSkyMove(cloud,t.Cell)
        },t=>{
            if(!CanSkyMove(cloud,t.Cell))return;
            if(cloud){
                if(!SpendCharge(GiantGift,HeritageBonus))return;
                giantReady=PowerTick+360;
                TravelBySpell("rrGiantGift",Caster,t.Cell);
            }else{
                if(!SkyBound && !SpendCharge(SkyFlight,HeritageBonus))return;
                flightReady=PowerTick+360;
                DragonBody.Launch(Caster,t.Cell);
            }
        },t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,cloud?12:15);});
    }
    bool HealingHandsTarget(Pawn ally)=>ally!=null && Caster.Spawned && ally.Spawned && ally.Map==Caster.Map && ally.Position.InHorDistOf(Caster.Position,1.5f) &&
        HasHeritage("Aasimar") && GiantProblem(AngelicTouch,1)==null && Friendly(ally) &&
        InSight(Caster,ally,1.5f) && Creatures.Of(ally).CanHeal && WorstWound(ally)!=null;
    bool GiveHealingHands(Pawn ally){
        if(!HealingHandsTarget(ally) || !HealWounds(ally,6*HeritageBonus))return false;
        SpendCharge(AngelicTouch,1);SpellBursts.AccentAt(Signature.Hands,ally,Caster);return true;
    }
    bool RevealAngel(){
        if(!HasHeritage("Aasimar") || HeritageLevel<3 || GiantProblem(Revelation,1,0,true)!=null || !SpendCharge(Revelation,1))return false;
        revealed=Lineage("Aasimar");
        angelEnd=PowerTick+3600;
        SpellBursts.AncestryAt(Caster,revealed);
        if(revealed!="Heavenly Wings"){
            foreach(var foe in PrayerEnemies(Caster,4)){
                if(revealed=="Inner Radiance")PrayerHit(foe,"radiantStrike",RadiantDamage,6*HeritageBonus);
                else foe.GetComp<OriginComp>()?.AffectMind(Caster,true,360,8+HeritageBonus+SaveMod(Ability.CHA),"Necrotic Shroud",false);
            }
        }
        return true;
    }
    static bool LineBreath(string lineage)=>lineage is "Blue" or "Black" or "Silver" or "Brass";
    int BreathReach=>LineBreath(Lineage("Dragonborn"))?12:9;
    int BreathPower=>12+6*(HeritageLevel>=17?3:HeritageLevel>=11?2:HeritageLevel>=5?1:0);
    int BreathDC=>8+HeritageBonus+SaveMod(Ability.CON);
    bool NativeBreath=>ReplacesFire;
    bool BreathAim(Pawn p)=>GiantEnemy(p,BreathReach) && p.Position!=Caster.Position &&
        (GiantResistance!=D.Poison || p.RaceProps.IsFlesh && p.GetStatValue(StatDefOf.ToxicResistance)<1 &&
            p.GetComp<OriginComp>()?.VenomFactor!=0);
    bool UnleashBreath(IntVec3 p){
        if(!NativeBreath || GiantProblem(BreathWeapon,HeritageBonus,breathReadyAt,true)!=null || p==Caster.Position || !p.InBounds(Caster.Map) ||
            !SpendCharge(BreathWeapon,HeritageBonus))return false;
        breathReadyAt=PowerTick+360;
        var element=GiantResistance;
        var foes=PrayerEnemies(Caster,BreathReach).Where(BreathAim).ToArray();
        bool line=BreathReach==12;
        SpellBursts.BreathAt(Caster,p,element,line,BreathReach);
        int dc=BreathDC;
        string name=BreathName(element);
        int Resolve(Pawn foe,int power){
            bool saved=foe.GetComp<OriginComp>()?.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.DEX,dc,name)==true;
            return SaveDamage(foe,Ability.DEX,power,saved);
        }
        if(element!=D.Acid)DragonBody.Exhale(Caster,p,foes,BreathPower,element,line,Resolve);
        else{
            var axis=p-Caster.Position;
            foreach(var foe in foes)if(foe.Spawned && !foe.Dead && foe.Map==Caster.Map &&
                DragonBody.InBreath(axis,foe.Position-Caster.Position,line)){
                CombatFeedback.Play(BattleCue.Venom,foe.DrawPos,foe.Map,false);
                int amount=Resolve(foe,BreathPower);
                if(amount>0)foe.TakeDamage(new DamageInfo(DefDatabase<DamageDef>.GetNamed("AcidBurn"),amount,.35f,-1,Caster));
            }
        }
        return true;
    }
    bool GiftEnabled(string lineage,int sensitivity){
        if(!HasHeritage("Goliath") || Lineage("Goliath")!=lineage ||
            GiantProblem(GiantGift,HeritageBonus,giantReady,ViolentGift(lineage))!=null ||
            !Auto(GiantGift,sensitivity,Charges(GiantGift,HeritageBonus)==1))return false;
        if(!SpendCharge(GiantGift,HeritageBonus))return false;
        giantReady=PowerTick+360;
        return true;
    }
    void GiantIncoming(ref DamageInfo hit,ref bool absorbed){
        if(absorbed || hit.Amount<=0 || hit.Instigator is not Pawn enemy || giantReady>PowerTick ||
            reactionUntil>PowerTick || Mode(GiantGift)==AutoMode.Off || !HasHeritage("Goliath") || !enemy.HostileTo(Caster))return;
        string gift=Lineage("Goliath");
        if(gift is not ("Storm" or "Stone") || gift=="Storm" && !GiantEnemy(enemy,12) ||
            !GiftEnabled(gift,ParryMinimum(hit.Amount)))return;
        reactionUntil=PowerTick+360;
        if(gift=="Stone"){
            float remainder=hit.Amount-Math.Max(1,24+2*SaveMod(Ability.CON));
            hit.SetAmount(Math.Max(0,remainder));
            absorbed=remainder<=0;
            SpellBursts.AccentAt(Signature.Stone,Caster);
        }else{
            SpellBursts.AccentAt(Signature.Thunder,enemy);
            PrayerHit(enemy,"shatter",DamageDefOf.Blunt,20);
        }
    }
    void GiantStrike(Pawn victim){
        if(angelEnd<=PowerTick && Mode(GiantGift)==AutoMode.Off)return;
        if(!HeritageReady || HasForm || victim==null || !victim.Spawned || victim.Dead || victim.Downed ||
            Caster.Map!=victim.Map || !victim.HostileTo(Caster))return;
        if(Revealing && angelNext<=PowerTick){
            angelNext=PowerTick+360;
            bool dark=revealed=="Necrotic Shroud";
            PrayerHit(victim,dark?"mercyHarm":"radiantStrike",dark?NecroticDamage:RadiantDamage,3*HeritageBonus);
        }
        if(giantReady>PowerTick || !victim.Spawned || victim.Dead || victim.Downed || !HasHeritage("Goliath"))return;
        string gift=Lineage("Goliath");
        if(gift is not ("Fire" or "Frost" or "Hill") || gift=="Hill" && victim.stances.stunner.Stunned)return;
        float health=victim.health.summaryHealth.SummaryHealthPercent;
        if(!GiftEnabled(gift,health>=.8f?1:health>=.5f?2:3))return;
        if(gift=="Fire"){
            SpellBursts.AccentAt(Signature.Ember,victim);
            victim.TakeDamage(new DamageInfo(DamageDefOf.Burn,20,.35f,-1,Caster));
        }else if(gift=="Frost"){
            SpellBursts.AccentAt(Signature.Rime,victim);
            var result=victim.TakeDamage(new DamageInfo(DefDatabase<DamageDef>.GetNamed("RR_FreezingBreath"),14,.35f,-1,Caster));
            if(result.totalDamageDealt>0 && victim.Spawned && !victim.Dead)victim.stances.stagger.StaggerFor(240,.5f);
        }else{
            if(victim.GetComp<OriginComp>()?.ResistsForce(this,GiantName(gift))==true)return;
            SpellBursts.AccentAt(Signature.Tumble,victim);
            victim.stances.stunner.StunFor(120,Caster);
            victim.stances.stagger.StaggerFor(120,.35f);
        }
    }
    void HeritageTarget(Func<Pawn,bool> valid,Action<Pawn> use,int range){
        Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetPawns=true,canTargetBuildings=false,validator=t=>valid(t.Thing as Pawn)
        },t=>{if(valid(t.Pawn))use(t.Pawn);},t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,range);});
    }
    static string BreathName(D element)=>"RR_BreathName".Translate(DisplayText.Get(element.ToString()));
    IEnumerable<CombatAction> GiantActions(){
        if(HasHeritage("Aasimar")){
            yield return RacialAction(AngelicTouch,"Healing Hands",$"Touch yourself or an adjacent ally to heal up to {6*HeritageBonus} wound severity.",
                46,1,GiantProblem(AngelicTouch,1),()=>HeritageTarget(HealingHandsTarget,p=>GiveHealingHands(p),1),
                "Heal a nearby ally or yourself below 40 / 60 / 80% health.");
            if(HeritageLevel>=3){
                string form=Lineage("Aasimar");
                string extra=form switch{
                    "Heavenly Wings"=>"Soar up to 15 cells outdoors every 6 seconds.",
                    "Inner Radiance"=>$"Deal {6*HeritageBonus} radiant damage to enemies within 4 cells on activation.",
                    _=>"Enemies within 4 cells must make a Wisdom save or flee for 6 seconds."
                };
                var damage=form=="Necrotic Shroud"?D.Necrotic:D.Radiant;
                yield return RacialAction(Revelation,"Celestial Revelation · "+form,
                    DisplayText.Get(extra)+" "+"RR_RevelationStrikes".Translate(3*HeritageBonus,
                        DisplayText.Get(damage.ToString()).ToLowerInvariant()),
                    FeatureArt.Boon,1,GiantProblem(Revelation,1,angelEnd,true),()=>RevealAngel(),
                    "RR_RevelationTrigger".Translate(form=="Heavenly Wings"?12:4));
            }
        }
        if(SkyBound || HasHeritage("Dragonborn") && HeritageLevel>=5){
            bool wings=SkyBound;
            yield return new CombatAction{
                Id=SkyFlight,Name=wings?"Heavenly Wings":"Draconic Flight",Kind=TrayKind.Martial,
                Icon=FeatureArt.Haste,Count=wings?Remaining(angelEnd):$"{Charges(SkyFlight,HeritageBonus)}/{HeritageBonus}",
                Description="Fly up to 15 cells over open ground. Recharges in 6 seconds."+(wings?"":"\n"+ChargeForecast(SkyFlight)),
                CanAuto=false,Disabled=!Caster.Spawned || Caster.Position.Roofed(Caster.Map)?"Move outdoors.":
                    DragonRiding.Riding(Caster)?"Dismount before taking flight.":GiantProblem(SkyFlight,wings?int.MaxValue:HeritageBonus,flightReady),Use=()=>SkyMove(false)
            };
        }
        if(NativeBreath){
            var element=GiantResistance;
            string shape=(BreathReach==12?"RR_BreathLine":"RR_BreathCone").Translate();
            string effect=element==D.Poison?"RR_BreathPoison".Translate(BreathPower,BreathDC):
                "RR_BreathDamage".Translate(BreathPower,DisplayText.Get(element.ToString()),BreathDC);
            yield return RacialAction(BreathWeapon,BreathName(element),shape+" "+effect,
                FeatureArt.Fireball,HeritageBonus,GiantProblem(BreathWeapon,HeritageBonus,breathReadyAt,true),
                ()=>DragonBody.Aim(Caster,Caster,BreathReach,BreathReach==12,
                    ()=>NativeBreath && GiantProblem(BreathWeapon,HeritageBonus,breathReadyAt,true)==null,p=>UnleashBreath(p)),"Aim at the group with the most enemies. Requires 3 / 2 / 1 targets.");
        }
        if(!HasHeritage("Goliath"))yield break;
        string gift=Lineage("Goliath");
        if(gift=="Cloud")yield return RacialAction(GiantGift,GiantName(gift),"Teleport up to 12 cells in sight. Recharges in 6 seconds.",
            FeatureArt.Haste,HeritageBonus,GiantProblem(GiantGift,HeritageBonus,giantReady),()=>SkyMove(true));
        else{
            bool reaction=gift is "Stone" or "Storm";
            var action=RacialAction(GiantGift,GiantName(gift),GiantDescription("Goliath",gift)+
                "\nClick to enable or disable automatic use while drafted. Recharges in 6 seconds.",
                reaction?FeatureArt.Armor:FeatureArt.Attack,HeritageBonus,null,
                ()=>SetMode(GiantGift,Mode(GiantGift)==AutoMode.Off?AutoMode.Balanced:AutoMode.Off),
                reaction?"React to attacks of 20 / 12 / 5 damage or more.":"Strike enemies above 80% health / above 50% / at any health.",reaction);
            if(giantReady>PowerTick)action.Count=Remaining(giantReady);
            yield return action;
        }
        if(HeritageLevel>=5)yield return RacialAction(GiantSize,"Large Form",
            "For 60 seconds grow larger, deal 40% more melee damage, move 25% faster and carry 50% more.",
            FeatureArt.Surge,1,GiantProblem(GiantSize,1,giantEnd),()=>EnlargeGiant(),
            "Grow when an enemy comes within 2 / 4 / 8 cells.");
    }
    bool AutoGiants(){
        if(!HeritageReady || HasForm)return false;
        if(Auto(AngelicTouch,1,true) && HasHeritage("Aasimar") && Charges(AngelicTouch,1)>0){
            var patient=Caster.Map.mapPawns.AllPawnsSpawned.Where(HealingHandsTarget)
                .OrderBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
            if(patient!=null && patient.health.summaryHealth.SummaryHealthPercent<=.2f+.2f*(int)Mode(AngelicTouch) && GiveHealingHands(patient))return true;
        }
        if(Auto(Revelation,1,true) && HasHeritage("Aasimar") && HeritageLevel>=3 && Charges(Revelation,1)>0 &&
            PrayerEnemies(Caster,Lineage("Aasimar")=="Heavenly Wings"?12:4).Length>=4-(int)Mode(Revelation) && RevealAngel())return true;
        if(Auto(GiantSize,1,true) && HasHeritage("Goliath") && HeritageLevel>=5 && Charges(GiantSize,1)>0 &&
            PrayerEnemies(Caster,1<<(int)Mode(GiantSize)).Length>0 && EnlargeGiant())return true;
        if(!Auto(BreathWeapon,1,Charges(BreathWeapon,HeritageBonus)==1) || !NativeBreath ||
            GiantProblem(BreathWeapon,HeritageBonus,breathReadyAt,true)!=null)return false;
        var candidates=PrayerEnemies(Caster,BreathReach).Where(BreathAim).ToArray();
        Pawn target=null;
        int best=3-(int)Mode(BreathWeapon);
        bool line=BreathReach==12;
        foreach(var aim in candidates){
            int count=candidates.Count(p=>DragonBody.InBreath(aim.Position-Caster.Position,p.Position-Caster.Position,line));
            if(count>best){target=aim;best=count;}
        }
        return target!=null && UnleashBreath(target.Position);
    }
}
