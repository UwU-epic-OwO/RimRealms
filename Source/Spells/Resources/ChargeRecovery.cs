using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    sealed class ChargeReturn : IExposable
    {
        public string pool;
        public int due;
        public void ExposeData()
        {
            Scribe_Values.Look(ref pool,"pool");
            Scribe_Values.Look(ref due,"due");
        }
    }

    // Keep deadlines in their original saved fields. Activation spends once,
    // while subsequent recovery remains independent of the buff duration.
    bool StartTimedCharge(string pool,int capacity,int duration,ref int until){
        if(until>PowerTick || !SpendCharge(pool,capacity))return false;
        until=PowerTick+duration;
        return true;
    }
    void ExpireStatEffect(ref int until){
        if(until<=0 || PowerTick<until)return;
        until=0;
        Invalidate();
    }
    string ChargeCount(string pool,int capacity,int until=0)=>
        until>PowerTick?Remaining(until):$"{Charges(pool,capacity)}/{capacity}";

    // Sorted by deadline across pools so idle ticks only inspect the first entry.
    List<ChargeReturn> usedCharges;
    int ChargeDelay(string id)=>id switch {
        "adrenalineRush" or "surge" or "warpriest" or "dice" or "channel" or "rage" or "wind" or
        "shape" or "focus" or "paladinChannel" or "pact"=>SlotDay/4,
        "rrIngenuity" or "psionic" or "signature" or "signature2" or "foreseen"=>SlotDay/4,
        "sorcery" when Sorcerer>=5=>SlotDay/4,
        "inspire" when Build.Rank(PathClass.Bard)>=5=>SlotDay/4,
        _=>SlotDay
    };
    internal int Charges(string id,int max)
    {
        if(usedCharges!=null)
            foreach(var item in usedCharges)if(item.pool==id)max--;
        return Math.Max(0,max);
    }
    void ScheduleCharge(string id,int due)
    {
        usedCharges??=new();
        int i=usedCharges.Count;
        while(i>0 && usedCharges[i-1].due>due)i--;
        usedCharges.Insert(i,new ChargeReturn{pool=id,due=due});
    }
    internal bool SpendCharge(string id,int max,int count=1)
    {
        if(count<=0 || Charges(id,max)<count)return false;
        int due=PowerTick+ChargeDelay(id);
        for(int i=0;i<count;i++)ScheduleCharge(id,due);
        return true;
    }
    internal void RestoreCharge(string id,int count=int.MaxValue)
    {
        if(usedCharges==null)return;
        for(int i=usedCharges.Count-1;i>=0 && count>0;i--)
            if(usedCharges[i].pool==id){usedCharges.RemoveAt(i);count--;}
    }
    bool HasDueCharge(int now)
    {
        if(usedCharges?.Count>0 && usedCharges[0].due<=now)return true;
        if(zealReady>0 && zealReady<=now || spellThiefDue>0 && spellThiefDue<=now || feyGiftDue>0 && feyGiftDue<=now)return true;
        if(heroReady?.Count>0)
            foreach(var pair in heroReady)
                if(pair.Value<=now && HeroPool(pair.Key)==null)return true;
        return false;
    }
    void ReturnCharges(int now,bool eligible)
    {
        if(!eligible)return;
        if(zealReady<=now)zealReady=0;
        if(spellThiefDue<=now)spellThiefDue=0;
        if(feyGiftDue<=now)feyGiftDue=0;
        if(usedCharges?.Count>0){
            int n=0;
            while(n<usedCharges.Count && usedCharges[n].due<=now)n++;
            if(n>0)usedCharges.RemoveRange(0,n);
        }
        // Standalone powers keep their original hour timers. The brief locks
        // between pooled uses never depend on wakefulness.
        if(heroReady?.Count>0)
            foreach(var c in HeroClasses)
                if(heroReady.TryGetValue(c,out int due) && due<=now && HeroPool(c)==null)heroReady.Remove(c);
    }
    void ExposeCharges()
    {
        Scribe_Collections.Look(ref usedCharges,"rdChargeReturns",LookMode.Deep);
        if(Scribe.mode!=LoadSaveMode.LoadingVars || usedCharges!=null)return;
        Dictionary<string,int> legacy=null;
        Scribe_Collections.Look(ref legacy,"rdCharges",LookMode.Value,LookMode.Value);
        if(legacy==null)return;
        int oldDue=0;
        Scribe_Values.Look(ref oldDue,"rdLongDue");
        // Old saves only recorded the first spend's 24-hour deadline.
        int start=oldDue>0?oldDue-SlotDay:PowerTick;
        foreach(var pair in legacy)
            for(int i=0;i<pair.Value;i++)ScheduleCharge(pair.Key,start+ChargeDelay(pair.Key));
    }
    internal string ChargeForecast(string id)
    {
        string text=$"Recovery   ·   {ChargeDelay(id)/2500}h per use";
        if(usedCharges?.Count>0){
            var times=usedCharges.Where(x=>x.pool==id).GroupBy(x=>x.due).ToList();
            if(times.Count>0){
                text+="\nReturns   ·   "+string.Join(", ",times.Select(t=>SlotTime(t.Key-PowerTick)+(t.Count()>1?" ×"+t.Count():"")));
                if(times[0].Key<=PowerTick && RecoveryBlock is string wait)text+="\n"+wait;
            }
        }
        return text;
    }
    internal string RestSummary=>usedCharges?.Count>0?"Next charge   ·   "+SlotTime(usedCharges[0].due-PowerTick):"";
}
