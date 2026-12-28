using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Each route owns its payload (corpse, passenger, item, etc). Put the
    // existing ledger under a single clock, including casts woven with weapons.
    void StartWarmup(string id,int rank,LocalTargetInfo focus,BattleCue cue=BattleCue.Focus,
        Pawn primary=null,bool automatic=false,bool adventurer=false,bool quickWeave=false)
    {
        // Only a validated manual order interrupts a shot. A verb can keep
        // firing between burst shots even after its stance has been replaced.
        if(!automatic && !adventurer){
            if(Caster.stances.curStance is Stance_Busy busy && busy.verb?.Bursting==true)
                busy.verb.Reset();
            if(Caster.equipment?.PrimaryEq?.PrimaryVerb is { Bursting:true } gun)gun.Reset();
            if(Caster.stances.curStance is Stance_Warmup)Caster.stances.CancelBusyStanceHard();
        }
        // Never erase the outstanding weapon cooldown, even for a ground cast.
        bool weave=WeaponRecovery;
        var s=Ledger;
        s.cast=id;
        s.rank=rank;
        s.origin=Caster.Position;
        s.automatic=automatic;
        s.adventurerCast=adventurer;
        s.weaving=weave;
        PlanMeta(id,rank,primary,automatic);
        int ticks=Warmup(id,rank);
        s.release=PowerTick+(quickWeave && weave?System.Math.Max(1,ticks/2):ticks);
        if(!weave)Caster.stances.SetStance(new SpellWarmup(ticks,Caster){focusTarg=focus});
        Cue(AreaRule.For(id)?.Charge??cue);
    }

    // Per-spell recovery follows the rank actually released, including Pact
    // upgrades. Reaction locks, warmup, effect duration and slot debt are separate.
    static int RepeatTicks(string id,int effectiveRank)=>id switch{
        "hand"=>120,
        "shield"=>720,
        "magicalSilence" or "rebuke"=>360,
        _=>effectiveRank<=3?180:360
    };
    void StartSpellCooldown(string id,int effectiveRank){
        int end=PowerTick+RepeatTicks(id,effectiveRank);
        // Preserve the original save fields and the shared timer across ranks.
        switch(id){
            case "shield": Ledger.shieldReady=end;break;
            case "armor": Ledger.armorReady=end;break;
            case "haste": Ledger.hasteReady=end;break;
            case "ray": Ledger.rayReady=end;break;
            case "bolt": Ledger.boltReady=end;break;
            default: (divineReady??=new())[id]=end;break;
        }
    }

    // A generic release may only commit once, after clearing its reservation.
    // Travel, held summons and resurrection validate their side effects first.
    int CommitSpell(string id,int rank){
        PayMaterial(id);
        int effective=PayCast(id,rank);
        StartSpellCooldown(id,effective);
        return effective;
    }

    bool CommitPointCast(string id,int rank,bool valid,out int effective){
        CancelCast(valid);
        effective=valid?CommitSpell(id,rank):0;
        return valid;
    }
}
