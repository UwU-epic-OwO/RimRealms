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
    internal readonly int ceiling, party, defenders;
    internal RaidLevels(IEnumerable<int> levels,int percent=100){
        var highest=levels.Where(n=>n>0).OrderByDescending(n=>n).Take(4).ToArray();
        defenders=highest.Length;
        ceiling=ScaledLevel(defenders==0?1:highest[0],percent);
        int average=defenders==0?1:(int)Math.Round(highest.Take(3).Average(),MidpointRounding.AwayFromZero);
        party=ScaledLevel(average,percent);
    }

    // Only raids roll ranks. Guild jobs and authored sites still use party.
    internal static int Weight(int rank)=>rank switch{<=4=>75,<=10=>35,<=16=>13,_=>3};
    internal int Tickets{
        get{int total=0;for(int i=1;i<=ceiling;i++)total+=Weight(i);return total;}
    }
    internal int RankAt(int ticket){
        for(int i=1;i<=ceiling;i++){
            ticket-=Weight(i);
            if(ticket<0)return i;
        }
        throw new ArgumentOutOfRangeException(nameof(ticket));
    }
    // Reuse the same percentile when a ceiling changes. Integer modulo
    // against a larger ticket pool can turn an elite into a novice.
    internal int Draw(){
        int total=Tickets;
        return RankAt(Math.Min(total-1,(int)(Rand.Value*total)));
    }

    internal static int ScaledLevel(int level,int percent)=>
        Math.Clamp((int)Math.Round(level*percent/100d,MidpointRounding.AwayFromZero),1,20);
    internal static RaidLevels For(Map map){
        return new RaidLevels(map.mapPawns.FreeColonistsSpawned
            .Where(p=>!p.Dead && !p.Downed && p.DevelopmentalStage==DevelopmentalStage.Adult && p is not SummonedPawn)
            .Select(p=>p.GetComp<OriginComp>()).Where(c=>c?.Active==true).Select(c=>c.Build.Level),EnemyTuning.LevelPercent);
    }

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
}

// The most expensive eligible caster pays the normal price. This keeps
// the total independent of pawn order, including after a rank adjustment.
internal partial struct RaidPremium
{
    float baseCost,burst,largest;
    static partial void TrialRate(ref float rate);
    internal static float Rate{
        get{float rate=.15f;TrialRate(ref rate);return rate;}
    }
    internal void Add(float power,int rank,C path,float? gear=null){
        float price=RaidLevels.Cost(power,rank,path);
        baseCost+=gear.HasValue?price-RaidLevels.GearCost(rank)+gear.Value:price;
        if(!OriginComp.RaidFireball(path,rank))return;
        float training=price-RaidLevels.GearCost(rank);
        burst+=training;
        largest=Math.Max(largest,training);
    }
    internal float Total(float scale)=>scale*(baseCost+(burst-largest)*Rate);
    internal static int Floor(int target,bool adaptive)=>adaptive?Math.Max(1,target-2):target;
    internal static bool Fits(float target,float floor,float budget,bool adaptive)=>
        target<=budget+.001f || adaptive && target<=budget*1.1f+.001f && floor<=budget+.001f;
}

internal static class AdventurerParty
{
    static readonly C[][] roles={
        new[]{C.Barbarian,C.Paladin,C.Monk},
        new[]{C.Bard,C.Cleric,C.Druid},
        new[]{C.Sorcerer,C.Warlock,C.Wizard},
        new[]{C.Ranger,C.Rogue,C.Fighter}
    };
    internal static int Role(C path)=>Array.FindIndex(roles,r=>Array.IndexOf(r,path)>=0);

    internal static readonly C[] Paths=roles.SelectMany(r=>r).ToArray();
    internal static int Tendency(string family,C path)=>family switch{
        "Goblin" when path is C.Rogue or C.Ranger=>2,
        "Orc" or "Goliath" when path is C.Barbarian or C.Fighter=>2,
        "Elf" when path is C.Ranger or C.Druid=>2,
        "Dwarf" when path is C.Fighter or C.Cleric=>2,
        "Kobold" when path is C.Rogue or C.Sorcerer=>2,
        "Halfling" when path is C.Rogue or C.Bard=>2,
        "Gnome" when path is C.Wizard or C.Ranger=>2,
        "Dragonborn" when path is C.Paladin or C.Sorcerer=>2,
        "Tiefling" when path is C.Warlock or C.Rogue=>2,
        "Aasimar" when path is C.Paladin or C.Cleric=>2,
        _=>1
    };
    internal static C Draw(int index,Options rules,string family,IEnumerable<C> pool){
        int role=(index%6) switch{0 or 3=>3,1=>1,5=>2,_=>0};
        var choices=pool.Where(p=>rules==null || rules.Weight(p)>0).ToList();
        if(rules==null || rules.raidWeights.Count==0){
            var preferred=choices.Where(p=>Role(p)==role).ToList();
            if(preferred.Count>0)choices=preferred;
        }
        return choices.RandomElementByWeight(p=>(rules?.Weight(p)??1)*Tendency(family,p));
    }

    internal readonly struct Candidate
    {
        internal readonly Pawn pawn;
        internal readonly float power,ancestryCost;
        internal readonly bool keepBody;
        internal readonly string family;
        readonly bool ranged,canCast;
        internal Candidate(Pawn p,bool includeLineage=true){
            keepBody=!includeLineage;
            pawn=p;
            var upgrade=includeLineage?AncestryGeneration.SpecialistFor(p,raidArrival:true):null;
            var type=upgrade??p.genes?.Xenotype;
            family=type==null?null:Ancestry.Mapped(type);
            float factor=type?.combatPowerFactor??1f;
            power=p.kindDef.combatPower*factor;
            ancestryCost=upgrade==null?0:power-p.kindDef.combatPower;
            ranged=p.equipment?.Primary?.def.IsRangedWeapon==true;
            canCast=p.health.capacities.GetLevel(PawnCapacityDefOf.Talking)>=.25f &&
                p.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation)>=.25f;
        }

        internal int Fit(C path,int role){
            if((role==1 || role==2) && !canCast)return -1;
            if(role==0 && ranged)return 0;
            var skill=path switch{
                C.Bard=>SkillDefOf.Social,C.Druid=>SkillDefOf.Animals,C.Cleric=>SkillDefOf.Medicine,
                C.Wizard or C.Sorcerer or C.Warlock=>SkillDefOf.Intellectual,
                _=>ranged?SkillDefOf.Shooting:SkillDefOf.Melee
            };
            return (pawn.skills?.GetSkill(skill)?.Level??0)+(role!=0 && ranged?25:0);
        }
    }

    // Match classes to bodies, then settle individual levels within the remaining budget.
    internal static List<(Pawn pawn,C path,int rank,bool keepBody)> Plan(List<Pawn> pool,int wanted,RaidLevels levels,float budget,
        Options rules=null,List<(C path,int rank)> orders=null,Func<Pawn,C,int,bool,float> deliver=null){
        var available=pool.Select(p=>new Candidate(p)).ToList();
        var picks=new List<(Candidate body,C path)>();
        float scale=(rules?.classCostPercent??100)/100f;
        for(int i=0;i<wanted && available.Count>0;i++){
            var legal=Paths.Where(p=>(rules==null || rules.Weight(p)>0) && available.Any(a=>a.Fit(p,Role(p))>=0)).ToList();
            if(legal.Count==0)break;
            // Keep variety when a gun-heavy group needs to substitute a martial class.
            // Custom weights can intentionally repeat a single class.
            C Fallback(List<C> options){
                var unused=options.Where(p=>picks.All(x=>x.path!=p)).ToList();
                return Draw(i,rules,available[0].family,
                    unused.Count>0 && (rules==null || rules.raidWeights.Count==0)?unused:options);
            }
            C path=orders!=null && i<orders.Count && legal.Contains(orders[i].path)?orders[i].path:Fallback(legal);
            if(Role(path)==0 && !available.Any(a=>a.Fit(path,0)>0)){
                var backup=legal.Where(p=>Role(p)==3).ToList();
                if(backup.Count>0)path=Fallback(backup);
            }
            int role=Role(path);
            var pick=available.Where(a=>a.Fit(path,role)>=0)
                .OrderByDescending(a=>(1+a.Fit(path,role))*(orders==null?1:Tendency(a.family,path))).First();
            picks.Add((pick,path));
            available.Remove(pick);
        }
        var targets=new int[picks.Count];
        for(int i=0;i<targets.Length;i++)
            targets[i]=orders!=null && i<orders.Count?orders[i].rank:levels.party;
        var ranks=new int[picks.Count];
        var issued=new float?[picks.Count];
        float Price(){
            var premium=new RaidPremium();
            float ancestry=0;
            for(int i=0;i<picks.Count;i++){
                var (body,path)=picks[i];
                ancestry+=body.ancestryCost;
                premium.Add(body.power,ranks[i],path,issued[i]);
            }
            return ancestry+premium.Total(scale);
        }
        bool adaptive=rules?.fixedRaidLevel==0;
        bool fixedRank=rules?.fixedRaidLevel>0;
        if(fixedRank)targets.CopyTo(ranks,0);
        else Array.Fill(ranks,1);
        // The optional second ancestry draw is subordinate to paid class seats.
        // Keep the original legal body if its replacement would break the budget.
        if(Price()>budget+.001f){
            foreach(int i in Enumerable.Range(0,picks.Count).OrderByDescending(i=>picks[i].body.ancestryCost)){
                var (body,path)=picks[i];
                if(body.ancestryCost<=0)break;
                picks[i]=(new Candidate(body.pawn,false),path);
                if(Price()<=budget+.001f)break;
            }
        }
        // Skill-based matching can put an expensive specialist on a much
        // costlier body than its reserved seat. Preserve the fixed ranks and
        // role mix by assigning the most costly roles first on a tight bill.
        if(rules!=null && Price()>budget+.001f){
            int rank=fixedRank?levels.ceiling:1;
            var remaining=pool.Select(p=>new Candidate(p,false)).ToList();
            var matched=picks.ToArray();
            foreach(int index in Enumerable.Range(0,picks.Count).OrderByDescending(i=>RaidLevels.Cost(100,rank,picks[i].path))){
                var path=picks[index].path;
                int role=Role(path);
                var legal=remaining.Where(a=>a.Fit(path,role)>=0 && (role!=0 || a.Fit(path,role)>0))
                    .OrderBy(a=>RaidLevels.Cost(a.power,rank,path)).ThenByDescending(a=>a.Fit(path,role));
                var body=legal.FirstOrDefault();
                if(body.pawn==null){matched=null;break;}
                matched[index]=(body,path);
                remaining.Remove(body);
            }
            if(matched!=null)picks=matched.ToList();
            // Within the same role a cheaper permitted class can keep every
            // seat. Never re-enable a class that the player has excluded.
            for(int i=picks.Count-1;i>=0 && Price()>budget+.001f;i--){
                var (body,path)=picks[i];
                var replacement=Paths.Where(p=>rules.Weight(p)>0 && Role(p)==Role(path))
                    .OrderBy(p=>RaidLevels.Cost(body.power,rank,p)).First();
                if(RaidLevels.Cost(body.power,rank,replacement)<RaidLevels.Cost(body.power,rank,path))
                    picks[i]=(body,replacement);
            }
        }
        var result=new List<(Pawn,C,int,bool)>();
        // Reprice the actual bodies without rerolling ranks. Only buy back
        // ranks up to each member's own draw. Fixed raids never downgrade.
        for(int drop=0;drop<(fixedRank?1:levels.ceiling);drop++){
            for(int i=0;i<ranks.Length;i++)ranks[i]=Math.Max(1,targets[i]-drop);
            if(Price()>budget+.001f)continue;
            if(adaptive)for(int step=drop-1;step>=0;step--){
                for(int i=0;i<ranks.Length;i++){
                    int next=targets[i]-step;
                    if(next!=ranks[i]+1)continue;
                    ranks[i]=next;
                    if(Price()>budget+.001f)ranks[i]--;
                }
            }
            // Settle each delivered outfit. Later seats may recover a lost
            // step from the savings, never above the original roll.
            for(int i=0;i<picks.Count;i++){
                var (body,path)=picks[i];
                if(deliver!=null && adaptive && drop>0){
                    while(ranks[i]<targets[i]){
                        ranks[i]++;
                        if(Price()>budget+.001f){ranks[i]--;break;}
                    }
                }
                result.Add((body.pawn,path,ranks[i],body.keepBody));
                issued[i]=deliver?.Invoke(body.pawn,path,ranks[i],body.keepBody);
            }
            break;
        }
        return result;
    }
}
