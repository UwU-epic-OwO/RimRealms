using System;
using System.IO;
using System.Linq;
using Verse;
using RimWorld;
using UnityEngine;
using HarmonyLib;

[StaticConstructorOnStartup]
public static class DragonHelmetFit
{
    static DragonHelmetFit()
    {
        new Harmony("local.dragon.helmet").Patch(AccessTools.Method(typeof(PawnRenderNodeWorker), "OffsetFor"), postfix: new HarmonyMethod(typeof(DragonHelmetFit), "RaiseBrim"));
    }

    static void RaiseBrim(PawnRenderNode __0, PawnDrawParms __1, ref Vector3 __result)
    {
        if (__0.apparel?.def.defName == "Apparel_SimpleHelmet" && __1.pawn.story?.headType?.defName == "RR_PilotDragon")
            __result.z += .13f;
    }
}

public sealed class DragonVisor : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => PawnRenderNodeWorker_Apparel_Head.HeadgearVisible(parms) && parms.pawn.apparel.WornApparel.Any(a => a.def.defName == "Apparel_PowerArmorHelmet");
}

public sealed class DragonRidges : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => parms.pawn.story?.headType?.defName != "RR_PilotDragon";
}

public sealed class DragonStudy : GameComponent
{
    public DragonStudy(Game g)
    {
    }

    int f;
    Pawn p, h;
    string path => GenFilePaths.SaveDataFolderPath;

    void Note(string s) => File.AppendAllText(path + "/study.txt", s + "\n");
    Rot4[] dirs =
    {
        Rot4.South,
        Rot4.East,
        Rot4.North,
        Rot4.West
    };
    public override void GameComponentOnGUI()
    {
        if (p == null || f < 50 || f >= 300)
            return;
        Widgets.DrawBoxSolid(new Rect(0, 80, 1020, 506), new Color(0.22f, 0.26f, 0.30f));
        for (int y = 0; y < 2; y++)
            for (int i = 0; i < 4; i++)
            {
                var who = y == 0 ? p : h;
                if (y == 0 && f >= 95 && f < 238)
                {
                    if (f < 110)
                        Pose("normal", "normal", "normal", 0);
                    else if (f < 140)
                        Pose("normal", "close", "normal", 0);
                    else if (f < 165)
                        Pose("normal", "normal", "smile", 0);
                    else if (f < 215)
                        Pose("angled", "normal", "open", 0.008f);
                    else
                        Pose("flat", "normal", "normal", -0.008f);
                }

                GUI.DrawTexture(new Rect(255 * i, 80 + 253 * y, 255, 253), PortraitsCache.Get(who, new Vector2(255, 253), dirs[i], new Vector3(0, 0, 0.32f), 1.88f, true, false, true, true));
            }
    }

    void Refresh()
    {
        p.Drawer.renderer.SetAllGraphicsDirty();
        PortraitsCache.SetDirty(p);
    }

    void Pose(string brow, string lid, string mouth, float gaze)
    {
        var c = p.AllComps.FirstOrDefault(o => o.GetType().Name == "FacialAnimationControllerComp");
        if (c == null)
            return;
        var asm = c.GetType().Assembly;
        var t = asm.GetType("FacialAnimation.FaceAnimationDef+AnimationFrame");
        var frame = Activator.CreateInstance(t);
        var mapper = AccessTools.Field(c.GetType(), "mapper").GetValue(c) ?? Activator.CreateInstance(asm.GetType("FacialAnimation.AnimationFrameMapper"), p);
        foreach (var field in t.GetFields(AccessTools.all).Where(o => o.Name.EndsWith("ShapeDef")))
        {
            var def = field.Name == "browShapeDef" ? brow : field.Name == "lidShapeDef" ? lid : field.Name == "mouthShapeDef" ? mouth : "normal";
            var val = GenDefDatabase.GetDefSilentFail(field.FieldType, def);
            if (val == null)
                val = GenDefDatabase.GetDefSilentFail(field.FieldType, "normal");
            if (val != null)
                field.SetValue(frame, val);
        }

        foreach (var field in t.GetFields(AccessTools.all).Where(o => o.FieldType == typeof(Vector3)))
            field.SetValue(frame, Vector3.zero);
        AccessTools.Field(t, "eyeballOffset").SetValue(frame, new Vector3(gaze, 0, 0));
        AccessTools.Method(mapper.GetType(), "ApplyFrame").Invoke(mapper, new object[] { frame, true });
    }

    public override void GameComponentUpdate()
    {
        if (Find.CurrentMap == null || LongEventHandler.AnyEventNowOrWaiting || f > 850)
            return;
        try
        {
            var map = Find.CurrentMap;
            ++f;
            if (f == 5)
            {
                Find.Selector.ClearSelection();
                map.weatherManager.TransitionTo(WeatherDefOf.Clear);
                Find.TickManager.Pause();
            }

            if (f == 34)
            {
                p = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(k => k.Name.ToStringShort == "Flint");
                if (p == null)
                {
                    p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer, fixedGender: Gender.Male, fixedBiologicalAge: 28, forcedXenotype: DefDatabase<XenotypeDef>.GetNamed("RR_Dragonborn")));
                    p.Name = new NameTriple("Ira", "Flint", "Vos");
                    GenSpawn.Spawn(p, map.Center.RandomAdjacentCell8Way(), map, Rot4.South);
                    p.story.hairDef = HairDefOf.Bald;
                    p.style.beardDef = BeardDefOf.NoBeard;
                    p.apparel.DestroyAll();
                    p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_CollarShirt"), ThingDefOf.Cloth));
                    p.Drawer.renderer.SetAllGraphicsDirty();
                    GameDataSaveLoader.SaveGame("flint");
                }

                p.story.headType = DefDatabase<HeadTypeDef>.GetNamed("RR_PilotDragon");
                p.Drawer.renderer.SetAllGraphicsDirty();
                h = map.mapPawns.FreeColonistsSpawned.First(x => x != p);
                Note($"{p.ThingID} {p.story.headType} {p.genes.Xenotype} {p.story.SkinColor} {string.Join(",", p.genes.GenesListForReading.Select(x => x.def.defName))}");
            }

            if (f >= 34)
                Find.CameraDriver.SetRootPosAndSize(p.DrawPos, 6);
            if (f == 80)
            {
                foreach (var c in p.AllComps.Where(c => c.GetType().Namespace == "FacialAnimation"))
                {
                    var t = c.GetType();
                    Note(t.Name + " " + AccessTools.Property(t, "FaceType")?.GetValue(c) + " " + AccessTools.Field(t, "Shape")?.GetValue(c));
                }
            }

            if (f == 91 || f == 151 || f == 209)
                ScreenCapture.CaptureScreenshot(path + "/frame" + f + ".png");
            if (f == 94)
            {
                p.story.skinColorOverride = new Color(.80f, .78f, .82f);
                Refresh();
            }

            if (f == 105 || f == 190 || f == 132)
                ScreenCapture.CaptureScreenshot(path + "/frame" + f + ".png");
            if (f == 140)
                Pose("normal", "normal", "smile", 0);
            if (f == 110 || f == 140 || f == 165 || f == 215)
                PortraitsCache.SetDirty(p);
            if (f == 234 || f == 256 || f == 280 || f == 297)
                ScreenCapture.CaptureScreenshot(path + "/frame" + f + ".png");
            if (f == 238)
            {
                p.story.hairDef = DefDatabase<HairDef>.GetNamed("BriefPonytail");
                p.style.beardDef = DefDatabase<BeardDef>.GetNamed("Boxed");
                Refresh();
            }

            if (f == 260)
            {
                p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_SimpleHelmet"), ThingDefOf.Steel));
                Refresh();
            }

            if (f == 283)
            {
                p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PowerArmorHelmet")));
                Refresh();
            }

            if (f == 300)
            {
                foreach (var item in p.apparel.WornApparel.Where(a => a.def.defName != "Apparel_CollarShirt").ToList())
                    item.Destroy();
                p.story.hairDef = HairDefOf.Bald;
                p.style.beardDef = BeardDefOf.NoBeard;
                Find.ScreenshotModeHandler.Active = true;
                Refresh();
            }

            if (f >= 300 && f < 380)
            {
                p.Rotation = dirs[(f - 300) / 20];
                if (f % 20 == 15)
                    ScreenCapture.CaptureScreenshot(path + "/map" + f + ".png");
            }

            if (f == 380)
            {
                Find.TickManager.CurTimeSpeed = TimeSpeed.Fast;
            }

            if (f >= 380 && f % 4 == 0)
                Note(f + " " + string.Join(" ", p.AllComps.Where(c => c.GetType().Namespace == "FacialAnimation").Select(c => AccessTools.Field(c.GetType(), "Shape")?.GetValue(c))));
            if (f == 845)
                Application.Quit();
        }
        catch (Exception e)
        {
            Note(e.ToString());
            f = 851;
            Application.Quit();
        }
    }
}
