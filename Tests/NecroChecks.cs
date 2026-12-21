using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeNecro(Action<bool,string> check){
        build=new Progression{XP=355000};
        spells=new SpellState();
        Caster.stances.SetStance(new Stance_Mobile());
        toLearn=unprepared=null;
        divineReady=null;
        for(int n=1;n<=7;n++){
            var path=PathClass.Wizard;
            check(Advance(path,build.NeedsTraining(path)?build.AvailableTrainings(path)[0]:"","",n==3?"Evocation":"",null),"Wizard "+n);
        }
        check(NewPages==Enumerable.Range(0,Pages.Length).Count(i=>Pages[i].rank>1 && AvailablePage(i)) && NewPages>=25 && !AvailablePage(DivineIndex("cure")),"Wizard unlocks");
        for(int i=0;i<Pages.Length;i++)if(AvailablePage(i) && !Learned(i))LearnOnly(i);
        ProbeLoadout("falseLife","animate","repose","unseen","familiar","fey");
        check(BeginSpell("falseLife",1,Caster) && ReleaseSpell() && TempHP==16 && !BeginSpell("falseLife",1,Caster),"Manual False Life");
        temporary.end=PowerTick;
        ProbeGrave(check);
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(p,cell,map);
        p.Kill(null);
        var body=p.Corpse;
        var ward=body.GetComp<ReposeComp>();
        int left=SlotsLeft(3);
        if(ModsConfig.AnomalyActive)check(MutantUtility.CanResurrectAsShambler(body,true),"Initially eligible for deadlife");
        check(BeginReturn("animate",3,body),"Start animation");
        ward.Preserve(PowerTick);
        check(!ReleaseSpell() && SlotsLeft(3)==left && !BeginReturn("animate",3,body),"Repose interrupts animation without cost");
        if(ModsConfig.AnomalyActive){
            check(!MutantUtility.CanResurrectAsShambler(body,true),"Deadlife blocked");
            body.DeSpawn();
            check(!p.health.hediffSet.hediffs.Any(h=>h is ReposeWard),"Packed corpse releases map ward");
            GenSpawn.Spawn(body,cell,map);
            check(!MutantUtility.CanResurrectAsShambler(body,true),"Ward restored on drop");
            GasUtility.AddGas(cell,map,GasType.DeadlifeDust,255);
            GasUtility.CorpseGasEffectsTickRare(body);
            check(p.Dead && p.Corpse==body && !p.IsMutant,"Body remains intact in dust");
        }
        ward.Preserve(PowerTick-ReposeComp.Duration);
        if(ModsConfig.AnomalyActive)check(MutantUtility.CanResurrectAsShambler(body,true),"Deadlife after expiry");
        ToggleBond("animate");
        int spentBefore=spells.Used(3);
        check(BeginReturn("animate",3,body) && ReleaseSpell() && ward.Bound && SlotsLeft(3)==left-1,"Raise mobile servant");
        var minion=ward.Servant;
        check(minion.Sustained && HeldSlots(3)==1 && spells.Used(3)==spentBefore,"Thrall holds a slot without a timer");
        ToggleBond("animate");
        check(!minion.IsColonist && minion.IsPlayerControlled && minion.IsColonySubhuman && minion.needs.mood==null,"Non-colonist summon");
        check(!map.mapPawns.FreeColonists.Contains(minion) && !map.mapPawns.FreeColonistsSpawned.Contains(minion),"Excluded from census");
        minion.drafter.Drafted=true;
        check(minion.Drafted && minion.CanTakeOrder && minion.GetGizmos().OfType<Command_Action>().Any(g=>g.defaultLabel=="Equip gear"),"Draft and equip commands");
        minion.drafter.Drafted=false;
        foreach(var work in new[]{"Firefighter","BasicWorker","Hauling","Cleaning"})
            check(minion.workSettings.WorkIsActive(DefDatabase<WorkTypeDef>.GetNamed(work)),"Thrall enables "+work);
        var coat=(Apparel)ThingMaker.MakeThing(ThingDefOf.Apparel_Parka,ThingDefOf.Cloth);
        GenPlace.TryPlaceThing(coat,Caster.Position,map,ThingPlaceMode.Near);
        check(minion.OrderGear(coat),"Order servant to wear");
        minion.jobs.StopAll();
        if(coat.Spawned)coat.DeSpawn();
        minion.apparel.Wear(coat);
        var gun=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_Autopistol"));
        minion.equipment.AddEquipment(gun);
        check(minion.equipment.Primary==gun && minion.apparel.WornApparel.Contains(coat),"Wear coat and wield gun");
        map.areaManager.Home[cell]=true;
        map.terrainGrid.SetTerrain(cell,TerrainDefOf.Concrete);
        check(FilthMaker.TryMakeFilth(cell,map,ThingDefOf.Filth_Dirt,out Filth dirt,3),"Spawn test dirt");
        // Vanilla ignores fresh filth. Age just the isolated test dirt.
        typeof(Filth).GetField("growTick",(System.Reflection.BindingFlags)54).SetValue(dirt,PowerTick-5000);
        minion.workSettings.SetPriority(WorkTypeDefOf.Hauling,0);
        var chore=new JobGiver_Work().TryIssueJobPackage(minion,default);
        check(chore.Job?.def==JobDefOf.Clean,"Available chores "+chore.Job?.def);
        minion.workSettings.SetPriority(WorkTypeDefOf.Hauling,1);
        var stock=new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,map.zoneManager);
        map.zoneManager.RegisterZone(stock);
        stock.GetStoreSettings().filter.SetDisallowAll();
        stock.GetStoreSettings().filter.SetAllow(ThingDefOf.Steel,true);
        stock.AddCell(GenRadial.RadialCellsAround(cell,9,false).Reverse().First(c=>c.Standable(map) && !c.Fogged(map) &&
            c.GetZone(map)==null && !c.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item) &&
            GenSight.LineOfSight(cell,c,map,true)));
        var steel=ThingMaker.MakeThing(ThingDefOf.Steel);
        GenPlace.TryPlaceThing(steel,Caster.Position,map,ThingPlaceMode.Near);
        steel.SetForbidden(false);
        map.listerHaulables.Notify_Spawned(steel);
        var move=new JobGiver_Work().TryIssueJobPackage(minion,default);
        check(move.Job?.def==JobDefOf.HaulToCell,"Hauling to a stockpile "+move.Job?.def);
        minion.jobs.StopAll();
        GameDataSaveLoader.SaveGame("SummonCheck");
        var memories=Caster.needs.mood.thoughts.memories.Memories;
        int count=memories.Count;
        minion.TakeDamage(new DamageInfo(DamageDefOf.Cut,600,3f,-1,null,minion.health.hediffSet.GetBrain()));
        check(minion.Destroyed,"Lethal injury dissolves summoned pawn");
        check(!ward.Bound,"Death releases the corpse binding");
        check(HeldSlots(3)==0 && spells.Used(3)==spentBefore+1 && spells.returns[3].Last()==PowerTick+SlotDay,"Thrall death starts one fresh cooldown");
        check(minion.Corpse==null,"No summoned corpse");
        check(memories.Count==count,"No death memory from summoned pawn");
        check(gun.Spawned && coat.Spawned && !coat.WornByCorpse,$"Drop clean gear · gun {gun.Spawned}, coat {coat.Spawned}, taint {coat.WornByCorpse}");
        check(ward.Bind(Caster),"Renew servant");
        minion=ward.Servant;
        coat.DeSpawn();
        coat.WornByCorpse=true;
        minion.apparel.Wear(coat);
        check(BeginReturn("repose",2,body) && ReleaseSpell() && !ward.Bound && minion.Destroyed && p.Dead,"Wizard dispels servant");
        check(coat.Spawned && coat.WornByCorpse,"Prior taint survives dismissal");
        body.DeSpawn();
    }
}
