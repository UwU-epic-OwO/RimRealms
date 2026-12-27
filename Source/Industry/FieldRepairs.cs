using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

internal static class FieldRepairs
{
    internal static int Amount(Apparel a)=>Math.Clamp(a.MaxHitPoints*4/5-a.HitPoints,0,20);
    internal static ThingDef Cost(Apparel a){
        if(a.GetComp<WorkTune>()?.Clothing!=true)return null;
        if(a.Stuff?.stuffProps?.categories is { } categories){
            if(categories.Any(c=>c.defName=="Metallic"))return ThingDefOf.Steel;
            if(categories.Any(c=>c.defName is "Fabric" or "Leathery"))return ThingDefOf.Cloth;
            return null;
        }
        if(a.def.costList?.Any(c=>c.thingDef==ThingDefOf.Steel || c.thingDef==ThingDefOf.Plasteel)==true)return ThingDefOf.Steel;
        return a.def.costList?.Any(c=>c.thingDef==ThingDefOf.Cloth)==true?ThingDefOf.Cloth:null;
    }
    internal static bool Valid(Pawn p,Pawn target,Apparel a,bool prepare){
        if(target?.Spawned!=true || p.Map!=target.Map || p.Drafted || p.Downed || !p.Awake() || !p.IsColonistPlayerControlled ||
            target.Faction!=Faction.OfPlayer || target.Dead || target.IsBurning() || target.IsForbidden(p) ||
            p.WorkTypeIsDisabled(WorkTypeDefOf.Crafting) || p.skills?.GetSkill(SkillDefOf.Crafting).Level is not >=4 ||
            !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))return false;
        if(prepare)return WorkTune.Expert(p,"Battle Smith",5) && WorkTune.Controlled(target) && MechRepairUtility.CanRepair(target) &&
            target.GetComp<WorkTune>() is WorkTune tune && tune.repairUntil<=GuildLedger.Now;
        return WorkTune.Expert(p,"Armorer",5) && a?.Wearer==target && !a.Destroyed && Amount(a)>0 && Cost(a)!=null;
    }
    internal static Gizmo Repair(Pawn wearer){
        if(!wearer.apparel.WornApparel.Any(a=>Amount(a)>0 && Cost(a)!=null) ||
            !wearer.Map.mapPawns.FreeColonistsSpawned.Any(p=>WorkTune.Expert(p,"Armorer",5)))return null;
        return new Command_Action{defaultLabel="RR_InPlace".Translate(),defaultDesc="RR_InPlaceHelp".Translate(),
            icon=ThingDefOf.Cloth.uiIcon,groupable=false,action=()=>{
                var list=new List<FloatMenuOption>();
                foreach(var a in wearer.apparel.WornApparel){
                    var material=Cost(a);
                    if(material==null || Amount(a)<=0)continue;
                    list.Add(new FloatMenuOption("RR_RepairQuote".Translate(a.LabelCap,Amount(a),material.LabelCap),()=>Select(wearer,a,false)));
                }
                if(list.Any())Find.WindowStack.Add(new FloatMenu(list));
            }};
    }
    internal static void Prepare(Pawn mech)=>Select(mech,null,true);
    static void Select(Pawn target,Apparel a,bool prepare){
        if(!target.Spawned)return;
        var list=new List<FloatMenuOption>();
        foreach(var p in target.Map.mapPawns.FreeColonistsSpawned){
            if(!Valid(p,target,a,prepare) || p!=target && !p.CanReserveAndReach(target,PathEndMode.Touch,Danger.Some))continue;
            list.Add(new FloatMenuOption(p.LabelShortCap,()=>{
                if(!Valid(p,target,a,prepare))return;
                Thing supply=prepare?null:WorkTune.Supply(p,Cost(a),3);
                if(!prepare && supply==null){Messages.Message("RR_NoRepairStock".Translate(Cost(a).LabelCap),MessageTypeDefOf.RejectInput,false);return;}
                var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed(prepare?"RR_PrepareMech":"RR_RepairWorn"),target,supply,a);
                job.count=3;
                p.jobs.TryTakeOrderedJob(job);
            }));
        }
        if(list.Any())Find.WindowStack.Add(new FloatMenu(list));
        else Messages.Message("RR_NoService".Translate(),MessageTypeDefOf.RejectInput,false);
    }
}

public sealed class ArtificerRepairDriver : JobDriver
{
    bool Prepare=>job.def.defName=="RR_PrepareMech";
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        (job.targetA.Pawn==pawn || pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed)) &&
        (Prepare || pawn.Reserve(job.targetB,job,1,3,null,errorOnFailed));
    protected override IEnumerable<Toil> MakeNewToils(){
        var target=job.targetA.Pawn;
        var piece=job.targetC.Thing as Apparel;
        this.FailOn(()=>!FieldRepairs.Valid(pawn,target,piece,Prepare));
        if(!Prepare){
            yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
        }
        if(target!=pawn)yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        int ticks=(int)Math.Ceiling((Prepare?250:300)/Math.Max(.05f,pawn.GetStatValue(StatDefOf.GeneralLaborSpeed)));
        yield return Toils_General.Wait(ticks).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            if(!FieldRepairs.Valid(pawn,target,piece,Prepare)){EndJobWith(JobCondition.Incompletable);return;}
            if(Prepare){
                var tune=target.GetComp<WorkTune>();
                tune.repairUntil=GuildLedger.Now+15000;
                tune.repairJob=-1;
                return;
            }
            var paid=pawn.carryTracker.CarriedThing;
            if(paid==null || paid!=job.targetB.Thing || paid.def!=FieldRepairs.Cost(piece) || paid.stackCount<3){
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            paid.SplitOff(3).Destroy();
            piece.HitPoints+=FieldRepairs.Amount(piece);
        });
    }
}
