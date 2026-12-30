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
    // Ignition is an explicit property of individual spells, never a damage-family blanket.
    // Weak electric attacks and non-flaming fire magic do not inherit it from their damage type.
    // Searing Smite sets only its struck target alight; Produce Flame is a projectile, not a burst.
    static readonly System.Collections.Generic.HashSet<string> IgnitesTargets=new(){
        "burningHands","scorchingSmite","fireball","fireStorm","meteorSwarm","strike","delayedFireball",
        "chainLightning","callLightning","lightningBolt","stormVengeance"
    };
    // These are chance multipliers per affected cell, following vanilla FireSpew and
    // DamageWorker_Flame. Natural terrain/object flammability still controls eligibility.
    internal static float IgnitionChance(string id)=>id switch{
        "burningHands" or "fireball" or "fireStorm" or "delayedFireball" or "strike" or "breathFire"=>.60f,
        "breathLightning"=>.40f,
        "meteorSwarm"=>.70f,
        "lightningBolt" or "chainLightning" or "callLightning" or "stormVengeance"=>.40f,
        "wallFire" or "incCloud" or "flamingSphere"=>.35f,
        "bolt" or "produceFlame"=>.20f,
        "ray"=>.25f,
        _=>0f
    };
    internal static bool Ignites(string id)=>id!=null && IgnitesTargets.Contains(id);
    internal static bool IgnitesGroundCell(string id)=>IgnitionChance(id)>0f;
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
        return i>=0 && (GuildAlly || RaidSpellAllowed(i));
    }
    static bool RaidSpellAllowed(int i){
        return Pages[i].rank<=EnemyTuning.SpellCap && !RimDndMod.Settings.bannedSpells.Contains(Pages[i].id);
    }
    // Only the hostile controller reads these. Player automation never uses them.
    int RaidDecisionDelay()=>EnemyTuning.Activity switch{0=>30+Caster.thingIDNumber%9,2=>6+Caster.thingIDNumber%4,_=>12+Caster.thingIDNumber%7};
    int RaidCastDelay(bool blast)=>EnemyTuning.Activity switch{0=>blast?300:90,2=>blast?30:6,_=>blast?90:15};
    internal double ClassWealthMultiplier=>1d+0.05d*(build?.Level??0);
}
