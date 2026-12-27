using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal float IndustryTestHealth=>TempHP;
}

// Only run in a disposable autostart colony. Check actual loaded defs, reservations and driver completion.
public sealed class IndustryChecks : GameComponent
{
    public IndustryChecks(Game game){}
    int frame;
    void Report(string line)=>File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath,"industry.txt"),line+"\n");
    void Check(bool valid,string label){
        if(!valid)throw new Exception(label);
        Report("OK "+label);
    }
    public override void GameComponentUpdate(){
        if(!GenCommandLine.CommandLineArgPassed("rrindustry") || Current.ProgramState!=ProgramState.Playing)return;
        try{
            Find.TickManager.Pause();
            if(++frame==12){
                if(GenCommandLine.CommandLineArgPassed("rrindustryload"))Reload();
                else Run();
            }
            if(frame==24)ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,"Research.png"));
            if(frame==32){Report("PASS");Application.Quit();}
        }catch(Exception e){Report("FAIL "+e);Application.Quit();}
    }
    void Reload(){
        Check(Discoveries.Samples.All(Discoveries.Known),"all seven discoveries after reload");
        Check(Find.CurrentMap.mapPawns.FreeColonistsSpawned.Any(q=>q.GetComp<OriginComp>()?.Discipline=="Alchemist"),"Alchemist after reload");
        Check(Find.CurrentMap.listerThings.ThingsOfDef(ThingDef.Named("Turret_MiniTurret"))
            .Any(t=>t.TryGetComp<WorkTune>() is {mode:Adjustment.Overpressure,left:119}),"turret after reload");
        Check(GuildLedger.CurrentLedger.MaterialCount(GuildJob.Warg)==2,"contract table after reload");
        Check(Current.Game.GetComponent<SupplyOrder>().price==750,"pending order after reload");
    }
    void CheckUtilities(Map map,Pawn pawn){
        ThingWithComps Make(string name){
            var d=ThingDef.Named(name);
            return (ThingWithComps)ThingMaker.MakeThing(d,d.MadeFromStuff?GenStuff.DefaultStuffFor(d):null);
        }
        var turret=Make("Turret_MiniTurret");
        turret.SetFaction(Faction.OfPlayer);
        var cellA=GenRadial.RadialCellsAround(pawn.Position,9,false).First(c=>c.InBounds(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && c.GetEdifice(map)==null);
        GenSpawn.Spawn(turret,cellA,map);
        var housing=turret.GetComp<WorkTune>();
        housing.Install(Adjustment.Housing,null,3,false);
        var info=new DamageInfo(DamageDefOf.Bullet,20);
        housing.PostPreApplyDamage(ref info,out _);
        Check(info.Amount==16 && housing.left==280,"reinforced housing");
        housing.Install(Adjustment.Overpressure,null,5,false);
        var shot=(Bullet)GenSpawn.Spawn(ThingDef.Named("Bullet_MiniTurret"),cellA,map);
        var gun=Make("Gun_MiniTurret");
        int original=shot.def.projectile.GetDamageAmount(gun);
        shot.Launch(turret,pawn.Position,pawn.Position,ProjectileHitFlags.All,false,gun);
        Check(shot.DamageAmount==Mathf.RoundToInt(original*1.15f) && housing.left==119,"direct shot uses overpressure once");
        shot.Destroy();
        if(ModsConfig.AnomalyActive){
            var pack=Make("Apparel_PackTurret");
            pack.GetComp<WorkTune>().Install(Adjustment.Housing,null,5,false);
            var grenade=(Projectile)GenSpawn.Spawn(ThingDef.Named("Grenade_TurretPack"),pawn.Position,map);
            grenade.Launch(pawn,cellA,cellA,ProjectileHitFlags.All,false,pack);
            for(int tick=0;tick<120 && !grenade.Destroyed;tick++)Find.TickManager.DoSingleTick();
            Check(map.listerThings.ThingsOfDef(ThingDef.Named("Turret_TacticalTurret"))
                .Any(t=>t.TryGetComp<WorkTune>() is {mode:Adjustment.Housing,left:300}),"Anomaly turret inherits pack adjustment");
        }
        var battery=Make("Battery");
        var cell=battery.GetComp<CompPowerBattery>();
        var other=Make("Battery").GetComp<CompPowerBattery>();
        var tune=battery.GetComp<WorkTune>();
        tune.Install(Adjustment.Charging,null,2,false);
        cell.AddEnergy(400);
        other.AddEnergy(400);
        Check(Math.Abs(cell.StoredEnergy-260)<.01f && Math.Abs(other.StoredEnergy-200)<.01f &&
            Math.Abs(tune.left-tune.fraction-11740)<.01f,"charging efficiency and separate service budgets");
        cell.AddEnergy(1000);
        Check(Math.Abs(cell.StoredEnergy-600)<.01f && cell.AmountCanAccept<.001f,"no overcharge");
        var generator=Make("WoodFiredGenerator");
        var power=generator.GetComp<CompPowerTrader>();
        power.PowerOutput=1000;
        var fuel=generator.GetComp<CompRefuelable>();
        fuel.Refuel(5);
        float before=fuel.Fuel;
        generator.GetComp<WorkTune>().Install(Adjustment.Draft,null,6,false);
        fuel.ConsumeFuel(1);
        Check(Math.Abs(before-fuel.Fuel-1.4f)<.01f && Math.Abs(power.PowerOutput-1250)<.01f,"forced draft output and fuel");
        power.PowerOutput=0;
        Check(power.PowerOutput==0,"zero production");
        var basin=Make("HydroponicsBasin");
        var pumps=basin.GetComp<CompPowerTrader>();
        pumps.PowerOutput=-70;
        basin.GetComp<WorkTune>().Install(Adjustment.Pumps,null,2,false);
        Check(Math.Abs(pumps.PowerOutput+56)<.01f,"efficient pumps");
        var helmet=Make("Apparel_Tuque");
        var coat=Make("Apparel_Parka");
        var knife=Make("MeleeWeapon_Knife");
        var rifle=Make("Gun_AssaultRifle");
        foreach(var (id,item) in new[]{("Lamplight",helmet),("Lifeline",coat),("Quarry",knife),("SureGrip",knife),("Snaring",rifle),("Rime",knife)}){
            var rune=ThingDef.Named("RR_Rune"+id);
            Check(("RR_Gear_"+id).CanTranslate() && WorkshopRunes.IsOrdinary(rune.defName) &&
                !GuildGoods.Runes.Contains(rune.defName) && GuildEnchantment.Block(item,rune)==null,"workshop rune "+id);
        }
        var glyph=rifle.GetComp<GuildEnchantment>();
        glyph.effect="FlameTongue";
        glyph.level=2;
        var setup=rifle.GetComp<WorkTune>();
        setup.Install(Adjustment.Shoulder,null,2,false);
        setup.Spend(120);
        Check(!setup.Works && glyph.effect=="FlameTongue" && glyph.level==2,"handling expires independently of both enchantments");
    }
    void Run(){
        var map=Find.CurrentMap;
        var p=map.mapPawns.FreeColonistsSpawned.First(q=>q.skills?.GetSkill(SkillDefOf.Intellectual).TotallyDisabled==false && q.Awake() && !q.Downed);
        var c=p.GetComp<OriginComp>();
        Check(c!=null && c.Build.Level==0,"classless worker");
        c.ProbeSpellInventory(Check,Report);
        var bills=DefDatabase<RecipeDef>.AllDefsListForReading.Where(r=>r.defName.StartsWith("RR_Make")).ToList();
        Check(bills.Count>=30,"production bills "+bills.Count);
        foreach(var b in bills){
            Check(b.recipeUsers.All(t=>t.AllRecipes.Contains(b)) && b.researchPrerequisite!=null &&
                b.ingredients.All(i=>i.filter.AllowedThingDefs.Count()==1 && b.fixedIngredientFilter.Allows(i.filter.AllowedThingDefs.Single())) &&
                b.products.Single().count==1,b.defName);
        }
        Check(Discoveries.Samples.Length==7 && !GuildGoods.Runes.Contains("RR_RuneRime"),"seven examples and separate treasure pool");
        var board=ThingMaker.MakeThing(ThingDef.Named("RR_NoticeBoard"));
        board.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(p.Position,map,6),map);
        var order=Current.Game.GetComponent<SupplyOrder>();
        var part=ThingDef.Named("RR_ArcaneComponent");
        var supplier=DefDatabase<TraderKindDef>.GetNamed("Caravan_Outlander_Exotic").stockGenerators.OfType<ArcaneStock>().Single();
        var rotation=Enumerable.Range(0,6).Select(i=>supplier.GenerateThings(map.Tile).Last().GetInnerIfMinified().def).ToArray();
        Check(rotation.Distinct().Count()==6 && rotation.All(d=>d!=part && supplier.HandlesThingDef(d)),"merchant rotates all six examples");
        Check(order.Place(part) && order.price==750 && !order.Collect(board),"quoted price and waiting period");
        order.due=GuildLedger.Now;
        var silver=ThingMaker.MakeThing(ThingDefOf.Silver);
        silver.stackCount=500;
        GenPlace.TryPlaceThing(silver,board.Position,map,ThingPlaceMode.Near);
        var more=ThingMaker.MakeThing(ThingDefOf.Silver);
        more.stackCount=250;
        GenPlace.TryPlaceThing(more,board.Position,map,ThingPlaceMode.Near);
        Check(order.Collect(board) && !order.Collect(board),"collect once");
        var sample=map.listerThings.ThingsOfDef(part).Single();
        Check(sample.stackCount==2 && !Discoveries.Known(part),"unspent sample");
        Check(Discoveries.Samples.Select(d=>d.GetCompProperties<SampleProperties>().analysisID).Distinct().Count()==7,"distinct discovery IDs");
        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_StudyExample"),sample);
        job.thingDefToCarry=part;
        p.jobs.TryTakeOrderedJob(job);
        for(int i=0;i<2400 && !Discoveries.Known(part);i++)Find.TickManager.DoSingleTick();
        Check(Discoveries.Known(part) && sample.stackCount==2 && !sample.Destroyed,"study work preserves both components");
        foreach(var def in Discoveries.Samples){
            var project=Discoveries.Project(def);
            if(def!=part)Check(!project.AnalyzedThingsRequirementsMet && Discoveries.Study(def),"study "+def.defName);
            Check(project.AnalyzedThingsRequirementsMet && !Discoveries.Study(def),"analysis tracked once "+def.defName);
        }
        Check(supplier.GenerateThings(map.Tile).Single().stackCount>=2,"extra parts after all research examples");
        var dose=(MagicSupply)ThingMaker.MakeThing(ThingDef.Named("RR_PotionStride"));
        dose.stackCount=2;
        GenPlace.TryPlaceThing(dose,p.Position,map,ThingPlaceMode.Near);
        Check(c.CanSupply(dose.Id,p.Position),"can drink");
        dose.Order(p,p);
        for(int i=0;i<300 && dose.stackCount==2;i++)Find.TickManager.DoSingleTick();
        Check(!dose.Destroyed && dose.stackCount==1 && !c.CanSupply(dose.Id,p.Position),"one dose consumed and duplicate blocked");
        var cooler=ThingMaker.MakeThing(ThingDef.Named("PassiveCooler"));
        var fuel=cooler.TryGetComp<CompRefuelable>();
        var gear=cooler.TryGetComp<GuildEnchantment>();
        Check(gear!=null && GuildEnchantment.Block(cooler,ThingDef.Named("RR_RuneRime"))==null &&
            GuildEnchantment.Block(cooler,ThingDef.Named("RR_RunePlusOne"))!=null,"cooler accepts only Rime");
        gear.effect="Rime";
        fuel.Refuel(5);
        float before=fuel.Fuel;
        fuel.ConsumeFuel(1);
        Check(Math.Abs(before-fuel.Fuel-.8f)<.001,"fuel rate");
        Check(ClassCatalog.Options(PathClass.Artificer).Length==(ModsConfig.BiotechActive?4:3),"discipline availability");
        var specialist=map.mapPawns.FreeColonistsSpawned.First(q=>q.GetComp<OriginComp>()?.Build.Level==0 &&
            !q.WorkTypeIsDisabled(WorkTypeDefOf.Crafting) && q.Awake() && !q.Downed);
        var maker=specialist.GetComp<OriginComp>();
        maker.Build.XP=355000;
        for(int n=1;n<=3;n++)
            Check(maker.Advance(PathClass.Artificer,n==1?"Arcana":"","",n==3?"Alchemist":""),"Artificer level "+n);
        Check(maker.MaxSlots==3 && maker.AlwaysReady(SpellLists.Index("mending")) && maker.AlwaysReady(SpellLists.Index("word")),
            "half caster and prepared grants");
        Check(maker.MartialActions()!=null && maker.ArtificerActions().Any(a=>a.Id=="rrMist"),"Alchemist action");
        specialist.skills.GetSkill(SkillDefOf.Crafting).Level=10;
        var lab=(Building_WorkTable)ThingMaker.MakeThing(ThingDef.Named("DrugLab"),ThingDefOf.Steel);
        lab.SetFaction(Faction.OfPlayer);
        var site=GenRadial.RadialCellsAround(p.Position,12,true).First(cell=>
            GenAdj.OccupiedRect(cell,Rot4.North,lab.def.size).ExpandedBy(1).All(t=>t.InBounds(map) &&
                t.Standable(map) && t.GetEdifice(map)==null && t.GetFirstPawn(map)==null && !t.Fogged(map)));
        GenSpawn.Spawn(lab,site,map);
        var setup=lab.GetComp<WorkTune>();
        var local=DefDatabase<RecipeDef>.GetNamed("RR_MakeMedicineIndustrial");
        Find.ResearchManager.FinishProject(local.researchPrerequisite,false,null,true);
        var bill=new Bill_Production(local){repeatMode=BillRepeatModeDefOf.Forever,suspended=true};
        lab.BillStack.AddBill(bill);
        var herbs=local.ingredients.Single(i=>i.filter.Allows(ThingDefOf.MedicineHerbal));
        int Cost()=>herbs.CountRequiredOfFor(ThingDefOf.MedicineHerbal,local,bill);
        Check(Cost()==3 && setup.Eligible(specialist,Adjustment.Extract,local,false),"baseline herbs and tuning eligibility");
        var metal=ThingMaker.MakeThing(ThingDefOf.Steel);
        metal.stackCount=10;
        GenSpawn.Spawn(metal,specialist.Position,map);
        var tune=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_TuneWork"),lab,metal);
        tune.count=5;
        tune.dutyTag=local.defName;
        tune.interactableIndex=(int)Adjustment.Extract;
        specialist.jobs.TryTakeOrderedJob(tune);
        for(int i=0;i<2300 && setup.left==0;i++)Find.TickManager.DoSingleTick();
        Check(setup.left==6 && Cost()==2 && metal.stackCount==5,"real setup job, 5 steel, 6 uses, 2 herbs");
        var worker=map.mapPawns.FreeColonistsSpawned.First(q=>q!=specialist && q.GetComp<OriginComp>()?.Build.Level==0 &&
            !q.WorkTypeIsDisabled(WorkTypeDefOf.Crafting) && !q.skills.GetSkill(SkillDefOf.Intellectual).TotallyDisabled && q.Awake());
        worker.skills.GetSkill(SkillDefOf.Intellectual).Level=12;
        worker.skills.GetSkill(SkillDefOf.Crafting).Level=12;
        worker.jobs.StopAll();
        specialist.jobs.StopAll();
        var cloth=ThingMaker.MakeThing(ThingDefOf.Cloth);
        cloth.stackCount=3;
        var medicine=ThingMaker.MakeThing(ThingDefOf.MedicineHerbal);
        medicine.stackCount=2;
        GenPlace.TryPlaceThing(cloth,lab.InteractionCell,map,ThingPlaceMode.Near);
        GenPlace.TryPlaceThing(medicine,lab.InteractionCell,map,ThingPlaceMode.Near);
        // Other colonists must not request this bill before its fixture ingredients exist.
        bill.suspended=false;
        bill.nextTickToSearchForIngredients=0;
        bill.ingredientSearchRadius=5;
        bill.SetPawnRestriction(worker);
        var giver=(WorkGiver_DoBill)DefDatabase<WorkGiverDef>.GetNamed("DoBillsProduceDrugs").Worker;
        Check(bill.ShouldDoNow() && bill.PawnAllowedToStartAnew(worker) && worker.CanReserve(lab) &&
            !medicine.IsForbidden(worker) && !cloth.IsForbidden(worker) && lab.UsableForBillsAfterFueling(),
            "bench, worker and ingredients ready");
        var production=giver.JobOnThing(worker,lab,true);
        Check(production?.bill==bill,"vanilla drug work giver accepts two herbs and three cloth");
        production.playerForced=true;
        worker.jobs.StartJob(production,JobCondition.InterruptForced);
        for(int i=0;i<6000 && worker.CurJob==production && setup.left==6;i++)Find.TickManager.DoSingleTick();
        Check(setup.left==5 && medicine.Destroyed && cloth.Destroyed,"unclassed worker actually completes a tuned bill");
        bill.suspended=true;
        for(int i=0;i<5;i++)bill.Notify_IterationCompleted(worker,new System.Collections.Generic.List<Thing>());
        Check(setup.left==0 && Cost()==3,"ordinary worker completes six bills, full cost returns");
        specialist.jobs.StopAll();
        specialist.drafter.Drafted=true;
        var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,specialist,specialist.RaceProps.body.corePart);
        wound.Severity=3;
        specialist.health.AddHediff(wound);
        Check(maker.CanInvent("Mist",specialist),"drafted Alchemist can heal");
        var mist=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_FieldAction"),specialist);
        mist.dutyTag="Mist";
        specialist.jobs.TryTakeOrderedJob(mist);
        for(int i=0;i<80 && maker.Charges("rrIngenuity",2)==2;i++)Find.TickManager.DoSingleTick();
        Check(!specialist.health.hediffSet.hediffs.Contains(wound) && maker.Charges("rrIngenuity",2)==1,"Restorative Mist heals and spends one charge");
        specialist.drafter.Drafted=false;
        for(int n=4;n<=11;n++)Check(maker.Advance(PathClass.Artificer,"",""),"Artificer level "+n);
        int index=SpellLists.Index("falseLife");
        if(!maker.Prepared("falseLife"))maker.ChangePage(index);
        var hat=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Tuque"),ThingDefOf.Cloth);
        GenPlace.TryPlaceThing(hat,specialist.Position,map,ThingPlaceMode.Near);
        var storage=SpellStorage.CurrentStore;
        int slots=maker.SlotsLeft(1);
        Check(storage.CanStore(specialist,hat,"falseLife") && slots>0,"prepared spell and shared slot");
        var store=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_StoreSpell"),hat);
        store.dutyTag="falseLife";
        specialist.jobs.TryTakeOrderedJob(store);
        for(int i=0;i<500 && storage.On(hat)==null;i++)Find.TickManager.DoSingleTick();
        Check(storage.On(hat)!=null && maker.SlotsLeft(1)==slots-1,"item stores a paid spell");
        worker.apparel.Wear(hat,true);
        var reader=worker.GetComp<OriginComp>();
        var release=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_ReleaseSpell"),worker,hat);
        release.dutyTag="falseLife";
        release.count=storage.On(hat).expires;
        worker.jobs.TryTakeOrderedJob(release);
        for(int i=0;i<120 && storage.On(hat)!=null;i++)Find.TickManager.DoSingleTick();
        Check(reader.Build.Level==0 && reader.IndustryTestHealth==16 && storage.On(hat)==null && maker.SlotsLeft(1)==slots-1,
            "classless wearer releases False Life once");
        setup.Install(Adjustment.Efficient,local,14,false);
        setup.Spend(3);
        setup.Refit(Adjustment.Continuous);
        Check(setup.left==12 && setup.capacity==18 && !setup.consecutive,"refit preserves remaining proportion");
        setup.Refit(Adjustment.Efficient);
        Check(setup.left==6 && setup.capacity==9,"no refit duplication");
        CheckUtilities(map,p);
        var legacy=new GuildLedger(Current.Game);
        Check(legacy.Rewards(GuildJob.Bounty,false).Single()=="Silver" &&
            legacy.Rewards(GuildJob.Warg,false).Contains("RR_RuneWarning"),"legacy rewards");
        var ledger=GuildLedger.CurrentLedger;
        ledger.stage=GuildStage.Waiting;
        ledger.deadline=0;
        ledger.Open(map);
        Check(ledger.stage==GuildStage.Offered && ledger.MaterialCount(GuildJob.Sabotage)==3 &&
            ledger.Rewards(GuildJob.Fallen,false).SequenceEqual(legacy.Rewards(GuildJob.Fallen,false)),"new rewards and opening choices");
        foreach(var key in new[]{GuildJob.Bounty,GuildJob.Warg}){
            int count=map.listerThings.ThingsOfDef(part).Sum(t=>t.stackCount);
            ledger.job=key;
            ledger.stage=GuildStage.Claim;
            Check(ledger.Choices.Single()==part.defName && ledger.Pay(board,part.defName) && !ledger.Pay(board,part.defName) &&
                map.listerThings.ThingsOfDef(part).Sum(t=>t.stackCount)==count+(key==GuildJob.Bounty?1:2),"component payment "+key);
        }
        Check("StudyRequirements".CanTranslate(),"study label");
        Check(order.Place(part),"second pending order");
        GameDataSaveLoader.SaveGame("IndustryCheckpoint");
        Messages.Clear();
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Research);
        var window=(MainTabWindow_Research)MainButtonDefOf.Research.TabWindow;
        window.CurTab=DefDatabase<ResearchTabDef>.GetNamed("RR_Crafts");
        window.Select(Discoveries.Project(part));
    }
}
