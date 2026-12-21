using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    void TravelPersistence(bool reload,Action<bool,string> check,Action<string> log){
        if(frames==1)Find.TickManager.Pause();
        if(frames==12){
            OriginComp.CheckTravelSave(reload,GenCommandLine.CommandLineArgPassed("rrcamp"),check);
        }
        if(frames==28){
            log("Travel persistence complete");
            UnityEngine.Application.Quit();
        }
    }
}

public sealed partial class OriginComp
{
    // Witnesses live outside the save so a replacement pawn or fresh slot timer cannot pass.
    internal static void CheckTravelSave(bool reload,bool camp,Action<bool,string> check){
        var path=Path.Combine(GenFilePaths.SaveDataFolderPath,"travelWitness.txt");
        if(!reload){
            var home=Find.CurrentMap;
            var caster=home.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
            var owner=caster.GetComp<OriginComp>();
            caster.jobs.StopAll();
            caster.stances.SetStance(new Stance_Mobile());
            owner.BondClass(PathClass.Wizard,7);
            owner.build.XP=0;
            owner.ToggleBond("fey");
            check(owner.BeginSpell("fey",3,caster) && owner.ReleaseSpell() && owner.fey.Sustained &&
                owner.HeldSlots(3)==1,"Summon a sustained fey before departure");
            var companion=owner.fey;
            var cargo=ThingMaker.MakeThing(ThingDefOf.Steel);
            cargo.stackCount=7;
            check(caster.inventory.innerContainer.TryAdd(cargo,false),"Load a distinct stack for the journey");
            var cells=new List<PlanetTile>();
            Find.WorldGrid.GetTileNeighbors(home.Tile,cells);
            var tile=cells.First(t=>Find.WorldPathGrid.Passable(t) && !Find.WorldObjects.AnyWorldObjectAt(t));
            var party=CaravanExitMapUtility.ExitMapAndCreateCaravan(new Pawn[]{caster,companion},
                Faction.OfPlayer,home.Tile,tile,tile,false);
            TravelArrival.Move(party,tile);
            check(party.Spawned && !caster.Spawned && !companion.Spawned && party.ContainsPawn(caster) &&
                party.ContainsPawn(companion) && owner.OwnsFey(companion),"Caravan carries wizard and summon together");
            File.WriteAllLines(path,new[]{home.uniqueID.ToString(),caster.ThingID,companion.ThingID,
                cargo.ThingID,party.ID.ToString(),tile.ToString()});
            GameDataSaveLoader.SaveGame("TravelCheck");
            return;
        }

        var ids=File.ReadAllLines(path);
        var colony=Find.Maps.Single(m=>m.uniqueID==int.Parse(ids[0]));
        var people=Find.Maps.SelectMany(m=>m.mapPawns.AllPawnsSpawned)
            .Concat(Find.WorldObjects.Caravans.SelectMany(c=>c.PawnsListForReading)).ToArray();
        var mage=people.Single(p=>p.ThingID==ids[1]);
        var f=(SummonedPawn)people.Single(p=>p.ThingID==ids[2]);
        var wizard=mage.GetComp<OriginComp>();
        void Verify(){
            check(wizard.Sustain("fey") && wizard.OwnsFey(f) && f.Sustained && wizard.HeldSlots(3)==1 &&
                wizard.SlotsLeft(3)==wizard.Capacity(3)-1 && wizard.spells.Used(3)==0,
                "Original fey holds one rank 3 slot with no recovery timer");
            check(new Pawn[]{mage,f}.SelectMany(p=>p.inventory.innerContainer).Single(t=>t.ThingID==ids[3]).stackCount==7,
                "Original cargo remains intact");
        }
        Verify();
        if(!camp){
            var caravan=mage.GetCaravan();
            check(caravan!=null && f.GetCaravan()==caravan && caravan.ID.ToString()==ids[4] &&
                caravan.Tile.ToString()==ids[5],"Reload restores caravan identity and tile");
            var site=GetOrGenerateMapUtility.GetOrGenerateMap(caravan.Tile,new IntVec3(100,1,100),WorldObjectDefOf.Ambush);
            CaravanEnterMapUtility.Enter(caravan,site,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
            check(site!=colony && mage.Map==site && f.Map==site && !caravan.Spawned,"Party enters separate camp");
            Verify();
            File.AppendAllText(path,site.uniqueID.ToString()+Environment.NewLine);
            GameDataSaveLoader.SaveGame("TravelCamp");
            return;
        }

        var from=Find.Maps.Single(m=>m.uniqueID==int.Parse(ids[6]));
        check(from!=colony && mage.Map==from && f.Map==from && mage.GetCaravan()==null &&
            f.GetCaravan()==null,"Multi-map reload restores the party only at camp");
        var incoming=CaravanExitMapUtility.ExitMapAndCreateCaravan(new Pawn[]{mage,f},
            Faction.OfPlayer,from.Tile,colony.Tile,colony.Tile,false);
        TravelArrival.Move(incoming,colony.Tile);
        check(mage.Map==colony && f.Map==colony && !incoming.Spawned && wizard.OwnsFey(f),
            "Both travelers return to the original home map");
        check(colony.listerThings.AllThings.Concat(new Pawn[]{mage,f}.SelectMany(p=>p.inventory.innerContainer))
            .Single(t=>t.ThingID==ids[3]).stackCount==7,"Cargo reaches home once");
        f.Dissolve();
        check(f.Destroyed && !wizard.HasFey && wizard.HeldSlots(3)==0 &&
            wizard.spells.returns[3].Single()==PowerTick+SlotDay,
            "Dismissing the returned fey starts exactly one full day of recovery");
    }
}
