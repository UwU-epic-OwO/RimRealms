using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class Block
{
    public static readonly int[] Tens = {10,10,10,10,10,10};
    internal static readonly Block Neutral = new() { Kind = "Neutral" };
    public string Kind;
    public int[] Base = Tens, Scores = Tens, Baseline = Tens;
    public int[] Child = new int[6], Adult = new int[6];
    public string ChildId, AdultId;
    public double Value(Effect effect, int[] scores = null)
    {
        scores ??= Scores;
        double scale=effect==Effects.All["MeleeDodgeChance"]?AdventureRules.Now.dodge/100d:
            effect==Effects.All["MeleeHitChance"] || effect==Effects.All["ShootingAccuracyPawn"]?AdventureRules.Now.accuracy/100d:1;
        return scale*(Kind == "Species" && RimDndMod.Settings?.normalizeAnimals == true
            ? effect.Normalized(scores, Baseline)
            : effect.Value(scores, Baseline));
    }
    public void Combine()
    {
        Scores = new int[6];
        for (int i=0; i<6; i++) Scores[i] = Base[i] + Math.Min(3, Child[i] + Adult[i]);
    }
    public string Pack() => string.Join("|", "1", Kind, ChildId, AdultId,
        string.Join(",", Base), string.Join(",", Child), string.Join(",", Adult), string.Join(",", Baseline));

    public static Block Unpack(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var fields = text.Split('|');
        if (fields.Length != 8 || fields[0] != "1") return null;
        int[][] vectors = new int[4][];
        for (int i=0; i<4; i++)
        {
            var values = fields[i+4].Split(',');
            if (values.Length != 6) return null;
            vectors[i] = new int[6];
            for(int j=0; j<6; j++)
                if (!int.TryParse(values[j], out vectors[i][j]) || vectors[i][j] < 0 || vectors[i][j] > 100) return null;
        }
        var b = new Block { Kind=fields[1], ChildId=fields[2], AdultId=fields[3],
            Base=vectors[0], Child=vectors[1], Adult=vectors[2], Baseline=vectors[3] };
        b.Combine();
        return b;
    }
}

// Lazy, once per pawn. Never look up another stat while the stat worker is running.
public sealed partial class OriginComp : ThingComp
{
    Block origin;
    public override void PostExposeData()
    {
        if(Scribe.mode==LoadSaveMode.LoadingVars)initialKit=false;
        string packed = Scribe.mode == LoadSaveMode.Saving ? origin?.Pack() : null;
        Scribe_Values.Look(ref packed, "rimDndOrigin");
        if (Scribe.mode == LoadSaveMode.LoadingVars) origin = Block.Unpack(packed);
        Scribe_Collections.Look(ref familyOrigins,"rrFamilyOrigins",LookMode.Value);
        Scribe_Values.Look(ref themeOverride,"rdSheetTheme",-1);
        ExposeAncestry();
        Scribe_Values.Look(ref lampEnabled,"rrLampLit");
        ExposeConditions();
        Scribe_Values.Look(ref healingReady,"rrHealingDoseReady");
        Scribe_Values.Look(ref scrollFireReady,"rrFireScrollReady");
        ExposeScoreChoices();
        ExposeClass();
        Scribe_Values.Look(ref recordedBodyPool,"rrBodyVitality",0);
        if(Scribe.mode==LoadSaveMode.LoadingVars && recordedBodyPool<=0)
            legacyBodyPool=BaseVitality+(build?.HitPoints??0);
        ExposeWarforgedRepair();
        ExposeCompanion();
        ExposeForm();
    }

    public Block Read()=>HasForm && (IsMist || FormRace!=null)?FormScores():ReadOriginal();
    internal Block ReadOriginal()
    {
        var pawn = (Pawn)parent;
        if (!RimDndMod.Enabled(pawn) || pawn.thingIDNumber <= 0) return null;
        return GeneratedScores();
    }
    internal Block GeneratedScores()
    {
        var pawn=(Pawn)parent;
        if (RimDndMod.Settings.mode == WorldMode.Neutral) return Block.Neutral;
        var story = pawn.story;
        var child = story?.Childhood;
        var adult = story?.Adulthood;
        if (origin == null || (origin.Kind == "Unmapped species" &&
            RimDndMod.Settings.autoTemplates && OriginTemplates.HasSpecies(pawn.def)))
        {
            string seed=OriginSeed;
            int[] template = OriginTemplates.Species(pawn.def);
            if (pawn.RaceProps.Humanlike)
                origin = new Block { Kind = "Natural", Base = Origins.Generate(seed,RimDndMod.Settings.heroicRolls) };
            else if (template != null)
                origin = new Block { Kind = "Species", Base = SpeciesScores(seed,template), Baseline = MonsterProfile.For(pawn.def)!=null?Block.Tens:template };
            else origin = new Block { Kind = "Unmapped species" };
            ApplySpent(origin);
        }
        // Released animals store the previous species template. Keep individual variation.
        if(origin.Kind=="Species" && Array.Exists(origin.Baseline,x=>x!=10) && MonsterProfile.For(pawn.def) is {} native){
            for(int i=0;i<6;i++)origin.Base[i]=Math.Clamp(native.Scores[i]+origin.Base[i]-origin.Baseline[i],1,100);
            origin.Baseline=Block.Tens;
            ApplySpent(origin);
        }
        if (origin.Kind == "Natural" &&
            ((child?.defName ?? "") != (origin.ChildId ?? "") || (adult?.defName ?? "") != (origin.AdultId ?? "")))
        {
            // During load a pawn's story may still be unresolved.
            if (Scribe.mode != LoadSaveMode.Inactive) return origin;
            if ((origin.ChildId ?? "") != (child?.defName ?? ""))
            {
                origin.ChildId = child?.defName;
                origin.Child = OriginTemplates.Bonus(child);
            }
            if ((origin.AdultId ?? "") != (adult?.defName ?? ""))
            {
                origin.AdultId = adult?.defName;
                origin.Adult = OriginTemplates.Bonus(adult);
            }
            ApplySpent(origin);
        }
        return origin;
    }
}
