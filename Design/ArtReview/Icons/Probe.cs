using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;

// Disposable autostart gallery only. Use the installed renderer and live definitions.
public class IconStudy : GameComponent
{
    int frame;
    string folder => GenFilePaths.SaveDataFolderPath;
    readonly string[] samples = "BodyThin BodyFat BodyHulk EarPointed JawHeavy FireResistant Firespew ArchiteMetabolism GrayEyes HeadboneMinihorns SkinColorOverride Darkvision ElongatedFingers Optimist BeardStyleBushyOnly FireWeakness".Split(' ');
    readonly string[] kinds = "Dragonborn Tiefling Elf Dwarf Halfling Gnome Orc Goblin Kobold Aasimar Goliath".Split(' ');
    readonly string[] genes = "Small Stocky Burly Tall Halo Tusks Crest Marks EmberScales fiendBlood celestialBlood aberrationBlood MetabolicAdaptation1 MetabolicAdaptation2 MetabolicAdaptation3 MetabolicAdaptation4".Split(' ');
    public IconStudy(Game game) {}
    readonly string[] extra = "KeenSenses LightFrame Burrower MetabolicAdaptation5 MetabolicAdaptation6 MetabolicAdaptation7 MetabolicAdaptation8 MetabolicAdaptation9 MetabolicAdaptation11 MetabolicAdaptation14".Split(' ');
    public override void GameComponentOnGUI()
    {
        if (frame < 25 || frame > 180) return;
        bool reference = frame < 65;
        Widgets.DrawBoxSolid(new Rect(0,0,UI.screenWidth,UI.screenHeight),new Color(.115f,.135f,.16f));
        Text.Anchor = TextAnchor.MiddleCenter;
        var stock = DefDatabase<XenotypeDef>.AllDefsListForReading.Where(x=>x.iconPath?.StartsWith("UI/Icons/Xenotypes/")==true).ToArray();
        for(int j=0;j<11;j++)
        {
            var x = reference ? stock[j] : DefDatabase<XenotypeDef>.GetNamed("RR_"+kinds[j]);
            int left=12+114*j;
            var icon=ContentFinder<Texture2D>.Get(x.iconPath);
            GUI.DrawTexture(new Rect(left+12,15,88,88),icon);
            GUI.color = XenotypeDef.IconColor;
            GUI.DrawTexture(new Rect(left+43,112,26,26),icon);
            GUI.color = Color.white;
            Widgets.Label(new Rect(left,142,114,50),x.label.Split('(', '（')[0].Trim());
            if((frame==45 || frame==95) && Event.current.type==EventType.Repaint) File.AppendAllText(folder+"/icons.txt",x.defName+" "+icon.width+" "+x.iconPath+"\n");
        }
        var page=frame<126 ? genes : extra;
        for(int j=0;j<page.Length;j++)
        {
            string name=page[j];
            var g=reference ? DefDatabase<GeneDef>.AllDefsListForReading.FirstOrDefault(d=>d.iconPath=="UI/Icons/Genes/Gene_"+samples[j])
                : DefDatabase<GeneDef>.GetNamed((name.EndsWith("Blood")?"RimRealms_":"RR_")+name);
            int left=15+156*(j%8),top=207+290*(j/8);
            var icon=ContentFinder<Texture2D>.Get(reference?"UI/Icons/Genes/Gene_"+samples[j]:g.iconPath);
            GUI.DrawTexture(new Rect(left+15,top,120,120),icon);
            if(g==null) continue;
            GeneUIUtility.DrawGeneDef(g,new Rect(left+35,top+127,80,80),GeneType.Endogene,null,true,false);
            Text.Anchor=TextAnchor.MiddleCenter;
            if((frame==45 || frame==95 || frame==150) && Event.current.type==EventType.Repaint) File.AppendAllText(folder+"/icons.txt",g.defName+" "+icon.width+" "+g.iconPath+"\n");
        }
        Text.Anchor=TextAnchor.UpperLeft;
    }
    public override void GameComponentUpdate()
    {
        if(Find.CurrentMap==null || LongEventHandler.AnyEventNowOrWaiting)return;
        frame++;
        Find.CameraDriver.SetRootPosAndSize(Find.CurrentMap.Center.ToVector3Shifted()+Vector3.left*30,6);
        if(frame==5){Find.ScreenshotModeHandler.Active=true;File.WriteAllText(folder+"/icons.txt",LanguageDatabase.activeLanguage.folderName+"\n");}
        if(frame==55 || frame==113)ScreenCapture.CaptureScreenshot(folder+(frame==55?"/vanilla.png":"/custom.png"));
        if(frame==160)ScreenCapture.CaptureScreenshot(folder+"/extra.png");
        if(frame==185)Application.Quit();
    }
}
