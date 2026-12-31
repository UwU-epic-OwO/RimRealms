using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class FrontierChecks
{
    void PackSupplies(Pawn p){
        foreach(var name in new[]{"RR_PotionHealing","RR_Goodberry"}){
            var item=ThingMaker.MakeThing(ThingDef.Named(name));
            item.stackCount=Math.Min(2,item.def.stackLimit);
            Check(p.inventory.innerContainer.TryAdd(item),"Packed "+name);
        }
    }

    void PlayRaid(){
        var map=Find.CurrentMap;
        var rules=RimDndMod.Settings;
        AdventureRules.Preset(rules,1);
        rules.onlyRimRealmsRaids=false;
        rules.raidShare=100;
        rules.adventurerAncestries=true;
        Current.Game.GetComponent<SetupControls>().nativeLineages=true;
        var home=map.mapPawns.FreeColonistsSpawned.First().Position;
        bool siege=GenCommandLine.CommandLineArgPassed("rrsiege");
        bool free=GenCommandLine.CommandLineArgPassed("rrfree");
        if(free)rules.RaidSize=100;
        Rand.PushState(siege?873:894);
        try{
            Pawn lead=null;
            foreach(var role in new[]{PathClass.Fighter,PathClass.Cleric,PathClass.Ranger,PathClass.Wizard}){
                var cell=CellFinder.RandomClosewalkCellNear(home,map,5);
                var p=GuildCompany.Spawn(map,cell,GuildCompany.Register(),role,14,false,supplier:TechLevel.Industrial);
                p.SetFaction(Faction.OfPlayer);
                p.drafter.Drafted=true;
                PackSupplies(p);
                lead??=p;
            }
            var faction=Faction.OfPirates;
            var incident=new IncidentParms{
                target=map,faction=faction,points=siege?2400:1450,forced=true,
                raidStrategy=siege?DefDatabase<RaidStrategyDef>.GetNamed("Siege"):RaidStrategyDefOf.ImmediateAttack,
                raidArrivalMode=siege?PawnsArrivalModeDefOf.EdgeWalkIn:DefDatabase<PawnsArrivalModeDef>.GetNamed("CenterDrop")
            };
            var existing=map.mapPawns.SpawnedPawnsInFaction(faction).ToHashSet();
            Check(IncidentDefOf.RaidEnemy.Worker.TryExecute(incident),"Raid dispatched");
            Check(incident.raidStrategy.defName==(siege?"Siege":"ImmediateAttack") &&
                incident.raidArrivalMode.defName==(siege?"EdgeWalkIn":"CenterDrop"),"Arrival and strategy retained");
            CameraJumper.TryJumpAndSelect(lead);
            GameDataSaveLoader.SaveGame(siege?(free?"01-Siege":"05-Siege-Control"):"02-Drop");
            Pawn[] Arrivals()=>map.mapPawns.SpawnedPawnsInFaction(faction).Where(p=>!existing.Contains(p)).ToArray();
            // Center drops can remain sealed for 520 ticks after impact.
            for(int t=0;t<(siege?180:780);t++)Find.TickManager.DoSingleTick();
            var group=Arrivals();
            var classes=group.Select(p=>p.GetComp<OriginComp>()).Where(c=>c?.HostileAdventurer==true).ToArray();
            LogLine($"Raid {incident.raidStrategy} {incident.raidArrivalMode} arrivals={group.Length} ranks="+
                string.Join(",",classes.Select(c=>c.Build.Level))+" lords="+string.Join(",",group.Select(p=>p.GetLord()?.LordJob?.GetType().Name).Distinct()));
            Check(group.Length>0 && (siege && !free || classes.Length>0) &&
                classes.All(c=>c.Build.Level>=1 && c.Build.Level<=14),"Arrivals inside ceiling");
            if(siege)Check(classes.All(c=>c.raidSiege) && group.Any(p=>p.GetLord()?.LordJob is LordJob_Siege),"Siege lord and tactics");
        }finally{Rand.PopState();}
    }

    Page_CreateWorldParams picker;
    GameInitData beforePicker;
    void FactionPicker(int tick){
        if(tick==3){
            beforePicker=Current.Game.InitData;
            Current.Game.InitData=new GameInitData();
            Find.WindowStack.Add(picker=new Page_CreateWorldParams());
        }
        if(tick==11)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Picker.png"));
        if(tick==17){
            var list=(System.Collections.Generic.List<FactionDef>)HarmonyLib.AccessTools.Field(
                typeof(Page_CreateWorldParams),"factions").GetValue(picker);
            Check(list.Count(d=>d.GetModExtension<FolkCommunity>()!=null)==4,"Four starting organizations");
            picker.Close();
            Current.Game.InitData=beforePicker;
        }
    }
}
