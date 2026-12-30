using System;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;
using HarmonyLib;
using C=RimDND.PathClass;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeBubble(bool reload,Action<bool,string> check){
        if(!reload){
            build=new Progression{XP=355000};
            build.Take(C.Wizard,"Scholarship","");
            GrantTemp(16,"False Life",PowerTick+1800,visible:false);
            arcaneWard=7;
            var hit=new DamageInfo(DamageDefOf.Bullet,12);
            PostPreApplyDamage(ref hit,out bool stopped);
            check(stopped && arcaneWard==0 && TempHP==11,"Damage passes from an independent ward to temporary HP");
        }
        check(TempHP==11 && temporary.maximum==16 && temporary.source=="False Life" && temporary.end>PowerTick,
            reload?"Temporary HP survives reload":"Temporary HP ready to save");
    }
    internal void CheckPlate(Action<bool,string> check,Action<string> report){
        build=new Progression{XP=1000};
        build.Take(C.Wizard,"Scholarship","");
        Caster.apparel.DropAll(Caster.Position);
        var torso=Caster.RaceProps.body.corePart;
        var head=Caster.health.hediffSet.GetBrain().parent;
        Apparel Plate(ThingDef stuff){
            var suit=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),stuff);
            suit.GetComp<CompQuality>().SetQuality(QualityCategory.Normal,ArtGenerationContext.Colony);
            return suit;
        }
        var steel=Plate(ThingDefOf.Steel);
        report(MageArmor.Ratings);
        foreach(var stat in new[]{StatDefOf.ArmorRating_Sharp,StatDefOf.ArmorRating_Blunt,StatDefOf.ArmorRating_Heat})
            check(Math.Abs(steel.GetStatValue(stat)-MageArmor.Rating(stat))<.0001f,"Normal steel matches "+stat.defName);
        var belt=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_ShieldBelt"));
        Caster.apparel.Wear(belt);
        spells=new SpellState();
        Caster.drafter.Drafted=true;
        Caster.jobs.StopAll();
        Caster.stances.SetStance(new Stance_Mobile());
        int before=SlotsLeft(1);
        check(HasShield && TryArmor() && ReleaseSpell() && Armored && armorUntil==PowerTick+15000 &&
            SlotsLeft(1)==before-1,"Cast Mage Armor with a shield belt for six colony hours");
        if(GenCommandLine.CommandLineArgPassed("rrsheetcheck")){
            var ui=AccessTools.TypeByName("Sandy_Detailed_RPG_Inventory.Sandy_Detailed_RPG_GearTab");
            check(ui!=null && Harmony.GetAllPatchedMethods().Count(m=>m.DeclaringType==ui &&
                Harmony.GetPatchInfo(m).Owners.Contains("rimrealms.inventory.plate"))==3,"Inventory armor display hooks");
            check(PowerLines(true).Contains(MageArmor.Ratings),"Active effects show plate ratings");
            void Chinese(string s){
                var shown=DisplayText.Get(s);
                report(shown);
                check(!System.Text.RegularExpressions.Regex.IsMatch(shown,"[a-zA-Z]{2,}"),"Translated sheet text");
            }
            foreach(string family in new[]{"Tiefling","Goliath","Dragonborn","Aasimar","Tabaxi","Orc","Human","Dwarf"})
                Chinese((string)AccessTools.Method(typeof(AttributeTab),"Milestones").Invoke(null,new object[]{family,"Cloud"}));
            Chinese("Ember scales resist fire.");
            Chinese("Allocate points (+2)");
            foreach(var item in new[]{"a reusable focus worth 400","components worth 50"})
                Chinese($"Requires {item} silver in reachable colony storage. 1 gold counts as 10 silver. Forbidden and reserved stacks are excluded.");
        }
        Caster.apparel.Remove(belt);
        check(MageArmor.UsePlate(Caster,torso,StatDefOf.ArmorRating_Sharp,out _) &&
            !MageArmor.UsePlate(Caster,head,StatDefOf.ArmorRating_Sharp,out _),"Steel plate coverage excludes head");
        int[] Sample(DamageDef def,float pen){
            Rand.PushState(54321);
            try{
                return Enumerable.Range(0,160).Select(i=>{
                    var hit=def;
                    float amount=ArmorUtility.GetPostArmorDamage(Caster,12,pen,torso,ref hit,out bool blocked,out bool reduced);
                    if(blocked && amount!=0 || reduced && amount!=6)throw new Exception("Metal feedback mismatch");
                    return (int)amount;
                }).ToArray();
            }finally{Rand.PopState();}
        }
        var bare=Sample(DamageDefOf.Bullet,0); report("Armor outcomes "+string.Join(", ",bare.GroupBy(v=>v).Select(g=>g.Key+" x "+g.Count())));
        if(ModsConfig.IsActive("mildev.armorcapbreaker")){
            // Real armor loses durability and can consume RNG. Compare each
            // first hit on pristine steel and the spell with the same seed.
            int Roll(int seed){
                Rand.PushState(seed);
                try{
                    var hit=DamageDefOf.Bullet;
                    return (int)ArmorUtility.GetPostArmorDamage(Caster,12,0,torso,ref hit,out _,out _);
                }finally{Rand.PopState();}
            }
            var magical=Enumerable.Range(1,160).Select(Roll).ToArray();
            var until=armorUntil;
            armorUntil=PowerTick;
            Caster.apparel.Wear(steel);
            var real=Enumerable.Range(1,160).Select(seed=>{steel.HitPoints=steel.MaxHitPoints;return Roll(seed);}).ToArray();
            report("Physical steel "+string.Join(", ",real.GroupBy(v=>v).Select(g=>g.Key+" x "+g.Count())));
            report("Magical steel "+string.Join(", ",magical.GroupBy(v=>v).Select(g=>g.Key+" x "+g.Count())));
            Caster.apparel.Remove(steel);
            armorUntil=until;
            // Durability draws shift the RNG stream. Check the outcome set and
            // a ten percentage point tolerance on each observed frequency.
            check(Armored && magical.Distinct().Count()>1 &&
                magical.Distinct().OrderBy(x=>x).SequenceEqual(real.Distinct().OrderBy(x=>x)) &&
                real.Distinct().All(v=>Math.Abs(magical.Count(x=>x==v)-real.Count(x=>x==v))<=16),
                "ArmorCapBreaker steel and Mage Armor outcomes agree within sampling tolerance");
        }else check(bare.Contains(0) && bare.Contains(6) && bare.Contains(12) && Armored,"Native deflection, reduction and penetration without depletion");
        check(Sample(DamageDefOf.Blunt,0).Contains(0) && Sample(DamageDefOf.Bullet,5).All(v=>v==12),"Blunt armor and high penetration");
        var wood=Plate(ThingDefOf.WoodLog);
        Caster.apparel.Wear(wood);
        int hp=wood.HitPoints;
        check(bare.SequenceEqual(Sample(DamageDefOf.Bullet,0)) && wood.HitPoints==hp,"Weaker armor adds no roll and suffers no wear");
        Caster.apparel.Remove(wood);
        var strong=Plate(ThingDefOf.Plasteel);
        Caster.apparel.Wear(strong);
        check(!MageArmor.UsePlate(Caster,torso,StatDefOf.ArmorRating_Sharp,out _),"Stronger armor wins");
        var bullet=DamageDefOf.Bullet;
        ArmorUtility.GetPostArmorDamage(Caster,12,0,torso,ref bullet,out _,out _);
        check(strong.HitPoints<strong.MaxHitPoints,"Winning equipment takes normal wear");
        Caster.apparel.Remove(strong);
        Caster.apparel.Wear(steel);
        check(!MageArmor.UsePlate(Caster,torso,StatDefOf.ArmorRating_Sharp,out _),"Equal steel uses worn armor only");
        Caster.apparel.Remove(steel);
        armorUntil=PowerTick;
        check(Sample(DamageDefOf.Bullet,0).All(v=>v==12),"Expired Mage Armor leaves no protection");
        if(GenCommandLine.CommandLineArgPassed("rrsheetcheck")){
            check(!PowerLines(true).Contains(MageArmor.Ratings),"Expired plate disappears from active effects");
            build.XP=355000;
            for(int level=2;level<=4;level++)
                check(build.Take(C.Wizard,build.NeedsTraining(C.Wizard)?build.AvailableTrainings(C.Wizard)[0]:"",
                    "",level==3?"Abjuration":""),"Wizard level "+level);
            Find.Selector.ClearSelection();
            Find.Selector.Select(Caster);
            check(build.Points==2 && Caster.def.inspectorTabsResolved.Count(t=>t is AttributeTab)==1,"Two points and one attribute tab");
            var shortcut=CompGetGizmosExtra().OfType<Command_Action>().Single(g=>g.defaultLabel==DisplayText.Get("Allocate points (+2)"));
            shortcut.action();
            check(Find.WindowStack.Windows.Any(w=>w is SheetWindow),"Allocation shortcut opens standalone sheet");
            int ability=Enumerable.Range(0,6).First(i=>Read().Scores[i]<=18);
            int beforeScore=Read().Scores[ability];
            var spending=CharacterSheet.Draft(Caster);
            spending.Adjust(ability,1);
            check(spending.Apply() && build.Points==1 && Read().Scores[ability]==beforeScore+1,"Partial ASI keeps one point");
            spending.Adjust(ability,1);
            check(spending.Apply() && build.Points==0 && Read().Scores[ability]==beforeScore+2,"Spend remaining ASI");
        }
    }

    static UnityEngine.Vector3? probeMouse;
    static bool ProbeCell(ref IntVec3 __result){
        if(!probeMouse.HasValue)return true;
        __result=probeMouse.Value.ToIntVec3();return false;
    }
    static bool HandMouse(ref UnityEngine.Vector3 __result){
        if(!probeMouse.HasValue)return true;
        __result=probeMouse.Value;return false;
    }
    internal void ProbeTricks(Action<bool,string> check){
        build=new Progression{XP=355000};
        check(Advance(C.Wizard,"Scholarship",""),"Choose Wizard");
        int hand=SpellLists.Index("hand"),bolt=SpellLists.Index("bolt"),light=SpellLists.Index("light");
        int spare=SpellLists.Index("dancingLights");
        int prepared=Preparation.Used;
        check(Cantrips.Total==3 && Cantrips.Used==0 && !Prepared("hand"),"Three empty Wizard picks");
        check(ChangePage(hand) && ChangePage(bolt) && ChangePage(light),"Learn three cantrips");
        check(!ChangePage(spare) && !SwapPrepared(spare,SpellLists.Index("armor")) && Cantrips.Used==3,"Enforce separate limits");
        check(SwapPrepared(spare,light) && !Prepared("light") && Prepared("dancingLights") && prepared==Preparation.Used,"Exchange cantrip only");
        check(PreparationPlan.CantripCapacity(C.Bard,4)==3 && PreparationPlan.CantripCapacity(C.Sorcerer,10)==6 &&
            PreparationPlan.CantripCapacity(C.Fighter,10,"Eldritch Knight")==3 && PreparationPlan.CantripCapacity(C.Ranger,12)==0,"Progression tables");
        check(Actions().Any(x=>x.Id=="hand") && !Actions().Any(x=>x.Id=="light"),"Chosen cantrips in tray");
        Caster.drafter.Drafted=true;
        check(!ChangePage(hand),"Drafted picks locked");
        Caster.drafter.Drafted=false;
        var saved=unprepared;
        unprepared=null;
        SetMode("dancingLights",AutoMode.Balanced);
        ResetPreparation();
        check(Cantrips.Used==3 && Prepared("dancingLights"),"Legacy picks preserve preferred autocasts");
        unprepared=saved;
        ResetPreparation();
        check(Cantrips.Used==3 && Prepared("hand") && !Prepared("light"),"Reload selected IDs");
        var wizard=build;
        build=new Progression{XP=355000};
        check(build.Take(C.Wizard,"Scholarship","") && build.Take(C.Bard,"",""),"Multiclass fixture");
        check(Cantrips.Total==5 && Cantrips.Used<=5,"Separate Bard and Wizard pools");
        build=new Progression{XP=355000};
        check(build.Take(C.Cleric,build.AvailableTrainings(C.Cleric)[0],"","","Thaumaturge") && Cantrips.Total==4,"Divine Order bonus");
        build=wizard;
        unprepared=saved;
        ResetPreparation();
        OpenBook();
    }
    internal Thing lightStack;
    internal IntVec3 dropSpot;
    internal void CheckLights(Action<bool,string> check,Action<string> report){
        var map=Caster.Map;
        build=new Progression{XP=355000};
        build.Take(C.Wizard,"Scholarship","");
        _=Preparation;
        toLearn?.Remove("hand");unprepared?.Remove("hand");
        var center=GenRadial.RadialCellsAround(Caster.Position,60,false).First(c=>
            CellRect.CenteredOn(c,15,11).All(t=>t.InBounds(map) && t.Standable(map) && !t.Fogged(map) &&
                t.GetEdifice(map)==null && t.GetThingList(map).All(v=>v is Plant or Filth)));
        Caster.drafter.Drafted=true;
        Caster.Position=center+IntVec3.South*2;
        Caster.Notify_Teleported();
        Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(),6f);
        int i=-6;
        foreach(var id in new[]{"light","dancingLights","daylight","continualFlame","guardsWards","minorIllusion"}){
            var t=center+new IntVec3(i,0,0);i+=2;
            foreach(var plant in t.GetThingList(map).OfType<Plant>().ToArray())plant.Destroy();
            var grass=GenSpawn.Spawn(ThingDef.Named("Plant_Grass"),t,map);
            var aim=id=="dancingLights"?t+IntVec3.North*2:t;
            foreach(var spot in SpellFootprint(id,aim)){
                if(spot==t)continue;
                foreach(var plant in spot.GetThingList(map).OfType<Plant>().ToArray())plant.Destroy();
            }
            report($"Aim {id} {StructureAim(id,aim)} {t} "+string.Join(",",t.GetThingList(map).Select(x=>x.def.defName)));
            check(StructureAim(id,aim),"Valid placement "+id);
            CastStructure(id,aim,0);
            check(grass.Spawned && t.GetThingList(map).OfType<SpellStructure>().Any(),"Preserved grass "+id);
        }
        int column=-7;
        foreach(var kind in new[]{"wallStone","wallIce","wallForce","prismWall"}){
            for(int n=0;n<3;n++){
                var piece=(SpellStructure)ThingMaker.MakeThing(StructureDef(kind));
                piece.expires=PowerTick+1200;
                GenSpawn.Spawn(piece,center+new IntVec3(column++,0,-5),map);
            }
            column++;
        }
        var item=ThingMaker.MakeThing(ThingDefOf.Steel);
        item.stackCount=50;
        GenSpawn.Spawn(item,center+new IntVec3(6,0,0),map);
        item.SetForbidden(false,false);
        report("Mage Hand count "+HandCount(item)+" cast problem "+CastProblem("hand",0));
        lightStack=item;
        dropSpot=HandLanding(item);
        var targets=HandTargets();
        check(targets.CanTarget(item) && targets.CanTarget(new TargetInfo(item.Position,map)),"Item and ground both selectable");
        item.SetForbidden(true,false);
        check(!targets.CanTarget(item) && !targets.CanTarget(new TargetInfo(item.Position,map)),"Forbidden pickup denied");
        item.SetForbidden(false,false);
        AimHand();
        ProbeClick(item.Position,check,item);
        check(spells?.handItem==item,"Mage Hand warmup");
    }
    void ProbeClick(IntVec3 cell,Action<bool,string> check,Thing expected=null){
        var mouse=AccessTools.Method(typeof(UI),"MouseMapPosition",Type.EmptyTypes);
        var harmony=new Harmony("rimrealms.test.hand");
        var tile=AccessTools.Method(typeof(UI),"MouseCell",Type.EmptyTypes);
        harmony.Patch(tile,prefix:new HarmonyMethod(typeof(OriginComp),nameof(ProbeCell)));
        harmony.Patch(mouse,prefix:new HarmonyMethod(typeof(OriginComp),nameof(HandMouse)));
        try{
            probeMouse=cell.ToVector3Shifted();
            var targeter=Find.Targeter;
            var target=(LocalTargetInfo)AccessTools.Method(typeof(Targeter),"CurrentTargetUnderMouse").Invoke(targeter,new object[]{false});
            check(target.IsValid && target.Cell==cell && (expected==null || target.Thing==expected),"Vanilla targeter selects "+(expected?.Label??"cell"));
            var prior=UnityEngine.Event.current;
            try{
                UnityEngine.Event.current=new UnityEngine.Event{type=UnityEngine.EventType.MouseDown,button=0};
                targeter.ProcessInputEvents();
            }finally{UnityEngine.Event.current=prior;}
        }finally{
            probeMouse=null;
            harmony.Unpatch(tile,HarmonyPatchType.Prefix,harmony.Id);
            harmony.Unpatch(mouse,HarmonyPatchType.Prefix,harmony.Id);
        }
    }
    internal void CheckHooks(Action<bool,string> check,Action<string> report){
        var map=Caster.Map;
        void Train(C path,string sub,int rank){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path)[0]:"",
                    path==C.Fighter && i==1?Progression.Styles[0]:"",i==3?sub:"",null,path==C.Fighter && i==4?"Polearm Master":path==C.Fighter && i==6?"Sentinel":""))throw new Exception("Train "+i);
        }
        Caster.equipment.DropAllEquipment(Caster.Position,false);
        Train(C.Wizard,"Abjuration",3);
        temporary=null;
        check(GrantTemp(16,"False Life",PowerTick+1800) && !GrantTemp(8,"Steps of the Fey",PowerTick+3600) &&
            !GrantTemp(16,"Inspiring Leader",PowerTick+3000) && temporary.end==PowerTick+1800,"Weaker and equal grants cannot extend temporary HP");
        arcaneWard=10;
        bastion=5;
        var strike=new DamageInfo(DamageDefOf.Bullet,20);
        bool caught=false;
        WardImpact(ref strike,ref caught);
        check(arcaneWard==0 && bastion==0 && strike.Amount==5 && TempHP==16,"Arcane Ward and Bastion absorb independently before temporary HP");
        SpendTemp(ref strike,ref caught);
        check(caught && TempHP==11 && GrantTemp(12,"Celestial Resilience",PowerTick+900) && TempHP==12,
            "Replacement compares remaining points, without adding");
        strike=new DamageInfo(DamageDefOf.Bullet,18);
        caught=false;
        SpendTemp(ref strike,ref caught);
        check(!caught && strike.Amount==6 && temporary==null,"Broken pool never reveals the replaced grant");
        Train(C.Wizard,"Abjuration",3);
        check(build.Take(C.Wizard,"","","",null,"Shield Master"),"Shield Master trained");
        float Explosion(){
            var hit=new DamageInfo(DamageDefOf.Bomb,20);
            FeatDefense(ref hit);
            return hit.Amount;
        }
        var gear=Caster.apparel.WornApparel.First();
        var belt=new CompShield{parent=gear};
        gear.AllComps.Add(belt);
        check(HasShield && !PhysicalShield && Explosion()==20,"Vanilla shield belt cannot qualify for Shield Master");
        gear.AllComps.Remove(belt);
        if(OptionalShields.Physical!=null){
        var bubble=(ThingComp)Activator.CreateInstance(OptionalShields.Bubble);
        bubble.parent=gear;
        gear.AllComps.Add(bubble);
        check(HasShield && !PhysicalShield && Explosion()==20,"VEF energy shield cannot qualify for Shield Master");
        gear.AllComps.Remove(bubble);
        var offhand=(ThingComp)Activator.CreateInstance(OptionalShields.Physical);
        offhand.parent=gear;
        OptionalShields.Equipped.SetValue(offhand,true);
        gear.AllComps.Add(offhand);
        check(!HasShield && PhysicalShield && Explosion()==10,"VEF off-hand shield qualifies for Shield Master");
        OptionalShields.Equipped.SetValue(offhand,false);
        check(!PhysicalShield && Explosion()==20,"Stowed shields give no bonus");
        gear.AllComps.Remove(offhand);
        }

        var dir=GenAdj.CardinalDirections.First(d=>SafeCell(Caster.Position+d) && SafeCell(Caster.Position+d+d));
        var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(p,Caster.Position+dir,map);
        if(GenCommandLine.CommandLineArgPassed("rrdoors")){
            var cell=GenRadial.RadialCellsAround(Caster.Position,10,false).First(t=>t.InBounds(map) &&
                t.Standable(map) && !t.GetThingList(map).Any() && (t+dir).InBounds(map) &&
                (t+dir).Standable(map) && !(t+dir).GetThingList(map).Any());
            var door=(Building_Door)ThingMaker.MakeThing(ThingDef.Named("Door"),ThingDefOf.Steel);
            door.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(door,cell,map);
            void Verify(bool sealedDoor,string label){
                bool correct=true;
                Exception error=null;
                var worker=new System.Threading.Thread(()=>{
                    try{
                        for(int i=0;i<1000;i++){
                            bool outsider=true,owner=true;
                            RuneDoors.Filter(door,p,ref outsider);
                            RuneDoors.Filter(door,Caster,ref owner);
                            if(outsider==sealedDoor || !owner || !door.PawnCanOpen(Caster))correct=false;
                        }
                    }catch(Exception ex){error=ex;}
                });
                worker.Start();
                if(!worker.Join(5000))throw new Exception("Door worker timeout");
                if(error!=null)throw new Exception("Door worker "+label,error);
                check(correct,"Worker door "+label);
            }
            Verify(false,"ordinary");
            lockedDoor=door;
            lockExpires=PowerTick+1000;
            var seals=map.GetComponent<DoorSeals>();
            seals.Track(this);
            Verify(true,"Arcane Lock");
            BreakLock(door);
            Verify(false,"Knock");
            var rune=(SpellStructure)ThingMaker.MakeThing(StructureDef("guardsWards"));
            rune.ward="guardsWards";
            rune.expires=PowerTick+1000;
            GenSpawn.Spawn(rune,cell+dir,map);
            Verify(true,"Guards and Wards");
            rune.Destroy();
            Verify(false,"removed ward");
            lockedDoor=door;
            lockExpires=PowerTick+1;
            seals.Track(this);
            lockExpires=PowerTick;
            seals.MapComponentTick();
            Verify(false,"expired seal");
            lockedDoor=null;
            door.Destroy();
        }
        var v=p.GetComp<OriginComp>();
        var brain=p.health.hediffSet.GetBrain();
        DamageWorker.DamageResult Fatal(){
            var hit=new DamageInfo(DamageDefOf.Cut,200,5,-1,Caster,brain);
            hit.SetAllowDamagePropagation(false);
            hit.SetIgnoreInstantKillProtection(true);
            return p.TakeDamage(hit);
        }
        Train(C.Paladin,"Oath of the Ancients",15);
        v.build=build;
        v.deathEnd=PowerTick+600;
        var result=Fatal();
        check(!p.Dead && v.deathEnd==0 && result.totalDamageDealt==0,"Death Ward prevents fatal brain injury without phantom damage");
        check(v.Charges("undying",1)==1,"Death Ward takes priority over Undying Sentinel");
        Fatal();
        check(!p.Dead && v.Charges("undying",1)==0,"Undying Sentinel stops the next fatal wound");
        Train(C.Barbarian,"Zealot",14);
        v.build=build;
        v.heroUntil=new(){{C.Barbarian,PowerTick+600}};
        v.divineGuard=true;
        Fatal();
        check(!p.Dead && v.zealReady==PowerTick+SlotDay,"Rage of the Gods averts lethal damage once");
        v.heroUntil=null;
        v.build=null;
        Train(C.Fighter,"Champion",3);
        Caster.drafter.Drafted=true;
        var next=p.Position+dir;
        p.pather.StartPath(next,PathEndMode.OnCell);
        p.pather.nextCell=next;
        PersonalPaused=true;
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Paused reactions preserve cooldown");
        PersonalPaused=false;
        Caster.stances.SetStance(new Stance_Cooldown(60,p,null));
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Busy defender preserves existing stance");
        Caster.jobs.StopAll();
        Caster.stances.stunner.StopStun();
        Caster.stances.SetStance(new Stance_Mobile());
        report($"Free {Caster.stances.curStance} {Caster.CurJobDef} {Caster.stances.FullBodyBusy} {CanAutomate}");
        check(!Caster.stances.FullBodyBusy && CanAutomate,"Free defender ready");
        v.withdrawUntil=PowerTick+100;
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Withdraw avoids an opportunity attack");
        v.withdrawUntil=0;
        AccessTools.Method(typeof(Pawn_PathFollower),"TryEnterNextPathCell").Invoke(p.pather,null);
        report($"Step {p.Position} expected {next} reaction {reactionUntil} tick {PowerTick}");
        check(reactionUntil==PowerTick+360,"Departing enemy provokes native melee attack");
        if(!p.Dead){Fatal();check(p.Dead,"No protection after Death Ward expires");}

        Train(C.Fighter,"Champion",6);
        var sword=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
        Caster.equipment.AddEquipment(sword);
        check(FeatOn("Polearm Master") && FeatOn("Sentinel"),"Reach feats ready");
        bool halted=false;
        for(int i=0;i<10 && !halted;i++){
            var raider=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(raider,next,map);
            raider.apparel.DropAll(raider.Position);
            Caster.jobs.StopAll();
            Caster.stances.SetStance(new Stance_Mobile());
            reactionUntil=0;
            var entry=Caster.Position+dir;
            raider.pather.StartPath(entry,PathEndMode.OnCell);
            raider.pather.nextCell=entry;
            AccessTools.Method(typeof(Pawn_PathFollower),"TryEnterNextPathCell").Invoke(raider.pather,null);
            check(reactionUntil==PowerTick+360,"Polearm Master reacts on entry");
            var foe=raider.GetComp<OriginComp>();
            halted=foe.Controlled(Condition.Halted) && raider.pather.debugDisabled && foe.ControlPenalty==0;
            if(halted){
                foe.haltEnd=PowerTick;
                foe.TickConditions();
                check(!raider.pather.debugDisabled,"Sentinel releases path after expiry");
            }
            if(raider.Spawned)raider.DeSpawn();
        }
        check(halted,"Sentinel halts on damage without a Dexterity penalty");
        Train(C.Warlock,"Celestial",14);
        var ally=map.mapPawns.FreeColonistsSpawned.First(x=>x!=Caster && InSight(Caster,x,12) && !x.Downed);
        var a=ally.GetComp<OriginComp>();
        var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,ally,ally.RaceProps.body.corePart);
        wound.Severity=8;
        ally.health.AddHediff(wound);
        AccessTools.Method(typeof(Pawn_HealthTracker),"MakeDowned").Invoke(ally.health,new object[]{new DamageInfo(DamageDefOf.Cut,8),wound});
        check(a.rescuePending && ally.Downed,"Downing queues rescue outside health callback");
        a.ResolveRescue();
        check(!a.rescuePending && Charges("searing",1)==0 && WorstWound(ally)==null && !ally.Downed,"One Celestial charge revives wounded ally");
    }
}
