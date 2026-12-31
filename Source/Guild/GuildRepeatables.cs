using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GuildLedger
{
    // Preserve the named rotation and indices used by old saves. Each row has
    // one expiry for the whole colony, independent of the objective or prize.
    internal static readonly GuildJob[][] Groups={
        new[]{GuildJob.Bounty,GuildJob.Survey,GuildJob.Roadblock,GuildJob.Watch},
        new[]{GuildJob.Salvage,GuildJob.RescuePorters,GuildJob.Stores,GuildJob.Fold},
        new[]{GuildJob.Dispatch,GuildJob.Siege,GuildJob.Crossing,GuildJob.Seal}
    };
    internal static readonly int[] WaitDays={1,3,7};
    internal static readonly string[] CommissionItems={
        "RR_Holding","RR_RuneResistanceCold","RR_Jug","RR_RuneFlameTongue","RR_RuneFrostBrand","RR_RunePlusTwo"
    };
    internal static int Group(GuildJob key)=>key switch{
        GuildJob.Bounty or GuildJob.Survey or GuildJob.Roadblock or GuildJob.Watch=>0,
        GuildJob.Salvage or GuildJob.RescuePorters or GuildJob.Stores or GuildJob.Fold=>1,
        GuildJob.Dispatch or GuildJob.Siege or GuildJob.Crossing or GuildJob.Seal=>2,
        _=>-1
    };
    internal static bool NewJob(GuildJob key)=>key is >=GuildJob.Survey and <=GuildJob.Seal;
    internal static bool Relief(GuildJob key)=>key is GuildJob.RescuePorters or GuildJob.Stores or GuildJob.Fold or GuildJob.Crossing or GuildJob.Siege;
    internal string JobTitle(GuildJob key)=>Quiet(key)?("RR_Quiet"+key).Translate():Field(key)?("RR_Field"+key).Translate():(key==GuildJob.Seal?"RR_SealJob":"RR_"+key).Translate();
    internal bool Expanded {get;private set;}
    internal bool Alternate=>alternate;
    bool alternate;
    int posting,failedJob=-1;
    internal int Posting=>posting;
    string commission;
    List<int> dueByGroup=new(),lastTaken=new(),lastShown=new(),pair=new(),runs=new();
    internal string Commission=>commission??CommissionItems[0];
    internal bool PickCommission(string id){
        if(!Expanded || stage!=GuildStage.Offered || !CommissionItems.Contains(id))return false;
        commission=id;
        return true;
    }
    internal int Wait(int group)=>group>=0 && group<dueByGroup.Count?Math.Max(0,dueByGroup[group]-Now):0;
    internal bool Retry(GuildJob key)=>failedJob==(int)key;
    internal bool Suggested(GuildJob key)=>pair.Contains((int)key);
    internal GuildJob FirstChoice(int group)=>(GuildJob)pair[2*group];
    internal IEnumerable<GuildJob> ByPreference(int group)=>Groups[group].Where(k=>!fieldOrders || !Retired(k))
        .OrderBy(k=>Suggested(k)?pair.IndexOf((int)k):Retry(k)?10:11);
    static void EnsureSize(ref List<int> list,int n){
        list??=new();
        while(list.Count<n)list.Add(0);
    }
    void SizeRows(){
        EnsureSize(ref dueByGroup,Groups.Length);
        int length=(int)GuildJob.Seal+1;
        EnsureSize(ref lastTaken,length);
        EnsureSize(ref lastShown,length);
        EnsureSize(ref runs,length);
        pair??=new();
    }
    void PostRepeats(bool expired){
        Expanded=true;
        SizeRows();
        posting++;
        var previous=pair;
        pair=new();
        foreach(var row in Groups){
            var choices=row.Where(k=>!fieldOrders || !Retired(k))
                .OrderBy(k=>expired && previous.Contains((int)k)).ThenBy(k=>lastTaken[(int)k]).ThenBy(k=>lastShown[(int)k]).ThenBy(k=>k).ToArray();
            var first=choices[0];
            var second=choices.Skip(1).OrderBy(k=>lastShown[(int)k]).First();
            pair.Add((int)first);
            pair.Add((int)second);
            lastShown[(int)first]=lastShown[(int)second]=posting;
        }
    }
    bool unusedCycle;
    void RecordStart(){
        if(!Expanded)return;
        unusedCycle=false;
        failedJob=-1;
        if(Group(job)<0)return;
        lastTaken[(int)job]=posting;
        runs[(int)job]++;
    }
    void RecordOutcome(bool won){
        if(Group(job)<0){closed|=1<<(int)job;return;}
        if(!Expanded)return;
        if(won)dueByGroup[Group(job)]=Now+WaitDays[Group(job)]*60000;
        else failedJob=(int)job;
    }
    void ExposeRepeats(){
        bool expanded=Expanded;
        Scribe_Values.Look(ref expanded,"rrExpandedJobs");
        Expanded=expanded;
        Scribe_Values.Look(ref posting,"rrPosting");
        Scribe_Values.Look(ref alternate,"rrAlternateRoute");
        Scribe_Values.Look(ref unusedCycle,"rrUnusedCycle");
        Scribe_Values.Look(ref failedJob,"rrLastFailure",-1);
        Scribe_Values.Look(ref commission,"rrCommission");
        Scribe_Collections.Look(ref dueByGroup,"rrGroupDue",LookMode.Value);
        Scribe_Collections.Look(ref lastTaken,"rrLastTaken",LookMode.Value);
        Scribe_Collections.Look(ref lastShown,"rrLastShown",LookMode.Value);
        Scribe_Collections.Look(ref runs,"rrJobRuns",LookMode.Value);
        Scribe_Collections.Look(ref pair,"rrSuggested",LookMode.Value);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)SizeRows();
        ExposeErrand();
        ExposeRelief();
    }
    internal bool NextRoute(GuildJob key)=>Expanded && (int)key<runs.Count && (runs[(int)key]&1)!=0;
    internal string RouteHint(GuildJob key){
        bool alt=stage==GuildStage.Offered?NextRoute(key):Alternate;
        if(Field(key))return ("RR_FindMap"+PlanFor(key,alt)).Translate();
        return Relief(key)?("RR_FindMap"+PlanFor(key,alt)).Translate()+" · "+GuildRelief.RouteHint(key,alt):
            GuildErrand.RouteHint(key,alt);
    }
    internal CryptPlan RepeatPlan=>PlanFor(job,Alternate);
    internal static CryptPlan PlanFor(GuildJob key,bool alt)=>key switch{
        GuildJob.Survey=>alt?CryptPlan.Winding:CryptPlan.Split,
        GuildJob.Roadblock or GuildJob.Fold=>CryptPlan.Aisles,
        GuildJob.Watch or GuildJob.Siege=>CryptPlan.Gatehouse,
        GuildJob.Salvage or GuildJob.Stores=>CryptPlan.Foundry,
        GuildJob.RescuePorters=>CryptPlan.Volcanic,
        GuildJob.Dispatch or GuildJob.Crossing=>CryptPlan.Cloister,
        GuildJob.Seal=>CryptPlan.Split,
        _=>throw new ArgumentOutOfRangeException(nameof(key))
    };
    internal void StartRepeat(Map map,Faction faction){
        if(Relief(job))StartRelief(map,faction);
        else StartErrand(map,faction);
    }
    internal string RepeatProgress=>Field(job)?TargetProgress:Relief(job)?ReliefProgress:ErrandProgress;
    internal static string Payment(int silver,int standing)=>silver>0?
        "RR_ContractPay".Translate(silver,standing):"RR_OnlyStanding".Translate(standing);
}
