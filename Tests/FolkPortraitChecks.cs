using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class FrontierChecks
{
    Pawn[] portraits;
    static readonly int[] GalleryOrder={17,0,3,2,1,7,5,6,11,14,13,9};
    void PortraitCheck(){
        if(GenCommandLine.CommandLineArgPassed("rrfolio") && frame>3){
            Find.Selector.ClearSelection();
            Find.CameraDriver.SetRootPosAndSize(new Vector3(15,0,15),7f);
            if(frame==18 || frame==45 || frame==53)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Faces"+frame+".png"));
        }
        if(frame==2){
            if(!ModsConfig.BiotechActive){
                Check(DefDatabase<HeadTypeDef>.GetNamedSilentFail("RR_HeadDragonborn")==null,"No Biotech heads");
                return;
            }
            Current.Game.GetComponent<SetupControls>().nativeLineages=true;
            Check(FolkAnimation.Active==GenCommandLine.CommandLineArgPassed("rranimated"),"Animation adapter "+FolkAnimation.Active);
            var map=Find.CurrentMap;
            var center=map.mapPawns.FreeColonistsSpawned.First().Position;
            var races=new[]{"Elf","Gnome","Halfling","Dwarf","Dwarf","Goblin","Kobold","Orc","Orc","Goliath",
                "Goliath","Dragonborn","Dragonborn","Aasimar","Tiefling","Tiefling","Tiefling","Baseliner","Dwarf","Dragonborn"};
            portraits=new Pawn[races.Length];
            for(int i=0;i<portraits.Length;i++){
                var race=races[i];
                var x=DefDatabase<XenotypeDef>.GetNamed(race=="Baseliner"?race:"RR_"+race);
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    forceGenerateNewPawn:true,fixedGender:i%2==1?Gender.Male:Gender.Female,fixedBiologicalAge:i>=18?8:27,forcedXenotype:x));
                GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(center,map,10),map);
                p.apparel.DestroyAll();
                if(i<18)p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_CollarShirt"),ThingDefOf.Cloth));
                p.style.beardDef=i==3 || i==11?DefDatabase<BeardDef>.GetNamed("Bushy"):BeardDefOf.NoBeard;
                if(i==11 || i==12 || i>=14 && i<=16){
                    var path=i switch{11=>"Blue",12=>"Gold",14=>"Infernal",15=>"Abyssal",_=>"Chthonic"};
                    Check(p.GetComp<OriginComp>().ChoosePath(race,path),path);
                }
                var head=FolkAppearance.Head(p);
                Check((i>=1 && i<=12)==(head!=null),race+" head "+head);
                p.Drawer.renderer.SetAllGraphicsDirty();
                portraits[i]=p;
            }
        }
        if(frame==62){
            if(!FolkAnimation.Active){
                CameraJumper.TryJumpAndSelect(portraits[11]);
                GameDataSaveLoader.SaveGame("06-Portraits");
                Find.Selector.ClearSelection();
            }
            foreach(int i in new[]{3,5,6,7,9,11,12}){
                var p=portraits[i];
                p.health.AddHediff(HediffDef.Named("BionicEye"),p.RaceProps.body.AllParts.First(x=>x.def.defName=="Eye"));
                p.apparel.Wear((Apparel)(i==12?ThingMaker.MakeThing(ThingDef.Named("Apparel_PowerArmorHelmet")):
                    ThingMaker.MakeThing(ThingDef.Named("Apparel_SimpleHelmet"),ThingDefOf.Steel)));
                p.Drawer.renderer.SetAllGraphicsDirty();
            }
        }
        if(frame==32 || frame==60 || frame==80 || frame==96)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Faces"+frame+".png"));
    }
    public override void GameComponentOnGUI(){
        if(portraits==null || frame<10 || portraits.Last()==null)return;
        Widgets.DrawBoxSolid(new Rect(0,0,UI.screenWidth,UI.screenHeight),new Color(.22f,.26f,.30f));
        if(GenCommandLine.CommandLineArgPassed("rrfolio")){
            var rotation=frame<22?Rot4.West:frame<42?Rot4.South:frame<49?Rot4.East:frame<57?Rot4.North:frame<62?Rot4.West:frame<86?Rot4.South:Rot4.East;
            for(int slot=0;slot<GalleryOrder.Length;slot++){
                var texture=PortraitsCache.Get(portraits[GalleryOrder[slot]],new Vector2(300,300),rotation,
                    new Vector3(0,0,.24f),1.45f,true,frame>=62,true,true);
                GUI.DrawTexture(new Rect(12+slot%6*212,115+slot/6*262,210,210),texture);
            }
            return;
        }
        for(int i=0;i<portraits.Length;i++){
            var portrait=PortraitsCache.Get(portraits[i],new Vector2(240,190),frame<42 || frame>=62 && frame<86?Rot4.South:Rot4.East,
                new Vector3(0,0,.34f),1.65f,true,frame>=62,true,true);
            GUI.DrawTexture(new Rect(i%5*225,85+i/5*150,200,158),portrait);
        }
    }
}
