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

// Run -rrindustry alone in a disposable autostart colony. Load IndustryCheckpoint
// in a new process with -rrindustry -rrindustryload. Use -rrreload only for CE.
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
            if(GenCommandLine.CommandLineArgPassed("rrreload")){
                if(++frame==12){ReloadDrill();Report("PASS");Application.Quit();}
                return;
            }
            if(++frame==12){
                if(GenCommandLine.CommandLineArgPassed("rrindustryload"))Reload();
                else Run();
            }
            if(frame==24)ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,"Research.png"));
            if(frame==27 && !GenCommandLine.CommandLineArgPassed("rrindustryload")){
                Find.MainTabsRoot.EscapeCurrentTab();
                Find.Selector.ClearSelection();
                var lab=Find.CurrentMap.listerThings.ThingsOfDef(ThingDef.Named("DrugLab")).First(t=>t.TryGetComp<WorkTune>()?.Priority==true);
                CameraJumper.TryJump(lab);
                Find.Selector.Select(lab);
            }
            if(frame==36)ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,"Orders.png"));
            if(frame==42 && !GenCommandLine.CommandLineArgPassed("rrindustryload")){
                var lab=Find.Selector.SingleSelectedThing;
                var menu=lab.TryGetComp<WorkTune>().CompGetGizmosExtra().OfType<Command_Action>()
                    .First(g=>g.defaultLabel=="RR_Tune".Translate().ToString());
                menu.action();
            }
            if(frame==48)ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,"Adjustments.png"));
            if(frame==56){Report("PASS");Application.Quit();}
        }catch(Exception e){Report("FAIL "+e);Application.Quit();}
    }
    void ReloadDrill(){
        var map=Find.CurrentMap;
        var p=map.mapPawns.FreeColonistsSpawned.First(q=>!q.Downed && q.Awake() && !q.WorkTagIsDisabled(WorkTags.Violent));
        p.jobs.StopAll();
        p.drafter.Drafted=true;
        var gun=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle"));
        if(p.equipment.Primary!=null)p.equipment.TryDropEquipment(p.equipment.Primary,out _,p.Position);
        p.equipment.AddEquipment(gun);
        var mag=ArtificerReload.Magazine(gun);
        Check(mag!=null,"provider magazine available");
        var count=mag.GetType().GetProperty("CurMagCount");
        var ammo=(ThingDef)mag.GetType().GetProperty("SelectedAmmo").GetValue(mag);
        if(ammo!=null){
            var supply=ThingMaker.MakeThing(ammo);
            supply.stackCount=Math.Min(100,ammo.stackLimit);
            p.inventory.innerContainer.TryAdd(supply);
        }
        int Cycle(){
            count.SetValue(mag,0);
            var job=(Job)HarmonyLib.AccessTools.Method(mag.GetType(),"TryMakeReloadJob").Invoke(mag,null);
            Check(job!=null,"provider reload job");
            job.playerForced=true;
            p.jobs.StartJob(job,JobCondition.InterruptForced);
            int ticks=0;
            while(p.CurJob==job && (int)count.GetValue(mag)==0 && ticks++<1200)Find.TickManager.DoSingleTick();
            Check((int)count.GetValue(mag)>0,"magazine refilled");
            p.jobs.StopAll();
            return ticks;
        }
        int normal=Cycle();
        var tune=gun.GetComp<WorkTune>();
        tune.Install(Adjustment.Reload,null,10,false);
        int fast=Cycle();
        Check(fast<normal && tune.left==44,"faster real reload consumes one use "+normal+" / "+fast);
    }
    void Reload(){
        Check(Discoveries.Samples.All(Discoveries.Known),"all seven discoveries after reload");
        Check(Find.CurrentMap.mapPawns.FreeColonistsSpawned.Any(q=>q.GetComp<OriginComp>()?.Discipline=="Alchemist"),"Alchemist after reload");
        Check(Find.CurrentMap.listerThings.ThingsOfDef(ThingDef.Named("Turret_MiniTurret"))
            .Any(t=>t.TryGetComp<WorkTune>() is {mode:Adjustment.Overpressure,left:119}),"turret after reload");
        Check(Find.CurrentMap.listerThings.ThingsOfDef(ThingDef.Named("DrugLab")).Any(t=>
            t.TryGetComp<WorkTune>() is {Priority:true,left:9,Bill:{suspended:true}}) &&
            !Find.CurrentMap.GetComponent<ServiceOrders>().Empty,"priority and work index after reload");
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
        tune.Install(Adjustment.Deep,null,6,false);
        cell.AddEnergy(220);
        Check(Math.Abs(cell.StoredEnergy-710)<.01f && cell.Props.storedEnergyMax==750 &&
            other.Props.storedEnergyMax==600,"deep storage isolated capacity");
        tune.Spend(tune.left);
        Check(cell.StoredEnergy==710 && cell.AmountCanAccept==0,"expired storage preserves energy without refilling");
        cell.DrawPower(120);
        Check(cell.Props.storedEnergyMax==600 && cell.StoredEnergy==590,"normal capacity after discharge");
        tune.Install(Adjustment.Reserve,null,10,false);
        Check(Math.Abs(GridTuning.Available(cell)-470)<.001f && cell.StoredEnergy==590,"dispatch reserve excludes 120 Wd");
        tune.released=true;
        Check(GridTuning.Available(cell)==590,"reserve release");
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
        var pump=basin.GetComp<WorkTune>();
        pump.Install(Adjustment.Emergency,null,10,false);
        Check(pumps.PowerOutput==-84 && pump.buffer==0,"pump reserve starts empty with extra draw");
        pump.buffer=350000;
        Check(pumps.PowerOutput==-70,"full pump reserve returns to normal draw");
        pump.Refit(Adjustment.Pumps);
        pump.Refit(Adjustment.Emergency);
        Check(pump.buffer==0,"refitting never recharges a pump");
        var cooler=Make("Cooler");
        var cooling=cooler.GetComp<CompPowerTrader>();
        cooling.PowerOutput=-200;
        cooler.GetComp<WorkTune>().Install(Adjustment.Compression,null,6,false);
        cooler.GetComp<CompTempControl>().operatingAtHighPower=true;
        Check(Math.Abs(cooling.PowerOutput+230)<.001f,"compressor active draw");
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
        setup.Install(Adjustment.Heavy,null,6,false);
        Check(Math.Abs(setup.Physical-.10f)<.001 && glyph.DamageExplanation("10").Contains(13.2f.ToString("0.##")),"flat enhancement before physical tuning");
        setup.Install(Adjustment.Shoulder,null,2,false);
        setup.Spend(120);
        Check(!setup.Works && glyph.effect=="FlameTongue" && glyph.level==2,"handling expires independently of both enchantments");
    }
    void Specialists(Map map,Pawn worker){
        Pawn Make(string discipline){
            var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,map.Tile);
            GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(worker.Position,map,5),map);
            for(int attempt=0;attempt<12 && (p.WorkTypeIsDisabled(WorkTypeDefOf.Crafting) ||
                p.WorkTagIsDisabled(WorkTags.Violent) || p.GetComp<OriginComp>().Build.Level>0);attempt++){
                p=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,map.Tile);
                GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(worker.Position,map,5),map);
            }
            p.skills.GetSkill(SkillDefOf.Crafting).Level=12;
            var c=p.GetComp<OriginComp>();
            c.Build.XP=355000;
            for(int n=1;n<=15;n++)
                if(!c.Advance(PathClass.Artificer,n==1?"Arcana":"","",n==3?discipline:""))throw new Exception(discipline+" "+n);
            Check(c.Discipline==discipline && c.ArtificerRank==15,discipline+" level 15");
            return p;
        }
        var gunner=Make("Artillerist");
        var artist=gunner.GetComp<OriginComp>();
        var def=ThingDef.Named("Turret_MiniTurret");
        var gun=(Building_TurretGun)ThingMaker.MakeThing(def,def.MadeFromStuff?GenStuff.DefaultStuffFor(def):null);
        gun.SetFaction(Faction.OfPlayer);
        var pos=GenRadial.RadialCellsAround(gunner.Position,8,false).First(c=>c.Standable(map) &&
            c.GetEdifice(map)==null && c.GetFirstPawn(map)==null && c.GetFirstItem(map)==null);
        GenSpawn.Spawn(gun,pos,map);
        var t=gun.GetComp<WorkTune>();
        var steel=ThingMaker.MakeThing(ThingDefOf.Steel);
        steel.stackCount=15;
        GenPlace.TryPlaceThing(steel,gunner.Position,map,ThingPlaceMode.Near);
        t.Queue(null,Adjustment.Standby);
        var orders=map.GetComponent<ServiceOrders>();
        var job=orders.JobFor(gunner,gun);
        Check(job!=null && orders.JobFor(worker,gun)==null,"battery service requires the specialist");
        t.StopOrders();
        Check(!orders.Valid(gunner,job,t),"canceled order invalidates existing work");
        t.Queue(null,Adjustment.Housing);
        var order=orders.JobFor(gunner,gun);
        order.playerForced=true;
        gunner.jobs.StartJob(order,JobCondition.InterruptForced);
        for(int i=0;i<2300 && !t.Works;i++)Find.TickManager.DoSingleTick();
        Check(t.Works && t.left==450 && !t.Marked,"individually serviced gun leaves queue");
        var armor=Make("Armorer");
        var coat=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Parka"),ThingDefOf.Cloth);
        armor.apparel.Wear(coat,true);
        coat.HitPoints=coat.MaxHitPoints*4/5-7;
        Check(FieldRepairs.Valid(armor,armor,coat,false) && FieldRepairs.Amount(coat)==7 &&
            FieldRepairs.Cost(coat)==ThingDefOf.Cloth,"repair cap and textile cost");
        var fabric=ThingMaker.MakeThing(ThingDefOf.Cloth);
        fabric.stackCount=3;
        GenPlace.TryPlaceThing(fabric,armor.Position,map,ThingPlaceMode.Near);
        var mend=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_RepairWorn"),armor,fabric,coat);
        mend.count=3;
        armor.jobs.TryTakeOrderedJob(mend);
        for(int i=0;i<1400 && FieldRepairs.Amount(coat)>0;i++)Find.TickManager.DoSingleTick();
        Check(fabric.Destroyed && coat.HitPoints==coat.MaxHitPoints*4/5,"actual repair while worn");
        var bench=(Building_WorkTable)ThingMaker.MakeThing(ThingDef.Named("HandTailoringBench"),ThingDefOf.WoodLog);
        bench.SetFaction(Faction.OfPlayer);
        IntVec3 Site(Thing table)=>GenRadial.RadialCellsAround(armor.Position,12,true).First(cell=>
            GenAdj.OccupiedRect(cell,Rot4.North,table.def.size).ExpandedBy(1).All(c=>c.InBounds(map) &&
                c.Standable(map) && c.GetEdifice(map)==null && c.GetFirstPawn(map)==null && !c.Fogged(map)));
        GenSpawn.Spawn(bench,Site(bench),map);
        var loose=ThingMaker.MakeThing(ThingDef.Named("Apparel_Parka"),ThingDefOf.Cloth);
        var slot=GenRadial.RadialCellsAround(bench.Position,6,true).First(c=>c.Standable(map) &&
            c.GetZone(map)==null && c.GetEdifice(map)==null && c.GetFirstItem(map)==null);
        var stock=new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,map.zoneManager);
        map.zoneManager.RegisterZone(stock);
        stock.AddCell(slot);
        GenSpawn.Spawn(loose,slot,map);
        var cloth=ThingMaker.MakeThing(ThingDefOf.Cloth);
        cloth.stackCount=5;
        GenPlace.TryPlaceThing(cloth,armor.Position,map,ThingPlaceMode.Near);
        var fitting=loose.TryGetComp<WorkTune>();
        fitting.Queue(bench,Adjustment.Cold);
        var fit=orders.JobFor(armor,loose);
        Check(fit!=null && orders.JobFor(worker,loose)==null,"stored garment reserved for Armorer");
        fit.playerForced=true;
        armor.jobs.StartJob(fit,JobCondition.InterruptForced);
        for(int i=0;i<2300 && !fitting.Works;i++)Find.TickManager.DoSingleTick();
        Check(cloth.Destroyed && fitting.Bearing(Adjustment.Cold) && !fitting.Marked,"crew fitting spends cloth once");
        if(ModsConfig.BiotechActive){
            var owner=Make("Battle Smith");
            var smith=owner.GetComp<OriginComp>();
            owner.health.AddHediff(HediffDefOf.MechlinkImplant,owner.health.hediffSet.GetBrain());
            var militor=PawnGenerator.GeneratePawn(PawnKindDef.Named("Mech_Militor"),Faction.OfPlayer,map.Tile);
            GenSpawn.Spawn(militor,CellFinder.RandomClosewalkCellNear(owner.Position,map,2),map);
            militor.relations.AddDirectRelation(PawnRelationDefOf.Overseer,owner);
            Check(WorkTune.Controlled(militor) && militor.GetComp<WorkTune>().Eligible(owner,Adjustment.Bracing,null,false),
                "controlled combat mech tuning");
            owner.jobs.StopAll();
            owner.drafter.Drafted=true;
            Check(smith.ArmJolt(militor,null) && OriginComp.JoltSource(militor)==smith && OriginComp.JoltSource(owner)==null,
                "relay bound to one controlled attacker");
            owner.drafter.Drafted=false;
            Check(smith.ArtificerActions().Any(a=>a.Id=="rrRelayShield"),"relay command");
            var charger=(Building_MechCharger)ThingMaker.MakeThing(ThingDef.Named("BasicRecharger"));
            charger.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(charger,Site(charger),map);
            var powered=charger.GetComp<CompPowerTrader>();
            var source=ThingMaker.MakeThing(ThingDef.Named("Battery"));
            source.SetFaction(Faction.OfPlayer);
            var powerSite=GenRadial.RadialCellsAround(charger.Position,5,false).First(c=>
                GenAdj.OccupiedRect(c,Rot4.North,source.def.size).All(v=>v.Standable(map) && v.GetEdifice(map)==null &&
                    v.GetFirstPawn(map)==null && v.GetFirstItem(map)==null && v!=charger.InteractionCell));
            GenSpawn.Spawn(source,powerSite,map);
            source.TryGetComp<CompPowerBattery>().SetStoredEnergyPct(1f);
            for(int tick=0;tick<500 && (!powered.PowerOn || powered.PowerNet==null);tick++)Find.TickManager.DoSingleTick();
            map.powerNetManager.UpdatePowerNetsAndConnections_First();
            if(powered.PowerNet==null)PowerConnectionMaker.TryConnectToAnyPowerNet(powered);
            var supplyNet=source.TryGetComp<CompPowerBattery>().PowerNet;
            Report("charger net "+(powered.PowerNet!=null)+" battery "+supplyNet?.CurrentStoredEnergy()+" power "+powered.PowerOn);
            Check(charger.IsCompatibleWithCharger(militor.kindDef),"light mech at basic recharger");
            Check(powered.PowerNet!=null && powered.PowerNet==supplyNet && supplyNet.CurrentStoredEnergy()>10,
                "compatible charger connected to a live battery");
            var charge=charger.GetComp<WorkTune>();
            var link=militor.GetComp<WorkTune>();
            link.Install(Adjustment.Bracing,null,5,false);
            link.Spend(link.left);
            charge.Install(Adjustment.FastCharge,null,9,false);
            charge.EnableCharger();
            Check(orders.JobFor(owner,militor)==null,"no remote service away from a charger");
            militor.needs.energy.CurLevelPercentage=.25f;

            powered.PowerOn=true;
            Check(charger.CanPawnChargeCurrently(militor),"native charging prerequisites");
            var plugin=JobMaker.MakeJob(JobDefOf.MechCharge,charger);
            plugin.playerForced=true;
            militor.jobs.StartJob(plugin,JobCondition.InterruptForced);
            for(int i=0;i<1200 && charger.CurrentlyChargingMech==null && militor.CurJob==plugin;i++){
                Find.TickManager.DoSingleTick();
            }

            Check(charge.Charging,"controlled mech reaches charging station");
            var parts=ThingMaker.MakeThing(ThingDefOf.Steel);
            parts.stackCount=15;
            GenPlace.TryPlaceThing(parts,owner.Position,map,ThingPlaceMode.Near);
            var maintenance=orders.JobFor(owner,militor);
            Check(maintenance?.targetC.Thing==charger && orders.JobFor(worker,militor)==null,"charger order assigned to smith");
            maintenance.playerForced=true;
            owner.jobs.StartJob(maintenance,JobCondition.InterruptForced);
            int remaining=charge.left;
            float energy=militor.needs.energy.CurLevel;
            for(int i=0;i<2500 && !link.Works && owner.CurJob==maintenance;i++){
                Find.TickManager.DoSingleTick();
            }
            Check(link.Works && link.left==200 && charge.Charging && charge.left<remaining &&
                militor.needs.energy.CurLevel>energy,"recharge renewal does not interrupt charging");
        }
        if(!ModsConfig.AnomalyActive || ExtendedCombat.Enabled){
            Check(!artist.ArtificerActions().Any(a=>a.Id=="rrDeploy"),"deployment hidden");
            return;
        }
        Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed("TurretPack"),false,null,true);
        gunner.jobs.StopAll();
        gunner.drafter.Drafted=true;
        int slots=artist.SlotsLeft(2),charges=artist.Charges("rrIngenuity",artist.Ideas);
        Check(!artist.Invent("Deploy",gun.Position) && artist.SlotsLeft(2)==slots,"obstructed deployment free");
        var cell=GenRadial.RadialCellsAround(gunner.Position,10,false).FirstOrDefault(c=>artist.CanInvent("Deploy",c));
        Check(artist.Invent("Deploy",cell) && artist.SlotsLeft(2)==slots-1 &&
            artist.Charges("rrIngenuity",artist.Ideas)==charges-1,"deployment pays one slot and one charge");
        var placed=cell.GetEdifice(map);
        Check(placed is Building_TurretGun && !placed.DeconstructibleBy(Faction.OfPlayer) &&
            placed.GetComp<WorkTune>().Bearing(Adjustment.Housing),"temporary tactical gun");
        for(int i=0;i<365;i++)Find.TickManager.DoSingleTick();
        Check(!GenRadial.RadialCellsAround(gunner.Position,10,false).Any(c=>artist.CanInvent("Deploy",c)),"one live field gun");
        placed.GetComp<WorkTune>().fieldExpiry=GenTicks.TicksGame+1;
        Find.TickManager.DoSingleTick();
        Check(placed.Destroyed && cell.GetFirstItem(map)==null,"field expiry without salvage");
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
        Check(GuildAccess.Usable(board),"usable board");
        Check(GenPlace.TryPlaceThing(silver,board.Position,map,ThingPlaceMode.Near),"place first payment");
        var more=ThingMaker.MakeThing(ThingDefOf.Silver);
        more.stackCount=250;
        Check(GenPlace.TryPlaceThing(more,board.Position,map,ThingPlaceMode.Near),"place second payment");
        foreach(var stack in map.listerThings.ThingsOfDef(ThingDefOf.Silver).Where(s=>s.Position.InHorDistOf(board.Position,5)))
            stack.SetForbidden(false,false);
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
                t.Standable(map) && t.GetEdifice(map)==null && t.GetFirstItem(map)==null && t.GetFirstPawn(map)==null && !t.Fogged(map)));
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
        // Use separate empty, reachable cells so the fixture stacks cannot merge with map supplies.
        var piles=GenRadial.RadialCellsAround(lab.InteractionCell,3,true).Where(cell=>cell.Standable(map) &&
            cell.GetEdifice(map)==null && cell.GetFirstItem(map)==null && !cell.Fogged(map) &&
            worker.CanReach(cell,PathEndMode.OnCell,Danger.Some)).Take(2).ToArray();
        GenSpawn.Spawn(cloth,piles[0],map);
        GenSpawn.Spawn(medicine,piles[1],map);
        // Other colonists must not request this bill before its fixture ingredients exist.
        bill.suspended=false;
        bill.nextTickToSearchForIngredients=0;
        foreach(var def in new[]{ThingDefOf.Cloth,ThingDefOf.MedicineHerbal})
            foreach(var item in map.listerThings.ThingsOfDef(def))
                item.SetForbidden(item!=medicine && item!=cloth,false);
        bill.ingredientSearchRadius=20;
        bill.SetPawnRestriction(worker);
        var giver=(WorkGiver_DoBill)DefDatabase<WorkGiverDef>.GetNamed("DoBillsProduceDrugs").Worker;
        Check(bill.ShouldDoNow() && bill.PawnAllowedToStartAnew(worker) && worker.CanReserve(lab) &&
            !medicine.IsForbidden(worker) && !cloth.IsForbidden(worker) && lab.UsableForBillsAfterFueling(),
            "bench, worker and ingredients ready");
        Check(worker.CanReserveSittableOrSpot(lab.InteractionCell,lab,true) && worker.CanReserve(cloth) &&
            worker.CanReserve(medicine) && local.FirstSkillRequirementPawnDoesntSatisfy(worker)==null && Cost()==2,"drug job reservations and tuned cost");
        var production=giver.JobOnThing(worker,lab,true);
        // DoBill can first ask the worker to clear items from the work surface.
        for(int attempt=0;attempt<4 && production!=null && production.bill==null;attempt++){
            Report("Preparing the lab "+production.def.defName);
            production.playerForced=true;
            worker.jobs.StartJob(production,JobCondition.InterruptForced);
            for(int i=0;i<1000 && worker.CurJob==production;i++)Find.TickManager.DoSingleTick();
            worker.jobs.StopAll();
            production=giver.JobOnThing(worker,lab,true);
        }
        if(production==null)Report("Drug work declined "+JobFailReason.Reason+" next "+bill.nextTickToSearchForIngredients);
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
        worker.jobs.StopAll();
        for(int n=12;n<=15;n++)Check(maker.Advance(PathClass.Artificer,"",""),"Artificer level "+n);
        setup.Install(Adjustment.Extract,local,15,false);
        setup.Spend(9);
        setup.trained=false;
        bill.repeatMode=BillRepeatModeDefOf.TargetCount;
        bill.targetCount=99;
        var payment=ThingMaker.MakeThing(ThingDefOf.Steel);
        payment.stackCount=10;
        GenPlace.TryPlaceThing(payment,worker.Position,map,ThingPlaceMode.Near);
        setup.SetPriority(specialist,bill);
        var service=(WorkGiver_Artifice)DefDatabase<WorkGiverDef>.GetNamed("RR_ServiceOrder").Worker;
        Check(service.JobOnThing(worker,lab,true)==null,"suspended priority stays idle");
        bill.suspended=false;
        var renewal=service.JobOnThing(worker,lab,true);
        Check(renewal?.targetC.Thing==lab && renewal.count==5 && !setup.Eligible(worker,Adjustment.Extract,local,true),
            "ordinary crafter receives paid hospital order without a lesson");
        var supply=renewal.targetB.Thing;
        int units=supply.stackCount;
        renewal.playerForced=true;
        worker.jobs.StartJob(renewal,JobCondition.InterruptForced);
        for(int i=0;i<2400 && setup.left==0;i++)Find.TickManager.DoSingleTick();
        Check(setup.left==9 && (supply.Destroyed?0:supply.stackCount)==units-5 && service.JobOnThing(worker,lab,true)==null,
            "paid hospital renewal completes once at original capacity");
        bill.suspended=true;
        Specialists(map,worker);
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
