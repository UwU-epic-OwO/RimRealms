using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class GuildOrders
{
    internal static readonly DesignationDef Paint=DefDatabase<DesignationDef>.GetNamed("RR_Paint");
    internal static readonly DesignationDef Polish=DefDatabase<DesignationDef>.GetNamed("RR_Polish");
    static GuildOrders(){
        var h=new Harmony("rimrealms.guild.orders");
        h.Patch(AccessTools.DeclaredMethod(typeof(Blueprint_Build),"GetGizmos"),
            postfix:new HarmonyMethod(typeof(GuildOrders),nameof(Orders)));
        h.Patch(AccessTools.DeclaredMethod(typeof(ThingWithComps),"GetGizmos"),
            postfix:new HarmonyMethod(typeof(GuildOrders),nameof(Equipment)));
        h.Patch(AccessTools.DeclaredMethod(typeof(WorkGiver_ConstructDeliverResourcesToBlueprints),"HasJobOnThing"),
            prefix:new HarmonyMethod(typeof(GuildOrders),nameof(AllowDelivery)));
        h.Patch(AccessTools.DeclaredMethod(typeof(Blueprint),"TryReplaceWithSolidThing"),
            prefix:new HarmonyMethod(typeof(GuildOrders),nameof(AllowFrame)));
    }
    static bool Pending(Thing t)=>t is Blueprint_Build && t.Map?.designationManager.DesignationOn(t,Paint)!=null;
    static bool AllowDelivery(Thing __1)=>!Pending(__1);
    static bool AllowFrame(Blueprint __instance)=>!Pending(__instance);
    static void Equipment(ThingWithComps __instance,ref IEnumerable<Gizmo> __result){
        if(__instance.def.category==ThingCategory.Item && (__instance.def.IsWeapon || __instance is Apparel))
            Orders(__instance,ref __result);
    }
    static void Orders(Thing __instance,ref IEnumerable<Gizmo> __result){
        if(__instance.Spawned)__result=__result.Concat(Commands(__instance));
    }
    internal static bool Eligible(Thing t){
        if(t?.Spawned!=true || t.IsBurning() || t.IsForbidden(Faction.OfPlayer))return false;
        if(t is Blueprint_Build b)return b.Faction==Faction.OfPlayer && b.BuildDef is {category:ThingCategory.Building} def &&
            def.IsResearchFinished && def.frameDef!=null && def.BuildableByPlayer && b.TotalMaterialCost().Count>0 &&
            GenConstruct.CanBuildOnTerrain(def,b.Position,b.Map,b.Rotation,b,b.stuffToUse);
        return t.stackCount==1 && (t.def.IsWeapon || t is Apparel) && t.TryGetComp<CompQuality>() is {Quality:<QualityCategory.Legendary};
    }
    internal static float Chance(Blueprint_Build bp,int skill){
        float cost=bp.TotalMaterialCost().Sum(c=>c.count*c.thingDef.BaseMarketValue);
        var labor=bp.BuildDef.GetStatValueAbstract(StatDefOf.WorkToBuild,bp.stuffToUse);
        return Mathf.Clamp(.93f+.045f*skill-.023f*Mathf.Sqrt(cost)-.002f*Mathf.Sqrt(labor),.05f,1f);
    }
    internal static ThingDef Supply(bool paint)=>ThingDef.Named(paint?"RR_Pigments":"RR_Oil");
    static IEnumerable<Gizmo> Commands(Thing t){
        var bp=t as Blueprint_Build;
        bool paint=bp!=null;
        var kind=paint?Paint:Polish;
        var dm=t.Map.designationManager;
        var pending=dm.DesignationOn(t,kind);
        var supply=Supply(paint);
        if(pending!=null){
            yield return new Command_Action{defaultLabel="RR_CancelMagic".Translate(),defaultDesc=supply.description,
                icon=supply.uiIcon,action=()=>dm.RemoveDesignation(pending)};
            yield break;
        }
        if(!Eligible(t) || !t.Map.listerThings.ThingsOfDef(supply).Any(s=>!s.IsForbidden(Faction.OfPlayer)))yield break;
        var label=(paint?"RR_PaintOrder":"RR_ImproveOrder").Translate();
        string tip=supply.description;
        if(paint){
            var artists=t.Map.mapPawns.FreeColonistsSpawned.Where(p=>p.skills!=null && !p.skills.GetSkill(SkillDefOf.Artistic).TotallyDisabled &&
                p.workSettings?.WorkIsActive(DefDatabase<WorkTypeDef>.GetNamed("Art"))==true).OrderByDescending(p=>p.skills.GetSkill(SkillDefOf.Artistic).Level);
            tip+="\n\n"+string.Join("\n",artists.Select(p=>"RR_ArtistOdds".Translate(p.LabelShortCap,Chance(bp,p.skills.GetSkill(SkillDefOf.Artistic).Level).ToStringPercent()).ToString()));
        }
        var cmd=new Command_Action{defaultLabel=label,defaultDesc=tip,icon=supply.uiIcon,groupable=false,
            action=()=>{
                if(Eligible(t) && dm.DesignationOn(t,kind)==null && !t.Map.reservationManager.IsReserved(t))
                    dm.AddDesignation(new Designation(t,kind));
            }};
        if(t.Map.reservationManager.IsReserved(t))cmd.Disable("RR_Reserved".Translate());
        yield return cmd;
    }
    internal static bool Apply(Pawn p,Thing target,Thing reagent){
        bool paint=target is Blueprint_Build;
        if(!Eligible(target) || target.Map!=p.Map || reagent==null || reagent.def!=Supply(paint) || reagent.Destroyed)return false;
        var dm=p.Map.designationManager;
        var order=dm.DesignationOn(target,paint?Paint:Polish);
        if(order==null)return false;
        if(target is Blueprint_Build bp){
            if(GenConstruct.FirstBlockingThing(bp,p)!=null)return false;
            dm.RemoveDesignation(order);
            if(!Rand.Chance(Chance(bp,p.skills.GetSkill(SkillDefOf.Artistic).Level))){
                reagent.SplitOff(1).Destroy();
                Messages.Message("RR_PaintFailed".Translate(p.LabelShortCap,bp.BuildDef.LabelCap),bp,MessageTypeDefOf.NegativeEvent);
                return true;
            }
            if(!bp.TryReplaceWithSolidThing(p,out var frame,out _) || frame is not Frame f)return false;
            reagent.SplitOff(1).Destroy();
            f.CompleteConstruction(p);
        }else{
            var quality=target.TryGetComp<CompQuality>();
            dm.RemoveDesignation(order);
            reagent.SplitOff(1).Destroy();
            quality.SetQuality(quality.Quality+1,null);
            Messages.Message("RR_Improved".Translate(target.LabelCap),target,MessageTypeDefOf.PositiveEvent);
        }
        return true;
    }
}

public sealed class WorkGiver_Guild : WorkGiver_Scanner
{
    bool Painting=>def.defName=="RR_Paint";
    DesignationDef Order=>Painting?GuildOrders.Paint:GuildOrders.Polish;
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)=>
        pawn.Map.designationManager.SpawnedDesignationsOfDef(Order).Select(d=>d.target.Thing);
    public override Job JobOnThing(Pawn pawn,Thing t,bool forced=false){
        if(!GuildOrders.Eligible(t) || pawn.Map.designationManager.DesignationOn(t,Order)==null ||
            !pawn.CanReserveAndReach(t,PathEndMode.Touch,Danger.Some) ||
            Painting && (pawn.skills==null || pawn.skills.GetSkill(SkillDefOf.Artistic).TotallyDisabled ||
                GenConstruct.FirstBlockingThing(t,pawn)!=null))return null;
        var supply=pawn.Map.listerThings.ThingsOfDef(GuildOrders.Supply(Painting))
            .Where(x=>!x.IsForbidden(pawn) && !x.IsBurning() && pawn.CanReserveAndReach(x,PathEndMode.Touch,Danger.Some))
            .OrderBy(x=>x.Position.DistanceToSquared(pawn.Position)).FirstOrDefault();
        if(supply==null)return null;
        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_Artisan"),t,supply);
        job.count=1;
        return job;
    }
}

public sealed class ArtisanJob : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed) && pawn.Reserve(job.targetB,job,1,1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        bool paint=job.targetA.Thing is Blueprint_Build;
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(()=>pawn.Map.designationManager.DesignationOn(job.targetA.Thing,paint?GuildOrders.Paint:GuildOrders.Polish)==null);
        yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return Toils_Haul.StartCarryThing(TargetIndex.B);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(paint?600:180).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            var carried=pawn.carryTracker.CarriedThing;
            if(carried!=job.targetB.Thing || !GuildOrders.Apply(pawn,job.targetA.Thing,carried))
                EndJobWith(JobCondition.Incompletable);
        });
    }
}
