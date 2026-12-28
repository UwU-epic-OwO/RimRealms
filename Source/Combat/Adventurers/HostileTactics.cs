using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int raidStunSafeUntil;
    internal bool DelegateReaction(string id,int minimum,bool last,int spending)=>
        spending>=minimum && (spending>1 || !last) &&
        (id=="paladinSmite" ? spending>1 && (spending==3 || !last) :
         id=="precision" ? ArmedPrecision :
         id is "parry" or "indomitable" or "deflect" or "wardingFlare" or "cutting" or "psiField" or
            "stunningStrike" or "psiStrike");
    internal bool DelegateMartial(Pawn foe,int spending){
        if(spending is <1 or >3 || !Caster.Drafted || !Caster.IsPlayerControlled || !Ready ||
            Caster.stances.stunner.Stunned || CastingSpell || foe==null || !foe.Spawned || foe.Map!=Caster.Map ||
            foe.Dead || foe.Downed || foe.IsPrisoner || !foe.HostileTo(Caster) || !CanPerceive(foe) ||
            foe.Position.Fogged(Caster.Map) || foe.GetComp<OriginComp>()?.Controlled(Condition.Veiled)==true)return false;
        int distance=Caster.Position.DistanceToSquared(foe.Position);
        if(distance>24*24 || !GenSight.LineOfSight(Caster.Position,foe.Position,Caster.Map,true))return false;
        return MartialTactics(foe,distance,spending,true);
    }
    System.Collections.Generic.IEnumerable<Pawn> MartialAllies()=>HostileAdventurer
        ?Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction):Caster.Map.mapPawns.FreeColonistsSpawned;

    bool RaidWarPriest(Pawn foe,int rangeSquared){
        if(guidedUntil<=PowerTick && rangeSquared<=225 && Blocked("guidedStrike")==null &&
            MartialAllies().Any(p=>p!=Caster && !p.Downed && !p.IsPrisoner && InSight(Caster,p,9)) &&
            Immediate("guidedStrike"))return true;
        // Restrict bonus ranged attacks to ordinary single-projectile weapons.
        var verb=Caster.equipment?.PrimaryEq?.PrimaryVerb;
        if(verb!=null && !verb.IsMeleeAttack && (!ExtendedCombat.FiresProjectile(verb) ||
            !ExtendedCombat.Loaded(verb) || verb.BurstShotCount!=1 || ExtendedCombat.Ammunition(verb)?.projectile?.explosionRadius!=0 ||
            !SafeShot(foe,false)))return false;
        return ExtraSwing("warpriest",foe);
    }

    // Raiders use their own decisions. Never write to the player's passive or autocast settings.
    bool AdventurerTactics(Pawn closest,int best){
        if(!HostileAdventurer || !Ready || CastingSpell || closest==null)return false;
        bool moving=Caster.pather.Moving;
        bool hurt=recentCombat>=0 && PowerTick-recentCombat<=300;
        bool inReach=best<=2;
        bool threatened=inReach || hurt || FightingUs(closest);
        if(threatened && !moving && PathIs(C.Druid,14,"Land") && SanctuaryUntil()<=PowerTick &&
            PlaceSanctuary(Caster.Position))return true;
        if(best<=64 && School("Bladesinger") && StartSong())return true;
        if(best<=25 && School("Enchanter") && WizardGaze(closest))return true;
        if(best<=324 && OccultRaid(closest,threatened))return true;
        return MartialTactics(closest,best,3);
    }
    bool MartialTactics(Pawn closest,int best,int spending,bool delegated=false){
        bool moving=Caster.pather.Moving;
        bool hurt=recentCombat>=0 && PowerTick-recentCombat<=300;
        bool inReach=best<=2;
        bool threatened=inReach || hurt || FightingUs(closest);
        bool cautious=spending==1;
        if(cautious && !threatened && RecentTarget(Caster)!=closest)return false;
        // A conservative pawn keeps the last charge of each pool. An ability
        // powered only by a cooldown (Cunning Action, for example) is still useful.
        bool CanSpend(int left,int cost=1)=>left>=cost+(cautious?1:0);
        bool Wounded(Pawn p)=>WorstWound(p) is Hediff_Injury h && (h.Severity>=(cautious?10:spending==2?6:4) || BleedingPatient(p));
        bool Eligible(Pawn p)=>delegated?!p.IsPrisoner && !p.Downed && !p.Dead && p.HostileTo(Caster) &&
            !p.Position.Fogged(Caster.Map) && CanPerceive(p):AdventurerFoe(p);
        if(BarbarianRank>0){
            if(Zeal(3) && Wounded(Caster) && CanSpend(Charges("godsHeal",GodsCapacity)) && GodsHeal())return true;
            if(FocusFree && !Raging && best<=(cautious?2:spending==2?16:81) &&
                CanSpend(Charges("rage",HeroCapacity(C.Barbarian))) && TryHero(C.Barbarian))return true;
            if(!cautious && Raging && Zeal(10) && Charges("zealPresence",1)>0 && ZealAllies().Any(a=>a!=this) && ZealPresence())return true;
        }
        if(Fighter>0){
            if(Wounded(Caster) && CanSpend(Charges("wind",HeroCapacity(C.Fighter))) && TryHero(C.Fighter))return true;
            var verb=Caster.equipment?.PrimaryEq?.PrimaryVerb;
            bool ranged=!inReach && verb!=null && !verb.IsMeleeAttack && ExtendedCombat.Loaded(verb) && verb.CanHitTarget(closest);
            if(BattleMaster && !ArmedPrecision && CanSpend(DiceLeft)){
                // Keep a die for Parry when pressed. Prefer a prepared rifle
                // shot over a throw, but keep Quick Toss for a closing foe.
                if((inReach && DiceLeft>1 || ranged && SafeShot(closest,false)) && Immediate("precision",delegated))return true;
                if(!inReach && best<=64 && SafeShot(closest,false) && Toss(closest))return true;
            }
            if(Fighter>=2 && CanSpend(Balance("surge")) &&
                (inReach || ranged || moving && best<=81 || threatened && moving) && Immediate("surge"))return true;
            if(Fighter>=5 && moving && threatened && surgeUntil<=PowerTick &&
                Charges("wind",HeroCapacity(C.Fighter))>1 && StartTechnique(Shift))return true;
        }
        if(build.Rank(C.Monk)>=2){
            if(Wounded(Caster) && CanSpend(Charges(HandPool,HandCapacity)) && UseHealingHand(Caster))return true;
            if(MercyHand && handHealReady<=PowerTick && CanSpend(Charges(HandPool,HandCapacity))){
                foreach(var ally in GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,1.5f,true).OfType<Pawn>())
                    if(ally!=Caster && !ally.IsPrisoner && Friendly(ally) && Wounded(ally) &&
                        !RaidReserved(ally,"word") && UseHealingHand(ally))return true;
            }
            if(TrainedElement && !inReach && BurstTarget(closest) && Charges("focus",HeroCapacity(C.Monk))>=3){
                var targets=BurstVictims(closest.Position).ToArray();
                if(targets.Length>=(cautious?3:2) && targets.All(Eligible) && BurstAt(closest))return true;
            }
            if(!delegated && moving && !inReach && best>=9 && !Caster.stances.FullBodyBusy && PathIs(C.Monk,6,"Warrior of Shadow") &&
                shadowReady<=PowerTick && MonkAgile && DimCell)
                foreach(var offset in GenAdj.AdjacentCells){
                    var landing=closest.Position+offset;
                    if(landing.InBounds(Caster.Map) && ShadowStep(landing))return true;
                }
            int focus=Charges("focus",HeroCapacity(C.Monk));
            if(CanSpend(focus) && threatened && Caster.health.summaryHealth.SummaryHealthPercent<.6f && StartTechnique(Defense))return true;
            if(inReach && CanSpend(focus) && TryHero(C.Monk))return true;
            if(!inReach && best<=100 && PathIs(C.Monk,3,"Warrior of the Mystic Arts") &&
                Charges("focus",HeroCapacity(C.Monk))>2 && DistantPalm(closest))return true;
            if(!inReach && moving && best<=144 && Charges("focus",HeroCapacity(C.Monk))>1 &&
                !Running(C.Monk) && StartTechnique(Step))return true;
            if(threatened && CanSpend(focus) && (hurt || Caster.health.summaryHealth.SummaryHealthPercent<.8f) && StartTechnique(Defense))return true;
        }
        if(build.Rank(C.Rogue)>=2){
            if(!cautious && Soulknife && moving && !inReach && (hurt || best<=144) && !PsychicHidden && UsePsychicVeil())return true;
            if((moving && best<=144 || threatened) && TryHero(C.Rogue,evasive:threatened))return true;
        }
        if(RangerLevel>0){
            if(RangerLevel>=14 && !inReach && threatened && CanSpend(Charges("natureVeil",VeilMax)) && ReviewUse("natureVeil"))return true;
            if((FocusFree || MarkActive && !LivePrey) && MarkProblem()==null &&
                (MarkActive || (FavoredLeft>0?CanSpend(FavoredLeft):!cautious && SlotsLeft(1)>(spending==2?1:0)))){
                Pawn priority=RecentTarget(Caster) ?? Caster.mindState?.enemyTarget as Pawn;
                if(!delegated && priority!=null && AdventurerFoe(priority) && MarkPrey(priority))return true;
                if(MarkPrey(closest))return true;
            }
            if(RangerLevel>=10 && Caster.needs?.rest?.CurLevel<.35f && TryHero(C.Ranger))return true;
        }
        if(KnightRank>0){
            if(spending==3 && KnightRank>=20 && best<=144 && OathProblem()==null){
                OathAction().Use();
                return true;
            }
            if(HeroProblem(C.Paladin)==null){
                var patient=GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,1.5f,true).OfType<Pawn>()
                    .Where(p=>!p.IsPrisoner && HeroTarget(C.Paladin,p) && Wounded(p) && !RaidReserved(p,"cure"))
                    .OrderByDescending(p=>p.Downed).ThenBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
                int left=Charges("hands",HeroCapacity(C.Paladin));
                if(patient!=null && CanSpend(left) && TryHero(C.Paladin,patient,CanSpend(left,5)?5:1))return true;
            }
            if(KnightRank>=3 && best<=144 && CanSpend(Charges("paladinChannel",PledgeMax)) && (Oath switch{
                DevotionOath=>ReviewUse("sacredBlade"),
                GloryOath=>ReviewUse("peerless"),
                GenieOath=>ReviewUse("xmEfreet"),
                AncientsOath=>best<=16 && ReviewArea("rootsOath").All(Eligible) && ReviewUse("rootsOath"),
                VengeanceOath=>ReviewUse("vowFoe",closest),
                _=>false
            }))return true;
        }
        if(!cautious && best<=144 && RaidDivinePower(closest))return true;
        if(!cautious && WarCleric && RaidWarPriest(closest,best))return true;
        if(build.Rank(C.Bard)>0 && CanSpend(SongLeft) && HeroProblem(C.Bard)==null){
            var ally=Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)
                .Where(p=>p!=Caster && !p.Downed && !p.IsPrisoner && p.Awake() && HeroTarget(C.Bard,p))
                .OrderByDescending(p=>RecentTarget(p)!=null).ThenBy(p=>p.Position.DistanceToSquared(closest.Position)).FirstOrDefault();
            return ally!=null && TryHero(C.Bard,ally);
        }
        return build.Rank(C.Sorcerer)>=3 && (threatened || best<=100) && TryHero(C.Sorcerer);
    }
}
