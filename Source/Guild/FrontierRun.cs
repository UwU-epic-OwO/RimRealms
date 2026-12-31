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
    // Contract ceilings and budgets are authored independently of colony progress.
    static (int level,int budget,int tier) Terms(GuildJob k)=>k switch{
        GuildJob.Warrens=>(3,250,1), GuildJob.Mine=>(5,500,2),
        GuildJob.Stronghold=>(9,1100,3), GuildJob.WarrensRace=>(12,2000,4),
        GuildJob.MineCollapse=>(14,2400,4), GuildJob.WarCouncil=>(18,4200,5),
        _=>throw new ArgumentOutOfRangeException(nameof(k))};
    internal static int Rank(GuildJob k)=>Terms(k).level;
    internal static string People(GuildJob k)=>Warren(k)?"Goblin":k is GuildJob.Mine or GuildJob.MineCollapse?"Kobold":"Orc";
    internal GuildJob job;
    internal int seed,silver,xp,level;
    internal bool peaceful;
    internal EncounterForce force;
    internal int count=>force?.members.Count??0;
    internal Faction partner;
    internal bool Mine=>job is GuildJob.Mine or GuildJob.MineCollapse;
    internal bool Hold=>job is GuildJob.Stronghold or GuildJob.WarCouncil;

    static FrontierRun Budget(Map home,GuildJob job,int level){
        var difficulty=Find.Storyteller.difficulty;
        int posting=GuildLedger.CurrentLedger.Posting;
        int seed=Gen.HashCombineInt(home.uniqueID,Gen.HashCombineInt(posting,(int)job));
        var run=new FrontierRun{job=job,level=level,seed=seed,peaceful=!difficulty.allowViolentQuests};
        if(run.peaceful)return run;
        var company=job switch{
            GuildJob.WarrensRace=>CompanyKind.Greenskins,
            GuildJob.MineCollapse=>CompanyKind.Dragon,
            GuildJob.Stronghold=>(posting%3) switch{1=>CompanyKind.Mercenaries,2=>CompanyKind.Hunters,_=>CompanyKind.Undead},
            GuildJob.WarCouncil=>posting%2==1?CompanyKind.Adventurers:CompanyKind.Cult,
            _=>CompanyKind.Cave};
        Rand.PushState(seed);
        try{
            string people=People(job);
            run.partner=Find.FactionManager.AllFactionsListForReading.Where(f=>!f.defeated &&
                AncestryGeneration.Community(f)?.sites.Contains(people)==true).RandomElementWithFallback();
            int points=(int)Math.Round(Terms(job).budget*difficulty.threatScale);
            run.force=EncounterForce.Plan(company,points,level,seed,job,run.HostilePartner?.def.techLevel);
        }finally{Rand.PopState();}
        return run;
    }
    internal static string Preview(Map home,GuildJob job,int level)=>Budget(home,job,level).Description(true);
    internal string Summary=>Description(false);
    internal Faction HostilePartner=>partner?.HostileTo(Faction.OfPlayer)==true?partner:null;
    string Description(bool preview){
        if(peaceful)return "RR_FrontierQuiet".Translate();
        string sides=preview?"RR_FrontierRelations".Translate().ToString():
            HostilePartner is {} enemy?"RR_FrontierEnemy".Translate(enemy.Name).ToString():
            "RR_FrontierLocal".Translate().ToString();
        return sides+"\n"+"RR_FrontierThreat".Translate(count,("RR_Force"+force.company).Translate(),
            ("RR_FieldTier"+Terms(job).tier).Translate(),force.budget);
    }

    internal static FrontierRun Commit(GuildLedger g,Map home){
        var r=Budget(home,g.job,g.level);
        r.silver=g.PayFor(g.job,g.level);
        r.xp=GuildLedger.ContractXP(g.job,g.level);
        return r;
    }

    public void ExposeData(){
        Scribe_Values.Look(ref job,"job");
        Scribe_Values.Look(ref seed,"seed");
        Scribe_Values.Look(ref level,"level");
        Scribe_Deep.Look(ref force,"force");
        Scribe_Values.Look(ref peaceful,"peaceful");
        Scribe_Values.Look(ref silver,"silver");
        Scribe_Values.Look(ref xp,"xp");
        Scribe_References.Look(ref partner,"partner");
        ExposeEncounter();
    }
}
