using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class SummonedPawn
{
    internal bool AutoRepair;
    internal bool Repairable=>def.defName is BrassBody or Terra;
    internal bool AvailableForRepair=>Repairable && Spawned && Faction==Faction.OfPlayer &&
        !Dead && !Downed && !Drafted && !InMentalState && !this.IsBurning() &&
        carryTracker?.CarriedThing==null && !stances.FullBodyBusy && GetComp<OriginComp>()?.HasForm!=true;

    // Only the two purpose-built bodies support field repairs. Never call RestorePart
    // on an arbitrary pawn, or strip unrelated hediffs from a damaged branch.
    internal Hediff RepairTarget(bool missing){
        var set=health.hediffSet;
        if(!Repairable)return null;
        if(missing)return set.GetMissingPartsCommonAncestors().FirstOrDefault(h=>
            h.Part!=null && !h.Part.IsCorePart && !OriginComp.ProtectedBranch(set,h.Part));
        return set.hediffs.OfType<Hediff_Injury>().Where(h=>h.Severity>0 && h.Part!=null &&
            OriginComp.NaturalPath(set,h.Part)).OrderByDescending(h=>h.Severity).FirstOrDefault();
    }
    internal bool NeedsRepair=>Repairable && (RepairTarget(true)!=null || RepairTarget(false)!=null);
    internal string RepairCost=>def.defName==Terra?"1 stone chunk":RepairTarget(true)!=null?"1 component":"5 steel";
    internal string RepairStatus=>(AutoRepair?"Automatic":"Manual")+" · "+(NeedsRepair?RepairCost:"Intact");
    internal Command_Action RepairCommand()=>SpiritMechanic.CommandFor(this);
}

public sealed partial class OriginComp
{
    internal bool autoWarforgedRepair;
    void ExposeWarforgedRepair()=>Scribe_Values.Look(ref autoWarforgedRepair,"rrWarforgedRepair");
    internal bool WarforgedPatient=>Caster.Spawned && !Caster.Dead && Caster.Faction==Faction.OfPlayer &&
        !Caster.IsPrisoner && !HasForm && Creature.Warforged;
    internal string WarforgedRepairStatus=>(autoWarforgedRepair?"Automatic":"Manual")+
        (WorstWound(Caster)!=null?" · 5 steel":" · No eligible injury");
    Command_Action WarforgedRepairCommand()=>WarforgedPatient?SpiritMechanic.CommandFor(Caster):null;
    // Reuse the existing injury selection (including healing blocks, protected
    // anatomy and scar exclusions), without applying magical healing bonuses.
    internal Hediff_Injury FrameWound()=>WarforgedPatient?WorstWound(Caster):null;
}

public sealed class SpiritMechanic : WorkGiver_Scanner
{
    internal const string Id="RimRealms_FieldRepair";
    static bool Automatic(Pawn p)=>p is SummonedPawn s?s.AutoRepair:p.GetComp<OriginComp>()?.autoWarforgedRepair==true;
    internal static bool Available(Pawn p)=>p is SummonedPawn s?s.AvailableForRepair:
        p.GetComp<OriginComp>()?.WarforgedPatient==true && !p.Drafted && !p.InMentalState && !p.IsBurning() &&
        p.carryTracker?.CarriedThing==null && (p.Downed || !p.stances.FullBodyBusy);
    internal static Hediff Target(Pawn p,bool missing)=>p is SummonedPawn s?s.RepairTarget(missing):
        missing?null:p.GetComp<OriginComp>()?.FrameWound();
    internal static bool CanService(Pawn p,bool forced)=> (forced || Automatic(p)) && Available(p) &&
        (Target(p,true)!=null || Target(p,false)!=null);
    internal static Command_Action CommandFor(Pawn p){
        var spirit=p as SummonedPawn;
        var origin=p.GetComp<OriginComp>();
        return new Command_Action{
            defaultLabel=DisplayText.Get(Automatic(p)?"Repair · Auto":"Repair"),
            defaultDesc=DisplayText.Get((spirit==null?"Five steel mend up to 25 points of fresh injury. Missing parts, implants and scars are left alone.":
                p.def.defName==SummonedPawn.Terra?"One stone chunk rebuilds a lost part or mends up to 25 damage.":
                "One industrial component replaces a lost part. Five steel mend up to 25 damage.")+
                "\nUndraft and choose a crafter. Automatic repairs use the Crafting work priority.\n"+
                (spirit?.RepairStatus??origin.WarforgedRepairStatus)),
            icon=ThingDefOf.Steel.uiIcon,groupable=false,
            action=()=>{
                var list=new List<FloatMenuOption>{
                    new(DisplayText.Get(Automatic(p)?"Stop automatic repairs":"Allow automatic repairs"),()=>{
                        if(spirit!=null)spirit.AutoRepair=!spirit.AutoRepair;
                        else origin.autoWarforgedRepair=!origin.autoWarforgedRepair;
                    })
                };
                if(!Available(p))list.Add(new FloatMenuOption(DisplayText.Get("Undraft and wait for a safe opportunity"),null));
                else if(Target(p,true)!=null || Target(p,false)!=null){
                    foreach(var worker in p.Map.mapPawns.FreeColonistsSpawned.Where(w=>w!=p && Capable(w))
                        .OrderByDescending(w=>w.skills.GetSkill(SkillDefOf.Crafting).Level)){
                        var job=Plan(worker,p,true);
                        string label=worker.LabelShortCap+" · Crafting "+worker.skills.GetSkill(SkillDefOf.Crafting).Level+" · "+(spirit?.RepairCost??"5 steel");
                        list.Add(new FloatMenuOption(DisplayText.Get(label+(job==null?" unavailable":"")),
                            job==null?null:()=>worker.jobs.TryTakeOrderedJob(job,JobTag.Misc)));
                    }
                    if(list.Count==1)list.Add(new FloatMenuOption(DisplayText.Get("No available crafter"),null));
                }else list.Add(new FloatMenuOption(DisplayText.Get("No damage to repair"),null));
                Find.WindowStack.Add(ChoiceMenu.Create(list));
            }
        };
    }
    public override PathEndMode PathEndMode=>PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest=>ThingRequest.ForGroup(ThingRequestGroup.Pawn);
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)=>
        pawn.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(Automatic);
    internal static bool Capable(Pawn p)=>p.IsFreeColonist && p.Spawned && !p.Drafted && !p.Downed && !p.InMentalState &&
        p.Awake() && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
        p.skills?.GetSkill(SkillDefOf.Crafting)?.TotallyDisabled==false &&
        !p.WorkTypeIsDisabled(DefDatabase<WorkGiverDef>.GetNamed(Id).workType);
    public override bool HasJobOnThing(Pawn pawn,Thing t,bool forced=false)=>t is Pawn s && Plan(pawn,s,forced)!=null;
    public override Job JobOnThing(Pawn pawn,Thing t,bool forced=false)=>t is Pawn s?Plan(pawn,s,forced):null;
    internal static Job Plan(Pawn worker,Pawn s,bool forced){
        if(worker==s || !CanService(s,forced) || !Capable(worker) || worker.Map!=s.Map ||
            s.IsForbidden(worker) || !worker.CanReserveAndReach(s,PathEndMode.Touch,Danger.Some))return null;
        bool stone=s.def.defName==SummonedPawn.Terra;
        bool missing=Target(s,true)!=null;
        int count=stone || missing?1:5;
        var request=stone?ThingRequest.ForGroup(ThingRequestGroup.HaulableEver):
            ThingRequest.ForDef(missing?ThingDefOf.ComponentIndustrial:ThingDefOf.Steel);
        var material=GenClosest.ClosestThingReachable(worker.Position,worker.Map,request,PathEndMode.ClosestTouch,
            TraverseParms.For(worker,Danger.Some),validator:t=>(!stone || t.def.IsWithinCategory(ThingCategoryDefOf.StoneChunks)) &&
            t.stackCount>=count && !t.IsForbidden(worker) && !t.IsBurning() && worker.CanReserve(t,1,count));
        if(material==null)return null;
        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed(Id),s,material);
        job.count=count;
        job.playerForced=forced;
        return job;
    }
}

public sealed class FieldRepairDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed) && pawn.Reserve(job.targetB,job,1,job.count,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        var spirit=(Pawn)job.targetA.Thing;
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(()=>!SpiritMechanic.CanService(spirit,job.playerForced) ||
            !SpiritMechanic.Capable(pawn) || spirit.IsForbidden(pawn));
        yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return Toils_Haul.StartCarryThing(TargetIndex.B,failIfStackCountLessThanJobCount:true);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        int level=pawn.skills.GetSkill(SkillDefOf.Crafting).Level;
        var work=Toils_General.WaitWith(TargetIndex.A,6000/(10+level),true,face:TargetIndex.A);
        work.activeSkill=()=>SkillDefOf.Crafting;
        if(ModsConfig.BiotechActive)work.PlaySustainerOrSound(SoundDefOf.RepairMech_Touch);
        work.WithEffect(spirit.def.defName==SummonedPawn.Terra?EffecterDefOf.ConstructDirt:EffecterDefOf.ConstructMetal,TargetIndex.A);
        yield return work;
        yield return Toils_General.Do(()=>{
            var carried=pawn.carryTracker.CarriedThing;
            if(carried!=job.targetB.Thing || !Apply(spirit,carried))return;
            (spirit as SummonedPawn)?.CheckPlumage();
            pawn.skills.Learn(SkillDefOf.Crafting,60);
            CombatFeedback.Play(BattleCue.Raise,spirit.DrawPos,spirit.Map,false);
        });
    }
    internal static bool Apply(Pawn spirit,Thing carried){
        if(!SpiritMechanic.Available(spirit))return false;
        bool stone=spirit.def.defName==SummonedPawn.Terra;
        bool rebuild=stone?SpiritMechanic.Target(spirit,true)!=null:carried?.def==ThingDefOf.ComponentIndustrial;
        int cost=stone || rebuild?1:5;
        if(carried==null || carried.stackCount<cost ||
            (stone?!carried.def.IsWithinCategory(ThingCategoryDefOf.StoneChunks):
            carried.def!=(rebuild?ThingDefOf.ComponentIndustrial:ThingDefOf.Steel)) ||
            SpiritMechanic.Target(spirit,rebuild) is not Hediff part)return false;
        if(part is Hediff_MissingPart)spirit.health.RemoveHediff(part);
        else{
            float budget=25;
            while(budget>0 && SpiritMechanic.Target(spirit,false) is Hediff_Injury injury){
                float amount=System.Math.Min(budget,injury.Severity);
                injury.Heal(amount);
                budget-=amount;
                if(injury.Severity>0)break;
            }
        }
        carried.SplitOff(cost).Destroy();
        return true;
    }
}
