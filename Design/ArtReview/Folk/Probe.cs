using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
using UnityEngine;
using HarmonyLib;

// Keep all underlying genes and abilities. Switch only the visuals for this test.
public class OriginalFolkArt : PawnRenderSubWorker
{
    public static string Part(Pawn pawn, string gene)
    {
        if (!FolkStudy.Preview)
            return null;
        return (pawn.genes?.Xenotype?.defName, gene) switch
        {
            ("RR_Elf", "Ears_Pointed") => "Elf",
            ("RR_Gnome", "Ears_Pointed") => "Gnome",
            ("RR_Tiefling", "Headbone_MiniHorns") => FolkStudy.Horns.GetValueOrDefault(pawn, "Horns"),
            ("RR_Tiefling", "Tail_Smooth") => "Tail",
            ("RR_Orc", "RR_Tusks") => pawn.gender == Gender.Female ? "TusksF" : "Tusks",
            ("RR_Goliath", "RR_Marks") => pawn.gender == Gender.Female ? "MarksF" : "Marks",
            ("RR_Aasimar", "RR_Halo") => "Halo",
            _ => null
        };
    }

    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => Part(parms.pawn, node.gene?.def.defName) == null;
}

public sealed class NewFolkArt : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => OriginalFolkArt.Part(parms.pawn, node.gene?.def.defName)is string part && node.Props.texPath == "FolkStudy/" + part;
}

public sealed class FolkStudy : GameComponent
{
    public static readonly Dictionary<Pawn,string> Horns = new();
    readonly List<Action> restore = new();
    // Only the gallery changes. Keep NL's selected lids, brows, gaze and mouth.
    void Portraits(bool show)
    {
        if (!show)
        {
            foreach (var undo in restore) undo();
            restore.Clear();
            return;
        }
        Horns[actors[5]] = "Horns";
        Horns[actors[6]] = "Ram";
        Horns[actors[7]] = "Sweep";
        foreach (var pawn in actors)
        {
            var race = pawn.genes.Xenotype.defName;
            if (race is not ("RR_Gnome" or "RR_Halfling" or "RR_Aasimar")) continue;
            var celestial = race == "RR_Aasimar";
            if (!celestial)
            {
                var old = pawn.story.headType;
                var body = pawn.story.bodyType;
                restore.Add(() => { pawn.story.headType = old; pawn.story.bodyType = body; });
                pawn.story.headType = DefDatabase<HeadTypeDef>.GetNamed("Study_" + race);
                if (race == "RR_Gnome")
                    pawn.story.bodyType = pawn.gender == Gender.Female ? BodyTypeDefOf.Female : BodyTypeDefOf.Male;
            }
            Note($"silhouette {pawn.ThingID} {pawn.story.headType} {pawn.story.bodyType}");
            foreach (var comp in pawn.AllComps)
            {
                var t = comp.GetType();
                if (t.FullName != (celestial ? "FacialAnimation.EyeballControllerComp" : "FacialAnimation.HeadControllerComp")) continue;
                var prop = AccessTools.Property(t, celestial ? "FaceColor" : "FaceTypeDefName");
                var old = prop.GetValue(comp);
                var dirty = AccessTools.Method(t, "SetDirty");
                restore.Add(() => { prop.SetValue(comp, old); dirty.Invoke(comp, null); });
                prop.SetValue(comp, celestial ? (object)new Color(.78f,.87f,.94f) : "Study" + race.Substring(3) + "Head");
                dirty.Invoke(comp, null);
                Note($"portrait {pawn.ThingID} {prop.GetValue(comp)}");
            }
        }
    }
    public FolkStudy(Game game)
    {
    }

    public static bool Preview;
    readonly string[] race =
    {
        "Elf",
        "Elf",
        "Elf",
        "Gnome",
        "Goliath",
        "Tiefling",
        "Tiefling",
        "Tiefling",
        "Orc",
        "Goliath",
        "Aasimar",
        "Dwarf",
        "Halfling",
        "Orc",
        "Baseliner"
    };
    readonly string[] hair =
    {
        "Flowy",
        "Long",
        "BriefPonytail",
        "Bob",
        "Bald",
        "Wavy",
        "BriefPonytail",
        "Long",
        "Topdog",
        "Bald",
        "Long",
        "Messy",
        "Bob",
        "BriefPonytail",
        "Bob"
    };
    readonly string[] paths =
    {
        "High",
        "Drow",
        "Wood",
        null,
        null,
        "Infernal",
        "Abyssal",
        "Chthonic"
    };
    readonly Rot4[] dirs =
    {
        Rot4.South,
        Rot4.East,
        Rot4.North,
        Rot4.West
    };
    readonly Pawn[] actors = new Pawn[15];
    string Folder => GenFilePaths.SaveDataFolderPath;

    void Note(string s) => File.AppendAllText(Folder + "/study.txt", s + "\n");
    int frame;
    int startTick;
    IntVec3 center;
    bool forge;
    void Prepare(Map map)
    {
        forge = File.Exists(Folder + "/forge.txt");
        if (forge)
        {
            foreach (int i in new[] { 3, 4, 11, 12, 14 }) race[i] = "Dwarf";
            race[8] = race[13] = "Kobold";
            race[9] = race[10] = "Goblin";
            hair[3] = "BriefPonytail";
            hair[4] = "BriefPonytail";
            hair[8] = hair[13] = hair[14] = "Bald";
            hair[9] = "Topdog";
            hair[10] = "BriefPonytail";
            hair[12] = "Messy";
        }
        Find.TickManager.Pause();
        Find.Selector.ClearSelection();
        map.weatherManager.TransitionTo(WeatherDefOf.Clear);
        Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + (int)((1.49f - GenLocalDate.DayPercent(map)) * 60000) % 60000);
        var saved = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(a => a.Name.ToStringShort == "Study0");
        center = GenRadial.RadialCellsAround(map.Center, 62, true).First(c => c.DistanceTo(map.Center) > 32 && CellRect.CenteredOn(c, 9, 6).All(v => v.Standable(map) && !v.Fogged(map) && !v.Roofed(map) && v.GetThingList(map).All(t => t is Plant || t is Filth)));
        foreach (var v in CellRect.CenteredOn(center, 9, 6))
        {
            foreach (var plant in v.GetThingList(map).OfType<Plant>().ToList())
                plant.DeSpawn();
            map.terrainGrid.SetTerrain(v, TerrainDefOf.Soil);
        }

        for (int i = 0; i < actors.Length; i++)
        {
            string tag = "Study" + i;
            if (saved != null)
                actors[i] = map.mapPawns.FreeColonistsSpawned.First(a => a.Name.ToStringShort == tag);
            else
            {
                var kind = DefDatabase<XenotypeDef>.GetNamed(race[i] == "Baseliner" ? race[i] : "RR_" + race[i]);
                var sex = (i is 2 or 6 or 8 or 9 or 11 || (forge && i is 12 or 14)) ? Gender.Male : Gender.Female;
                var a = actors[i] = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer, fixedGender: sex, fixedBiologicalAge: !forge && i == 14 ? 8 : 27, forcedXenotype: kind));
                a.Name = new NameTriple("Folk", tag, "Study");
                GenSpawn.Spawn(a, center + IntVec3.East * (i % 5 * 3 - 6) + IntVec3.North * (3 - i / 5 * 3), map, Rot4.South);
                a.story.hairDef = DefDatabase<HairDef>.GetNamed(hair[i]);
                a.style.beardDef = i == 11 || (forge && i == 14) ? DefDatabase<BeardDef>.GetNamed("Bushy") : BeardDefOf.NoBeard;
                a.apparel.DestroyAll();
                if (forge || i != 14)
                {
                    a.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_CollarShirt"), ThingDefOf.Cloth));
                    if (i == 7)
                        a.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Duster"), ThingDefOf.Cloth));
                }

                if (i < paths.Length && paths[i] != null)
                {
                    var origin = a.AllComps.Single(c => c.GetType().FullName == "RimDND.OriginComp");
                    if (!(bool)AccessTools.Method(origin.GetType(), "ChoosePath").Invoke(origin, new object[] { race[i], paths[i] }))
                        throw new Exception("Missing " + paths[i]);
                }
            }

            if (saved != null)
            {
                var a = actors[i];
                a.DeSpawn();
                GenSpawn.Spawn(a, center + IntVec3.East * (i % 5 * 3 - 6) + IntVec3.North * (3 - i / 5 * 3), map, Rot4.South);
                a.Drawer.tweener.ResetTweenedPosToRoot();
            }

            if (forge && i is 3 or 4 or 11 or 12 or 14)
            {
                bool grey = i is 4 or 14;
                actors[i].story.hairDef = DefDatabase<HairDef>.GetNamed(hair[i]);
                actors[i].story.skinColorOverride = grey ? new Color(.46f,.43f,.53f) : new Color(.89f,.66f,.49f);
                actors[i].story.HairColor = grey ? new Color(.85f,.85f,.90f) : new Color(.47f,.23f,.13f);
            }
            Note($"{i} {actors[i].ThingID} {actors[i].genes.Xenotype} {actors[i].story.SkinColor} {actors[i].story.headType} {actors[i].story.bodyType}");
        }

        foreach (var elf in actors.Take(3))
        {
            var active = elf.genes.Endogenes.Where(g => !g.Overridden).ToList();
            int met = active.Sum(g => g.def.biostatMet);
            Note($"{elf.ThingID} metabolism {met} beauty {elf.GetStatValue(StatDefOf.PawnBeauty)}");
            if (met != 0 || !active.Any(g => g.def.defName == "Beauty_Beautiful"))
                throw new Exception("Check Elf genes");
        }
        if (saved == null)
            GameDataSaveLoader.SaveGame("folk");
    }

    void Refresh()
    {
        foreach (var a in actors)
        {
            FolkAppearance.RefreshElf(a);
            a.Drawer.renderer.SetAllGraphicsDirty();
            PortraitsCache.SetDirty(a);
        }
    }

    void Pose(Pawn p, string brow, string lid, string mouth, float gaze)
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

    public override void GameComponentOnGUI()
    {
        bool fitted = frame >= 840 && frame < 930 && !ModsConfig.IsActive("Nals.FacialAnimation");
        if (frame < 60 || (frame >= 420 && frame < 620) || (frame >= 740 && !fitted) || actors[14] == null)
            return;
        int stage = fitted ? 16 + (frame - 840) / 30 : frame < 420 ? (frame - 60) / 30 : 12 + (frame - 620) / 30;
        bool full = stage == 15 || stage >= 6 && stage <= 8;
        var dir = stage switch
        {
            1 or 3 or 7 or 10 or 15 or 17 => Rot4.East,
            4 or 8 or 11 => Rot4.North,
            5 or 18 => Rot4.West,
            _ => Rot4.South
        };
        Widgets.DrawBoxSolid(new Rect(0, 70, 1280, 705), new Color(.22f, .26f, .30f));
        for (int i = 0; i < actors.Length; i++)
        {
            if (stage == 12)
                Pose(actors[i], "normal", "close", "normal", 0);
            if (stage == 13)
                Pose(actors[i], "angled", "normal", "open", .005f);
            if (stage == 14)
                Pose(actors[i], "s-shaped", "normal", "normal", -.005f);
            var portrait = PortraitsCache.Get(actors[i], new Vector2(256, 235), dir, new Vector3(0, 0, full ? 0 : .34f), full ? 1.03f : 1.75f, true, false, true, true);
            GUI.DrawTexture(new Rect((i % 5) * 256, 70 + (i / 5) * 235, 256, 235), portrait);
        }
    }

    public override void GameComponentUpdate()
    {
        if (Find.CurrentMap == null || LongEventHandler.AnyEventNowOrWaiting || frame > 1200)
            return;
        try
        {
            frame++;
            if (frame == 30)
            {
                Prepare(Find.CurrentMap);
                Refresh();
                Find.ScreenshotModeHandler.Active = true;
            }

            if (frame < 30)
                return;
            Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted() + ((frame < 420 || frame >= 620) ? Vector3.left * 23 : Vector3.zero), frame < 520 || frame >= 620 ? 6 : 14);
            if (frame == 120)
            {
                Preview = true;
                if (!forge) Portraits(true);
                if (forge)
                    for (int i = 0; i < actors.Length; ++i)
                        ForgeLook.Show(actors[i], i is 4 or 14, i is 11 or 14);
                foreach (var pawn in actors.Take(4))
                    Note($"ears {pawn.ThingID} {OriginalFolkArt.Part(pawn, "Ears_Pointed") ?? "original"}");
                Refresh();
                foreach (var a in actors.Where(a => a.genes.Xenotype.defName is "RR_Orc" or "RR_Goliath" or "RR_Elf" or "RR_Gnome" or "RR_Dwarf" or "RR_Goblin" or "RR_Kobold"))
                    foreach (var c in a.AllComps.Where(c => c.GetType().Namespace == "FacialAnimation"))
                        Note(a.ThingID + " " + c.GetType().Name + " " + AccessTools.Property(c.GetType(), "FaceType")?.GetValue(c));
            }

            if (frame == 320)
                foreach (var pawn in actors.Take(4))
                    Note($"earless {pawn.ThingID} {FolkAppearance.EarlessLoads.GetValueOrDefault(pawn.thingIDNumber, "unchanged")}");

            if (frame == 330)
            {
                foreach (var a in actors.Take(forge ? 15 : 14))
                    a.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_SimpleHelmet"), ThingDefOf.Steel));
                Refresh();
            }

            if (frame >= 60 && frame < 420 && frame % 30 == 24)
                ScreenCapture.CaptureScreenshot(Folder + "/pose" + ((frame - 60) / 30) + ".png");
            if (frame == 420)
            {
                foreach (var a in actors)
                    foreach (var hat in a.apparel.WornApparel.Where(x => x.def.defName == "Apparel_SimpleHelmet").ToList())
                        hat.Destroy();
                Refresh();
            }

            if (frame >= 420 && frame < 620)
            {
                int k = (frame - 420) / 25;
                foreach (var a in actors)
                    a.Rotation = dirs[k % 4];
                if (frame % 25 == 14)
                    ScreenCapture.CaptureScreenshot(Folder + "/map" + k + ".png");
            }

            if (frame >= 620 && frame < 740)
            {
                if (!forge && frame == 710)
                {
                    Preview = false;
                    Portraits(false);
                }
                if ((frame - 620) % 30 == 0)
                    Refresh();
                if ((frame - 620) % 30 == 24)
                    ScreenCapture.CaptureScreenshot(Folder + "/pose" + (12 + (frame - 620) / 30) + ".png");
            }

            if (frame == 740)
            {
                Preview = true;
                if (!forge) Portraits(true);
                Refresh();
                startTick = Find.TickManager.TicksGame;
                actors[5].Rotation = Rot4.South;
                actors[6].Rotation = Rot4.North;
            }

            if (frame >= 740 && frame < 840)
            {
                Find.CameraDriver.SetRootPosAndSize(actors[5].DrawPos + Vector3.right * 1.5f, 6);
                int n = frame - 740;
                if (n % 4 == 0)
                    Find.TickManager.DebugSetTicksGame(startTick + (int)Math.Round(n * 180.0 / 96));
                if (n % 4 == 3)
                    ScreenCapture.CaptureScreenshot(Folder + "/sway" + (n / 4) + ".png");
            }

            if (frame == 840)
            {
                if (!ModsConfig.IsActive("Nals.FacialAnimation"))
                {
                    foreach (var a in actors.Where(a => a.DevelopmentalStage == DevelopmentalStage.Adult))
                        a.health.AddHediff(HediffDef.Named("BionicEye"), a.RaceProps.body.AllParts.First(x => x.def.defName == "Eye"));
                    Refresh();
                }
                Find.TickManager.CurTimeSpeed = TimeSpeed.Fast;
            }
            if (frame >= 840 && frame < 930 && frame % 30 == 24 && !ModsConfig.IsActive("Nals.FacialAnimation"))
                ScreenCapture.CaptureScreenshot(Folder + "/implant" + ((frame - 840) / 30) + ".png");

            if (frame > 840 && frame % 5 == 0)
                foreach (var a in actors)
                {
                    var lid = a.AllComps.FirstOrDefault(x => x.GetType().Name == "LidControllerComp");
                    if (lid != null && AccessTools.Field(lid.GetType(), "Shape")?.GetValue(lid)?.ToString() == "close")
                        Note("blink " + a.ThingID);
                }

            if (frame == 1195)
                Application.Quit();
        }
        catch (Exception e)
        {
            Note(e.ToString());
            frame = 1201;
            Application.Quit();
        }
    }
}
