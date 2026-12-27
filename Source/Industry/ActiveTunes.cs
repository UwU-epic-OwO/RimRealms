using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// Time only tuned garments that are worn and controlled mechs doing work.
public sealed class ActiveTunes : GameComponent
{
    public ActiveTunes(Game game){}
    List<Thing> active=new();
    public override void ExposeData(){
        if(Scribe.mode==LoadSaveMode.Saving)active.RemoveAll(t=>t==null || t.Destroyed);
        Scribe_Collections.Look(ref active,"rrTimedTunes",LookMode.Reference);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)active??=new();
    }
    internal void Track(Thing t){if(!active.Contains(t))active.Add(t);}
    internal static bool Working(Pawn p)=>p.Spawned && !p.Downed && p.Awake() && p.CurJob?.def.isIdle==false &&
        p.CurJob.def!=JobDefOf.Wait && p.CurJob.def!=JobDefOf.GotoWander && WorkTune.Controlled(p);
    public override void GameComponentTick(){
        if(active.Count==0 || GenTicks.TicksGame%250!=0)return;
        for(int i=active.Count-1;i>=0;i--){
            var t=active[i];
            var tune=t?.TryGetComp<WorkTune>();
            if(tune==null || t.Destroyed || !tune.Timed || tune.left==0){active.RemoveAt(i);continue;}
            if(tune.Power && t.Spawned && t.TryGetComp<CompPowerTrader>() is { PowerOn:true } power &&
                power.PowerOutput!=0)tune.Spend(250);
            else if(t is Apparel a && a.Wearer is {Dead:false} || t is Pawn p && Working(p))tune.Spend(250);
        }
    }
}

[StaticConstructorOnStartup]
internal static class TuneHooks
{
    static TuneHooks(){
        var h=new Harmony("rimrealms.industry.tuning");
        h.Patch(AccessTools.DeclaredMethod(typeof(Bill_Production),"Notify_IterationCompleted"),
            postfix:new HarmonyMethod(typeof(TuneHooks),nameof(Completed)));
        if(ModsConfig.BiotechActive)
            h.Patch(AccessTools.PropertyGetter(typeof(Need_MechEnergy),"FallPerDay"),
                postfix:new HarmonyMethod(typeof(TuneHooks),nameof(Drain)));
        foreach(var stat in DefDatabase<RecipeDef>.AllDefsListForReading.Where(WorkTune.Recipe)
            .Select(r=>r.workSpeedStat).Distinct().Append(StatDefOf.ComfyTemperatureMin).Append(StatDefOf.ComfyTemperatureMax).Append(StatDefOf.AimingDelayFactor).Distinct()){
            stat.parts=stat.parts==null?new():new(stat.parts);
            stat.parts.Add(new TuneStat{parentStat=stat});
        }
    }
    static void Completed(Bill_Production __instance){
        var bench=__instance.billStack?.billGiver as Thing;
        bench?.TryGetComp<WorkTune>()?.Finish(__instance.recipe);
    }
    static void Drain(Pawn ___pawn,ref float __result){
        if(__result>0 && ___pawn?.GetComp<WorkTune>() is {mode:Adjustment.Endurance,left:>0} && ActiveTunes.Working(___pawn))
            __result*=.85f;
    }
}

public sealed class TuneStat : StatPart
{
    float Modifier(Pawn p,out Adjustment mode){
        mode=Adjustment.None;
        if(parentStat==StatDefOf.ComfyTemperatureMin || parentStat==StatDefOf.ComfyTemperatureMax){
            bool cold=parentStat==StatDefOf.ComfyTemperatureMin;
            if(p.apparel==null)return 0;
            mode=cold?Adjustment.Cold:Adjustment.Heat;
            float best=0;
            foreach(var a in p.apparel.WornApparel){
                var tune=a.GetComp<WorkTune>();
                if(tune?.mode==mode && tune.Works)
                    best=Math.Max(best,a.GetStatValue(cold?StatDefOf.Insulation_Cold:StatDefOf.Insulation_Heat)*.25f);
            }
            return Math.Min(6,best)*(cold?-1:1);
        }
        if(parentStat==StatDefOf.AimingDelayFactor){
            mode=Adjustment.Shoulder;
            return p.equipment?.Primary?.GetComp<WorkTune>() is {mode:Adjustment.Shoulder,left:>0}?.85f:0;
        }
        var bill=p.CurJob?.bill;
        if(bill?.recipe?.workSpeedStat!=parentStat || bill.billStack?.billGiver is not Thing bench)return 0;
        var setup=bench.TryGetComp<WorkTune>();
        if(setup==null || !setup.Matches(bill.recipe) || setup.Rate==1)return 0;
        mode=setup.mode;
        return setup.Rate;
    }
    public override void TransformValue(StatRequest req,ref float val){
        if(req.Thing is not Pawn p)return;
        float mod=Modifier(p,out var mode);
        if(mod==0)return;
        if(mode is Adjustment.Heat or Adjustment.Cold)val+=mod;
        else val*=mod;
    }
    public override string ExplanationPart(StatRequest req){
        if(req.Thing is not Pawn p)return null;
        float mod=Modifier(p,out var mode);
        if(mod==0)return null;
        return WorkTune.Name(mode)+"   "+(mode is Adjustment.Heat or Adjustment.Cold?
            mod.ToString("+0.##;-0.##")+" °C":"×"+mod.ToString("0.###"));
    }
}
