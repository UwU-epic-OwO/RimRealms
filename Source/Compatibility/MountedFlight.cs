using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

// Keep the provider's Mounted job running. Only the rider receives a new
// order. Both pawns stay registered, with no second flyer or hidden holder.
[StaticConstructorOnStartup]
public sealed class MountedFlight : JobDriver
{
    static MountedFlight(){
        if(!DragonRiding.Available)return;
        new Harmony("rimrealms.mountedflight").Patch(AccessTools.PropertyGetter(typeof(Pawn_DrawTracker),"DrawPos"),
            postfix:new HarmonyMethod(typeof(MountedFlight),nameof(Arc)));
    }
    static void Arc(Pawn ___pawn,ref Vector3 __result){
        // Giddy-Up uses the mount's DrawPos as the base for the rider.
        if(___pawn.CurJob?.targetA.Thing is not Pawn rider || rider.jobs?.curDriver is not MountedFlight flight ||
            flight.job.targetB.Thing!=___pawn || !___pawn.Spawned)return;
        float progress=flight.Progress;
        Vector3 pos=flight.Point(progress);
        __result.x=pos.x;
        __result.z=pos.z+Mathf.Sin(progress*Mathf.PI)*1.5f;
    }
    internal static bool Order(Pawn rider,Pawn mount,IntVec3 dest){
        var flight=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RimRealms_MountedFlight"),dest,mount,rider.Position);
        return rider.jobs.TryTakeOrderedJob(flight,requestQueueing:false);
    }
    Pawn Mount=>job.targetB.Thing as Pawn;
    int Duration=>18+Mathf.CeilToInt(job.targetC.Cell.DistanceTo(job.targetA.Cell)*2);
    float Progress=>Mathf.Clamp01(1f-(float)ticksLeftThisToil/Duration);
    Vector3 Point(float t)=>Vector3.Lerp(job.targetC.Cell.ToVector3Shifted(),job.targetA.Cell.ToVector3Shifted(),t);
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>true;
    bool Together()=>pawn.Spawned && pawn.Drafted && !pawn.Downed && !pawn.InMentalState && pawn.Awake() &&
        !pawn.stances.stunner.Stunned && Mount is {Spawned:true} p && DragonRiding.Rider(p)==pawn &&
        p.GetComp<SkywyrmComp>()?.Airworthy==true;
    void Move(IntVec3 dest){
        if(dest==pawn.Position || !dest.InBounds(Map) || !dest.Standable(Map) || dest.Roofed(Map) ||
            dest.Fogged(Map) || dest.ContainsStaticFire(Map) || dest.GetFirstPawn(Map)!=null ||
            dest.IsForbidden(pawn) || dest.IsForbidden(Mount) || !DragonRiding.AllowsLanding(Map,dest))return;
        // Always leave a safe footing if the rider is dismounted or struck.
        pawn.Position=dest;
        Mount.Position=dest;
        pawn.Notify_Teleported(false,true);
        Mount.Notify_Teleported(false,true);
    }
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOn(()=>!Together());
        var soar=ToilMaker.MakeToil();
        soar.defaultCompleteMode=ToilCompleteMode.Delay;
        soar.defaultDuration=Duration;
        soar.initAction=()=>{
            pawn.pather.StopDead();
            Mount.pather.StopDead();
            pawn.rotationTracker.FaceCell(job.targetA.Cell);
            CombatFeedback.Play(BattleCue.Dash,pawn.DrawPos,Map);
        };
        soar.tickAction=()=>{
            var cell=Point(Progress).ToIntVec3();
            if(!cell.InBounds(Map) || cell.Roofed(Map)){EndJobWith(JobCondition.Incompletable);return;}
            if(cell!=job.targetA.Cell)Move(cell);
        };
        yield return soar;
        yield return Toils_General.Do(()=>{
            Move(job.targetA.Cell);
            FleckMaker.ThrowDustPuff(pawn.DrawPos,Map,1.5f);
        });
    }
}
