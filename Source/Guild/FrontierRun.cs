using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// One commitment per contract. The ledger owns the quest, portal, prisoner and payment transaction.
internal sealed partial class FrontierRun : IExposable
{
    internal static readonly GuildJob[] Jobs={GuildJob.Warrens,GuildJob.Mine,GuildJob.Stronghold,
        GuildJob.WarrensRace,GuildJob.MineCollapse,GuildJob.WarCouncil};
    internal static bool Is(GuildJob k)=>k is >=GuildJob.Warrens and <=GuildJob.WarCouncil;
    internal static bool Warren(GuildJob k)=>k is GuildJob.Warrens or GuildJob.WarrensRace;
    internal static bool Veteran(GuildJob k)=>k is GuildJob.WarrensRace or GuildJob.MineCollapse or GuildJob.WarCouncil;
    internal static bool Offered(GuildJob k)=>Is(k) && RimDndMod.Settings.frontierJobs &&
        (Find.Storyteller.difficulty.allowViolentQuests || k is GuildJob.Warrens or GuildJob.Mine);
    internal static int Rank(GuildJob k,int level)=>k switch{
        GuildJob.Warrens=>Math.Clamp(level,1,5),GuildJob.Mine=>Math.Clamp(level,2,6),
        GuildJob.Stronghold=>Math.Clamp(level,4,10),GuildJob.WarrensRace=>Math.Clamp(level,11,15),
        GuildJob.MineCollapse=>Math.Clamp(level,13,17),_=>Math.Clamp(level,17,20)};
    internal static string People(GuildJob k)=>Warren(k)?"Goblin":k is GuildJob.Mine or GuildJob.MineCollapse?"Kobold":"Orc";
    internal GuildJob job;
    internal int seed,silver,xp,count,level,crew,top,gear;
    internal bool peaceful;
    float scale;
    internal Faction partner;
    internal string lineage,beast;
    internal bool Mine=>job is GuildJob.Mine or GuildJob.MineCollapse;
    internal bool Hold=>job is GuildJob.Stronghold or GuildJob.WarCouncil;

    static FrontierRun Budget(Map home,GuildJob job,int level){
        var adults=home.mapPawns.FreeColonistsSpawned.Where(p=>p.DevelopmentalStage==DevelopmentalStage.Adult &&
            p is not SummonedPawn && !p.Downed).ToArray();
        int top=adults.Select(p=>p.GetComp<OriginComp>()).Where(c=>c?.Active==true)
            .Select(c=>c.Build.Level).OrderByDescending(n=>n).Take(3).Sum();
        float Value(Pawn p)=>(p.equipment?.Primary?.MarketValue??0f)+(p.apparel?.WornApparel.Sum(a=>a.MarketValue)??0f);
        int gear=(int)adults.Sum(Value);
        var difficulty=Find.Storyteller.difficulty;
        bool peaceful=!difficulty.allowViolentQuests;
        int minimum=job==GuildJob.WarrensRace?7:Veteran(job)?4:job==GuildJob.Stronghold?2:1;
        float pressure=(adults.Length/6f+top/35f+gear/18000f)*difficulty.threatScale;
        return new FrontierRun{job=job,level=level,peaceful=peaceful,scale=difficulty.threatScale,
            crew=adults.Length,top=top,gear=gear,count=peaceful?0:minimum+Math.Clamp((int)pressure,0,Veteran(job)?3:1)};
    }
    internal static string Preview(Map home,GuildJob job,int level)=>Budget(home,job,level).Description(true);
    internal string Summary=>Description(false);
    internal Faction HostilePartner=>partner?.HostileTo(Faction.OfPlayer)==true?partner:null;
    string Description(bool preview){
        if(peaceful)return "RR_FrontierQuiet".Translate();
        string sides=preview?"RR_FrontierRelations".Translate().ToString():
            HostilePartner is {} enemy?"RR_FrontierEnemy".Translate(enemy.Name).ToString():
            "RR_FrontierLocal".Translate().ToString();
        return sides+"\n"+"RR_FrontierThreat".Translate(count);
    }

    internal static FrontierRun Commit(GuildLedger g,Map home){
        var r=Budget(home,g.job,g.level);
        r.seed=Gen.HashCombineInt(home.uniqueID,GuildLedger.Now+(int)g.job);
        r.silver=g.PayFor(g.job,g.level);
        r.xp=GuildLedger.ContractXP(g.job,g.level);
        Rand.PushState(r.seed);
        try{
            string people=People(g.job);
            r.partner=Find.FactionManager.AllFactionsListForReading.Where(f=>!f.defeated &&
                AncestryGeneration.Community(f)?.sites.Contains(people)==true).RandomElementWithFallback();
            if(!r.peaceful){
                r.lineage=AncestryGeneration.Frontier(people)?.defName;
                if(g.job==GuildJob.MineCollapse)
                    r.beast=new[]{"RimRealms_WildSkywyrm","RimRealms_FrostSkywyrm","RimRealms_StormSkywyrm","RimRealms_VenomSkywyrm"}.RandomElement();
                else if(g.job==GuildJob.WarrensRace)r.beast="Warg";
                else if(SetupControls.BestiaryEncounters && RimDndMod.Settings.monsterSites && r.count>1 && !r.Hold){
                    var kind=Bestiary.PickDungeon(home.Biome,Veteran(g.job)?330:90);
                    if(kind!=null && !Bestiary.IsMimic(kind))r.beast=kind.defName;
                }
            }
        }finally{Rand.PopState();}
        return r;
    }

    public void ExposeData(){
        Scribe_Values.Look(ref job,"job");
        Scribe_Values.Look(ref seed,"seed");
        Scribe_Values.Look(ref level,"level");
        Scribe_Values.Look(ref crew,"crew");
        Scribe_Values.Look(ref top,"top");
        Scribe_Values.Look(ref gear,"gear");
        Scribe_Values.Look(ref scale,"scale");
        Scribe_Values.Look(ref peaceful,"peaceful");
        Scribe_Values.Look(ref count,"count");
        Scribe_Values.Look(ref silver,"silver");
        Scribe_Values.Look(ref xp,"xp");
        Scribe_Values.Look(ref lineage,"lineage");
        Scribe_Values.Look(ref beast,"beast");
        Scribe_References.Look(ref partner,"partner");
        ExposeEncounter();
    }
}
