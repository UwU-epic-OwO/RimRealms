using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int raidStunSafeUntil;
    // Raiders use their own decisions. Never write to the player's passive or autocast settings.
    bool AdventurerTactics(Pawn closest,int best){
        if(!HostileAdventurer || !Ready || CastingSpell || closest==null)return false;
        bool moving=Caster.pather.Moving;
        bool hurt=recentCombat>=0 && PowerTick-recentCombat<=300;
        bool inReach=best<=2;
        bool threatened=inReach || hurt || FightingUs(closest);
        bool Wounded(Pawn p)=>WorstWound(p) is Hediff_Injury h && (h.Severity>=4 || BleedingPatient(p));
        if(BarbarianRank>0)return !Raging && best<=81 && TryHero(C.Barbarian);
        if(Fighter>0){
            if(Wounded(Caster) && TryHero(C.Fighter))return true;
            if(Fighter>=2 && inReach && ExtraSwing("surge",closest))return true;
            return Fighter>=5 && moving && threatened && Charges("wind",HeroCapacity(C.Fighter))>1 && StartTechnique(Shift);
        }
        if(build.Rank(C.Monk)>=2){
            if(Wounded(Caster) && UseHealingHand(Caster))return true;
            if(inReach && TryHero(C.Monk))return true;
            if(!inReach && moving && best<=144 && Charges("focus",HeroCapacity(C.Monk))>1 &&
                !Running(C.Monk) && StartTechnique(Step))return true;
            return threatened && (hurt || Caster.health.summaryHealth.SummaryHealthPercent<.8f) && StartTechnique(Defense);
        }
        if(build.Rank(C.Rogue)>=2)
            return (moving && best<=144 || threatened) && TryHero(C.Rogue,evasive:threatened);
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
            return KnightRank>=3 && best<=144 && ReviewUse("vowFoe",closest);
        }
        if(build.Rank(C.Bard)>0 && HeroProblem(C.Bard)==null){
            var ally=Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)
                .Where(p=>p!=Caster && !p.Downed && !p.IsPrisoner && p.Awake() && HeroTarget(C.Bard,p))
                .OrderByDescending(p=>RecentTarget(p)!=null).ThenBy(p=>p.Position.DistanceToSquared(closest.Position)).FirstOrDefault();
            return ally!=null && TryHero(C.Bard,ally);
        }
        return build.Rank(C.Sorcerer)>=3 && (threatened || best<=100) && TryHero(C.Sorcerer);
    }
}
