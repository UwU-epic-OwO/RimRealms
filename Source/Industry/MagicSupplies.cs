using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

// Both ordinary eating and ordered supply jobs go through Thing.Ingested.
public sealed class GoodberryHealing : IngestionOutcomeDoer
{
    protected override void DoIngestionOutcomeSpecial(Pawn pawn,Thing ingested,int ingestedCount){
        if(ingestedCount>0 && !pawn.Dead)OriginComp.HealWounds(pawn,ingestedCount);
    }
}

public sealed partial class MagicSupply : ThingWithComps
{
    internal string Id=>def.defName;
    internal bool Scroll=>Id.StartsWith("RR_Scroll",StringComparison.Ordinal);
    internal bool Berry=>Id=="RR_Goodberry";
    internal bool Medical=>Berry || Id is "RR_PotionHealing" or "RR_PotionAntitoxin";
    internal bool Aimed=>Scroll && Id!="RR_ScrollFeather";
    internal int Duration=>Id switch{"RR_ScrollMisty"=>30,"RR_ScrollFireball"=>90,"RR_ScrollGrowth"=>180,_=>60};
    internal bool InBag(Pawn p)=>p.inventory?.innerContainer.Contains(this)==true;
    internal bool CanUse(Pawn p,bool automatic=false){
        if(p?.Spawned!=true || (!p.IsColonistPlayerControlled && !(automatic && !Scroll && InBag(p) && p.GetComp<OriginComp>()?.HostileAdventurer==true)) || p.Downed || !p.Awake() || p.InMentalState ||
            p.GetComp<OriginComp>()==null || !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) ||
            Scroll && !p.health.capacities.CapableOf(PawnCapacityDefOf.Sight) ||
            Id=="RR_ScrollFireball" && p.WorkTagIsDisabled(WorkTags.Violent))return false;
        return !Destroyed && stackCount>0 && (!Berry || IngestibleNow) && (InBag(p) || p.carryTracker?.CarriedThing==this ||
            Spawned && Map==p.Map && !IsForbiddenFor(p) && !this.IsBurning());
    }
    bool IsForbiddenFor(Pawn p)=>this.IsForbidden(p);
    internal bool Patient(Pawn p,Pawn patient)=>Medical && patient!=null && patient!=p && patient.Spawned &&
        patient.Map==p.Map && patient.Faction==Faction.OfPlayer && !patient.Dead &&
        !p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && patient.GetComp<OriginComp>()!=null &&
        (Berry || patient.playerSettings==null || MedicalCareUtility.AllowsMedicine(patient.playerSettings.medCare,ThingDefOf.MedicineIndustrial));

    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var g in base.GetGizmos())yield return g;
        if(!Spawned)yield break;
        yield return UseCommand(null,false);
        if(Medical)yield return UseCommand(null,true);
    }
    internal static IEnumerable<Gizmo> Carried(Pawn pawn){
        if(pawn.inventory==null)yield break;
        if(pawn.Drafted){
            if(pawn.inventory.innerContainer.Any(t=>t is MagicSupply))yield return CombatItems(pawn);
            yield break;
        }
        foreach(var entry in SupplyCommands(pawn))yield return entry.command;
    }
    Command_Action UseCommand(Pawn user,bool administer){
        var cmd=new Command_Action{groupable=false,icon=def.uiIcon,defaultDesc=def.description,
            defaultLabel=(Berry?(administer?"RR_FeedGoodberry":"RR_EatGoodberry"):
                administer?"RR_AdministerDose":Scroll?"RR_ReadScroll":"RR_DrinkDose").Translate(def.LabelCap),
            action=()=>{
                if(user!=null){if(InBag(user))SelectTarget(user,administer);else Reject();return;}
                if(!Spawned)return;
                var opts=Map.mapPawns.FreeColonistsSpawned.Where(p=>CanUse(p) &&
                    p.CanReserveAndReach(this,PathEndMode.Touch,Danger.Some) &&
                    (administer?!p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor):Aimed || p.GetComp<OriginComp>().CanSupply(Id,p.Position)))
                    .Select(p=>new FloatMenuOption(p.LabelShortCap,()=>SelectTarget(p,administer))).ToList();
                if(opts.Count==0)Reject();else Find.WindowStack.Add(new FloatMenu(opts));
            }};
        if(user!=null && (!CanUse(user) || (administer?user.WorkTypeIsDisabled(WorkTypeDefOf.Doctor):
            !Aimed && !user.GetComp<OriginComp>().CanSupply(Id,user.Position))))
            cmd.Disable("RR_SupplyInvalid".Translate());
        return cmd;
    }
    static void Reject()=>Messages.Message("RR_SupplyInvalid".Translate(),MessageTypeDefOf.RejectInput,false);
    void SelectTarget(Pawn p,bool administer){
        if(!CanUse(p)){Reject();return;}
        if(!administer && !Aimed){Order(p,p);return;}
        var comp=p.GetComp<OriginComp>();
        Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetLocations=!administer,canTargetItems=false,canTargetBuildings=false,canTargetPawns=administer,
            mapObjectTargetsMustBeAutoAttackable=false,
            validator=t=>t.Map==p.Map && (administer?Patient(p,t.Thing as Pawn) && ((Pawn)t.Thing).GetComp<OriginComp>().CanSupply(Id,t.Cell):
                comp.CanSupply(Id,t.Cell))
        },target=>Order(p,target),t=>{if(!administer && t.IsValid && p.Spawned)comp.PreviewSupply(Id,t.Cell);});
    }
    internal void Order(Pawn p,LocalTargetInfo target){
        if(!CanUse(p)){Reject();return;}
        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_UseSupply"),this,target);
        job.count=1;
        p.jobs.TryTakeOrderedJob(job);
    }
}

public sealed class UseSupplyDriver : JobDriver
{
    MagicSupply Item=>job.targetA.Thing as MagicSupply;
    Pawn Patient=>job.targetB.Pawn;
    bool Automatic=>job.targetC.Pawn==pawn && Patient==pawn;
    bool Allowed(MagicSupply item)=>item!=null && item.CanUse(pawn,Automatic) && (!Automatic || pawn.GetComp<OriginComp>().KeepDrinking(item));
    bool Administer=>Patient!=null && Patient!=pawn;
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>Item!=null &&
        (Item.InBag(pawn) || pawn.Reserve(Item,job,1,1,null,errorOnFailed)) &&
        (!Administer || pawn.Reserve(Patient,job,1,-1,null,errorOnFailed));
    protected override IEnumerable<Toil> MakeNewToils(){
        // Preserve the toil sequence when the game reconstructs a job after pickup.
        var prepare=Toils_General.Wait(1);
        var wait=Toils_General.Wait(Administer?120:Item.Duration).WithProgressBarToilDelay(TargetIndex.B);
        this.FailOn(()=>!Allowed(Item) || Administer && !Item.Patient(pawn,Patient));
        yield return Toils_Jump.JumpIf(prepare,()=>Item.InBag(pawn));
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.A);
        if(Administer)yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return prepare;
        if(Administer)yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.Touch);
        yield return wait;
        yield return Toils_General.Do(()=>{
            var item=Item;
            var patient=Patient??pawn;
            var comp=patient.GetComp<OriginComp>();
            var cell=job.targetB.Cell;
            if(!Allowed(item) || !item.InBag(pawn) && pawn.carryTracker.CarriedThing!=item &&
                (Administer || !pawn.Position.AdjacentTo8WayOrInside(item.Position)) ||
                Administer && (!item.Patient(pawn,patient) || !pawn.Position.AdjacentTo8WayOrInside(patient.Position)) ||
                comp==null || !comp.CanSupply(item.Id,cell)){
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            if(item.Berry){
                float nutrition=item.Ingested(patient,FoodUtility.NutritionForEater(patient,item));
                patient.needs.food.CurLevel+=nutrition;
                patient.records?.AddTo(RecordDefOf.NutritionEaten,nutrition);
                return;
            }
            string id=item.Id;
            item.SplitOff(1).Destroy();
            comp.UseSupply(id,cell);
        });
    }
}

public sealed partial class OriginComp
{
    int healingReady,scrollFireReady;
    internal bool CanSupply(string id,IntVec3 cell){
        if(!Caster.Spawned || Caster.Dead || CastingSpell)return false;
        return id switch{
            // Match manual eating. Saved automatic food policies can predate this item.
            "RR_Goodberry"=>Caster.needs?.food is Need_Food food && Caster.FoodIsSuitable(ThingDef.Named(id)) &&
                !FoodUtility.InappropriateForTitle(ThingDef.Named(id),Caster,allowIfStarving:true) &&
                (food.CurLevel<food.MaxLevel || WorstWound(Caster)!=null),
            "RR_PotionHealing"=>PowerTick>=healingReady && WorstWound(Caster)!=null,
            "RR_PotionAntitoxin"=>!PoisonWard && Caster.RaceProps.IsFlesh,
            "RR_PotionStoneblood"=>TempHP<16,
            "RR_PotionInvisible"=>!BoonInvisible,
            "RR_PotionSight"=>!UtilityActive("darkvision"),
            "RR_PotionStride"=>!HasBoon("longstrider"),
            "RR_ScrollFeather"=>!HasBoon("featherFall"),
            "RR_ScrollRain"=>Caster.Position.InHorDistOf(cell,18) && GroundTarget("water",cell),
            "RR_ScrollLight"=>GroundTarget("light",cell),
            "RR_ScrollMisty"=>GroundTarget("misty",cell),
            "RR_ScrollTraps"=>Caster.Position.InHorDistOf(cell,18) && GroundTarget("findTraps",cell),
            "RR_ScrollGrowth"=>Caster.Position.InHorDistOf(cell,18) && GroundTarget("growth",cell) &&
                UtilityObjects("growth",cell).OfType<Plant>().Any(p=>!Current.Game.GetComponent<GrowthRecord>().plants.Contains(p)),
            "RR_ScrollFireball"=>PowerTick>=scrollFireReady && GroundTarget("fireball",cell),
            _=>false
        };
    }
    internal void PreviewSupply(string id,IntVec3 cell){
        if(!cell.InBounds(Caster.Map))return;
        if(id=="RR_ScrollFireball"){
            var cells=BlastCells("fireball",cell);
            GenDraw.DrawFieldEdges(cells,PreviewRisk(cells)?Color.red:Color.yellow);
        }else{
            int radius=id switch{"RR_ScrollLight"=>8,"RR_ScrollTraps"=>12,"RR_ScrollRain"=>4,"RR_ScrollGrowth"=>6,_=>0};
            if(radius>0)GenDraw.DrawRadiusRing(cell,radius);
        }
    }
    internal void UseSupply(string id,IntVec3 cell){
        switch(id){
            case "RR_PotionHealing": healingReady=PowerTick+15000; HealWounds(Caster,8); break;
            case "RR_PotionAntitoxin":
                HealthUtility.AdjustSeverity(Caster,HediffDefOf.ToxicBuildup,-.2f);
                poisonWardEnd=PowerTick+2500;
                Invalidate();
                break;
            case "RR_PotionSight": (utilityEffects??=new())["darkvision"]=PowerTick+10000; Invalidate(); break;
            case "RR_PotionStride": CastBoon("longstrider",Caster,1);break;
            case "RR_PotionStoneblood": GrantTemp(16,ThingDef.Named(id).LabelCap,PowerTick+960);break;
            case "RR_PotionInvisible": CastBoon("invisibility",Caster,2,900);break;
            case "RR_ScrollFeather": CastBoon("featherFall",Caster,1);break;
            case "RR_ScrollRain": UtilityRelease("water",cell);break;
            case "RR_ScrollLight": CastStructure("light",cell,0);break;
            case "RR_ScrollTraps": UtilityRelease("findTraps",cell);break;
            case "RR_ScrollMisty": TravelBySpell("misty",Caster,cell);break;
            case "RR_ScrollGrowth": UtilityRelease("growth",cell,true);break;
            case "RR_ScrollFireball": scrollFireReady=PowerTick+2500; ReleaseBlast("fireball",3,cell,true);break;
        }
    }
}
