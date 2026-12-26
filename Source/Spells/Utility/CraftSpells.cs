using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static (string id,string name,int rank,int icon,string school,string detail)[] CraftPages=>new (string,string,int,int,string,string)[]{
        ("script","Illusory Script",1,704,"Illusion","Trace a luminous seal on clear ground. Select the seal to write, revise or erase a message for your colony. Its words appear only on inspection."),
        ("waterBreathing","Water Breathing",3,705,"Transmutation","Choose a point. Up to ten allies within 6 visible cells breathe freely in water. They shed the movement penalties of shallow water and snow for one colony day. Impassable water remains impassable."),
        ("arcaneLock","Arcane Lock",2,680,"Abjuration","Seal a colony door against forced entry. It closes when clear and repairs 25 damage every 3 seconds. Only members of the colony can open it while you remain on the map. Knock breaks the seal. You may ward one door at a time."),
        ("shadowCreation","Creation",5,681,"Illusion","Choose a permanent stack of timber, cloth or stone blocks. Cast at higher ranks for larger stacks or rarer materials, from steel at rank 6 to uranium at rank 9."),
        ("fabricate","Fabricate",4,682,"Transmutation","Choose a working bench with a production bill. You gather the ingredients as usual, then finish the work in an instant using your skill. You may resume your own unfinished work. If interrupted, return to the same bill within one day."),
        ("controlWater","Control Water",4,683,"Transmutation","Draw a wave from water within 9 visible cells. Extinguish fires in that area and drive visible enemies within 5 cells of the center away from you, slowing them for 6 seconds."),
        ("purifyFood","Purify Food and Drink",1,684,"Transmutation","Purify fresh food within 3 visible cells. Remove food poisoning and reset spoilage. Rotten food, corpses and forbidden or reserved stacks remain untouched."),
        ("moveEarth","Move Earth",6,685,"Transmutation","Turn exposed sand and gravel into soil within 3 visible cells. Occupied cells, floors, pollution and existing plants are left alone."),
        ("secretChest","Secret Chest",4,686,"Conjuration","Send a loose stack weighing up to 150 kg to an empty cell in an accepting colony storage building on this map. Burning, forbidden and reserved cargo cannot travel."),
        ("mansion","Magnificent Mansion",7,687,"Conjuration","Enchantment fills an enclosed room around an allied bed. Every 6 seconds for one colony day, up to 12 sleeping allies within 8 cells in that room recover 5% rest and 5% hunger. You may host one room at a time.")
    };
    static string CraftClasses(string id)=>id switch{
        "arcaneLock" or "fabricate" or "secretChest"=>"Wizard",
        "shadowCreation" or "moveEarth"=>"Sorcerer Wizard"+(id=="moveEarth"?" Druid":""),
        "controlWater"=>"Cleric Druid Wizard",
        "purifyFood"=>"Cleric Druid Paladin",
        "mansion"=>"Bard Wizard",
        "script"=>"Bard Warlock Wizard",
        "waterBreathing"=>"Druid Ranger Sorcerer Wizard",
        _=>""
    };
    static bool CraftSpell(string id)=>CraftClasses(id)!="";
    static string CraftDuration(string id)=>id switch{
        "script"=>"10 colony days",
        "waterBreathing" or "arcaneLock" or "mansion"=>"1 colony day",
        _=>"Instantaneous"
    };
    Building_Door lockedDoor;
    Building_Bed hostedBed;
    int lockExpires,lockPulse,hostExpires,hostPulse;
    int waterBreathingUntil;
    internal bool BreathingWater=>waterBreathingUntil>PowerTick;
    void ExposeCraft(){
        ExposeIndustry();
        Scribe_Values.Look(ref waterBreathingUntil,"rrWaterBreathing");
        if(Scribe.mode==LoadSaveMode.Saving && lockedDoor==null && hostedBed==null)return;
        Scribe_References.Look(ref lockedDoor,"rrSpellLock");
        Scribe_References.Look(ref hostedBed,"rrHostedBed");
        Scribe_Values.Look(ref lockExpires,"rrSpellLockEnd");
        Scribe_Values.Look(ref lockPulse,"rrSpellLockPulse");
        Scribe_Values.Look(ref hostExpires,"rrHostedEnd");
        Scribe_Values.Look(ref hostPulse,"rrHostedPulse");
    }
    void TickCraft(){
        if(lockedDoor!=null && PowerTick>=lockPulse){
            if(!lockedDoor.Spawned || lockedDoor.Faction!=Caster.Faction || PowerTick>=lockExpires)lockedDoor=null;
            else{
                lockPulse=PowerTick+180;
                lockedDoor.HitPoints=Math.Min(lockedDoor.MaxHitPoints,lockedDoor.HitPoints+25);
                if(lockedDoor.Open && !lockedDoor.HoldOpen && Caster.Spawned && Caster.Map==lockedDoor.Map &&
                    lockedDoor.Position.GetFirstPawn(Caster.Map)==null)lockedDoor.StartManualCloseBy(Caster);
            }
        }
        if(hostedBed==null || PowerTick<hostPulse)return;
        if(!hostedBed.Spawned || hostedBed.Faction!=Caster.Faction || hostedBed.ForPrisoners || PowerTick>=hostExpires){
            hostedBed=null;
            return;
        }
        hostPulse=PowerTick+360;
        var map=hostedBed.Map;
        var room=hostedBed.Position.GetRoom(map);
        if(room==null || room.PsychologicallyOutdoors)return;
        foreach(var guest in map.mapPawns.FreeColonistsSpawned.Where(p=>!p.Awake() && !p.Downed &&
            p.Position.InHorDistOf(hostedBed.Position,8) && p.Position.GetRoom(map)==room).Take(12)){
            if(guest.needs?.rest is Need_Rest rest)rest.CurLevelPercentage=Math.Min(1f,rest.CurLevelPercentage+.05f);
            if(guest.needs?.food is Need_Food hunger)hunger.CurLevelPercentage=Math.Min(1f,hunger.CurLevelPercentage+.05f);
        }
    }

    bool CraftLoose(Thing t)=>t.Spawned && t.Map==Caster.Map && t.def.category==ThingCategory.Item &&
        t is not Corpse && t.def.EverHaulable && !t.IsForbidden(Caster) && !t.IsForbidden(Faction.OfPlayer) &&
        !t.IsBurning() && !t.Map.reservationManager.IsReserved(t);

    bool CraftClear(IntVec3 c)=>c.InBounds(Caster.Map) && !c.Fogged(Caster.Map) && c.Standable(Caster.Map) &&
        !c.GetThingList(Caster.Map).Any() && !Caster.Map.reservationManager.IsReserved(c);
    IEnumerable<IntVec3> CraftArea(IntVec3 center,float r)=>GenRadial.RadialCellsAround(center,r,true).Where(c=>
        c.InBounds(Caster.Map) && !c.Fogged(Caster.Map) && (c==center || GenSight.LineOfSight(center,c,Caster.Map,true)));

    IntVec3 ShelfCell(Thing t){
        var map=Caster.Map;
        foreach(var shelf in map.listerBuildings.allBuildingsColonist.OfType<Building_Storage>()){
            if(shelf.IsForbidden(Caster) || shelf.IsBurning() || !shelf.Accepts(t))continue;
            foreach(var cell in shelf.AllSlotCells()){
                if(cell.Fogged(map) || cell.GetThingList(map).Any(item=>item.def.category==ThingCategory.Item) ||
                    map.reservationManager.IsReserved(cell) || !StoreUtility.IsGoodStoreCell(cell,map,t,Caster,Faction.OfPlayer))continue;
                return cell;
            }
        }
        return IntVec3.Invalid;
    }
    Thing CraftObject(string id,IntVec3 cell)=>cell.GetThingList(Caster.Map).FirstOrDefault(t=>id switch{
        "arcaneLock"=>t is Building_Door door && !door.HoldOpen && door.Faction==Caster.Faction && !door.IsBurning(),
        "mansion"=>t is Building_Bed bed && bed.Faction==Caster.Faction && !bed.ForPrisoners && !bed.IsBurning() &&
            cell.GetRoom(Caster.Map)?.PsychologicallyOutdoors==false,
        "secretChest"=>CraftLoose(t) && !StoreUtility.IsInAnyStorage(t) && t.GetStatValue(StatDefOf.Mass)*t.stackCount<=150 && ShelfCell(t).IsValid,

        _=>false
    });
    bool PlantableSoil(IntVec3 c)=>CraftClear(c) && c.GetTerrain(Caster.Map).defName is "Sand" or "Gravel" &&
        (!ModsConfig.BiotechActive || !c.IsPolluted(Caster.Map));
    IEnumerable<Thing> FoodToPurify(IntVec3 center)=>CraftArea(center,3).SelectMany(c=>c.GetThingList(Caster.Map)).Where(t=>
        CraftLoose(t) && t.def.ingestible!=null && t.def.IsNutritionGivingIngestible &&
        t.TryGetComp<CompRottable>() is {Stage:RotStage.Fresh} food &&
        (food.RotProgress>0 || t.TryGetComp<CompFoodPoisonable>()?.PoisonPercent>0));
    IEnumerable<OriginComp> WaterParty(IntVec3 center)=>Caster.Map.mapPawns.AllPawnsSpawned
        .Where(p=>Friendly(p) && p.Position.InHorDistOf(center,6) &&
            (p.Position==center || GenSight.LineOfSight(center,p.Position,Caster.Map,true)))
        .OrderBy(p=>p.Position.DistanceToSquared(center)).ThenBy(p=>p.thingIDNumber)
        .Select(p=>p.GetComp<OriginComp>()).Where(c=>c!=null).Take(10);
    IEnumerable<Pawn> PrayerEnemiesAtWater(IntVec3 cell)=>Caster.Map.mapPawns.AllPawnsSpawned.Where(q=>
        q.HostileTo(Caster) && !q.Downed && q.Position.InHorDistOf(cell,5) && !q.Position.Fogged(Caster.Map) &&
        GenSight.LineOfSight(cell,q.Position,Caster.Map,true));
    bool CraftAim(string id,IntVec3 cell){
        if(!Caster.Spawned || !cell.IsValid || !cell.InBounds(Caster.Map) || cell.Fogged(Caster.Map) ||
            !Caster.Position.InHorDistOf(cell,18) || !GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true))return false;
        return id switch{
            "fabricate"=>FabricationSite(WorkbenchAt(cell)),
            "waterBreathing"=>WaterParty(cell).Any(),
            "script" or "shadowCreation"=>CraftClear(cell),
            "controlWater"=>CraftArea(cell,9).Any(c=>c.GetTerrain(Caster.Map).IsWater) &&
                (CraftArea(cell,9).Any(c=>c.GetThingList(Caster.Map).Any(t=>t is Fire)) || PrayerEnemiesAtWater(cell).Any()),
            "moveEarth"=>CraftArea(cell,3).Any(PlantableSoil),
            "purifyFood"=>FoodToPurify(cell).Any(),
            _=>CraftObject(id,cell)!=null
        };
    }
    void CastCraft(string id,IntVec3 cell,int rank){
        if(!CraftAim(id,cell))return;
        var map=Caster.Map;
        var signs=map.GetComponent<SpellBursts>();
        switch(id){
            case "script":
                var sign=(IllusorySign)ThingMaker.MakeThing(ThingDef.Named("RimRealms_IllusorySign"));
                sign.expires=PowerTick+600000;
                GenSpawn.Spawn(sign,cell,map);
                signs.WorkAt(id,cell,cell);
                break;
            case "waterBreathing":
                foreach(var target in WaterParty(cell)){
                    target.waterBreathingUntil=PowerTick+60000;
                    if(target.ShowMotion)signs.WorkAt(id,target.Caster.Position,cell);
                }
                break;
            case "arcaneLock":
                lockedDoor=(Building_Door)CraftObject(id,cell);
                lockExpires=PowerTick+60000;
                lockPulse=PowerTick;
                Caster.Map.GetComponent<DoorSeals>().Track(this);
                TickCraft();
                signs.WorkAt(id,cell,cell);
                break;
            case "mansion":
                hostedBed=(Building_Bed)CraftObject(id,cell);
                hostExpires=PowerTick+60000;
                hostPulse=PowerTick;
                TickCraft();
                signs.WorkAt(id,cell,cell);
                break;
            case "shadowCreation":
                var material=ThingMaker.MakeThing(ThingDef.Named(creationMaterial??"WoodLog"));
                material.stackCount=CreationYield(material.def.defName,rank);
                GenSpawn.Spawn(material,cell,map);
                CombatFeedback.Play(BattleCue.Creation,cell.ToVector3Shifted(),map);
                return;
            case "secretChest":
                var item=CraftObject(id,cell);
                var landing=ShelfCell(item);
                if(!landing.IsValid)return;
                item.DeSpawn();
                if(!GenPlace.TryPlaceThing(item,landing,map,ThingPlaceMode.Direct))GenSpawn.Spawn(item,cell,map);
                else SpellBursts.Cross(map,cell,landing,id,true);
                return;
            case "moveEarth":
                foreach(var c in CraftArea(cell,3).Where(PlantableSoil).ToArray()){
                    map.terrainGrid.SetTerrain(c,TerrainDefOf.Soil);
                    signs.WorkAt(id,c,cell);
                }
                break;
            case "controlWater":
                signs.WorkAt(id,cell,cell);
                foreach(var enemy in PrayerEnemiesAtWater(cell).ToArray()){
                    if(enemy.GetComp<OriginComp>() is not OriginComp target)continue;
                    var hit=enemy.Position;
                    ApplyBlow(target,"Push");
                    enemy.stances.stagger.StaggerFor(360,.5f);
                    if(target.ShowMotion)signs.WorkAt("water",hit,cell);
                }
                foreach(var f in CraftArea(cell,9).SelectMany(c=>c.GetThingList(map)).OfType<Fire>().Distinct().ToArray()){
                    if(!f.Spawned)continue;
                    var site=f.Position;
                    f.Destroy();
                    signs.WorkAt("water",site,cell);
                }
                break;
            case "purifyFood":
                foreach(var stack in FoodToPurify(cell).ToArray()){
                    stack.TryGetComp<CompRottable>().RotProgress=0;
                    var poison=stack.TryGetComp<CompFoodPoisonable>();
                    if(poison!=null && poison.PoisonPercent>0)AccessTools.Field(typeof(CompFoodPoisonable),"poisonPct")?.SetValue(poison,0f);
                    signs.WorkAt(id,stack.Position,cell);
                }
                break;
        }
        signs.WorkSound(id,cell);
    }
}

// Adjust steps after vanilla selects a traversable route. Freedom covers passable
// terrain and snow, Water Breathing covers water and snow. Both respect obstacles.
[StaticConstructorOnStartup]
static class WaterBreathingMovement
{
    static WaterBreathingMovement(){
        var method=AccessTools.Method(typeof(Verse.AI.Pawn_PathFollower),"CostToMoveIntoCell",new[]{typeof(Pawn),typeof(IntVec3)});
        new Harmony("rimrealms.waterbreathing").Patch(method,postfix:new HarmonyMethod(typeof(WaterBreathingMovement),nameof(Step)));
    }
    static void Step(Pawn __0,IntVec3 __1,ref float __result){
        if(__0?.Spawned!=true)return;
        bool free=GuildArmor.Find(__0,"Freedom")!=null;
        if(!free && __0.GetComp<OriginComp>()?.BreathingWater!=true)return;
        var map=__0.Map;
        if(!__1.InBounds(map) || !__1.Walkable(map) || __1.GetEdifice(map)!=null)return;
        var ground=__1.GetTerrain(map);
        int snow=WeatherBuildupUtility.MovementTicksAddOn(map.snowGrid.GetCategory(__1));
        int reduction=free || ground.IsWater?Math.Max(ground.pathCost,snow):Math.Max(0,snow-ground.pathCost);
        if(reduction<=0)return;
        bool diagonal=__0.Position.x!=__1.x && __0.Position.z!=__1.z;
        float normal=diagonal?__0.TicksPerMoveDiagonal:__0.TicksPerMoveCardinal;
        if(__result>normal)__result=Math.Max(normal,__result-reduction);
    }
}

public sealed partial class IllusorySign : Building
{
    internal int expires;
    internal string message="";
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref expires,"expires");
        Scribe_Values.Look(ref message,"message","");
    }
    protected override void Tick(){
        base.Tick();
        if(Spawned && GenTicks.TicksGame>=expires)Destroy(DestroyMode.Vanish);
    }
    public override string GetInspectString()=>(string.IsNullOrEmpty(message)?"An unwritten seal":message)+
        "\nFades in "+(Math.Max(0,expires-GenTicks.TicksGame)/60000f).ToString("0.00")+" colony days";
    public override IEnumerable<Gizmo> GetGizmos(){
        yield return new Command_Action{defaultLabel=DisplayText.Get("Write message"),defaultDesc=DisplayText.Get("Change the words hidden in this seal."),
            groupable=false,icon=TexButton.Rename,action=()=>Find.WindowStack.Add(new Inscription(this))};
        yield return TransitCircle.Button("Dismiss","Erase the seal and its message.",()=>{if(Spawned)Destroy(DestroyMode.Vanish);});
    }
    sealed class Inscription : Window
    {
        readonly IllusorySign seal;
        string draft;
        public override UnityEngine.Vector2 InitialSize=>new UnityEngine.Vector2(500,175);
        internal Inscription(IllusorySign sign){seal=sign;draft=sign.message;doCloseX=true;absorbInputAroundWindow=true;}
        public override void DoWindowContents(UnityEngine.Rect r){
            Widgets.Label(new UnityEngine.Rect(0,0,r.width,30),DisplayText.Get("Illusory Script"));
            draft=Widgets.TextField(new UnityEngine.Rect(0,34,r.width,32),draft,120,null);
            if(Widgets.ButtonText(new UnityEngine.Rect(0,85,130,35),DisplayText.Get("Cancel")))Close();
            if(Widgets.ButtonText(new UnityEngine.Rect(r.width-130,85,130,35),DisplayText.Get("Inscribe"))){
                if(seal.Spawned)seal.message=draft.Trim().Replace('<','‹').Replace('>','›');
                Close();
            }
        }
    }
}
