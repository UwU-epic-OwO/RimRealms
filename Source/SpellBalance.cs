using System;
using RimWorld;
using Verse;

namespace RimDND;

// Offensive spell constants keep their D&D-facing base values at the call sites.
// SpellHit applies this conversion once, after saves and before typed protections.
internal static class SpellBalance
{
    static readonly int[] PercentByRank={100,280,230,200,180,165,150,140,130,125};
    internal static int Percent(int rank)=>rank>=0&&rank<PercentByRank.Length?PercentByRank[rank]:100;
    internal static int Convert(int rank,double baseDamage)=>baseDamage<=0?0:
        Math.Max(1,(int)Math.Round(baseDamage*Percent(rank)/100d,MidpointRounding.AwayFromZero));
    internal static int Damage(string page,int amount){
        int i=SpellLists.Index(page);
        return i<0?amount:Convert(OriginComp.Pages[i].rank,amount);
    }
    // Only actual fire bursts and strong lightning leave RimWorld fires behind.
    // Weak electric attacks (Shock Grasp, Lightning Arrow) and non-flaming fire magic
    // (Heat Metal, Flame Blade) must not inherit ignition merely from their damage type.
    // Searing Smite sets its struck target alight but does not seed the ground around it.
    static readonly System.Collections.Generic.HashSet<string> IgnitesTargets=new(){
        "burningHands","scorchingSmite","fireball","fireStorm","meteorSwarm",
        "chainLightning","callLightning","lightningBolt","stormVengeance"
    };
    static readonly System.Collections.Generic.HashSet<string> IgnitesGround=new(){
        "burningHands","fireball","fireStorm","meteorSwarm",
        "chainLightning","callLightning","lightningBolt","stormVengeance"
    };
    internal static bool Ignites(string id)=>id!=null && IgnitesTargets.Contains(id);
    internal static bool IgnitesGroundCell(string id)=>id!=null && IgnitesGround.Contains(id);
}

internal static class EnemyTuning
{
    internal static int LevelPercent=>RimDndMod.Settings?.enemyLevelPercent??100;
    internal static int Activity=>RimDndMod.Settings?.enemyAbilityActivity??1;
    internal static int SpellCap=>RimDndMod.Settings?.enemySpellCap??9;
}

public sealed partial class OriginComp
{
    internal bool EnemySpellAllowed(string id){
        int i=SpellLists.Index(id);
        return i>=0 && Pages[i].rank<=EnemyTuning.SpellCap;
    }
    // Only the hostile controller reads these. Player automation never uses them.
    int RaidDecisionDelay()=>EnemyTuning.Activity switch{0=>45+Caster.thingIDNumber%11,2=>8+Caster.thingIDNumber%5,_=>18+Caster.thingIDNumber%9};
    int RaidCastDelay(bool blast)=>EnemyTuning.Activity switch{0=>blast?540:180,2=>blast?60:12,_=>blast?180:30};
    internal double ClassWealthMultiplier=>1d+0.05d*(build?.Level??0);
}
