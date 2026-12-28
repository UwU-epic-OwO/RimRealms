using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int rageLimit,deflectUntil;
    internal bool Raging=>Running(C.Barbarian);
    void EndRage()
    {
        if(temporary?.rage==true)temporary=null;
        rageLimit=0;
        if(heroUntil?.Remove(C.Barbarian)==true)Invalidate();
    }
    static string HeroPool(C c)=>c switch {
        C.Barbarian=>"rage",C.Fighter=>"wind",C.Monk=>"focus",C.Cleric=>"channel",
        C.Warlock=>"light",C.Bard=>"inspire",C.Druid=>"shape",C.Paladin=>"hands",_=>null
    };
    static string HeroKey(C c)=>HeroPool(c)??c switch{
        C.Rogue=>"cunning",C.Warlock=>"light",C.Sorcerer=>"scales",_=>"tireless"
    };
    int HeroCapacity(C c)
    {
        int r=Build.Rank(c);
        return c switch {
            C.Barbarian=>r>=17?6:r>=12?5:r>=6?4:r>=3?3:2,
            C.Fighter=>r>=10?4:r>=4?3:2,
            C.Druid=>r>=17?4:r>=6?3:2,
            C.Warlock=>1+r,C.Cleric=>ChannelMax,C.Monk=>r,C.Paladin=>5*r,
            C.Bard=>Math.Max(1,Effects.Mod(Read()?.Scores[(int)Ability.CHA]??10)),
            _=>1
        };
    }
    static string HeroRest(C c)=>c switch{
        C.Barbarian=>" Ends concentration and blocks spells. Activate again to end early. Fighting can extend Rage up to 60s. From rank 15 it lasts 60s immediately.",
        C.Cleric=>" Shares Channel Divinity with Guided Strike.",
        C.Monk=>" Costs 1 Focus.",
        C.Bard=>" Each use returns after 24 hours, or 6 hours from Bard level 5.",
        C.Fighter or C.Druid or C.Paladin or C.Warlock=>"",
        _=>$" Recharges in {HeroHours(c)} hours."
    };
    static string HeroPolicy(C c)=>c switch{
        C.Fighter or C.Paladin or C.Cleric or C.Warlock=>"Heal an eligible injury of at least 10 / 6 / 3 severity. Prioritize the worst wound.",
        C.Ranger=>"Restore rest below 15 / 30 / 45%.",
        C.Bard=>"Inspire an ally who recently attacked a hostile.",
        C.Barbarian=>"Use in close combat within 1.5 / 3 / 5 cells. Never break concentration automatically.",
        _=>"Use against a current hostile threat within 1.5 / 3 / 5 cells."
    };
    CombatAction EndRageAction()=>new(){
        Id="endRage",Name="End Rage",Kind=TrayKind.Martial,Icon=16+(int)C.Barbarian,
        Count=Remaining(heroUntil[C.Barbarian]),Description="End Rage immediately.",CanAuto=false,
        Disabled=HeroProblem(C.Barbarian),Use=()=>{if(Raging)ActivateHero(C.Barbarian);}
    };
    IEnumerable<CombatAction> HeroActions()
    {
        foreach(var action in HuntActions())yield return action;
        foreach(var c in HeroClasses){
            int rank=Build.Rank(c);
            if(rank<HeroUnlock(c)||!HeroAvailable(c,Build.Subclass(c)))continue;
            bool stop=c==C.Barbarian && Raging;
            var pool=HeroPool(c);
            int cap=HeroCapacity(c);
            string count=pool==null?(heroReady?.ContainsKey(c)==true?"0/1":"1/1"):$"{Charges(pool,cap)}/{cap}";
            string variant=HeroVariant(c,Build.Subclass(c));
            yield return new CombatAction{
                Id=HeroKey(c),Name=c==C.Paladin?"Lay on Hands · 5 points":HeroName(c),Kind=TrayKind.Martial,
                Description=HeroDescription(c,rank)+(variant==""?"":"\n"+variant)
                    +(pool==null?"\n"+RecoveryText:"\n6s cooldown. "+ChargeForecast(pool)),
                Icon=c switch {C.Paladin=>28,C.Fighter=>29,C.Monk=>30,C.Druid=>31,_=>16+(int)c},
                Count=stop?Remaining(heroUntil[c]):count,Disabled=stop?"Already active.":HeroProblem(c)??(c==C.Paladin && Charges("hands",cap)<5?"Requires 5 points.":null),
                Use=()=>{if(c!=C.Barbarian || !Raging)ActivateHero(c);},
                CanReserve=pool!=null,Policy=HeroPolicy(c)
            };
        }
    }
    static Pawn RecentTarget(Pawn pawn)
    {
        if(pawn.LastAttackTargetTick<=0 || PowerTick-pawn.LastAttackTargetTick>300)return null;
        if(pawn.LastAttackedTarget.Thing is Pawn p && p.Spawned && !p.Downed && !p.Dead &&
            p.Map==pawn.Map && pawn.HostileTo(p))return p;
        return null;
    }
    void AutoHero()
    {
        if(!Ready || CastingSpell)return;
        if(Auto("huntersMark") && MarkPrey(RecentTarget(Caster),true))return;
        foreach(var c in HeroClasses){
            string id=HeroKey(c);
            if(!Auto(id) || HeroProblem(c)!=null || Running(c))continue;
            if(HeroPool(c)!=null && Reserve(id) && Charges(id,HeroCapacity(c))<=1)continue;
            int setting=(int)Mode(id);
            Pawn target=null;
            if(c is C.Paladin or C.Warlock or C.Cleric or C.Fighter){
                float worst=setting==1?10:setting==2?6:3;
                foreach(var pawn in Caster.Map.mapPawns.FreeColonistsSpawned){
                    if(c==C.Fighter && pawn!=Caster)continue;
                    if(!HeroTarget(c,pawn))continue;
                    float wound=WorstWound(pawn)?.Severity??0;
                    if(wound>=worst){worst=wound;target=pawn;}
                }
                if(target==null)continue;
            }else if(c==C.Bard){
                foreach(var pawn in Caster.Map.mapPawns.FreeColonistsSpawned)
                    if(HeroTarget(c,pawn)&&RecentTarget(pawn)!=null && PowerTick-pawn.LastAttackTargetTick<=setting*100){target=pawn;break;}
                if(target==null)continue;
            }else if(c==C.Ranger){
                if(Caster.needs.rest==null || Caster.needs.rest.CurLevel>=setting*.15f)continue;
            }else{
                if(c==C.Barbarian && !FocusFree)continue;
                var foe=RecentTarget(Caster);
                if(foe==null || !Caster.Position.InHorDistOf(foe.Position,setting==1?1.5f:setting==2?3f:5f))continue;
            }
            if(c==C.Paladin && Charges(id,HeroCapacity(c))<(Reserve(id)?6:5))continue;
            if(TryHero(c,target,(c==C.Warlock) && Reserve(id)?Charges(id,HeroCapacity(c))-1:5))return;
        }
    }
    CombatAction DeflectAction()=>new(){
        Id="deflect",Name="Deflect Attacks",Kind=TrayKind.Reactions,Icon=30,
        Description=Build.Rank(C.Monk)>=13?$"For 3s, deflect up to {DeflectPower} damage from the next physical or energy attack. A successful block uses the 6s reaction recovery.":$"For 3s, deflect up to {DeflectPower} damage from the next physical hit. A successful block uses the 6s reaction recovery.",
        Policy=Build.Rank(C.Monk)>=13?"Deflect physical or energy attacks of at least 20 / 12 / 8 damage.":"Deflect physical blows of at least 20 / 12 / 8 damage.",Count=deflectUntil>PowerTick?Remaining(deflectUntil):"∞",
        Disabled=!Ready?"Unavailable":Math.Max(reactionUntil,deflectReady)>PowerTick?"Recovering "+Remaining(Math.Max(reactionUntil,deflectReady)):
            deflectUntil>PowerTick?"Guarding":null,
        Use=()=>{if(Ready && reactionUntil<=PowerTick && deflectReady<=PowerTick){deflectUntil=PowerTick+180;Cue(BattleCue.Guard);}}
    };
    bool Deflect(ref DamageInfo hit,DamageFamily family=DamageFamily.Unknown)
    {
        if(!Ready || Build.Rank(C.Monk)<3 || reactionUntil>PowerTick || deflectReady>PowerTick ||
            hit.Amount<=0)return false;
        bool energy=(family&(MonkEnergy|DamageFamily.Force))!=0;
        if(energy ? Build.Rank(C.Monk)<13 || hit.Instigator==null :
            hit.Def.armorCategory!=DamageArmorCategoryDefOf.Sharp && hit.Def.armorCategory?.defName!="Blunt")return false;
        if(deflectUntil<=PowerTick){
            if(hit.Instigator is not Pawn attacker || !attacker.HostileTo(Caster) || hit.Amount<8)return false;
            int threshold=hit.Amount>=20?1:hit.Amount>=12?2:3;
            if(HostileAdventurer){
                if(!attacker.Spawned || attacker.Map!=Caster.Map || !AdventurerFoe(attacker) ||
                    Caster.stances.stunner.Stunned || threshold>EnemyTuning.Activity+1)return false;
            }else if(!Auto("deflect",threshold))return false;
        }
        deflectUntil=0;deflectReady=reactionUntil=PowerTick+360;
        float blocked=Math.Min(hit.Amount,DeflectPower);
        hit.SetAmount(hit.Amount-blocked);
        Respond(Motion.Turn,hit.Instigator,glancing:hit.Amount>0);
        MartialLabel($"Deflected {blocked:0.#}");
        return true;
    }
}
