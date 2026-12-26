using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// CE's CompSuppressable.AddSuppression already multiplies the incoming amount
// by this stat. Keep its armor checks, mood threshold, jobs and decay intact.
[StaticConstructorOnStartup]
internal static class ExtendedSuppression
{
    internal static readonly StatDef Stat;
    static readonly Type Component;
    static readonly AccessTools.FieldRef<object,bool> Suppressed;

    static ExtendedSuppression(){
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        Stat=DefDatabase<StatDef>.GetNamedSilentFail("Suppressability");
        if(Stat!=null){
            Stat.parts=Stat.parts==null?new():new(Stat.parts);
            Stat.parts.Add(new SuppressionPart{parentStat=Stat});
            Registry.Affected.Add(Stat);
        }
        // Optional read-only combat cue. A changed CE component must not
        // disable the independent stat bonus or the rest of enemy tactics.
        try{
            Component=AccessTools.TypeByName("CombatExtended.CompSuppressable");
            if(Component?.GetField("isSuppressed")?.FieldType==typeof(bool))
                Suppressed=AccessTools.FieldRefAccess<bool>(Component,"isSuppressed");
        }catch(Exception e){
            Log.Warning("[RimRealms] CE suppression state unavailable. "+e.Message);
        }
    }

    internal static bool IsSuppressed(Pawn pawn){
        if(Suppressed==null || pawn?.AllComps==null)return false;
        foreach(var comp in pawn.AllComps)
            if(Component.IsInstanceOfType(comp))return Suppressed(comp);
        return false;
    }
}

internal sealed class SuppressionPart : StatPart
{
    static double Factor(StatRequest req,StatNotes notes=null)=>
        req.Thing is Pawn pawn && pawn.GetComp<OriginComp>() is OriginComp c
            ?c.SuppressionFactor(notes):1;
    public override void TransformValue(StatRequest req,ref float val)=>val*=(float)Factor(req);
    public override string ExplanationPart(StatRequest req){
        var notes=new StatNotes();
        double factor=Factor(req,notes);
        if(factor==1)return null;
        string Rate(int level)=>OriginComp.LevelSuppression(level).ToString("P0");
        return notes.Render(factor,0)+"\n  "+"RR_CESuppressionHelp".Translate(
            Rate(5),Rate(20),OriginComp.SuppressionModCap);
    }
}

public sealed partial class OriginComp
{
    internal const int SuppressionModCap=5;
    internal static double LevelSuppression(int level)=>5d/(5+level);
    internal double SuppressionFactor(StatNotes notes=null){
        if(!Active || LostTraining)return 1;
        // Each five levels adds another baseline's worth of fire to reach
        // the same pressure. Multiplication preserves CE's own zeroes.
        double level=LevelSuppression(build.Level);
        double wisdom=1-.04*Math.Clamp(SaveMod(Ability.WIS),0,SuppressionModCap);
        double endurance=1-.02*Math.Clamp(SaveMod(Ability.CON),0,SuppressionModCap);
        double trained=SaveTrained(Ability.WIS)?1-.02*Proficiency:1;
        double rage=Raging?.75:1;
        double fearless=MindImmune(true)?.65:1;
        notes?.Multiply("Class levels",level);
        notes?.Multiply("WIS",wisdom);
        notes?.Multiply("CON",endurance);
        notes?.Multiply("Wisdom save proficiency",trained);
        notes?.Multiply("Rage",rage);
        notes?.Multiply("Fear immunity",fearless);
        return level*wisdom*endurance*trained*rage*fearless;
    }
}
