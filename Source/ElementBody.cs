using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class SummonedPawn
{
    internal const string Terra="RimRealms_Terra";
    static readonly string[] TerraSuffix={"","_l","_r","_lr","_c","_lc","_rc","_lrc"};
    internal string TerraParts{
        get{
            int mask=0,side=1;
            foreach(var part in RaceProps.body.AllParts){
                if(part.def.defName=="RR_TerraFist"){
                    if(health.hediffSet.PartIsMissing(part))mask|=side;
                    side<<=1;
                }else if(part.def.defName=="RR_TerraCore" && health.hediffSet.PartIsMissing(part))mask|=4;
            }
            return TerraSuffix[mask&7];
        }
    }
    bool WorkingStone(string partName){
        var set=health.hediffSet;
        foreach(var part in RaceProps.body.AllParts)
            if(part.def.defName==partName && !set.PartIsMissing(part) &&
                set.GetPartHealth(part)>=part.def.GetMaxHealth(this)*.5f)return true;
        return false;
    }
    internal bool EarthCanHaul=>def.defName!=Terra || WorkingStone("RR_TerraFist");
    internal bool EarthFunctional=>def.defName!=Terra || EarthCanHaul && WorkingStone("RR_TerraCore");
}

// Use the same designations, reservations, safety checks and vanilla mining
// driver as a colonist. A Terra has no human work priorities or equipment.
public sealed class TerraMiner : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)=>FindMine(pawn);
    internal static Job FindMine(Pawn pawn){
        if(pawn is not SummonedPawn {def.defName:SummonedPawn.Terra,Spawned:true,Drafted:false,
            Downed:false,EarthFunctional:true} || pawn.InMentalState ||
            !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))return null;
        var giver=DefDatabase<WorkGiverDef>.GetNamed("Mine").Worker as WorkGiver_Scanner;
        if(giver==null || giver.ShouldSkip(pawn,false))return null;
        var targets=giver.PotentialWorkThingsGlobal(pawn);
        if(targets==null)return null;
        var rock=GenClosest.ClosestThing_Global_Reachable(pawn.Position,pawn.Map,targets,giver.PathEndMode,
            TraverseParms.For(pawn,giver.MaxPathDanger(pawn)),
            validator:t=>t is Mineable && !t.IsForbidden(pawn) && pawn.CanReserve(t) && giver.HasJobOnThing(pawn,t,false));
        if(rock==null)return null;
        var job=giver.JobOnThing(pawn,rock,false);
        if(job!=null)job.workGiverDef=giver.def;
        return job;
    }
}
