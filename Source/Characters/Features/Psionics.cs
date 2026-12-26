using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool linkGranted,bladesEnabled=true;
    int fieldUntil,strikeUntil,strikeDue,bladeDue,rendUntil,rendDue;
    bool PsiWarrior=>PathIs(C.Fighter,3,"Psi Warrior");
    int FieldRange=>Fighter>=15?20:10;
    bool Soulknife=>PathIs(C.Rogue,3,"Soulknife");
    int DiceLimit=>2*Proficiency;
    int FieldPower=>16+Fighter+Math.Max(0,SaveMod(Ability.INT));
    int StrikePower=>7+Fighter/2+Math.Max(0,SaveMod(Ability.INT));
    int BladePower=>8+Build.Rank(C.Rogue)/2;
    bool Sensitive=>Caster.GetStatValue(StatDefOf.PsychicSensitivity)>0f;
    void ExposePsionics(){
        Scribe_Values.Look(ref linkGranted,"rrPsylinkGranted");
        Scribe_Values.Look(ref bladesEnabled,"rrBlades",true);
        Scribe_Values.Look(ref bulwarkDue,"rrBulwarkDue");
        Scribe_Values.Look(ref fieldUntil,"rrPsiField");
        Scribe_Values.Look(ref strikeUntil,"rrPsiStrike");
        Scribe_Values.Look(ref strikeDue,"rrPsiStrikeDue");
        Scribe_Values.Look(ref bladeDue,"rrPsiBladeDue");
        Scribe_Values.Look(ref rendUntil,"rrRendMind");
        Scribe_Values.Look(ref rendDue,"rrRendMindDue");
    }
    // Committed builds only. Never grant during a preview, replace an implant or
    // regenerate a link that was lost after the character took their subclass.
    void EnsurePsylink(){
        if(linkGranted || !ModsConfig.RoyaltyActive || !(PsiWarrior || Soulknife) ||
           !(CanAdvance || HostileAdventurer && Caster.Spawned) || HasForm || Caster.psychicEntropy==null)return;
        if(Caster.GetPsylinkLevel()>0){linkGranted=true;return;}
        if(!Sensitive || Caster.health.hediffSet.GetBrain()==null)return;
        Caster.ChangePsylinkLevel(1,false);
        linkGranted=Caster.GetPsylinkLevel()>0;
    }
    Pawn_PsychicEntropyTracker Heat=>ModsConfig.RoyaltyActive?Caster.psychicEntropy:null;
    float HeatCost(int cost)=>cost*Caster.GetStatValue(StatDefOf.PsychicEntropyGain);
    string PsiProblem(int cost){
        if(!Ready || Caster.stances?.stunner?.Stunned==true)return "Unavailable";
        if(!Sensitive)return "No psychic sensitivity";
        if(Heat is not { } h)return Charges("psionic",DiceLimit)>0?null:"No psionic dice left";
        if(Caster.GetPsylinkLevel()<1)return "Requires a psylink";
        // Respect the hard limit for automatic attacks even if a player allows overload.
        return h.EntropyValue+HeatCost(cost)>h.MaxEntropy || h.WouldOverflowEntropy(cost)?"Not enough neural heat capacity":null;
    }
    bool SpendPsi(int cost){
        if(PsiProblem(cost)!=null)return false;
        return Heat is { } h?h.TryAddEntropy(cost,Caster,true,false):SpendCharge("psionic",DiceLimit);
    }
    bool LastPsi(int cost)=>Heat is { } h?h.EntropyValue+2*HeatCost(cost)>h.MaxEntropy:Charges("psionic",DiceLimit)<=1;
    CombatAction PsiAction(string id,string name,int icon,int cost,int until,int due,string text,string policy,Action arm){
        bool guard=id=="psiField";
        var h=Heat;
        string resource=h!=null?$"{HeatCost(cost):0.#} neural heat. Cooling {h.RecoveryRate:0.##}/s.":
            "1 shared psionic die. Each returns after 6 colony hours.";
        string Problem()=>due>PowerTick?"Recovering "+Remaining(due):until>PowerTick?"Ready for "+Remaining(until):PsiProblem(cost);
        return new CombatAction{
            Id=id,Name=name,Kind=guard?TrayKind.Reactions:TrayKind.Martial,Icon=icon,
            Description=text+"\nManual  ·  Watch for 6 seconds. Pay only on a qualifying hit.\nCost  ·  "+resource,
            Count=h!=null?$"{Math.Max(0,h.MaxEntropy-h.EntropyValue):0} free":$"{Charges("psionic",DiceLimit)}/{DiceLimit}",
            Disabled=Problem(),CanReserve=true,Policy=policy,Use=()=>{if(Problem()==null){arm();Cue(BattleCue.Focus);}}
        };
    }
    IEnumerable<CombatAction> PsionicActions(){
        if(PsiWarrior){
            if(Fighter>=15)yield return BulwarkAction();
            yield return PsiAction("psiField","Protective Field",30,8,fieldUntil,reactionUntil,
                $"Block up to {FieldPower} damage from a hostile physical hit on you or an ally in sight within {FieldRange} cells. Reaction recovery 6s.",
                "Block hits of at least 24 / 14 / 8 damage.",()=>fieldUntil=PowerTick+360);
            yield return PsiAction("psiStrike","Psionic Strike",49,6,strikeUntil,strikeDue,
                $"Deal {StrikePower} extra force damage on a weapon hit within 12 cells. Recovery 6s.",
                "Strike targets at or above 70 / 35 / 0% health.",()=>strikeUntil=PowerTick+360);
        }
        if(!Soulknife)yield break;
        yield return new CombatAction{Id="psychicBlades",Name="Psychic Blades",Icon=51,Kind=TrayKind.Martial,
            Toggle=true,CanAuto=false,Count=bladesEnabled?"On":"Off",Use=()=>bladesEnabled=!bladesEnabled,
            Description=$"While empty-handed, your melee hits deal {BladePower} extra psychic damage once per second. Requires psychic sensitivity. No cost."};
        if(Build.Rank(C.Rogue)>=17)
            yield return PsiAction("rendMind","Rend Mind",55,12,rendUntil,rendDue,
                "Your next psychic blade can stun a foe for 3s. Intelligence save negates. Recovery 12s.",
                "Target foes at or above 70 / 35 / 0% health.",()=>rendUntil=PowerTick+360);
    }
    // Use one protection per impact. Check the victim first, then nearby allies.
    void ProtectWithPsi(ref DamageInfo hit){
        if(!Caster.Spawned || Caster.Faction!=Faction.OfPlayer && !HostileAdventurer || hit.Amount<=0 || hit.Def.isExplosive ||
           hit.Def.armorCategory?.defName is not ("Sharp" or "Blunt") || TypedResistance.IsSpellImpact(Caster,hit) ||
           hit.Instigator is not Pawn enemy || !enemy.HostileTo(Caster))return;
        if(TryField(Caster,ref hit) || HostileAdventurer)return;
        foreach(var other in ReactionSources.For(Caster.Map).Psi)
            if(other!=this && other.Caster.Map==Caster.Map && other.Caster.IsFreeColonist && other.TryField(Caster,ref hit))return;
    }
    bool TryField(Pawn target,ref DamageInfo hit){
        if(!PsiWarrior || reactionUntil>PowerTick || !Ready || !InSight(Caster,target,FieldRange))return false;
        if(fieldUntil<=PowerTick && !(HostileAdventurer && hit.Amount>=14) && (hit.Amount<8 || !Auto("psiField",hit.Amount>=24?1:hit.Amount>=14?2:3,LastPsi(8))))return false;
        if(!SpendPsi(8))return false;
        fieldUntil=0;reactionUntil=PowerTick+360;
        float blocked=Math.Min(FieldPower,hit.Amount);
        hit.SetAmount(hit.Amount-blocked);
        SpellBursts.AccentAt(Signature.Mind,target);
        target.GetComp<OriginComp>()?.MartialLabel($"Field  −{blocked:0.#}");
        return true;
    }
    void PsiHit(Pawn target,bool melee){
        if(!(Soulknife || PsiWarrior) || !Ready || !Sensitive || Caster.stances.stunner.Stunned)return;
        int Threshold()=>target.health.summaryHealth.SummaryHealthPercent switch{>=.7f=>1,>=.35f=>2,_=>3};
        if(Soulknife && melee && bladesEnabled && bladeDue<=PowerTick && Caster.equipment?.Primary==null && !HasForm){
            bladeDue=PowerTick+60;
            SpellBursts.AccentAt(Signature.PsychicBlade,target,Caster);
            var result=SpellHit(target,"psychicBlade",new DamageInfo(DamageDefOf.Blunt,BladePower,.6f,-1,Caster));
            if(!target.Spawned || target.Dead || target.Downed)return;
            if(Build.Rank(C.Rogue)>=17 && result.totalDamageDealt>0 && rendDue<=PowerTick &&
               target.stances?.stunner?.Stunned==false && target.GetComp<OriginComp>() is { } victim &&
               (rendUntil>PowerTick || Auto("rendMind",Threshold(),LastPsi(12))) && SpendPsi(12)){
                rendUntil=0;rendDue=PowerTick+720;
                if(!victim.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.INT,8+Proficiency+SaveMod(Ability.DEX),"Rend Mind"))
                    victim.ApplyControl(Condition.Stunned,180,Caster);
                if(target.stances?.stunner?.Stunned==true)SpellBursts.AccentAt(Signature.Stun,target,audible:false);
            }
        }
        if(!PsiWarrior || strikeDue>PowerTick || !InSight(Caster,target,12) ||
           strikeUntil<=PowerTick && !(HostileAdventurer && AdventurerFoe(target)) && !Auto("psiStrike",Threshold(),LastPsi(6)) || !SpendPsi(6))return;
        strikeUntil=0;strikeDue=PowerTick+360;
        SpellBursts.AccentAt(Signature.PsiStrike,target);
        SpellHit(target,"psiStrike",new DamageInfo(DamageDefOf.Blunt,StrikePower,.5f,-1,Caster));
        if(Fighter>=7 && adeptPush)MartialPush(target,Ability.INT,"Telekinetic Adept");
    }
}
