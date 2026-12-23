using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeCraft(Action<bool,string> check){
        foreach(var page in CraftPages){
            int i=DivineIndex(page.id);
            check(i>=0 && CraftSpell(page.id) && GroundSpell(page.id) && CraftClasses(page.id).Split(' ')
                .All(name=>SpellLists.Required(Enum.Parse<PathClass>(name),"",i)>0),"Colony magic · "+page.name);
        }
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,12,false).First(c=>CraftAim("shadowCreation",c));
        CastCraft("script",cell,1);
        var sign=cell.GetThingList(map).OfType<IllusorySign>().FirstOrDefault();
        try{
            check(sign!=null && !CraftAim("script",cell),"Script occupies one clear tile");
            if(sign!=null){
                sign.message="South caravan gate";
                check(sign.GetInspectString().Contains(sign.message) && sign.expires==PowerTick+600000,
                    "Script reveals its words on inspection for ten days");
            }
        }finally{if(sign?.Spawned==true)sign.Destroy();}
        var old=WaterParty(Caster.Position).ToDictionary(c=>c,c=>c.waterBreathingUntil);
        try{
            CastCraft("waterBreathing",Caster.Position,3);
            check(old.Count>0 && old.Count<=10 && old.Keys.All(c=>c.BreathingWater && c.waterBreathingUntil==PowerTick+60000),
                "Water Breathing protects up to ten allies for one day");
        }finally{foreach(var pair in old)pair.Key.waterBreathingUntil=pair.Value;}
        check(CreationYield("WoodLog",5)>0 && CreationYield("Steel",5)==0 && CreationYield("Steel",6)>0 &&
            CreationYield("Plasteel",9)>CreationYield("Plasteel",8) && CreationYield("Gold",9)==0,"Creation rarity and rank limits");
        creationMaterial="Steel";
        CastCraft("shadowCreation",cell,6);
        var steel=cell.GetThingList(map).FirstOrDefault(t=>t.def==ThingDefOf.Steel);
        check(steel?.stackCount==40,"Creation yields a lasting stack of steel");
        steel.Destroy();creationMaterial=null;
        var choices=SkyWard.Options(map).ToArray();
        check(choices.Contains(WeatherDefOf.Clear) && !SkyWard.Dangerous(WeatherDefOf.Clear) &&
            SkyWard.Dangerous(WeatherDef.Named("DryThunderstorm")),"Weather separates lightning from ordinary choices");
        var ward=map.GetComponent<SkyWard>();
        var oldWeather=map.weatherManager.curWeather;
        var rain=WeatherDef.Named("Rain");
        var forced=new GameCondition_ForceWeather{def=new GameConditionDef(),weather=rain};
        map.gameConditionManager.ActiveConditions.Add(forced);
        try{
            check(map.weatherDecider.ForcedWeather==rain,"Forced rain fixture is active");
            ward.Apply(WeatherDefOf.Clear);
            map.weatherManager.TransitionTo(rain);
            map.weatherDecider.WeatherDeciderTick();
            check(ward.Hold(PowerTick+19999) && map.weatherManager.curWeather==WeatherDefOf.Clear &&
                map.weatherDecider.ForcedWeather==rain,"Weather holds for eight hours without deleting forced rain");
            check(ward.Hold(PowerTick+20000) && !ward.Hold(PowerTick+20001) && map.weatherManager.curWeather==rain,
                "Forced weather resumes at expiry");
        }finally{
            map.gameConditionManager.ActiveConditions.Remove(forced);
            map.weatherManager.TransitionTo(oldWeather);
        }
        var start=Caster.Position;
        var def=ThingDef.Named("TableStonecutter");
        var pos=GenRadial.RadialCellsAround(start,14,false).First(c=>GenAdj.OccupiedRect(c,Rot4.North,def.size).ExpandedBy(1).All(x=>
            x.InBounds(map) && x.Standable(map) && !x.Fogged(map) && x.GetFirstPawn(map)==null && x.GetEdifice(map)==null &&
            !x.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item)));
        var bench=(Building_WorkTable)ThingMaker.MakeThing(def,ThingDefOf.WoodLog);
        bench.SetFaction(Caster.Faction);
        GenSpawn.Spawn(bench,pos,map,Rot4.North);
        var rock=ThingMaker.MakeThing(ThingDef.Named("ChunkGranite"));
        try{
            var station=bench.InteractionCell;
            Transport(Caster,station);
            GenSpawn.Spawn(rock,station,map);
            rock.SetForbidden(false,false);
            check(!CraftAim("fabricate",station) && !FabricationSite(bench),"No fabrication on loose stone or idle tables");
            var bill=new Bill_Production(DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksAny"));
            bench.BillStack.AddBill(bill);
            bill.ingredientSearchRadius=3;
            bill.suspended=true;
            check(!FabricationSite(bench),"Suspended bills excluded");
            bill.suspended=false;
            check(FabricationSite(bench) && CraftAim("fabricate",pos),"Bench with unlocked stone recipe");
            check(StartFabrication(bench) && Caster.CurJob.bill==bill && Fabricating,"Native bill job starts with ingredients");
            check(!StartFabrication(bench),"Cannot duplicate a pending fabrication");
            var driver=(JobDriver_DoBill)Caster.jobs.curDriver;
            var toil=Toils_Recipe.DoRecipeWork();
            toil.actor=Caster;
            driver.workLeft=1600;
            foreach(var callback in toil.preTickIntervalActions)callback(1);
            check(driver.workLeft==0 && !Fabricating,"Fabrication completes one work phase through the recipe hook");
            driver.workLeft=1600;
            foreach(var callback in toil.preTickIntervalActions)callback(1);
            check(driver.workLeft==1600,"Next recipe receives no free work");
        }finally{
            if(Caster.CurJob?.targetA.Thing==bench)Caster.jobs.StopAll();
            if(!rock.Destroyed)rock.Destroy();
            if(bench.Spawned)bench.Destroy();
            Transport(Caster,start);
        }
    }
}

public sealed partial class GameProbe
{
    Thing liveRock;
    int initialBlocks,initialIndustrySlots;
    Bill expectedProduction;
    void IndustryTrial(Action<bool,string> check){
        if(frames<12)return;
        var map=Find.CurrentMap;
        int Blocks()=>map.listerThings.ThingsOfDef(ThingDef.Named("BlocksGranite")).Sum(t=>t.stackCount);
        if(frames==12){
            Find.TickManager.Pause();
            subject=map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.Downed &&
                !p.WorkTypeIsDisabled(WorkTypeDefOf.Crafting) && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
                p.health.capacities.CapableOf(PawnCapacityDefOf.Talking));
            subject.drafter.Drafted=false;
            subject.jobs.StopAll();
            var def=ThingDef.Named("TableStonecutter");
            var pos=GenRadial.RadialCellsAround(subject.Position,28,false).First(c=>GenAdj.OccupiedRect(c,Rot4.North,def.size).ExpandedBy(2).All(x=>
                x.InBounds(map) && x.Standable(map) && !x.Fogged(map) && x.GetFirstPawn(map)==null && x.GetEdifice(map)==null &&
                !x.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item)));
            var bench=(Building_WorkTable)ThingMaker.MakeThing(def,ThingDefOf.WoodLog);
            bench.SetFaction(subject.Faction);
            GenSpawn.Spawn(bench,pos,map,Rot4.North);
            var bill=new Bill_Production(DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksAny"));
            var disabled=new Bill_Production(bill.recipe){suspended=true};
            bench.BillStack.AddBill(disabled);
            bench.BillStack.AddBill(bill);
            bill.ingredientSearchRadius=4;
            bill.SetStoreMode(BillStoreModeDefOf.DropOnFloor);
            bill.SetPawnRestriction(subject);
            subject.Position=bench.InteractionCell;
            subject.Notify_Teleported();
            initialBlocks=Blocks();
            liveRock=ThingMaker.MakeThing(ThingDef.Named("ChunkGranite"));
            GenSpawn.Spawn(liveRock,subject.Position+IntVec3.East,map);
            liveRock.SetForbidden(false,false);
            expectedProduction=bill;
            initialIndustrySlots=subject.GetComp<OriginComp>().StartIndustryTrial(check,pos,bill);
            startTick=GenTicks.TicksGame;
        }
        Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
        if(liveRock.Destroyed && Blocks()==initialBlocks+20){
            check(subject.GetComp<OriginComp>().IndustryPaid(initialIndustrySlots,expectedProduction),"Consumed one slot and finished the active bill");
            check(true,"Live Fabricate consumes the hauled chunk and makes exactly twenty granite blocks in "+(GenTicks.TicksGame-startTick)+" ticks");
            UnityEngine.Application.Quit();return;
        }
        if(GenTicks.TicksGame-startTick>900 || frames>1300)
            check(false,"Production timeout · "+subject.CurJob+" · "+subject.jobs.curDriver?.CurToilString+" · "+liveRock.Destroyed+" · "+(Blocks()-initialBlocks));
    }
}
public sealed partial class OriginComp
{
    internal bool IndustryPaid(int before,Bill bill)=>SlotsLeft(4)==before-1 && !Fabricating && !bill.suspended;
    internal int StartIndustryTrial(Action<bool,string> check,IntVec3 table,Bill bill){
        build=new Progression{XP=355000};
        spells=new SpellState();
        Caster.stances.SetStance(new Stance_Mobile());
        toLearn=unprepared=null;
        divineReady=null;
        for(int n=1;n<=7;n++){
            var path=PathClass.Wizard;
            if(!build.Take(path,n==1?build.AvailableTrainings(path).First():"","",n==3?"Evocation":""))throw new Exception("Industry trial level "+n);
        }
        Invalidate();
        int before=SlotsLeft(4);
        ProbeLoadout("fabricate");
        bill.suspended=true;
        check(!GroundTarget("fabricate",table) && SlotsLeft(4)==before,"Suspended bills cannot spend a slot");
        bill.suspended=false;
        check(CastProblem("fabricate",4)==null,"Fabricate ready "+CastProblem("fabricate",4));
        check(GroundTarget("fabricate",table),"Valid workbench cell");
        AimPrayer("fabricate",4);
        ProbeClick(table,check);
        check(spells.cast=="fabricate" && SlotsLeft(4)==before-1 && SharedUnavailable(4)==0,"Click reserves a slot without spending it during warmup");
        return before;
    }
}
