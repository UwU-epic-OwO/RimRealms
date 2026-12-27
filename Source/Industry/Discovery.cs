using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Persist only vanilla analysis progress. A sample's physical owner can change.
internal static class Discoveries
{
    static ThingDef[] samples;
    internal static ThingDef[] Samples=>samples??=DefDatabase<ThingDef>.AllDefsListForReading
        .Where(d=>d.GetCompProperties<SampleProperties>()!=null).OrderBy(d=>d.defName,StringComparer.Ordinal).ToArray();
    internal static bool Known(ThingDef def)=>Find.AnalysisManager.TryGetAnalysisProgress(def.GetCompProperties<SampleProperties>().analysisID,out var state) && state.Satisfied;
    internal static ResearchProjectDef Project(ThingDef sample)=>
        DefDatabase<ResearchProjectDef>.AllDefsListForReading.First(p=>p.requiredAnalyzed?.Contains(sample)==true);
    internal static bool Study(ThingDef sample){
        var manager=Find.AnalysisManager;
        int id=sample.GetCompProperties<SampleProperties>().analysisID;
        if(!manager.HasAnalysisWithID(id))manager.AddAnalysisTask(id,1);
        return !manager.IsAnalysisComplete(id) && manager.TryIncrementAnalysisProgress(id,out _);
    }
    static bool Contains(Thing thing,ThingDef sample){
        if(thing is MinifiedThing pack)thing=pack.InnerThing;
        if(thing==null || thing.Destroyed)return false;
        var gear=thing.TryGetComp<GuildEnchantment>();
        return thing.def==sample || gear?.Recover(false)==sample || gear?.Recover(true)==sample;
    }
    static bool Present(Thing host,ThingDef sample){
        if(host is not Pawn p)return Contains(host,sample);
        return p.Faction==Faction.OfPlayer && !p.Dead &&
            (Contains(p.equipment?.Primary,sample) || p.apparel?.WornApparel.Any(g=>Contains(g,sample))==true);
    }
    internal static bool Valid(Pawn p,Thing host,ThingDef sample)=>host?.Spawned==true && p.Map==host.Map &&
        p.IsColonistPlayerControlled && p.Awake() && !p.Downed && p.skills?.GetSkill(SkillDefOf.Intellectual).TotallyDisabled==false &&
        p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && !host.IsBurning() &&
        !host.IsForbidden(p) && (host is not Building || host.Faction==Faction.OfPlayer) &&
        sample!=null && sample.GetCompProperties<SampleProperties>()!=null && !Known(sample) && Present(host,sample);

    internal static IEnumerable<Gizmo> Commands(Thing host){
        if(!host.Spawned || host is Building && host.Faction!=Faction.OfPlayer)yield break;
        foreach(var entry in Samples){
            var sample=entry;
            if(!Present(host,sample) || Known(sample))continue;
            yield return new Command_Action{defaultLabel="RR_StudySample".Translate(sample.LabelCap),
                defaultDesc="RR_StudyHelp".Translate(Project(sample).LabelCap),icon=sample.uiIcon,groupable=false,
                action=()=>Choose(host,sample)};
        }
    }
    static void Choose(Thing host,ThingDef sample){
        if(!host.Spawned)return;
        var options=new List<FloatMenuOption>();
        foreach(var p in host.Map.mapPawns.FreeColonistsSpawned.Where(p=>Valid(p,host,sample) &&
            (p==host || p.CanReserveAndReach(host,PathEndMode.Touch,Danger.Some)))){
            options.Add(new FloatMenuOption(p.LabelShortCap,()=>{
                if(!Valid(p,host,sample))return;
                var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_StudyExample"),host);
                job.thingDefToCarry=sample;
                p.jobs.TryTakeOrderedJob(job);
            }));
        }
        if(options.Count==0)Messages.Message("RR_NoResearcher".Translate(),MessageTypeDefOf.RejectInput,false);
        else Find.WindowStack.Add(new FloatMenu(options));
    }
}

public sealed class SampleProperties : CompProperties_CompAnalyzableUnlockResearch
{
    public SampleProperties(){
        compClass=typeof(StudySample);
        requiresMechanitor=false;
        destroyedOnAnalyzed=false;
        analysisDurationHours=.5f;
        activateTexPath="Things/Guild/Jug";
    }
}

public sealed class StudySample : CompAnalyzableUnlockResearch
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()=>Discoveries.Commands(parent);
    public override string CompInspectStringExtra()=>(Discoveries.Known(parent.def)?"RR_Studied":"RR_NotStudied")
        .Translate(Discoveries.Project(parent.def).LabelCap);
}

public sealed class StudyExampleDriver : JobDriver
{
    Thing Host=>job.targetA.Thing;
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>Host==pawn || pawn.Reserve(Host,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        var sample=job.thingDefToCarry;
        this.FailOn(()=>!Discoveries.Valid(pawn,Host,sample));
        if(Host!=pawn)yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(1250).WithProgressBarToilDelay(TargetIndex.A).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Do(()=>{
            if(!Discoveries.Valid(pawn,Host,sample) || !Discoveries.Study(sample)){EndJobWith(JobCondition.Incompletable);return;}
            var project=Discoveries.Project(sample);
            Find.LetterStack.ReceiveLetter("RR_Studied".Translate(project.LabelCap),
                "RR_StudyDone".Translate(pawn.LabelShortCap,sample.LabelCap,project.LabelCap),LetterDefOf.PositiveEvent,Host);
        });
    }
}

[StaticConstructorOnStartup]
static class PackedStudy
{
    static PackedStudy(){
        new Harmony("rimrealms.industry.study").Patch(AccessTools.DeclaredMethod(typeof(MinifiedThing),"GetGizmos"),
            postfix:new HarmonyMethod(typeof(PackedStudy),nameof(Extra)));
    }
    static void Extra(MinifiedThing __instance,ref IEnumerable<Gizmo> __result){
        if(__instance.InnerThing?.def.defName=="RR_Jug")__result=__result.Concat(Discoveries.Commands(__instance));
    }
}
