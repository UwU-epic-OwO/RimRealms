using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
namespace RimDND;

// Disposable quicktest capture. Leave the regular renderer and mod hooks active.
public sealed partial class OriginComp
{
    internal void GalleryEffect(string effect){
        ClearForms();
        EndBoonFocus();
        boons=null;
        if(effect is "blur" or "greaterInvis" or "disguiseSelf"){
            CastBoon(effect,Caster,effect=="greaterInvis"?4:2);
        }else if(effect!=null){
            build=AdventurerDraft(PathClass.Wizard,18,false,null,"Conjurer");
            Invalidate();
            if(!ResolveTransformation("shapechange",Caster,effect))throw new Exception(effect);
        }
        RefreshFormVisual();
    }
}
internal sealed class AppearanceGallery
{
    int row,step,changed;
    Pawn[] cast;
    IntVec3 center;
    ThingWithComps[] guns;
    static readonly string[][] rows={
        new string[3],
        new[]{"AA_Behemoth","DND_FaerieDragon","DND_DisplacerBeast"},
        new[]{"Bear_Grizzly","AA_UnblinkingEye","DND_Owlbear"},
        new[]{"blur","greaterInvis","disguiseSelf"},
        new string[3]
    };
    internal bool Update(int frame,Action<string> report){
        if(step==0 && Find.TickManager.Paused)Find.TickManager.CurTimeSpeed=TimeSpeed.Fast;
        if(frame<50)return false;
        if(frame==50){
            Find.ScreenshotModeHandler.Active=true;
            Find.Selector.ClearSelection();
            var map=Find.CurrentMap;
            map.weatherManager.TransitionTo(WeatherDefOf.Clear);
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame+(int)((1.42f-GenLocalDate.DayPercent(map))*60000)%60000);
            cast=map.mapPawns.FreeColonistsSpawned.OrderBy(p=>p.thingIDNumber).Take(3).ToArray();
            center=GenRadial.RadialCellsAround(cast[0].Position,40,true).First(c=>
                c.DistanceTo(cast[0].Position)>19 && CellRect.CenteredOn(c,10,6).All(q=>q.InBounds(map)) && CellRect.CenteredOn(c,7,4).All(x=>x.InBounds(map) && x.Standable(map) && !x.Fogged(map) &&
                x.GetEdifice(map)==null && !x.Roofed(map) && x.GetFirstPawn(map)==null));
            foreach(var x in CellRect.CenteredOn(center,10,6)){
                foreach(var t in x.GetThingList(map).ToList())if(t is not Pawn && t.def.destroyable)t.Destroy();
                map.terrainGrid.SetTerrain(x,TerrainDef.Named("WoodPlankFloor"));
            }
            guns=new ThingWithComps[3];
            for(int i=0;i<3;i++){
                var p=cast[i];
                p.Position=center+IntVec3.East*(i-1)*4;
                p.Notify_Teleported();p.jobs.StopAll();
                p.drafter.Drafted=true;p.drafter.FireAtWill=false;
                p.apparel.DestroyAll();p.equipment.DestroyAllEquipment();
                var hair=DefDatabase<HairDef>.GetNamedSilentFail(i==0?"PLPenelo":"PLPavlov");
                if(hair!=null && i!=1)p.story.hairDef=hair;
                var coat=(Apparel)ThingMaker.MakeThing(ThingDef.Named(i==0?"Apparel_Duster":"Apparel_Jacket"),ThingDefOf.Cloth);
                coat.SetColor(new[]{new Color(.22f,.48f,.75f),new Color(.8f,.23f,.17f),new Color(.28f,.58f,.36f)}[i]);
                p.apparel.Wear(coat);
                guns[i]=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle"));
                p.equipment.AddEquipment(guns[i]);
                p.Drawer.renderer.SetAllGraphicsDirty();
            }
        }
        Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(),8f);
        if(step==0)changed=GenTicks.TicksGame;
        if(step==1 && GenTicks.TicksGame-changed<85)return false;
        // Hold simulation still once the transformation burst has faded.
        // Otherwise drafted stance updates can turn the pawn before capture.
        if(step==1)Find.TickManager.Pause();
        if(row>=rows.Length)return true;
        for(int i=0;i<3;i++){
            var p=cast[i];
            if(step==0)p.GetComp<OriginComp>().GalleryEffect(rows[row][i]);
            p.Rotation=step<16?Rot4.South:step<32?Rot4.East:Rot4.North;
            if(step==12 && row==4 && p.equipment.Primary!=guns[i])throw new Exception("Weapon not restored");
        }
        if(step%16==12){
            string name=new[]{"before","monsters","animals","illusions","after"}[row]+"-"+cast[0].Rotation.AsInt;
            if(row==3 && (!cast[0].GetComp<OriginComp>().Blurred || !cast[1].GetComp<OriginComp>().Veiled ||
                !cast[2].GetComp<OriginComp>().ReplacesPawnArt))throw new Exception("Illusion expired before capture");
            ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,name+".png"));
            report(name);
        }
        if(++step==48){step=0;row++;}
        return false;
    }
}
