using System;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    // Re-evaluate the hostile policy at the trigger. A captive or recruit
    // must never inherit NPC settings in their saved player automation.
    bool RaidReactionAvailable(string id)=>HostileAdventurer && reactionUntil<=PowerTick &&
        Array.IndexOf(RaidKit(build.ClassAt(1)),id)>=0 && EnemySpellAllowed(id) &&
        SpellReady && Caster.CurJobDef!=JobDefOf.Flee && !Controlled(Condition.Fleeing);

    bool RaidShieldTrigger(DamageInfo hit){
        if(hit.Amount<6 || Shielded || spells?.shieldReady>PowerTick || !RaidReactionAvailable("shield"))return false;
        // Damage remaining after passive defenses is what this barrier can
        // actually stop. Protect concentration and react to volleys sooner.
        bool urgent=hit.Def.isRanged || TypedResistance.IsSpellImpact(Caster,hit) || !FocusFree;
        int minimum=EnemyTuning.Activity switch{0=>urgent?16:24,2=>urgent?6:10,_=>urgent?8:14};
        return hit.Amount>=minimum;
    }

    bool RaidCounterIncoming()=>!CastingSpell && RaidReactionAvailable("magicalSilence") &&
        CounterIncoming(raider:true);

    bool RaidCounterThreat(SpellState cast,bool threat){
        // Even aggressive casters keep their reaction for leveled spells.
        // Reserve the final use for a substantial threat to the party.
        if(cast.rank<=0)return false;
        if(LastCastUse("magicalSilence",3) && cast.rank<3)return false;
        return EnemyTuning.Activity switch{
            0=>cast.rank>=3 && threat,
            2=>threat || cast.rank>=2,
            _=>threat || cast.rank>=4
        };
    }

    void RaidRebuke(Pawn attacker,float amount){
        if(CastingSpell || !RaidReactionAvailable("rebuke") || !RebukeReady)return;
        int minimum=EnemyTuning.Activity switch{0=>20,2=>5,_=>10};
        // Warlocks also need Pact slots for their other spells.
        if(amount>=minimum && (amount>=20 || !LastCastUse("rebuke",1)))RaidCast("rebuke",attacker);
    }
}
