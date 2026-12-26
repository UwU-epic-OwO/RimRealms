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
    Building_WorkTable fabricationTable;
    Bill fabricationBill;
    int fabricationUntil;
    string creationMaterial,chosenWeather;
    void ExposeIndustry(){
        Scribe_Values.Look(ref creationMaterial,"rrCreationMaterial");
        Scribe_Values.Look(ref chosenWeather,"rrWeatherChoice");
        if(Scribe.mode==LoadSaveMode.Saving && !Fabricating)return;
        Scribe_References.Look(ref fabricationTable,"rrFabricationTable");
        Scribe_References.Look(ref fabricationBill,"rrFabricationBill");
        Scribe_Values.Look(ref fabricationUntil,"rrFabricationUntil");
    }
    bool Fabricating=>fabricationUntil>PowerTick && fabricationTable?.Spawned==true &&
        fabricationBill!=null && !fabricationBill.DeletedOrDereferenced && fabricationTable.BillStack.Bills.Contains(fabricationBill);
    bool ProductionBill(Building_WorkTable table,Bill b)=>b is Bill_Production && b is not Bill_Autonomous &&
        !b.suspended && b.recipe!=null && b.recipe.AvailableNow && b.recipe.AvailableOnNow(table,null) &&
        b.recipe.PawnSatisfiesSkillRequirements(Caster) && (b.recipe.products?.Count>0 || b.recipe.specialProducts?.Count>0) &&
        (b is Bill_ProductionWithUft unfinished && unfinished.BoundUft!=null?
            unfinished.BoundWorker==Caster:b.PawnAllowedToStartAnew(Caster));
    Building_WorkTable WorkbenchAt(IntVec3 cell){
        var map=Caster.Map;
        if(map==null || !cell.IsValid || !cell.InBounds(map) || cell.Fogged(map))return null;
        foreach(var thing in cell.GetThingList(map))
            if(thing is Building_WorkTable table)return table;
        return null;
    }
    void FabricationHint(LocalTargetInfo target){
        var cell=UI.MouseCell();
        var table=WorkbenchAt(cell);
        string key=table==null?"RR_FabBench":table.BillStack.Bills.Count==0?"RR_FabEmpty":
            !FabricationSite(table)?"RR_FabUnavailable":!CraftAim("fabricate",cell)?"RR_FabRange":"RR_FabQueue";
        GenUI.DrawMouseAttachment(null,key.Translate());
    }
    bool FabricationSite(Building_WorkTable table)=>table!=null && table.Spawned && table.Map==Caster.Map &&
        table.Faction==Caster.Faction && !table.IsForbidden(Caster) && !table.IsBurning() && table.CurrentlyUsableForBills() &&
        table.BillStack.Bills.Any(b=>b.ShouldDoNow() && ProductionBill(table,b));
    // Let the bench's normal work giver select ingredients, bill and any unfinished product.
    // Never manufacture a product here. Vanilla owns quality, costs, storage and bill counters.
    bool StartFabrication(Building_WorkTable table){
        if(Caster.Drafted || Fabricating || !FabricationSite(table))return false;
        var job=Caster.CurJob;
        if(job?.targetA.Thing!=table || Caster.jobs.curDriver is not JobDriver_DoBill){
            job=null;
            foreach(var giver in DefDatabase<WorkGiverDef>.AllDefsListForReading){
                if(giver.fixedBillGiverDefs?.Contains(table.def)!=true || giver.workType==null ||
                   Caster.WorkTypeIsDisabled(giver.workType) || Caster.WorkTagIsDisabled(giver.workTags) ||
                   giver.Worker is not WorkGiver_DoBill worker)continue;
                var next=worker.JobOnThing(Caster,table,false);
                if(next?.def!=JobDefOf.DoBill || next.targetA.Thing!=table || !ProductionBill(table,next.bill))continue;
                next.workGiverDef=giver;
                job=next;break;
            }
        }
        if(job==null || !ProductionBill(table,job.bill))return false;
        if(job!=Caster.CurJob && !Caster.jobs.TryTakeOrderedJob(job,requestQueueing:false))return false;
        fabricationTable=table;fabricationBill=job.bill;fabricationUntil=PowerTick+60000;
        return true;
    }
    internal void FinishFabrication(JobDriver_DoBill driver){
        if(!Fabricating || driver.workLeft<=0 || driver.job?.bill!=fabricationBill ||
            driver.job.targetA.Thing!=fabricationTable || driver.pawn!=Caster || !Caster.Spawned ||
            fabricationTable.Map!=Caster.Map || !fabricationTable.CurrentlyUsableForBills() ||
            !ProductionBill(fabricationTable,fabricationBill))return;
        CombatFeedback.Play(BattleCue.Forge,fabricationTable.DrawPos,Caster.Map);
        driver.workLeft=0;
        fabricationTable=null;fabricationBill=null;fabricationUntil=0;
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Fabricated"));
    }
    static readonly (string id,int tier,int count)[] Materials={
        ("WoodLog",5,75),("Cloth",5,50),("BlocksGranite",5,60),("BlocksLimestone",5,60),
        ("BlocksMarble",5,60),("BlocksSandstone",5,60),("BlocksSlate",5,60),
        ("Steel",6,40),("WoolSheep",6,30),("Chemfuel",7,20),("Plasteel",8,12),("Uranium",9,10)
    };
    static int CreationYield(string name,int rank){
        var choice=Materials.FirstOrDefault(m=>m.id==name);
        var def=choice.id==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(name);
        return def==null || choice.tier>rank || rank>9?0:Math.Min(def.stackLimit,choice.count*(4+rank-choice.tier)/4);
    }
    void ChooseMaterial(int rank){
        var choices=new List<FloatMenuOption>();
        foreach(var material in Materials){
            var d=DefDatabase<ThingDef>.GetNamedSilentFail(material.id);
            if(d==null)continue;
            int amount=CreationYield(material.id,rank);
            choices.Add(new FloatMenuOption(DisplayText.Get(amount>0?$"{d.LabelCap} × {amount}":$"{d.LabelCap} · requires rank {material.tier}"),
                amount>0?()=>{if(CastingSpell)return;creationMaterial=d.defName;AimLanding("shadowCreation",rank,null);}:null));
        }
        Find.WindowStack.Add(ChoiceMenu.Create(choices,"Creation"));
    }
    void CreationRanks(){
        var choices=new List<FloatMenuOption>();
        for(int n=5;n<=9;n++){
            int rank=n;
            if(Capacity(rank)==0)continue;
            string problem=CastProblem("shadowCreation",rank);
            choices.Add(new FloatMenuOption(DisplayText.Get($"Rank {rank} · "+(problem??CastCost("shadowCreation",rank))),problem==null?()=>ChooseMaterial(rank):null));
        }
        if(choices.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(choices,"Creation"));
    }
    void WeatherChoices(bool dangerous=false){
        var menu=new List<FloatMenuOption>();
        foreach(var d in SkyWard.Options(Caster.Map).Where(d=>SkyWard.Dangerous(d)==dangerous).OrderBy(d=>d.label)){
            var weather=d;
            menu.Add(new FloatMenuOption(DisplayText.Get(d.LabelCap+" · "+d.modContentPack?.Name),()=>{
                if(CastingSpell)return;
                chosenWeather=weather.defName;
                AimLanding("weather",8,null);
            }));
        }
        if(!dangerous && SkyWard.Options(Caster.Map).Any(SkyWard.Dangerous))
            menu.Add(new FloatMenuOption(DisplayText.Get("Dangerous weather…"),()=>WeatherChoices(true)));
        if(menu.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(menu,"Control Weather"));
        else Messages.Message(DisplayText.Get("No eligible weather on this map."),MessageTypeDefOf.RejectInput,false);
    }
    bool ValidIndustry(string id,int rank,IntVec3 cell){
        if(id=="shadowCreation")return CreationYield(creationMaterial??"WoodLog",rank)>0;
        if(id=="weather")return SkyWard.Options(Caster.Map).Any(d=>d.defName==chosenWeather);
        if(id!="fabricate")return true;
        if(StartFabrication(WorkbenchAt(cell)))return true;
        Messages.Message(DisplayText.Get("No eligible production job. Check ingredients, reservations, skill and bill restrictions. You keep the slot."),Caster,MessageTypeDefOf.RejectInput,false);
        return false;
    }
}

public sealed class SkyWard : MapComponent
{
    int until;
    string weather;
    public SkyWard(Map map):base(map){}
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref until,"rrSkyUntil");
        Scribe_Values.Look(ref weather,"rrSkyDef");
    }
    internal static bool Dangerous(WeatherDef d)=>d.isBad || d.doToxicBuildup || d.preventsShuttleLaunch ||
        d.favorability is Favorability.Bad or Favorability.VeryBad || d.eventMakers?.Any(e=>e.eventClass?.Name.Contains("Lightning")==true)==true;
    internal static IEnumerable<WeatherDef> Options(Map map){
        if(map==null || map.Biome.inVacuum || map.IsPocketMap)return Enumerable.Empty<WeatherDef>();
        return map.weatherDecider.WeatherCommonalities.Where(r=>r.commonality>0).Select(r=>r.weather)
            .Append(WeatherDefOf.Clear).Distinct().Where(d=>d!=null && d.minMonolithLevel<=0 &&
                d.temperatureRange.Includes(map.mapTemperature.OutdoorTemp));
    }
    internal void Apply(WeatherDef d){
        weather=d.defName;until=GenTicks.TicksGame+20000;
        map.weatherManager.TransitionTo(d);
    }
    internal bool Hold(int now){
        if(weather==null)return false;
        var d=DefDatabase<WeatherDef>.GetNamedSilentFail(weather);
        if(d!=null && until>now){
            if(map.weatherManager.curWeather!=d)map.weatherManager.TransitionTo(d);
            return true;
        }
        weather=null;until=0;
        var forced=map.weatherDecider.ForcedWeather;
        if(forced!=null)map.weatherManager.TransitionTo(forced);
        else map.weatherDecider.StartNextWeather();
        return true;
    }
}

[StaticConstructorOnStartup]
static class IndustryHooks
{
    static IndustryHooks(){
        var h=new Harmony("rimrealms.industry");
        h.Patch(AccessTools.Method(typeof(Toils_Recipe),"DoRecipeWork"),postfix:new HarmonyMethod(typeof(IndustryHooks),nameof(Recipe)));
        h.Patch(AccessTools.Method(typeof(WeatherDecider),"WeatherDeciderTick"),prefix:new HarmonyMethod(typeof(IndustryHooks),nameof(Weather)));
    }
    static void Recipe(Toil __result){
        var work=__result;
        work.AddPreTickIntervalAction(_=>{
            if(work.actor?.jobs?.curDriver is JobDriver_DoBill driver)
                work.actor.GetComp<OriginComp>()?.FinishFabrication(driver);
        });
    }
    static bool Weather(Map ___map)=>___map?.GetComponent<SkyWard>()?.Hold(GenTicks.TicksGame)!=true;
}
