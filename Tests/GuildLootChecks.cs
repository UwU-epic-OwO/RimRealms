using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace RimDND;

// -rimdndclass -rrcontracts -rrloot [-rrcaravan] [-rrexplore]
// Reload ChestOrder or ChestPaid with -rimdndreload.
internal static class GuildLootChecks
{
    static bool Flag(string x)=>GenCommandLine.CommandLineArgPassed(x);
    static GuildStair Entrance(GuildLedger g){
        if(g.exploreGate!=null)return g.exploreGate;
        var camp=g.delve.Map??GetOrGenerateMapUtility.GetOrGenerateMap(g.delve.Tile,new IntVec3(100,1,100),WorldObjectDefOf.Site);
        return camp.listerThings.AllThings.OfType<GuildStair>().Single();
    }
    static void Inventory(Action<bool,string> check){
        var side=new List<string>{"RR_Holding","RR_Jug"};
        var north=new List<string>{"RR_RuneResistance","RR_RuneWarning"};
        int count=0;
        foreach(var plan in Enum.GetValues<CryptPlan>()){
            var local=GuildLoot.Local(plan);
            foreach(var id in GuildLoot.Targets.Append(null)){
                var f=GuildLoot.Roll(plan,id,side,north,123+count++);
                string[] ids={f.primary,f.alternative,f.east,f.north,local.a,local.b};
                var valid=ids.Where(x=>x!=null).ToList();
                if(valid.Count!=valid.Distinct().Count() || valid.Any(x=>ThingDef.Named(x)==null) ||
                    !GuildGoods.Runes.Contains(f.north) || north.Contains(f.north) ||
                    side.Contains(f.east) || id==null && (f.alternative==null || side.Contains(f.primary) || side.Contains(f.alternative)) ||
                    id!=null && (f.primary!=id || f.alternative!=null || f.count!=(id==GuildLedger.Part?2:1)))
                    throw new Exception("Loot pool "+plan+" "+id);
            }
        }
        check(count==72,"All nine maps × seven exact lots plus Explore, distinct offers, history and guaranteed north rune");
    }
    static void CheckMap(GuildLedger g,Map map,Action<bool,string> check){
        var chests=map.listerThings.AllThings.OfType<GuildChest>().ToArray();
        var lot=g.find;
        var main=chests.Single(c=>c.slot is ChestSlot.Explore or ChestSlot.Target);
        check(main.loot==lot.primary && main.count==lot.count && main.alternative==lot.alternative &&
            chests.Single(c=>c.slot==ChestSlot.North).loot==lot.north &&
            chests.Where(c=>c.slot==ChestSlot.East).All(c=>c.loot==lot.east) &&
            chests.All(c=>map.reachability.CanReach(map.Center+new IntVec3(0,0,-17),c,PathEndMode.Touch,TraverseParms.For(TraverseMode.PassDoors))),
            "Reachable saved manifest for "+lot.plan+" "+lot.Prize+" at "+lot.Clue);
        GuildCryptChecks.Routes(map,check);
    }
    static int Count(Map map,string id)=>map.listerThings.AllThings.Sum(t=>(t is MinifiedThing packed?packed.InnerThing:t).def.defName==id?t.stackCount:0);
    static void Visit(Pawn actor,GuildChest chest){
        actor.jobs.StopAll();
        actor.drafter.Drafted=false;
        actor.Position=chest.Position;
        actor.Notify_Teleported();
        if(chest.Position.Fogged(chest.Map))FloodFillerFog.FloodUnfog(chest.Position,chest.Map);
        CameraJumper.TryJumpAndSelect(actor);
    }
    static void Work(Pawn actor,int ticks){
        for(int i=0;i<ticks && actor.jobs.curDriver is GuildUseDriver;i++)actor.jobs.curDriver.DriverTick();
    }
    static void Matrix(GuildLedger g,Map home,Thing board,Action<bool,string> check){
        foreach(var target in GuildLoot.Targets.Append(null)){
            var plans=new HashSet<CryptPlan>();
            foreach(int n in Enumerable.Range(0,9)){
                g.exploreAt=0;
                var pair=g.RoutesFor(target);
                var chosen=target==null || n==8?pair.first:pair.second;
                check(plans.Add(chosen) && g.Seek(home,board,target,chosen),"Distinct next route "+chosen);
                var stair=Entrance(g);
                var map=stair.GetOtherMap();
                CheckMap(g,map,check);
                if(g.portalMode)stair.Retire();
                else{
                    PocketMapUtility.DestroyPocketMap(map);
                    var camp=g.delve.Map;
                    Current.Game.DeinitAndRemoveMap(camp,false);
                    if(g.delve?.Spawned==true)Find.WorldObjects.Remove(g.delve);
                }
            }
            check(plans.Count==9,"All nine choices covered for "+target);
        }
    }
    internal static void Frame(int frame,bool reload,Action<bool,string> check,Action<string> report,Action<string> shot){
        var g=GuildLedger.CurrentLedger;
        bool portal=!Flag("rrcaravan");
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        string target=Flag("rrexplore")?null:Flag("rrparts")?GuildLedger.Part:"RR_RuneFlameTongue";
        if(frame==10){
            Find.TickManager.Pause();
            Inventory(check);
            check("RR_FindExplore".Translate().ToString()==(Flag("rrchinese")?"自由探索":"Explore"),"Active language "+LanguageDatabase.activeLanguage.folderName);
            if(!reload){
                Find.Storyteller.difficulty.allowViolentQuests=true;
                var board=ThingMaker.MakeThing(ThingDef.Named("RR_NoticeBoard"));
                board.SetFaction(Faction.OfPlayer);
                var cell=CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,6);
                GenSpawn.Spawn(board,cell,home);
                g.portalMode=portal;
                g.Open(home);
                if(Flag("rrlootmatrix")){
                    Matrix(g,home,board,check);
                    report("Loot matrix complete");
                    UnityEngine.Application.Quit();
                    return;
                }
                var menu=new GuildBoard(board);
                menu.PreviewFind(target);
                Find.WindowStack.Add(menu);
            }else{
                check(g.find?.target==target && g.HasLead && g.portalMode==portal,"Restored dungeon lead and target");
                var menu=new GuildBoard(g.Board());
                menu.PreviewFind(target);
                Find.WindowStack.Add(menu);
            }
        }
        if(frame==20)shot(reload?"ActiveFind":"FindPreview");
        if(frame==26){
            Find.WindowStack.WindowOfType<GuildBoard>().Close();
            if(!reload){
                var pair=g.RoutesFor(target);
                check(!g.Seek(home,g.Board(),target,(CryptPlan)55) && pair==g.RoutesFor(target),"Invalid requests leave rotation alone");
                check(g.Seek(home,g.Board(),target,pair.first) && !g.Seek(home,g.Board(),target,pair.first) &&
                    g.exploreAt==GuildLedger.Now+420000 && g.find.plan==pair.first,"One shared lead clock");
                check(g.SelectOffer(home,GuildJob.Fallen) && g.Accept(g.Board()),"Simultaneous contract");
                GameDataSaveLoader.SaveGame("ChestBefore");
            }
            var stair=Entrance(g);
            var map=stair.GetOtherMap();
            if(map.mapPawns.FreeColonistsSpawned.Count==0){
                CheckMap(g,map,check);
                var actor=home.mapPawns.FreeColonistsSpawned.First();
                actor.DeSpawn();
                GenSpawn.Spawn(actor,stair.GetDestinationLocation(),map);
                stair.OnEntered(actor);
                var main=map.listerThings.AllThings.OfType<GuildChest>().Single(c=>c.slot is ChestSlot.Target or ChestSlot.Explore);
                Visit(actor,main);
                var options=main.GetFloatMenuOptions(actor).Where(o=>o.Label.Contains(ThingDef.Named(main.loot).LabelCap.ToString()) ||
                    main.Other!=null && o.Label.Contains(ThingDef.Named(main.Other).LabelCap.ToString())).ToArray();
                check(options.Length==(target==null?2:1),"Right-click orders "+string.Join(", ",options.Select(o=>o.Label)));
                options[0].action();
                Work(actor,8);
                check(actor.jobs.curDriver is GuildUseDriver && main.Spawned,"Adjacent order reserves chest");
                actor.jobs.StopAll();
                check(main.Spawned && main.loot==g.find.primary,"Cancellation keeps both options");
                if(target==GuildLedger.Part){
                    var blockers=GenRadial.RadialCellsAround(main.Position,3f,false)
                        .Where(c=>c.InBounds(map) && c.Standable(map) && c.GetThingList(map).Count==0)
                        .Select(c=>GenSpawn.Spawn(ThingDef.Named(GuildLedger.Part),c,map)).ToArray();
                    foreach(var stack in blockers)stack.stackCount=stack.def.stackLimit-1;
                    int before=Count(map,GuildLedger.Part);
                    options[0].action();
                    Work(actor,200);
                    check(blockers.Length>0 && main.Spawned && Count(map,GuildLedger.Part)==before,"No partial merge into a nearly full stack");
                    foreach(var block in blockers)block.Destroy();
                }
                options.Last().action();
                Work(actor,40);
                check(actor.jobs.curDriver is GuildUseDriver && actor.CurJob.thingDefToCarry.defName==(main.Other??main.loot),"Saving during chosen order");
                GameDataSaveLoader.SaveGame("ChestOrder");
                Find.WindowStack.Add(new FloatMenu(options.ToList()));
            }else{
                var actor=map.mapPawns.FreeColonistsSpawned.Single();
                var all=map.listerThings.AllThings;
                var main=all.OfType<GuildChest>().SingleOrDefault(c=>c.slot is ChestSlot.Target or ChestSlot.Explore);
                string expected=g.find.alternative??g.find.primary;
                if(main==null){
                    check(Count(map,expected)==g.find.count && !all.OfType<GuildChest>().Any(),"No replacement chest on reload");
                    return;
                }
                check(actor.jobs.curDriver is GuildUseDriver && actor.CurJob.thingDefToCarry?.defName==expected,"Choice persisted in active job");
                if(Flag("rrbreakchest")){
                    main.TakeDamage(new DamageInfo(DamageDefOf.Bullet,9999,10));
                    Work(actor,200);
                    check(main.Destroyed && Count(map,g.find.primary)==g.find.count &&
                        (g.find.alternative==null || Count(map,g.find.alternative)==0),"Destroying chest interrupts choice and releases first prize only");
                    return;
                }
                Work(actor,200);
                check(main.Destroyed && !main.Open(actor) && Count(map,expected)==g.find.count,"One selected prize released");
                var east=all.OfType<GuildChest>().SingleOrDefault(c=>c.slot==ChestSlot.East);
                if(east!=null){
                    Visit(actor,east);
                    var local=GuildLoot.Local(g.find.plan);
                    int a=Count(map,local.a),b=Count(map,local.b);
                    var option=east.GetFloatMenuOptions(actor).Last();
                    var blockers=GenRadial.RadialCellsAround(east.Position,3f,false)
                        .Where(c=>c.InBounds(map) && c.Standable(map) && c.GetThingList(map).Count==0)
                        .Select(c=>GenSpawn.Spawn(ThingDefOf.Silver,c,map)).ToArray();
                    option.action();
                    Work(actor,200);
                    check(east.Spawned && Count(map,local.a)==a && Count(map,local.b)==b,"Blocked supply bundle stays intact");
                    foreach(var block in blockers)block.Destroy();
                    option.action();
                    Work(actor,200);
                    option.action();
                    check(east.Destroyed && Count(map,local.a)==a+local.n && Count(map,local.b)==b+local.m && Count(map,east.loot??g.find.east)==0,
                        "Supply bundle once, stale order rejected");
                }
                var crate=all.OfType<GuildChest>().Single(c=>c.slot==ChestSlot.North);
                crate.TakeDamage(new DamageInfo(DamageDefOf.Bullet,9999,10));
                check(crate.Destroyed && Count(map,g.find.north)==1,"Lethal damage releases a single rune");
                GameDataSaveLoader.SaveGame("ChestPaid");
            }
        }
        if(frame==38)shot("Chest");
        if(frame==47){report("Loot complete");UnityEngine.Application.Quit();}
    }
}
