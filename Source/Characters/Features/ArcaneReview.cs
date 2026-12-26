using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int lastSongContact=-3601,valorDie;
    bool counterSong=true,tides=true,balance=true,bendLuck,majestic=true,beguiling=true,valorDamage=true;
    int BardDie=>Build.Rank(C.Bard) switch {>=15=>12,>=10=>10,>=5=>8,_=>6};
    void ExposeArcaneReview(){
        ExposeCasterFinish();
        Scribe_Values.Look(ref lastSongContact,"rrSongContact",-3601);
        Scribe_Values.Look(ref valorDie,"rrValorDie");
        Scribe_Values.Look(ref counterSong,"rrCounterSong",true);
        Scribe_Values.Look(ref tides,"rrChaosTides",true);
        Scribe_Values.Look(ref balance,"rrClockworkBalance",true);
        Scribe_Values.Look(ref bendLuck,"rrBendLuck");
        Scribe_Values.Look(ref majestic,"rrMajestic",true);
        Scribe_Values.Look(ref beguiling,"rrBeguiling",true);
        Scribe_Values.Look(ref valorDamage,"rrValorDamage",true);
    }
    void ArcaneContact(){
        if(build==null || !Active || LostTraining)return;
        bool dance=BardFeature("Dance",6);
        if(!dance && build.Rank(C.Bard)<18)return;
        int idle=PowerTick-lastSongContact;
        lastSongContact=PowerTick;
        if(idle<3600 || !Ready)return;
        if(dance && !AutoPaused)
            foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned)
                if(p.Faction==Caster.Faction && !p.Downed && p.RaceProps.Humanlike && (p==Caster || InSight(Caster,p,10)))
                    InspireMovement(p);
        if(build.Rank(C.Bard)<18)return;
        int missing=Math.Min(2,HeroCapacity(C.Bard))-SongLeft;
        if(missing<=0)return;
        RestoreCharge("inspire",missing);
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Inspiration +"+missing));
    }
    void ValorStrike(ref DamageInfo hit){
        if(valorDie<=0 || inspiredUntil<=PowerTick || !Ready || hit.Weapon?.IsWeapon!=true)return;
        int extra=Rand.RangeInclusive(1,valorDie);
        hit.SetAmount(hit.Amount+extra);
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Valor +"+extra));
    }
    bool ArcaneReaction=>Ready && !AutoPaused && !Raging && reactionUntil<=PowerTick &&
        Caster.stances?.stunner?.Stunned!=true;

    void ArcaneGuard(ref DamageInfo hit,ref bool absorbed){
        if(!Active || absorbed || hit.Amount<12 || !DirectImpact(hit) || hit.Instigator is not Pawn foe ||
           !foe.Spawned || foe.Map!=Caster.Map || !foe.HostileTo(Caster) || !ArcaneReaction)return;
        if(majestic && BardFeature("Glamour",14) && InSight(Caster,foe,12) && foe.GetComp<OriginComp>() is OriginComp attacker){
            reactionUntil=PowerTick+360;
            if(!attacker.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CHA,
                8+Proficiency+SaveMod(Ability.CHA),"Unbreakable Majesty")){
                hit.SetAmount(0);
                absorbed=true;
                SpellBursts.AccentAt(Signature.Majesty,Caster);
            }
            return;
        }
        if(beguiling && Patron("Archfey",10) && hit.Amount>=20 && SpendCharge("beguilingDefense",1)){
            reactionUntil=PowerTick+360;
            hit.SetAmount(hit.Amount*.5f);
            feyAttacker=foe;
            feyRebuke=hit.Amount;
            SpellBursts.AccentAt(Signature.Fey,Caster);
        }
    }

    // One helper per failed save. The original die and the intervention stay in the same history row.
    void ArcaneRescue(SaveRoll roll){
        if(!Caster.Spawned || Caster.Dead || roll.Passed)return;
        int needed=roll.dc-roll.modifier-roll.proficiency;
        if(Peerless(roll,needed-roll.die))return;
        if(needed>20 && needed-roll.die>6)return;
        if(TrySaveAid(roll,true,needed))return;
        if(Caster.Faction==null)return;
        foreach(var other in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(other==Caster || other.GetComp<OriginComp>() is not OriginComp helper || !helper.Active ||
                !InSight(other,Caster,10))continue;
            if(helper.TrySaveAid(roll,false,needed,Caster))return;
        }
    }
    bool TrySaveAid(SaveRoll roll,bool self,int needed,Pawn recipient=null){
        if(!Active || !Ready || AutoPaused)return false;
        if(self && tides && needed<=20 && PathIs(C.Sorcerer,3,"Wild Magic") && SpendCharge("tides",1)){
            SaveSecondChance(roll,"Tides of Chaos");
            SpellBursts.AccentAt(Signature.Tides,Caster);
            return true;
        }
        if(!ArcaneReaction)return false;
        bool singing=false;
        if(counterSong && Build.Rank(C.Bard)>=7 && roll.ability==Ability.WIS && needed<=20 && !Silenced &&
            Caster.health.capacities.GetLevel(PawnCapacityDefOf.Talking)>=.25f){
            SaveSecondChance(roll,"Countercharm");
            singing=true;
        }else if(balance && needed<=10 && PathIs(C.Sorcerer,3,"Clockwork") && SpendCharge("restoreBalance",Proficiency)){
            roll.effect+=$" · Restore Balance ({roll.die} → 10)";
            roll.die=10;
        }else if(!self && bendLuck && roll.die<20 && needed-roll.die<=4 && PathIs(C.Sorcerer,6,"Wild Magic") && SpendCharge("sorcery",Sorcerer)){
            int bonus=Rand.RangeInclusive(1,4);
            roll.effect+=" · Bend Luck +"+bonus;
            roll.modifier+=bonus;
        }else if(!CosmicOmen(roll,needed-roll.die))return false;
        reactionUntil=PowerTick+360;
        SpellBursts.AccentAt(singing?Signature.CounterSong:Signature.Aid,recipient??Caster,Caster);
        return true;
    }
    static void SaveSecondChance(SaveRoll roll,string name){
        int other=Rand.RangeInclusive(1,20);
        roll.effect+=$" · {name} ({roll.die}/{other})";
        roll.die=Math.Max(roll.die,other);
    }
    IEnumerable<CombatAction> ArcaneReviewActions(){
        CombatAction Toggle(string id,string name,int icon,string description,bool on,Action flip,string pool=null,int cap=1)=>new(){
            Id=id,Name=name,Kind=id=="valorDamage"?TrayKind.Martial:TrayKind.Reactions,Icon=icon,Toggle=true,CanAuto=false,Use=flip,
            Count=!on?"Off":pool==null?"On":$"{Charges(pool,cap)}/{cap}",
            Description=description+(pool==null?"":"\n"+ChargeForecast(pool))
        };
        foreach(var action in CasterFinishActions())yield return action;
        if(Build.Rank(C.Bard)>=7)
            yield return Toggle("counterSong","Countercharm",FeatureArt.Book,"Use your reaction to reroll a failed Wisdom save for yourself or a visible ally within 10 cells. Keep the higher die. Requires speech.",counterSong,()=>counterSong=!counterSong);
        if(BardFeature("Valor",3))
            yield return Toggle("valorDamage","Combat Inspiration",FeatureArt.Attack,$"Your Inspiration also adds 1d{BardDie} damage to each weapon hit while the recipient remains inspired.",valorDamage,()=>valorDamage=!valorDamage);
        if(BardFeature("Glamour",14))
            yield return Toggle("majestic","Unbreakable Majesty",FeatureArt.Armor,"React to a direct hit of 12 or more from a visible foe within 12 cells. A failed Charisma save negates the hit.",majestic,()=>majestic=!majestic);
        if(Patron("Archfey",10))
            yield return Toggle("beguilingDefense","Beguiling Defenses",FeatureArt.Armor,"React to a direct hostile hit of 20 or more by halving the damage. Reflect the prevented damage as psychic damage and step up to 8 cells away.",beguiling,()=>beguiling=!beguiling,"beguilingDefense");
        if(PathIs(C.Sorcerer,3,"Clockwork"))
            yield return Toggle("restoreBalance","Restore Balance",FeatureArt.Recovery,"Use a reaction to turn a failed saving die into a 10 when that will rescue you or a visible ally within 10 cells.",balance,()=>balance=!balance,"restoreBalance",Proficiency);
        if(PathIs(C.Sorcerer,3,"Wild Magic"))
            yield return Toggle("tides","Tides of Chaos",48,"Roll a failed save again and keep the higher die.",tides,()=>tides=!tides,"tides");
        if(PathIs(C.Sorcerer,6,"Wild Magic"))
            yield return Toggle("bendLuck","Bend Luck",60,"Spend a reaction and 1 Sorcery Point to add 1d4 to a visible ally's saving throw within 10 cells when they fail by 4 or less.",bendLuck,()=>bendLuck=!bendLuck,"sorcery",Sorcerer);
    }
}
