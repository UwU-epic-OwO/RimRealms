using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using UnityEngine;

namespace RimDND;

public sealed partial class GameProbe
{
    Pawn artist;
    void SpellArtChecks(Action<bool,string> check,Action<string> report,Action<string> shot){
        var map=Find.CurrentMap;
        if(frames==1)Find.TickManager.Pause();
        if(GenCommandLine.CommandLineArgPassed("rimdndreload")){
            if(frames==12){
                var packed=map.listerThings.AllThings.OfType<MinifiedThing>().Single(t=>t.InnerThing is CloneVessel);
                var shell=(CloneVessel)packed.InnerThing;
                var subject=shell.subject;
                check(subject?.GetComp<OriginComp>()?.LinkedTo(shell)==true,"Packed vessel survives save and reload");
                packed.InnerThing=null;
                packed.Destroy();
                GenSpawn.Spawn(shell,CloneVessel.Site(subject),map,Rot4.North);
                subject.GetComp<OriginComp>().ArtReturn(check);
                report("Art checks complete");
                Application.Quit();
            }
            return;
        }
        if(frames==12){
            var site=GenRadial.RadialCellsAround(map.Center,38,true).First(c=>
                GenAdj.OccupiedRect(c,Rot4.North,new IntVec2(12,8)).All(x=>
                    x.Standable(map) && !x.Fogged(map) && x.GetEdifice(map)==null && x.GetFirstPawn(map)==null));
            foreach(var cell in GenAdj.OccupiedRect(site,Rot4.North,new IntVec2(12,8)))
            {
                cell.GetPlant(map)?.Destroy();
                map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
            }
            artist=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,map.Tile);
            GenSpawn.Spawn(artist,site,map);
            artist.health.Reset();
            artist.Rotation=Rot4.South;
            artist.GetComp<OriginComp>().ArtSetup(check);
            Find.CameraDriver.SetRootPosAndSize(artist.DrawPos,5f);
        }
        if(frames<12)return;
        var comp=artist.GetComp<OriginComp>();
        if(frames==30)shot("likeness");
        if(frames==36)comp.ArtBoon("invisibility",check);
        if(frames==46)shot("veil");
        if(frames==49)comp.ArtBoon("blur",check);
        if(frames==59)shot("blur");
        if(frames==65){
            comp.ArtBoon(null,check);
            map.GetComponent<StillTime>().Start(artist);
        }
        if(frames==78)shot("clock");
        if(frames==84){
            map.GetComponent<StillTime>().Interrupt(artist);
            map.GetComponent<SpellBursts>().Pulse(BattleCue.Forge,artist.DrawPos);
            map.GetComponent<SpellBursts>().Pulse(BattleCue.Creation,artist.DrawPos+Vector3.right*3);
            for(int j=0;j<24;j++)Find.TickManager.DoSingleTick();
        }
        if(frames==92)shot("weave");
        if(frames==95){
            for(int j=0;j<86;j++)Find.TickManager.DoSingleTick();
            comp.ArtMeteor();
            Find.CameraDriver.SetRootPosAndSize(artist.DrawPos+Vector3.forward*2,8f);
        }
        if(frames==106)shot("meteors");
        if(frames==110){
            comp.ArtPack(check);
            GameDataSaveLoader.SaveGame("SpellArtCheck");
        }
        if(frames==120){
            report("Ready to reload");
            Application.Quit();
        }
    }
}
public sealed partial class OriginComp
{
    internal void ArtSetup(Action<bool,string> check){
        var map=Caster.Map;
        check(CloneVessel.Site(Caster).IsValid,"Vessel site on "+Caster.Position.GetTerrain(Caster.Map));
        check(SoulTarget("clone",Caster),$"Clone eligibility free={Caster.IsFreeNonSlaveColonist} awake={Caster.Awake()} friendly={Friendly(Caster)} eligible={CorpseEligible("clone",Caster)}");
        CastSoul("clone",Caster,8);
        check(vessel?.Spawned==true && vessel.subject==Caster && !SoulTarget("clone",Caster),"Installed clone and duplicate exclusion");
        var echo=SummonedPawn.BindSpirit(Caster,"simulacrum",Caster.Position+IntVec3.East*3);
        echo.Rotation=Rot4.South;
        check(echo.Likeness==Caster,"Simulacrum linked");
        foreach(var cue in Enum.GetValues<BattleCue>())
            check(DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(cue).sound)!=null,"Sound "+cue);
        images=3;imagesEnd=PowerTick+360;
        for(int i=0;i<5;i++){
            var panel=GenSpawn.Spawn(ThingDef.Named("RimRealms_Structure_prismWall"),
                Caster.Position+IntVec3.North*3+IntVec3.East*(i-2),map);
            panel.HitPoints=300-i*60;
        }
    }
    internal void ArtBoon(string id,Action<bool,string> check){
        imagesEnd=0;
        boonFocus=id;boonDeadline=PowerTick+360;
        boons=id==null?null:new(){new Benefit{id=id,author=Caster,end=boonDeadline,attack=PowerTick}};
        check(id==null || (id=="blur"?Blurred:Veiled),"Appearance "+(id??"restored"));
    }
    internal void ArtMeteor(){
        Ledger.cast="meteorSwarm";
        Ledger.target=Caster;
        Ledger.release=PowerTick+16;
    }
    internal void ArtPack(Action<bool,string> check){
        CancelCast();
        check(vessel.def.Minifiable && vessel.def.installBlueprintDef!=null,"Native reinstall blueprint");
        var packed=vessel.MakeMinified();
        GenSpawn.Spawn(packed,Caster.Position+IntVec3.West*4,Caster.Map);
        check(cloneBound && !vessel.Spawned,"Packed vessel stays dormant");
    }
    internal void ArtReturn(Action<bool,string> check){
        var map=Caster.Map;
        var queue=map.GetComponent<CloneReturns>();
        var shell=vessel;
        check(shell.Spawned && shell.Map==map,"Reinstalled on destination map");
        ProbeSouls(check);
        var cells=new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(map.Tile,cells);
        var tile=cells.First(t=>Find.WorldPathGrid.Passable(t) && !Find.WorldObjects.AnyWorldObjectAt(t));
        var away=GetOrGenerateMapUtility.GetOrGenerateMap(tile,new IntVec3(100,1,100),WorldObjectDefOf.Ambush);
        Caster.DeSpawn();
        GenSpawn.Spawn(Caster,GenRadial.RadialCellsAround(away.Center,25,true).First(c=>c.Standable(away)),away);
        Caster.Kill(null);
        queue.ResolveDue(GenTicks.TicksGame+61);
        check(Caster.Spawned && Caster.Map==map && !Caster.Dead && shell.Destroyed,"Death on other map returns to installed vessel");
        check(CloneVessel.Site(Caster).IsValid,"Vessel site on "+Caster.Position.GetTerrain(Caster.Map));
        check(SoulTarget("clone",Caster),$"Clone eligibility free={Caster.IsFreeNonSlaveColonist} awake={Caster.Awake()} friendly={Friendly(Caster)} eligible={CorpseEligible("clone",Caster)}");
        CastSoul("clone",Caster,8);
        check(vessel?.Spawned==true,"Recast on revived subject");
        Caster.DeSpawn();
        var party=CaravanMaker.MakeCaravan(new[]{Caster},Faction.OfPlayer,tile,true);
        Caster.Kill(null);
        queue.ResolveDue(GenTicks.TicksGame+61);
        check(Caster.Spawned && Caster.Map==map && !Caster.Dead && (party.Destroyed || !party.PawnsListForReading.Contains(Caster)) &&
            !Caster.IsWorldPawn(),"Solo caravan death returns to installed vessel");
        CastSoul("clone",Caster,8);
        check(vessel?.Spawned==true,"New vessel after caravan recall");
        vessel.Destroy();
        check(!HasClone && SoulTarget("clone",Caster),"Destroyed vessel frees the bond");
        CastSoul("clone",Caster,8);
        var packed=vessel.MakeMinified();
        GenSpawn.Spawn(packed,Caster.Position+IntVec3.East*4,map);
        Caster.Kill(null);
        queue.ResolveDue(GenTicks.TicksGame+61);
        check(Caster.Dead && !packed.Destroyed,"Actual death while packed does not recall");
    }
}
