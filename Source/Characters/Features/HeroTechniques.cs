using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Defense, Step and Shift each run for 3 seconds, then recover for 3 seconds.
    int defenseReady,stepReady,shiftReady,indomitableUntil,sneakReady,frenzyReady;
    bool retreat;
    int lastTechniqueTick;
    const string Defense="patientDefense", Step="windStep", Shift="tacticalShift";
    static readonly string[] TechniqueIds={Defense,Step,Shift};

    void ExposeTechniques(){
        Scribe_Values.Look(ref defenseReady,"rrDefenseReady");
        Scribe_Values.Look(ref stepReady,"rrStepReady");
        Scribe_Values.Look(ref shiftReady,"rrShiftReady");
        Scribe_Values.Look(ref indomitableUntil,"rrIndomitable");
        Scribe_Values.Look(ref sneakReady,"rrSneakReady");
        Scribe_Values.Look(ref frenzyReady,"rrFrenzyReady");
        Scribe_Values.Look(ref retreat,"rrRetreat");
    }
    void TickTechniques(){
        TickHunt();
        if(stepReady==0 && shiftReady==0 && defenseReady==0)return;
        int now=PowerTick;
        bool changed=false;
        void Clear(ref int deadline){
            if(deadline-180>lastTechniqueTick && deadline-180<=now)changed=true;
            if(deadline<=now)deadline=0;
        }
        Clear(ref defenseReady);Clear(ref stepReady);Clear(ref shiftReady);
        lastTechniqueTick=now;
        if(changed)Invalidate();
    }
    int TechniqueReady(string id)=>id switch {
        Defense=>defenseReady,Step=>stepReady,_=>shiftReady
    };
    bool KnownTechnique(string id)=>id switch {
        Defense or Step=>Build.Rank(C.Monk)>=2,Shift=>Fighter>=5,_=>false
    };
    static string TechniquePool(string id)=>id switch {
        Defense or Step=>"focus",Shift=>"wind",_=>null
    };
    int TechniqueCapacity(string id)=>HeroCapacity(id==Shift?C.Fighter:C.Monk);
    string TechniqueProblem(string id){
        if(!Ready || !KnownTechnique(id) || Caster.stances?.stunner?.Stunned==true)return "Unavailable.";
        if(id==Step && TorsoArmor)return "Remove torso armor.";
        if(CastingSpell)return "Casting a spell.";
        if(TechniqueReady(id)>PowerTick)return "Ready in "+Remaining(TechniqueReady(id));
        if(TechniquePool(id) is string pool && Charges(pool,TechniqueCapacity(id))==0)return "No uses left.";
        return null;
    }
    bool StartTechnique(string id){
        if(TechniqueProblem(id)!=null)return false;
        if(TechniquePool(id) is string pool && !SpendCharge(pool,TechniqueCapacity(id)))return false;
        int deadline=PowerTick+360;
        switch(id){
            case Defense:defenseReady=deadline;if(HeightenedFocus)GrantTemp(12,"Patient Defense",PowerTick+720);break;
            case Step:stepReady=deadline;break;
            case Shift:shiftReady=deadline;break;
        }
        Invalidate();
        if(id==Defense)Respond(Motion.Guard);
        else SpellBursts.AccentAt(id==Step?Signature.Step:Signature.Shift,Caster);
        return true;
    }
    double TechniqueFactor(string stat,StatNotes notes=null){
        double Term(string name,double factor){notes?.Multiply(name,factor);return factor;}
        if(stat=="MeleeDamageFactor")
            return RecklessActive?Term("Reckless Attack",1.35):1;
        if(stat=="MoveSpeed"){
            double mobility=Term("Unarmored Movement",MobilityBonus());
            if(stepReady>PowerTick+180 && MonkAgile)return Term("Step of the Wind",HeightenedFocus?2:1.75)*mobility;
            if(shiftReady>PowerTick+180)return Term("Tactical Shift",1.5)*mobility;
            return mobility;
        }
        return 1;
    }
    float TechniqueProtection(DamageFamily family=DamageFamily.Unknown){
        float factor=1;
        if(RecklessActive)factor*=1.20f;
        if(defenseReady>PowerTick+180 && (!SuperiorDefense || (family&MonkResists)==0))factor*=.65f;
        if(shiftReady>PowerTick+180)factor*=Fighter>=17?.65f:.85f;
        return factor;
    }
    bool AutoTechnique(){
        if(!Ready || CastingSpell)return false;
        if(AutoMetabolism())return true;
        if(Auto("evade") && Caster.pather.Moving && recentCombat>=0 && PowerTick-recentCombat<=300 &&
            Caster.health.summaryHealth.SummaryHealthPercent<=.30f+.2f*(int)Mode("evade") && TryHero(C.Rogue,evasive:true))return true;
        foreach(var id in TechniqueIds){
            if(!Auto(id) || TechniqueProblem(id)!=null)continue;
            if(TechniquePool(id) is string pool && Reserve(id) && Charges(pool,TechniqueCapacity(id))<=1)continue;
            int mode=(int)Mode(id);
            float health=Caster.health.summaryHealth.SummaryHealthPercent;
            if(recentCombat<0 || PowerTick-recentCombat>300 || health>.30f+.2f*mode)continue;
            if(id is Step or Shift && (!Caster.pather.Moving || stepReady>PowerTick+180 || shiftReady>PowerTick+180))continue;
            if(StartTechnique(id))return true;
        }
        return false;
    }

    int RetryCapacity=>Fighter>=17?3:Fighter>=13?2:1;
    bool TryIndomitable(int margin){
        if(!Ready || Fighter<9 || reactionUntil>PowerTick)return false;
        int left=Charges("indomitable",RetryCapacity);
        if(indomitableUntil<=PowerTick && !(HostileAdventurer && margin<=6) &&
            !Auto("indomitable",margin<=3?1:margin<=6?2:3,left==1))return false;
        if(!SpendCharge("indomitable",RetryCapacity))return false;
        indomitableUntil=0;
        reactionUntil=PowerTick+360;
        SpellBursts.AccentAt(Signature.Indomitable,Caster);
        return true;
    }
    string RetryProblem()=>!Ready || Fighter<9?"Unavailable.":reactionUntil>PowerTick?"Recovering "+Remaining(reactionUntil):
        indomitableUntil>PowerTick?"Armed.":Charges("indomitable",RetryCapacity)==0?"No uses left.":null;

    IEnumerable<CombatAction> TechniqueActions(){
        foreach(var id in TechniqueIds){
            if(!KnownTechnique(id))continue;
            var (name,detail,icon)=id switch {
                Defense=>("Patient Defense",Build.Rank(C.Monk)>=18?"Halve recognized damage except force. Other attacks deal 35% less damage. Costs 1 Focus.":"Take 35% less attack damage. Costs 1 Focus.",30),
                Step=>("Step of the Wind",HeightenedFocus?"Double movement speed along your chosen route. Costs 1 Focus.":"Move 75% faster along your chosen route. Costs 1 Focus.",FeatureArt.Haste),
                _=>("Tactical Shift",Fighter>=17?"Move 50% faster and take 35% less attack damage. Costs 1 Second Wind.":"Move 50% faster and take 15% less attack damage. Costs 1 Second Wind.",29),
            };
            string pool=TechniquePool(id);
            int cap=TechniqueCapacity(id),end=TechniqueReady(id)-180;
            yield return new CombatAction{
                Id=id,Name=name,Kind=TrayKind.Martial,Icon=icon,
                Description=detail+" Duration 3s. Cooldown 6s."+(id==Defense && HeightenedFocus?"\nYou gain 12 temporary HP for 12 seconds.":"")+(pool==null?"":"\n"+ChargeForecast(pool)),
                Count=end>PowerTick?Remaining(end):pool==null?"∞":$"{Charges(pool,cap)}/{cap}",
                CanReserve=pool!=null,Disabled=TechniqueProblem(id),Use=()=>StartTechnique(id),
                Policy="Within 5s of combat at or below 50 / 70 / 90% health."+(id==Defense?"":" Only while moving.")
            };
        }
        if(Fighter>=9)yield return new CombatAction{
            Id="indomitable",Name="Indomitable",Kind=TrayKind.Reactions,Icon=FeatureArt.Armor,
            Description="Arm for 3s. Reroll the next failed save once. Spend 1 use and lock reactions for 6s on the retry.\n"+ChargeForecast("indomitable"),
            Count=indomitableUntil>PowerTick?Remaining(indomitableUntil):$"{Charges("indomitable",RetryCapacity)}/{RetryCapacity}",
            CanReserve=true,Disabled=RetryProblem(),Use=()=>{if(RetryProblem()==null)indomitableUntil=PowerTick+180;},
            Policy="Retry a save missed by up to 3 / 6 / any number of points."
        };
        if(Build.Rank(C.Rogue)>=HeroUnlock(C.Rogue))yield return new CombatAction{
            Id="evade",Name="Evasive Retreat",Kind=TrayKind.Martial,Icon=FeatureArt.Haste,
            Description=$"Move 25% faster and take 30% less attack damage for {Duration(C.Rogue,Build.Rank(C.Rogue))}s. Shares Cunning Action’s 6h cooldown.\n"+RecoveryText,
            Count=heroReady?.ContainsKey(C.Rogue)==true?"0/1":"1/1",Disabled=HeroProblem(C.Rogue),
            Policy="Moving within 5s of combat at or below 50 / 70 / 90% health.",Use=()=>TryHero(C.Rogue,evasive:true)
        };
        if(Build.Rank(C.Paladin)>0)yield return new CombatAction{
            Id="handsOne",Name="Lay on Hands · 1 point",Kind=TrayKind.Martial,Icon=28,
            Description="Heal up to 1 injury point on yourself or an adjacent ally. Shares the Lay on Hands pool and 6s cooldown.\n"+ChargeForecast("hands"),
            Count=$"{Charges("hands",HeroCapacity(C.Paladin))}/{HeroCapacity(C.Paladin)}",
            CanAuto=false,Disabled=HeroProblem(C.Paladin),Use=()=>ActivateHero(C.Paladin,1)
        };
    }

    void OpeningStrike(Pawn victim,ref DamageInfo hit,bool melee,bool critical){
        if(!Active || !Ready || victim.Downed || victim.Dead)return;
        int before=CombatFeedback.SoundSequence;
        disguiseUntil=0;
        if(melee){SongStrike(ref hit);StunningHit(victim,hit.Amount);DisciplineHit(victim);}
        int extra=0;
        if(melee && frenzy && Raging && frenzyReady<=PowerTick && Build.Subclass(C.Barbarian)=="Berserker"){
            extra=3+Build.Rank(C.Barbarian)/3;
            frenzyReady=PowerTick+360;
            Contact(Motion.Frenzy,victim);
        }
        int rogue=Build.Rank(C.Rogue);
        if(sneakAttack && rogue>0 && sneakReady<=PowerTick){
            bool unaware=victim.LastAttackTargetTick<=0 || PowerTick-victim.LastAttackTargetTick>300;
            if(SneakOpening(victim)){
                extra+=3+(rogue+1)/2;
                if(assassinate && unaware && Build.Subclass(C.Rogue)=="Assassin")extra+=4;
                sneakReady=PowerTick+360;
                CunningHit(victim,ref extra);
                OccultSneak(victim,ref extra);
                Contact(Motion.Ambush,victim);
            }
        }
        // Contact already shows the rider. Its pre-armor bonus is not a wound.
        if(extra>0)hit.SetAmount(hit.Amount+extra);
        if(assassinate && Build.Subclass(C.Rogue)=="Assassin"){
            if(openerReady<=PowerTick){
                hit.SetAmount(hit.Amount*1.4f);
                DeathStrike(victim,ref hit);
                if(before==CombatFeedback.SoundSequence)Cue(BattleCue.Strike);
                MartialLabel("Assassinate");
            }
            openerReady=PowerTick+900;
        }
        ChampionHit(victim,ref hit,critical);
    }
}
