using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int raidStunSafeUntil;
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
        bool Wounded(Pawn p)=>WorstWound(p) is Hediff_Injury h && (h.Severity>=4 || BleedingPatient(p));
        if(BarbarianRank>0){
            if(FocusFree && !Raging && best<=81 && TryHero(C.Barbarian))return true;
            if(Zeal(3) && Wounded(Caster) && GodsHeal())return true;
            return Raging && Zeal(10) && Charges("zealPresence",1)>0 && ZealAllies().Any(a=>a!=this) && ZealPresence();
        }
        if(Fighter>0){
            if(Wounded(Caster) && TryHero(C.Fighter))return true;
            if(BattleMaster && !ArmedPrecision && DiceLeft>0){
                if(!inReach && best<=64 && SafeShot(closest,false) && Toss(closest))return true;
                if((inReach || Caster.equipment?.Primary?.def.IsRangedWeapon==true && SafeShot(closest,false)) &&
                    (!inReach || DiceLeft>1) && Immediate("precision"))return true;
            }
            if(Fighter>=2 && inReach && ExtraSwing("surge",closest))return true;
            return Fighter>=5 && moving && threatened && Charges("wind",HeroCapacity(C.Fighter))>1 && StartTechnique(Shift);
        }
        if(build.Rank(C.Monk)>=2){
            if(Wounded(Caster) && UseHealingHand(Caster))return true;
            if(MercyHand && handHealReady<=PowerTick && Charges(HandPool,HandCapacity)>0){
                foreach(var ally in GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,1.5f,true).OfType<Pawn>())
                    if(ally!=Caster && !ally.IsPrisoner && Friendly(ally) && Wounded(ally) &&
                        !RaidReserved(ally,"word") && UseHealingHand(ally))return true;
            }
            if(TrainedElement && !inReach && BurstTarget(closest) && Charges("focus",HeroCapacity(C.Monk))>=3){
                var targets=BurstVictims(closest.Position).ToArray();
                if(targets.Length>=2 && targets.All(AdventurerFoe) && BurstAt(closest))return true;
            }
            if(moving && !inReach && best>=9 && !Caster.stances.FullBodyBusy && PathIs(C.Monk,6,"Warrior of Shadow") &&
                shadowReady<=PowerTick && MonkAgile && DimCell)
                foreach(var offset in GenAdj.AdjacentCells){
                    var landing=closest.Position+offset;
                    if(landing.InBounds(Caster.Map) && ShadowStep(landing))return true;
                }
            if(inReach && TryHero(C.Monk))return true;
            if(!inReach && best<=100 && PathIs(C.Monk,3,"Warrior of the Mystic Arts") &&
                Charges("focus",HeroCapacity(C.Monk))>2 && DistantPalm(closest))return true;
            if(!inReach && moving && best<=144 && Charges("focus",HeroCapacity(C.Monk))>1 &&
                !Running(C.Monk) && StartTechnique(Step))return true;
            return threatened && (hurt || Caster.health.summaryHealth.SummaryHealthPercent<.8f) && StartTechnique(Defense);
        }
        if(build.Rank(C.Rogue)>=2){
            if(Soulknife && moving && !inReach && (hurt || best<=144) && !PsychicHidden && UsePsychicVeil())return true;
            return (moving && best<=144 || threatened) && TryHero(C.Rogue,evasive:threatened);
        }
        if(RangerLevel>0){
            if(RangerLevel>=14 && !inReach && threatened && ReviewUse("natureVeil"))return true;
            if((FocusFree || MarkActive && !LivePrey) && MarkProblem()==null){
                Pawn priority=RecentTarget(Caster) ?? Caster.mindState?.enemyTarget as Pawn;
                if(priority!=null && AdventurerFoe(priority) && MarkPrey(priority))return true;
                if(MarkPrey(closest))return true;
            }
            return RangerLevel>=10 && Caster.needs?.rest?.CurLevel<.35f && TryHero(C.Ranger);
        }
        if(KnightRank>0){
            if(KnightRank>=20 && best<=144 && OathProblem()==null){
                OathAction().Use();
                return true;
            }
            if(HeroProblem(C.Paladin)==null){
                var patient=GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,1.5f,true).OfType<Pawn>()
                    .Where(p=>!p.IsPrisoner && HeroTarget(C.Paladin,p) && Wounded(p) && !RaidReserved(p,"cure"))
                    .OrderByDescending(p=>p.Downed).ThenBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
                if(patient!=null && TryHero(C.Paladin,patient,Charges("hands",HeroCapacity(C.Paladin))>=5?5:1))return true;
            }
            if(KnightRank<3 || best>144)return false;
            return Oath switch{
                DevotionOath=>ReviewUse("sacredBlade"),
                GloryOath=>ReviewUse("peerless"),
                GenieOath=>ReviewUse("xmEfreet"),
                AncientsOath=>best<=16 && ReviewArea("rootsOath").All(AdventurerFoe) && ReviewUse("rootsOath"),
                VengeanceOath=>ReviewUse("vowFoe",closest),
                _=>false
            };
        }
        if(best<=144 && RaidDivinePower(closest))return true;
        if(WarCleric && RaidWarPriest(closest,best))return true;
        if(build.Rank(C.Bard)>0 && HeroProblem(C.Bard)==null){
            var ally=Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)
                .Where(p=>p!=Caster && !p.Downed && !p.IsPrisoner && p.Awake() && HeroTarget(C.Bard,p))
                .OrderByDescending(p=>RecentTarget(p)!=null).ThenBy(p=>p.Position.DistanceToSquared(closest.Position)).FirstOrDefault();
            return ally!=null && TryHero(C.Bard,ally);
        }
        return build.Rank(C.Sorcerer)>=3 && (threatened || best<=100) && TryHero(C.Sorcerer);
    }
}
