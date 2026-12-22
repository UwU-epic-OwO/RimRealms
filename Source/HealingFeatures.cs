using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal const string RestoreTouchText="Spend 5 Lay on Hands points to end one magical condition on yourself or an adjacent ally. Fear or charm takes priority, then blindness, then deafness. Shares the 6s cooldown.";
    internal const string PhysicianText="Hand of Healing also clears magical blindness, deafness or poison, in that order. Hand of Harm halves the next attack within 6s unless the enemy is immune to poison.";
    bool RemovableMind=>Caster.MentalState is CombatMind mind &&
        mind.causedByPawn?.GetComp<OriginComp>()?.controlId!="magicJar";
    bool TouchCondition(bool paladin)=>paladin && RemovableMind ||
        blindEnd>PowerTick || Deafened || !paladin && Remedies("antidote",Caster).Length>0;

    bool CleanTouch(bool paladin){
        if(paladin && RemovableMind && Caster.MentalState is CombatMind mind){
            mind.RecoverFromState();
            return true;
        }
        if(blindEnd>PowerTick || Deafened){
            bool deaf=blindEnd<=PowerTick;
            // Remove just this target from renewable sensory spells. Area hazards can reapply.
            foreach(var pawn in Caster.Map.mapPawns.AllPawnsSpawned){
                var owner=pawn.GetComp<OriginComp>();
                if(owner?.entranced==null || !(owner.controlId=="blindness" && owner.deafFocus==deaf ||
                    !deaf && owner.controlId=="eyebite" && !owner.sleepGaze))continue;
                if(owner.entranced.RemoveAll(entry=>entry?.pawn==Caster)>0 && owner.entranced.Count==0)
                    owner.EndControlSpell();
            }
            if(deaf){deafUntil=0;Caster.health.capacities.Notify_CapacityLevelsDirty();}
            else blindEnd=0;
            Invalidate();
            return true;
        }
        if(paladin || Remedies("antidote",Caster).Length==0)return false;
        ClearRemedies("antidote",Caster);
        return true;
    }
}
