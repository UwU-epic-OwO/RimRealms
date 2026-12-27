using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal int masterworkGear;
    internal int ArtificerRank=>Active && !LostTraining?build.Rank(PathClass.Artificer):0;
    internal string Discipline=>ArtificerRank>=3?build.Subclass(PathClass.Artificer):"";
}

internal enum Adjustment { None, Efficient, Extract, Continuous, Heat, Cold, Housing, Endurance,
    Shoulder, Grip, Lean, Draft, Solar, Wind, Turbine, Charging, Pumps, Nutrients, Overpressure }

public sealed class WorkTune : ThingComp
{
    internal Adjustment mode;
    internal RecipeDef recipe;
    internal int left,capacity;
    internal bool trained,consecutive;
    Pawn maker;
    OriginComp Master=>maker is {Dead:false} && maker.Faction==Faction.OfPlayer &&
        maker.GetComp<OriginComp>() is {ArtificerRank:>=20} c?c:null;
    bool Masterwork=>Master?.masterworkGear==parent.thingIDNumber;
    bool Renewable=>trained || Masterwork;
    bool Disposable=>parent.def.defName is "Apparel_PackTurret" or "Turret_TacticalTurret";
    public override void PrePreTraded(TradeAction action,Pawn playerNegotiator,ITrader trader){
        if(Masterwork)Master.masterworkGear=0;
        maker=null;
    }
    internal float fraction;
    internal bool Power=>mode is Adjustment.Lean or Adjustment.Draft or Adjustment.Solar or Adjustment.Wind
        or Adjustment.Turbine or Adjustment.Pumps or Adjustment.Nutrients;
    internal static bool Supported(ThingDef d)=>d.defName is "DrugLab" or "Brewery" or "TableSculpting" or "FueledSmithy"
        or "WoodFiredGenerator" or "ChemfuelPoweredGenerator" or "Battery" or "HydroponicsBasin" or "SolarGenerator"
        or "WindTurbine" or "WatermillGenerator" or "GeothermalGenerator" or "ElectricSmithy" or "HandTailoringBench" or "ElectricTailoringBench" or "Turret_MiniTurret" or "Apparel_PackTurret" or "Turret_TacticalTurret" ||
        (d.IsApparel || d.IsWeapon) && GuildEnchantment.Eligible(d) ||
        ModsConfig.BiotechActive && d.race?.IsMechanoid==true;
    public override void PostExposeData(){
        Scribe_Values.Look(ref mode,"rrTune");
        if(mode==Adjustment.None)return;
        Scribe_References.Look(ref maker,"rrTuneMaker");
        Scribe_Defs.Look(ref recipe,"rrTuneRecipe");
        Scribe_Values.Look(ref left,"rrTuneLeft");
        Scribe_Values.Look(ref fraction,"rrTuneFraction");
        Scribe_Values.Look(ref capacity,"rrTuneMax");
        Scribe_Values.Look(ref trained,"rrTuneTaught");
        Scribe_Values.Look(ref consecutive,"rrTuneRun");
    }
    internal bool Timed=>Power || mode is Adjustment.Heat or Adjustment.Cold or Adjustment.Endurance;
    internal static bool Controlled(Pawn mech)=>ModsConfig.BiotechActive && mech.IsColonyMechPlayerControlled &&
        MechanitorUtility.GetOverseer(mech)?.Faction==Faction.OfPlayer;
    internal bool Works=>left>0 && (parent is not Pawn mech || Controlled(mech));
    internal bool Matches(RecipeDef def)=>Works && recipe==def;
    internal float Rate=>mode==Adjustment.Efficient?1.25f:mode==Adjustment.Continuous && consecutive?10f/7:1f;
    internal void Finish(RecipeDef def){
        if(left<=0 || recipe==null)return;
        consecutive=def==recipe;
        if(consecutive)Spend(1);
    }
    internal void Spend(int n){
        left=Math.Max(0,left-n);
        if(left==0 && parent is Apparel a)a.Wearer?.GetComp<OriginComp>()?.Invalidate();
    }
    internal bool CanRefit(Pawn p,Adjustment next,RecipeDef bill)=>!Disposable && Works && capacity>0 &&
        mode!=next && recipe==bill && p?.GetComp<OriginComp>()?.ArtificerRank>=14 && Eligible(p,next,bill,false);
    internal void Refit(Adjustment next){
        double proportion=(left-fraction)/(double)capacity;
        int baseUses=Units;
        mode=next;
        capacity=(int)((long)capacity*Units/baseUses);
        left=(int)Math.Floor(proportion*capacity+1e-8);
        consecutive=false;
        fraction=0;
        if(Timed && parent.Spawned)Current.Game.GetComponent<ActiveTunes>().Track(parent);
    }
    int Units=>Power?900000:mode switch{
        Adjustment.Overpressure=>120,Adjustment.Charging=>12000,Adjustment.Shoulder or Adjustment.Grip=>120,
        Adjustment.Housing=>300,Adjustment.Heat or Adjustment.Cold=>900000,
        Adjustment.Endurance=>300000,Adjustment.Continuous=>12,_=>6};
    internal void Install(Adjustment next,RecipeDef bill,int rank,bool renew,Pawn author=null){
        if(!renew){
            mode=next;
            recipe=bill;
            maker=rank>=20 && !Disposable?author:null;
            capacity=Units*(rank>=18?4:rank>=10?3:2)/2;
        }
        trained=!renew && rank>=6 && !Disposable;
        consecutive=false;
        fraction=0;
        left=capacity;
        if(Timed && parent.Spawned)Current.Game.GetComponent<ActiveTunes>().Track(parent);
    }
    internal static string Name(Adjustment m)=>("RR_Adjust"+m).Translate();
    internal static string Detail(Adjustment m)=>("RR_Adjust"+m+"Help").Translate();
    public override string CompInspectStringExtra(){
        var record=Current.Game?.GetComponent<SpellStorage>()?.On(parent);
        if(mode==Adjustment.None)return record?.Summary;
        string amount=Timed?left.ToStringTicksToPeriod():left+" / "+capacity;
        return Name(mode)+(recipe==null?"":" · "+recipe.LabelCap)+" · "+amount+
            (Masterwork?" · "+"RR_Masterwork".Translate():trained?" · "+"RR_Taught".Translate():"")+"\n"+Detail(mode)+(record==null?"":"\n"+record.Summary);
    }
    public override string GetDescriptionPart()=>CompInspectStringExtra();

    public override void PostSpawnSetup(bool respawningAfterLoad){
        if(!respawningAfterLoad && parent.def.defName=="Turret_TacticalTurret")GuildWeaponHit.TransferPack(this);
    }
    public override void PostPreApplyDamage(ref DamageInfo dinfo,out bool absorbed){
        absorbed=false;
        if(mode!=Adjustment.Housing || !Works || dinfo.Amount<=0 || !dinfo.Def.harmsHealth)return;
        float amount=Math.Min(dinfo.Amount,left);
        dinfo.SetAmount(dinfo.Amount-.2f*amount);
        Spend((int)Math.Ceiling(amount));
    }

    internal static bool Recipe(RecipeDef r)=>r?.products?.Count==1 && r.products[0].count==1 &&
        r.workSpeedStat!=null && (r.defName.StartsWith("RR_Make",StringComparison.Ordinal) ||
            r.products[0].thingDef==ThingDefOf.MedicineIndustrial || r.products[0].thingDef.IsApparel);
    internal bool Eligible(Pawn p,Adjustment next,RecipeDef bill,bool renew){
        if(p?.Spawned!=true || !p.IsColonistPlayerControlled || p.Drafted || p.Downed || !p.Awake() ||
            p.WorkTypeIsDisabled(WorkTypeDefOf.Crafting) || p.skills?.GetSkill(SkillDefOf.Crafting).Level is not >=4 ||
            !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) || !parent.Spawned || p.Map!=parent.Map ||
            parent.IsForbidden(p) || parent.IsBurning() || parent is Building && parent.Faction!=Faction.OfPlayer)return false;
        if(parent is Pawn mech && !Controlled(mech))return false;
        if(renew && !(Renewable && left==0 && next==mode && recipe==bill))return false;
        var c=p.GetComp<OriginComp>();
        if(!renew && !(c?.ArtificerRank>=2))return false;
        if(parent is Building_WorkTable table && (!Recipe(bill) || !table.BillStack.Bills.Any(b=>b.recipe==bill) || !bill.AvailableNow))return false;
        var id=parent.def.defName;
        bool advanced=renew || c.ArtificerRank>=6;
        return next switch{
            Adjustment.Grip=>parent.def.IsMeleeWeapon && !ModsConfig.IsActive("CETeam.CombatExtended"),
            Adjustment.Shoulder=>parent.def.IsRangedWeapon && !ModsConfig.IsActive("CETeam.CombatExtended") &&
                parent.GetComp<CompEquippable>()?.PrimaryVerb is Verb_Shoot v && v.verbProps.warmupTime>0,
            Adjustment.Lean or Adjustment.Draft=>id is "WoodFiredGenerator" or "ChemfuelPoweredGenerator" &&
                (next==Adjustment.Lean || advanced),
            Adjustment.Solar=>id=="SolarGenerator" && advanced,
            Adjustment.Wind=>id=="WindTurbine" && advanced,
            Adjustment.Turbine=>id is "WatermillGenerator" or "GeothermalGenerator" && (renew || c.ArtificerRank>=10),
            Adjustment.Charging=>id=="Battery",
            Adjustment.Pumps or Adjustment.Nutrients=>id=="HydroponicsBasin" && (next==Adjustment.Pumps || advanced),
            Adjustment.Efficient=>parent is Building_WorkTable,
            Adjustment.Extract=>bill?.defName=="RR_MakeMedicineIndustrial" && (renew || c.Discipline=="Alchemist"),
            Adjustment.Continuous=>parent.def.defName=="DrugLab" && (renew || c.Discipline=="Alchemist" && c.ArtificerRank>=9),
            Adjustment.Housing or Adjustment.Overpressure=>
                (id=="Turret_MiniTurret" || id=="Apparel_PackTurret" && ModsConfig.AnomalyActive && !ModsConfig.IsActive("CETeam.CombatExtended")) &&
                (next!=Adjustment.Overpressure || !ModsConfig.IsActive("CETeam.CombatExtended") && (renew || c.ArtificerRank>=5)) &&
                (renew || c.Discipline=="Artillerist"),
            Adjustment.Heat or Adjustment.Cold=>parent is Apparel && parent.GetStatValue(StatDef.Named("Insulation_"+next))>0 &&
                (renew || c.Discipline=="Armorer"),
            Adjustment.Endurance=>parent is Pawn && (renew || c.Discipline=="Battle Smith"),
            _=>false
        };
    }
    internal ThingDef Material=>parent is Apparel && parent.def.defName!="Apparel_PackTurret"?ThingDefOf.Cloth:ThingDefOf.Steel;
    public override IEnumerable<Gizmo> CompGetGizmosExtra(){
        if(!parent.Spawned || parent is Building && parent.Faction!=Faction.OfPlayer || parent is Pawn mech && !Controlled(mech))yield break;
        if(parent.def.defName=="Turret_TacticalTurret")yield break;
        if(SpellStorage.CurrentStore.StoreCommand(parent) is Command storage)yield return storage;
        if(Master is OriginComp author)yield return new Command_Toggle{groupable=false,
            defaultLabel="RR_Masterwork".Translate(),defaultDesc="RR_MasterHelp".Translate(maker.LabelShortCap),icon=Material.uiIcon,
            isActive=()=>Masterwork,toggleAction=()=>{if(Master==author)author.masterworkGear=Masterwork?0:parent.thingIDNumber;}};
        if(!Renewable && !parent.Map.mapPawns.FreeColonistsSpawned.Any(p=>p.GetComp<OriginComp>()?.ArtificerRank>=2))yield break;
        yield return new Command_Action{defaultLabel="RR_Tune".Translate(),defaultDesc="RR_TuneHelp".Translate(Material.LabelCap),
            icon=Material.uiIcon,groupable=false,action=Choose};
    }
    void Choose(){
        if(!parent.Spawned)return;
        var list=new List<FloatMenuOption>();
        void Offer(Adjustment next,RecipeDef bill,bool renew){
            var workers=parent.Map.mapPawns.FreeColonistsSpawned.Where(p=>Eligible(p,next,bill,renew)).ToArray();
            if(workers.Length==0)return;
            string label=Name(next)+(bill==null?"":" · "+bill.LabelCap);
            if(renew)label="RR_Renew".Translate(label);
            else{
                var experts=workers.Where(p=>CanRefit(p,next,bill)).ToList();
                if(experts.Count>0)list.Add(new FloatMenuOption("RR_Refit".Translate(label),()=>
                    Find.WindowStack.Add(new FloatMenu(experts.Select(p=>new FloatMenuOption(p.LabelShortCap,()=>{
                        if(!CanRefit(p,next,bill) || !p.CanReserveAndReach(parent,PathEndMode.Touch,Danger.Some))return;
                        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_Refit"),parent);
                        job.interactableIndex=(int)next;
                        job.dutyTag=bill?.defName;
                        p.jobs.TryTakeOrderedJob(job);
                    })).ToList()))){tooltip=new TipSignal("RR_RefitHelp".Translate()+"\n"+Detail(next))});
            }
            list.Add(new FloatMenuOption(label,()=>Find.WindowStack.Add(new FloatMenu(workers.Select(p=>
                new FloatMenuOption(p.LabelShortCap,()=>{
                    void Start(){
                        if(!Eligible(p,next,bill,renew) || !p.CanReserveAndReach(parent,PathEndMode.Touch,Danger.Some))return;
                        var material=p.Map.listerThings.ThingsOfDef(Material).Where(t=>t.stackCount>=5 && !t.IsForbidden(p) &&
                            !t.IsBurning() && p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Some,1,5))
                            .OrderBy(t=>t.Position.DistanceToSquared(p.Position)).FirstOrDefault();
                        if(material==null){Messages.Message("RR_TuneMissing".Translate(Material.LabelCap),MessageTypeDefOf.RejectInput,false);return;}
                        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_TuneWork"),parent,material);
                        job.count=5;
                        job.dutyTag=bill?.defName;
                        job.interactableIndex=(int)next*(renew?-1:1);
                        p.jobs.TryTakeOrderedJob(job);
                    }
                    if(left>0)Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_ReplaceTune".Translate(Name(mode),label),Start));
                    else Start();
                })).ToList()))){tooltip=new TipSignal(Detail(next)+"\n"+"RR_TuneHelp".Translate(Material.LabelCap))});
        }
        if(Renewable && left==0)Offer(mode,recipe,true);
        if(parent is Building_WorkTable table){
            foreach(var r in table.BillStack.Bills.Select(b=>b.recipe).Where(Recipe).Distinct()){
                Offer(Adjustment.Efficient,r,false);
                Offer(Adjustment.Extract,r,false);
                Offer(Adjustment.Continuous,r,false);
            }
        }else foreach(Adjustment next in Enum.GetValues(typeof(Adjustment)))
            if(next>=Adjustment.Heat)Offer(next,null,false);
        if(list.Count==0)Messages.Message("RR_NoTuner".Translate(),MessageTypeDefOf.RejectInput,false);
        else Find.WindowStack.Add(new FloatMenu(list));
    }
}

public sealed class TuneDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed) &&
        (job.def.defName=="RR_Refit" || pawn.Reserve(job.targetB,job,1,5,null,errorOnFailed));
    protected override IEnumerable<Toil> MakeNewToils(){
        var tune=job.targetA.Thing.TryGetComp<WorkTune>();
        var mode=(Adjustment)Math.Abs(job.interactableIndex);
        bool renew=job.interactableIndex<0;
        var recipe=string.IsNullOrEmpty(job.dutyTag)?null:DefDatabase<RecipeDef>.GetNamedSilentFail(job.dutyTag);
        if(job.def.defName=="RR_Refit"){
            this.FailOn(()=>tune==null || !tune.CanRefit(pawn,mode,recipe));
            yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
            yield return Toils_General.Wait(250).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(()=>tune.Refit(mode));
            yield break;
        }
        this.FailOn(()=>tune==null || !tune.Eligible(pawn,mode,recipe,renew));
        yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return Toils_Haul.StartCarryThing(TargetIndex.B);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        int ticks=(int)Math.Ceiling(500/Math.Max(.05f,pawn.GetStatValue(StatDefOf.GeneralLaborSpeed)));
        yield return Toils_General.Wait(ticks).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            var paid=pawn.carryTracker.CarriedThing;
            if(paid==null || paid!=job.targetB.Thing || paid.def!=tune.Material || paid.stackCount<5 ||
                !tune.Eligible(pawn,mode,recipe,renew)){EndJobWith(JobCondition.Incompletable);return;}
            paid.SplitOff(5).Destroy();
            tune.Install(mode,recipe,pawn.GetComp<OriginComp>()?.ArtificerRank??0,renew,pawn);
        });
    }
}

public sealed class LocalMedicine : RecipeWorker
{
    public override float GetIngredientCount(IngredientCount ingredient,Bill bill){
        float amount=base.GetIngredientCount(ingredient,bill);
        var setup=(bill?.billStack?.billGiver as Thing)?.TryGetComp<WorkTune>();
        return setup?.mode==Adjustment.Extract && setup.Matches(bill.recipe) &&
            ingredient.filter.Allows(ThingDefOf.MedicineHerbal)?Math.Max(1,amount-1):amount;
    }
}
