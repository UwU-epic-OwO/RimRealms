using System;
using RimWorld;
using Verse;

namespace RimDND;

// Wrap only vanilla rot ticks. Never serialize a magical change to disabled.
// A corpse can be buried, moved off-map or frozen without losing its own clock.
public sealed partial class ReposeComp : ThingComp
{
    internal const int Duration=10*60000;
    int start,end,banked;
    CompRottable held;
    internal bool ActiveAt(int now)=>end>now;
    internal int Elapsed(int now)=>banked+Math.Max(0,Math.Min(now,end)-start);
    internal void Preserve(int now){
        banked=Elapsed(now);
        start=now;
        end=now+Duration;
        Unbind();
    }
    public override void PostExposeData(){
        Scribe_References.Look(ref master,"rdSentryMaster");
        Scribe_Values.Look(ref until,"rdSentryEnd");
        Scribe_References.Look(ref Servant,"rrServant");
        Scribe_Values.Look(ref start,"rdReposeStart");
        Scribe_Values.Look(ref end,"rdReposeEnd");
        Scribe_Values.Look(ref banked,"rdReposeBank");
    }
    public override string CompInspectStringExtra(){
        int now=GenTicks.TicksGame;
        if(Bound && Servant.Sustained)return $"Animate Dead · {Servant.BondLabel} · {Servant.LabelShort}";
        if(Bound)return $"Animate Dead · {(until-now)/2500f:0.#} h left · {Servant.LabelShort}";
        if(end==0)return null;
        int age=Math.Max(0,now-((Corpse)parent).timeOfDeath-Elapsed(now));
        string clock=age<=3600?$"{age/60f:0.#}s":$"{age/60000f:0.###} days";
        return (ActiveAt(now)?$"Gentle Repose · {(end-now)/2500f:0.#} h left\n":"")+"Resurrection age · "+clock;
    }
    void Hold(){
        if(master!=null && !Bound)Unbind();
        if(end==0 && until==0)return;
        SyncWard();
        if(!ActiveAt(GenTicks.TicksGame))return;
        var rot=parent.GetComp<CompRottable>();
        if(rot==null || rot.disabled)return;
        held=rot;
        held.disabled=true;
    }
    internal void Resume(){
        if(held==null)return;
        held.disabled=false;
        held=null;
    }
    public override void CompTickRare()=>Hold();
    public override void CompTickInterval(int delta)=>Hold();
}
public sealed class ReposeEndComp : ThingComp
{
    public override void CompTickRare()=>parent.GetComp<ReposeComp>().Resume();
    public override void CompTickInterval(int delta)=>parent.GetComp<ReposeComp>().Resume();
}
