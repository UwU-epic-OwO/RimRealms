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
    static void StylePortrait(Pawn p,int i){
        var (hair,locks,outfit,dye)=i switch{
            17=>("Wavy",0x523137,"Jacket",0x476694),
            0=>("Flowy",0xe5c582,"Cape",0x227663),
            3=>("BraidedKnot",0xaa522d,"Jacket",0x78432d),
            2=>("Curly",0x693828,"CollarShirt",0xd3803b),
            1=>("Pigtails",0xb74e38,"Jacket",0x437386),
            7=>("ShaveTopBraid",0x2b2629,"TribalA",0x95423b),
            5=>("BriefPonytail",0x422b3d,"Cape",0x86522d),
            6=>("Bald",0x733820,"CollarShirt",0x217886),
            11=>("Bald",0x232c40,"Cape",0x983f32),
            14=>("Long",0x332126,"Corset",0x583577),
            13=>("FancyBun",0xffefcf,"RobeRoyal",0xe6c27e),
            _=>("Bald",0x2e3035,"TribalA",0x365275)
        };
        Color Tint(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        p.story.bodyType=i switch{7 or 9=>BodyTypeDefOf.Hulk,3=>BodyTypeDefOf.Fat,11=>BodyTypeDefOf.Male,_=>BodyTypeDefOf.Female};
        p.story.hairDef=DefDatabase<HairDef>.GetNamed(hair);
        p.story.HairColor=Tint(locks);
        if(outfit is "Jacket" or "RobeRoyal" or "Cape"){
            var shirt=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_CollarShirt"),ThingDefOf.Cloth);
            shirt.SetColor(Tint(i switch{3=>0x423037,13=>0xfdf5de,0=>0xb5daab,11=>0x34395a,_=>0xe9c78c}));
            p.apparel.Wear(shirt);
        }
        var garb=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_"+outfit),ThingDefOf.Cloth);
        garb.SetColor(Tint(dye));
        p.apparel.Wear(garb);
    }
    void PortraitCheck(){
        bool folio=GenCommandLine.CommandLineArgPassed("rrfolio");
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
                    forceGenerateNewPawn:true,fixedGender:(folio?i is 3 or 7 or 9 or 11:i%2==1)?Gender.Male:Gender.Female,fixedBiologicalAge:i>=18?8:27,forcedXenotype:x));
                GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(center,map,10),map);
                p.apparel.DestroyAll();
                if(folio && GalleryOrder.Contains(i))StylePortrait(p,i);
                else if(i<18)p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_CollarShirt"),ThingDefOf.Cloth));
                p.style.beardDef=i==3 || i==11?DefDatabase<BeardDef>.GetNamed("Bushy"):BeardDefOf.NoBeard;
                if(folio && i==0)Check(p.GetComp<OriginComp>().ChoosePath(race,"High"),"High elf");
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
        if(frame==62 && !folio){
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
        if(frame==32 || !folio && (frame==60 || frame==80 || frame==96))ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Faces"+frame+".png"));
    }
    public override void GameComponentOnGUI(){
        if(portraits==null || frame<10 || portraits.Last()==null)return;
        Widgets.DrawBoxSolid(new Rect(0,0,UI.screenWidth,UI.screenHeight),new Color(.22f,.26f,.30f));
        if(GenCommandLine.CommandLineArgPassed("rrfolio")){
            var rotation=frame<22?Rot4.West:frame<42?Rot4.South:frame<49?Rot4.East:frame<57?Rot4.North:Rot4.West;
            for(int slot=0;slot<GalleryOrder.Length;slot++){
                var texture=PortraitsCache.Get(portraits[GalleryOrder[slot]],new Vector2(300,300),rotation,
                    new Vector3(0,0,.24f),1.45f,true,false,true,true);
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
