using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class OriginTemplates
{
    static readonly Dictionary<ThingDef, int[]> animals = new();
    static readonly Dictionary<BackstoryDef, int[]> stories = new();

    static OriginTemplates()
    {
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            var race = def.race;
            if (race?.Animal != true || Origins.Species(def.defName) != null) continue;
            float speed = def.statBases?.Find(s => s?.stat?.defName == "MoveSpeed")?.value ?? 4f;
            animals[def] = Origins.InferSpecies(race.baseBodySize, race.baseHealthScale,
                speed, race.predator, race.trainability?.defName, race.petness);
        }
        foreach (var story in DefDatabase<BackstoryDef>.AllDefsListForReading)
        {
            var gains = new Dictionary<string,int>();
            if (story.skillGains != null)
                foreach (var gain in story.skillGains)
                    if (gain?.skill?.defName is string id && gain.amount > 0)
                        gains[id] = gain.amount;
            stories[story] = Origins.Background(story.defName, gains);
        }
    }

    internal static bool HasSpecies(ThingDef def) => animals.ContainsKey(def);

    internal static int[] Species(ThingDef def) => MonsterProfile.For(def)?.Scores.ToArray() ?? Origins.Species(def.defName) ??
        (RimDndMod.Settings.autoTemplates && animals.TryGetValue(def, out var scores)
            ? (int[])scores.Clone() : null);

    internal static int[] Bonus(BackstoryDef story) =>
        story != null && RimDndMod.Settings.autoTemplates && stories.TryGetValue(story, out var scores)
            ? (int[])scores.Clone() : Origins.Background(story?.defName, null);
}
