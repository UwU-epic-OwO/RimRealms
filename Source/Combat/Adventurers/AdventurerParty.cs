using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

// The colony sets the ceiling. Threat points pay for the actual ranks.
internal readonly struct RaidLevels
{
    internal readonly int leader, party;
    RaidLevels(int leader,int party){this.leader=leader;this.party=party;}
    internal RaidLevels(IEnumerable<int> levels){
        var highest=levels.Where(n=>n>0).OrderByDescending(n=>n).Take(3).ToArray();
        leader=highest.Length==0?1:highest[0];
        party=highest.Length==0?1:(int)Math.Round(highest.Average(),MidpointRounding.AwayFromZero);
    }

    internal static int ScaledLevel(int level,int percent)=>
        Math.Clamp((int)Math.Round(level*percent/100d,MidpointRounding.AwayFromZero),1,20);
    internal static RaidLevels For(Map map){
        var baseLevels=new RaidLevels(map.mapPawns.FreeColonistsSpawned
            .Where(p=>p.DevelopmentalStage==DevelopmentalStage.Adult && p is not SummonedPawn)
            .Select(p=>p.GetComp<OriginComp>()).Where(c=>c?.Active==true).Select(c=>c.Build.Level));
        int percent=EnemyTuning.LevelPercent;
        return new RaidLevels(ScaledLevel(baseLevels.leader,percent),ScaledLevel(baseLevels.party,percent));
    }

    internal static int Divisor(int frequency)=>frequency switch{1=>10,2=>5,4=>3,_=>2};
    // Only the incremental class and equipment cost comes out of the reserve.
    internal static float GearCost(int rank)=>RimDndMod.Settings?.adventurerGear==false?0:rank switch{
        <=4=>4,<=8=>12,<=12=>28,<=16=>55,_=>90
    };
    static float TrainingCost(float power,int rank)=>Math.Max(10*rank,Experience.RaidCost(power,rank)-power);
    internal static float Cost(float power,int rank)=>TrainingCost(power,rank)+GearCost(rank);
    internal static float Cost(float power,int rank,C path)=>GearCost(rank)+TrainingCost(power,rank)*(path switch{
        C.Wizard or C.Sorcerer or C.Warlock=>1.60f,
        C.Cleric or C.Druid or C.Bard=>1.40f,
        C.Ranger or C.Paladin=>1.15f,
        _=>1f
    });
    internal float Reserve(float points,int frequency){
        if(frequency<=0 || points<400)return 0;
        // Estimate the mix before pawn kinds are known. Leave at least 350 points
        // and a majority of every raid for the vanilla group generator.
        const float typical=85;
        float extra=Cost(typical,party)/Divisor(frequency);
        float budget=points*extra/(typical+extra)+Cost(typical,leader)-Cost(typical,party);
        float limit=frequency switch{1=>.30f,2=>.40f,_=>.48f};
        return Math.Min(points-350,Math.Min(limit*points,budget));
    }
}

internal static class AdventurerParty
{
    // Each six-seat cycle has two frontliners, two skirmishers and two casters. Use every suitable
    // class in the role before drawing a duplicate.
    static readonly C[][] roles={
        new[]{C.Barbarian,C.Paladin,C.Monk},
        new[]{C.Bard,C.Cleric,C.Druid},
        new[]{C.Sorcerer,C.Warlock,C.Wizard},
        new[]{C.Ranger,C.Rogue,C.Fighter}
    };
    internal static int Role(C path)=>Array.FindIndex(roles,r=>Array.IndexOf(r,path)>=0);

    internal readonly struct Candidate
    {
        internal readonly Pawn pawn;
        internal readonly float power,ancestryCost;
        internal float Cost(int rank,C path)=>ancestryCost+RaidLevels.Cost(power,rank,path);
        readonly bool ranged,canCast;
        internal Candidate(Pawn p){
            pawn=p;
            var upgrade=AncestryGeneration.SpecialistFor(p,raidArrival:true);
            var type=upgrade??p.genes?.Xenotype;
            float factor=upgrade!=null || Ancestry.Native(type)?Math.Max(1f,type.combatPowerFactor):1f;
            power=p.kindDef.combatPower*factor;
            ancestryCost=upgrade==null?0:power-p.kindDef.combatPower;
            ranged=p.equipment?.Primary?.def.IsRangedWeapon==true;
            canCast=p.health.capacities.GetLevel(PawnCapacityDefOf.Talking)>=.25f &&
                p.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation)>=.25f;
        }

        internal int Fit(C path,int role){
            if(role==0 && ranged || (role==1 || role==2) && !canCast)return -1;
            var skill=path switch{
                C.Bard=>SkillDefOf.Social,C.Druid=>SkillDefOf.Animals,C.Cleric=>SkillDefOf.Medicine,
                C.Wizard or C.Sorcerer or C.Warlock=>SkillDefOf.Intellectual,
                _=>ranged?SkillDefOf.Shooting:SkillDefOf.Melee
            };
            return (pawn.skills?.GetSkill(skill)?.Level??0)+(role!=0 && ranged?25:0);
        }
    }

    internal static List<(Pawn pawn,C path,int rank)> Plan(List<Pawn> pool,int wanted,RaidLevels levels,float budget){
        var result=new List<(Pawn,C,int)>();
        var available=pool.Select(p=>new Candidate(p)).ToList();
        var decks=roles.Select(r=>r.ToList()).ToArray();
        foreach(var deck in decks)deck.Shuffle();
        var order=new List<int>{0,3,0,3,1,2};
        order.Shuffle();
        // A large party gets support without making a lone specialist a guaranteed healer.
        if(wanted>=4){
            // Lead with a weapon specialist and guarantee a support draw before an arcanist.
            order=new List<int>{3,1,0,3,0,2};
            if(Rand.Bool)(order[2],order[5])=(order[5],order[2]);
            if(Rand.Bool)(order[0],order[4])=(order[4],order[0]);
        }
        // Skipping frontliners in gun-heavy factions must not promote extra casters.
        int casterSeats=(Math.Min(wanted,available.Count)+2)/3;
        int turn=0;
        while(wanted>0 && available.Count>0 && budget>=10){
            bool captain=result.Count==0;
            int cap=captain?levels.leader:levels.party;
            float share=budget/Math.Min(available.Count,wanted);
            float allowance=captain && wanted>1?Math.Max(share,budget*.40f):share;
            int selected=-1,role=0;
            C path=default;
            for(int attempt=0;attempt<order.Count && selected<0;attempt++){
                role=order[turn++%order.Count];
                if(role is 1 or 2 && casterSeats<=0)continue;
                if(role==0 && !available.Any(p=>p.Fit(decks[0][0],0)>=0))role=3;
                path=decks[role][0];
                int best=-1;
                for(int i=0;i<available.Count;i++){
                    var c=available[i];
                    if(c.Cost(1,path)>allowance)continue;
                    int score=c.Fit(path,role);
                    if(score<=best)continue;
                    best=score;
                    selected=i;
                }
            }
            if(selected<0){
                // A costly faction may only be able to field a smaller party.
                wanted--;
                continue;
            }
            var pick=available[selected];
            if(captain && cap>=9 && wanted>1 && budget>=pick.Cost(cap,path))
                allowance=Math.Max(allowance,pick.Cost(cap,path));
            int rank=cap;
            while(rank>1 && pick.Cost(rank,path)>allowance)rank--;
            budget-=pick.Cost(rank,path);
            if(role is 1 or 2)casterSeats--;
            result.Add((pick.pawn,path,rank));
            available.RemoveAt(selected);
            decks[role].RemoveAt(0);
            decks[role].Add(path);
            wanted--;
        }
        return result;
    }
}
