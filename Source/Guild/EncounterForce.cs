using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

internal enum CompanyKind { Greenskins, Cave, Dragon, Hunters, Mercenaries, Cult, Undead, Adventurers, Quarry, Gunners, Thieves, Tide }

internal sealed class EncounterMember : IExposable
{
    internal PawnKindDef kind;
    internal XenotypeDef family;
    internal int rank;
    internal C role;
    internal MonsterRank grade;
    internal bool skeleton;
    internal bool Caster=>rank>0 && role is C.Wizard or C.Sorcerer or C.Warlock or C.Druid or C.Cleric or C.Bard;
    internal float Power=>kind.combatPower*(family?.combatPowerFactor??1f);
    public void ExposeData(){
        Scribe_Defs.Look(ref kind,"kind");
        Scribe_Defs.Look(ref family,"family");
        Scribe_Values.Look(ref rank,"rank");
        Scribe_Values.Look(ref role,"role");
        Scribe_Values.Look(ref grade,"grade");
        Scribe_Values.Look(ref skeleton,"skeleton");
    }
}

// The budget includes the body, training, extra area casters and the maximum kit upgrade.
// Assignment is stable before generation. No market values or player loadouts enter the bill.
internal struct EncounterBill
{
    float bodies;
    RaidPremium training;
    internal float Total=>bodies+training.Total(1);
    internal void Add(float power,int rank,C role,float? gear=null){
        bodies+=power;
        if(rank>0)training.Add(power,rank,role,gear);
    }
    internal void Add(Pawn pawn){
        var c=pawn.GetComp<OriginComp>();
        bool active=c?.Active==true;
        Add(pawn.kindDef.combatPower*(pawn.genes?.Xenotype?.combatPowerFactor??1f),
            active?c.Build.Level:0,active?c.Build.ClassAt(1):default,c?.IssuedGearPoints);
    }
}

internal sealed class EncounterForce : IExposable
{
    internal CompanyKind company;
    internal int budget;
    internal float reserved;
    internal TechLevel tech;
    internal List<EncounterMember> members=new();
    public void ExposeData(){
        Scribe_Values.Look(ref company,"company");
        Scribe_Values.Look(ref tech,"tech");
        Scribe_Values.Look(ref budget,"budget");
        Scribe_Values.Look(ref reserved,"reserved");
        Scribe_Collections.Look(ref members,"members",LookMode.Deep);
    }

    // Repeated entries are weights. The opening roles establish the identity of each force.
    static (string[] peoples,C[] roles,TechLevel tech) Pattern(CompanyKind group)=>group switch{
        CompanyKind.Gunners=>(new[]{"Dwarf","Gnome"},new[]{C.Fighter,C.Artificer},TechLevel.Industrial),
        CompanyKind.Thieves=>(new[]{"Goblin"},new[]{C.Rogue,C.Ranger,C.Fighter},TechLevel.Medieval),
        CompanyKind.Tide=>(new[]{"Orc","Goblin","Orc","Goblin"},new[]{C.Barbarian,C.Ranger,C.Fighter,C.Rogue},TechLevel.Medieval),
        CompanyKind.Greenskins=>(new[]{"Goblin","Goblin","Orc","Goliath"},new[]{C.Barbarian,C.Fighter,C.Ranger,C.Rogue,C.Sorcerer},TechLevel.Medieval),
        CompanyKind.Cave=>(new[]{"Kobold","Kobold","Goblin"},new[]{C.Rogue,C.Ranger,C.Sorcerer,C.Ranger},TechLevel.Neolithic),
        CompanyKind.Dragon=>(new[]{"Kobold","Kobold","Dragonborn"},new[]{C.Fighter,C.Paladin,C.Sorcerer,C.Ranger,C.Rogue},TechLevel.Medieval),
        CompanyKind.Hunters=>(new[]{"Elf","Halfling","Human"},new[]{C.Ranger,C.Druid,C.Ranger,C.Rogue},TechLevel.Industrial),
        CompanyKind.Mercenaries=>(new[]{"Dwarf","Gnome","Human"},new[]{C.Fighter,C.Ranger,C.Artificer,C.Fighter,C.Ranger},TechLevel.Industrial),
        CompanyKind.Cult=>(new[]{"Tiefling","Tiefling","Human","Dragonborn"},new[]{C.Warlock,C.Cleric,C.Wizard,C.Fighter},TechLevel.Medieval),
        CompanyKind.Undead=>(new[]{"Human"},new[]{C.Wizard,C.Fighter,C.Ranger,C.Fighter},TechLevel.Medieval),
        _=>(new[]{"Human","Elf","Dwarf","Orc","Goblin","Aasimar","Dragonborn","Gnome","Tiefling","Halfling","Goliath","Kobold"},
            new[]{C.Paladin,C.Cleric,C.Wizard,C.Ranger,C.Rogue,C.Bard,C.Fighter},TechLevel.Industrial)
    };

    static int Rank(CompanyKind group,int i,int level){
        if(i==0)return level;
        int pct=group switch{
            CompanyKind.Greenskins=>(i%4) switch{1=>0,2=>20,3=>0,_=>45},
            CompanyKind.Cave=>i%3==0?0:Rand.Range(20,50),
            CompanyKind.Dragon=>i switch{1=>90,2=>80,3=>70,4=>65,_=>i%3==0?0:45},
            CompanyKind.Hunters=>i%4==0?0:Rand.Range(30,65),
            CompanyKind.Gunners or CompanyKind.Thieves or CompanyKind.Tide or CompanyKind.Mercenaries=>i%3==0?0:Rand.Range(25,55),
            CompanyKind.Cult=>i<=2?65:i%3==0?0:25,
            CompanyKind.Undead=>i%3==1?45:0,
            _=>Math.Max(45,95-i*7)
        };
        return pct==0?0:Math.Max(1,(level*pct+50)/100);
    }

    internal static EncounterForce Hunt(PawnKindDef kind,GuildJob job){
        var beast=new EncounterMember{kind=kind,grade=job==GuildJob.BridgeToll && MonsterProfile.For(kind.race)!=null?MonsterRank.Elite:MonsterRank.Ordinary};
        return new EncounterForce{company=CompanyKind.Quarry,members={beast},
            reserved=beast.Power,budget=(int)Math.Ceiling(beast.Power)};
    }

    internal static EncounterForce Plan(CompanyKind group,int points,int level,int seed,GuildJob? job=null,TechLevel? supplier=null){
        Rand.PushState(seed);
        try{
            var pattern=Pattern(group);
            var force=new EncounterForce{company=group,budget=points,tech=supplier??pattern.tech};
            var bill=new EncounterBill();
            int misses=0;
            for(int i=0;i<48;i++){
                var role=pattern.roles[i%pattern.roles.Length];
                var family=group is CompanyKind.Gunners or CompanyKind.Tide?pattern.peoples[i%pattern.peoples.Length]:pattern.peoples.RandomElement();
                int rank=Rank(group,i,level);
                string creature=null;
                if(group==CompanyKind.Dragon && i==0)
                    creature=new[]{"RimRealms_WildSkywyrm","RimRealms_FrostSkywyrm","RimRealms_StormSkywyrm","RimRealms_VenomSkywyrm"}.RandomElement();
                if(group==CompanyKind.Tide && i%4==2 || group==CompanyKind.Greenskins && i%8==3)creature="Warg";
                if(group==CompanyKind.Hunters && i%6==3)creature="Wolf_Timber";
                if(group==CompanyKind.Dragon && i==1)family="Dragonborn";
                if(group==CompanyKind.Undead && i>0)role=i%3==2?C.Ranger:C.Fighter;
                if(i==0 && job.HasValue && creature==null){
                    family=FrontierRun.People(job.Value);
                    if(job is GuildJob.Stronghold or GuildJob.WarCouncil)role=C.Barbarian;
                    if(job==GuildJob.Warrens)role=C.Fighter;
                }
                var next=new EncounterMember{role=role,rank=creature==null?rank:0,
                    skeleton=group==CompanyKind.Undead && i>0};
                if(creature!=null){
                    next.kind=PawnKindDef.Named(creature);
                    if(group==CompanyKind.Dragon && i==0 && job==GuildJob.MineCollapse)
                        next.grade=MonsterRank.Boss;
                }
                else{
                    next.kind=GuildCompany.Kind(group==CompanyKind.Gunners?C.Ranger:role,force.tech);
                    if(ModsConfig.BiotechActive)
                        next.family=AncestryGeneration.Frontier(family)??XenotypeDefOf.Baseliner;
                    // Preserve the leader and lineage. If even rank one would not fit,
                    // choose a lighter starting kit before reducing the promised rank.
                    if(i==0 && force.tech>=TechLevel.Industrial && next.Power+RaidLevels.Cost(next.Power,1,role)>points)
                        next.kind=GuildCompany.Kind(role,TechLevel.Medieval);
                }
                // Keep the target even at very low storyteller settings. For the last
                // defender try cheaper ranks of the same role, never a free upgrade.
                int before=force.members.Count;
                while(true){
                    var candidate=bill;
                    candidate.Add(next.Power,next.rank,next.role);
                    if(candidate.Total<=points+.01f || i==0 && next.rank<=1){
                        bill=candidate;
                        force.members.Add(next);
                        break;
                    }
                    if(next.rank<2 || i>1 && next.rank<=rank/2)break;
                    next.rank--;
                }
                misses=force.members.Count>before?0:misses+1;
                if(misses>=6 || bill.Total>=points)break;
            }
            force.reserved=bill.Total;
            force.budget=Math.Max(points,(int)Math.Ceiling(bill.Total));
            return force;
        }finally{Rand.PopState();}
    }

    internal Pawn Spawn(EncounterMember slot,Map map,IntVec3 cell,Faction faction){
        if(slot.kind.RaceProps.Animal){
            var animal=PawnGenerator.GeneratePawn(slot.kind);
            if(animal.GetComp<MonsterCombat>() is {} monster)monster.rank=slot.grade;
            animal.SetFactionDirect(faction);
            GenSpawn.Spawn(animal,cell,map);
            GuildUndead.Provision(animal);
            return animal;
        }
        var p=GuildCompany.Spawn(map,cell,faction,slot.role,slot.rank,false,
            lineage:slot.family,supplier:tech,plannedKind:slot.kind,kit:company,captain:slot==members[0]);
        if(p!=null && slot.skeleton)GuildUndead.Prepare(p);
        return p;
    }
}
