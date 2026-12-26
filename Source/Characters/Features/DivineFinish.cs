using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    Thing sacredWeapon;
    Pawn gloryAlly,flareAlly;
    bool gloriousDefense=true;
    int flareReadyEnd,flareWardEnd,doubleEnd,doublePulse,swapReady,doubleMap;
    float flareWard;
    IntVec3 doubleCell;
    bool BladeHeld=>sacredWeapon!=null && sacredWeapon==Caster.equipment?.Primary;
    int FlareMax=>Math.Max(1,SaveMod(Ability.WIS));
    int FlareProtection=>Math.Max(1,9+SaveMod(Ability.WIS));
    int GloryProtection=>Math.Min(75,35+5*Math.Max(1,SaveMod(Ability.CHA)));

    void ExposeDivineFinish(){
        Scribe_References.Look(ref sacredWeapon,"rrConsecratedWeapon");
        Scribe_References.Look(ref gloryAlly,"rrGloryAlly");
        Scribe_References.Look(ref flareAlly,"rrFlareAlly");
        Scribe_Values.Look(ref gloriousDefense,"rrGloryEnabled",true);
        Scribe_Values.Look(ref flareReadyEnd,"rrFlareReady");
        Scribe_Values.Look(ref flareWardEnd,"rrFlareEnd");
        Scribe_Values.Look(ref flareWard,"rrFlareWard");
        Scribe_Values.Look(ref doubleEnd,"rrDoubleEnd");
        Scribe_Values.Look(ref doublePulse,"rrDoublePulse");
        Scribe_Values.Look(ref doubleMap,"rrDoubleMap");
        Scribe_Values.Look(ref doubleCell,"rrDoubleCell");
        Scribe_Values.Look(ref swapReady,"rrDoubleSwap");
    }

    static bool BleedingPatient(Pawn p)=>p.health.hediffSet.hediffs.Any(h=>h is Hediff_Injury && h.BleedRate>0);
    IEnumerable<Pawn> LifeTriage()=>Caster.Map.mapPawns.AllPawnsSpawned
        .Where(p=>Friendly(p) && InSight(Caster,p,8) && p.health.summaryHealth.SummaryHealthPercent<.5f && WorstWound(p)!=null)
        .OrderByDescending(p=>p.Downed).ThenByDescending(BleedingPatient)
        .ThenBy(p=>p.health.summaryHealth.SummaryHealthPercent);
    void PreserveLife(){
        float budget=5*Ordained;
        foreach(var p in LifeTriage().ToArray()){
            float spent=0,scale=BodyMultiplierFor(p);
            // Recheck vanilla health after each small step. Missing parts and disease can
            // keep health below half even when all recoverable damage is gone.
            while(budget>.001f && p.health.summaryHealth.SummaryHealthPercent<.5f && WorstWound(p) is Hediff_Injury wound){
                float amount=Math.Min(Math.Min(.5f,budget)*scale,wound.Severity);
                wound.Heal(amount);
                spent+=amount;budget-=amount/scale;
            }
            if(spent>0)p.GetComp<OriginComp>()?.MartialLabel($"+{spent:0.#} healed");
            if(budget<=.001f)break;
        }
    }

    // A projection has no pawn identity, inventory, faction record or corpse.
    bool DoubleActive=>doubleEnd>PowerTick && Caster.Spawned && doubleMap==Caster.Map.uniqueID &&
        doubleCell.InBounds(Caster.Map) && Ready && PathIs(C.Cleric,3,"Trickery");
    void TrackDouble(){
        // During load readiness and faction may still be settling. Only index
        // the saved source and map here. DoubleAura checks eligibility live.
        if(doubleEnd==0 || !Caster.Spawned || doubleMap!=Caster.Map.uniqueID)return;
        var owners=Caster.Map.GetComponent<PaladinAuras>().Projections;
        if(!owners.Contains(this))owners.Add(this);
    }
    void ForgetDouble(Map map){
        if(doubleEnd!=0)map?.GetComponent<PaladinAuras>()?.Projections.Remove(this);
    }
    void StartDouble(){
        doubleEnd=PowerTick+1800;
        doubleMap=Caster.Map.uniqueID;
        doublePulse=PowerTick;
        doubleCell=Arrivals(Caster.Position,2,false).DefaultIfEmpty(Caster.Position).First();
        TrackDouble();
    }
    double DoubleAura(){
        if(!Caster.Spawned || Caster.Faction!=Faction.OfPlayer || !RimDndMod.Included(Caster))return 1;
        var map=Caster.Map;
        double bonus=1;
        foreach(var source in map.GetComponent<PaladinAuras>().Projections){
            if(!source.doubleCell.InHorDistOf(Caster.Position,4) || source.Caster.Map!=map ||
                !map.mapPawns.FreeColonistsSpawned.Contains(source.Caster) || !source.DoubleActive ||
                !FieldReaches(source.doubleCell,Caster.Position,map))continue;
            if(source.Ordained>=17)return 1.4;
            bonus=1.2;
        }
        return bonus;
    }
    void TickDivineFinish(){
        if(flareReadyEnd!=0 && flareReadyEnd<=PowerTick){flareReadyEnd=0;flareAlly=null;}
        if(doubleEnd==0)return;
        if(!DoubleActive){ForgetDouble(Caster.Map);doubleEnd=0;Invalidate();return;}
        if(doublePulse>PowerTick)return;
        doublePulse=PowerTick+120;
        if(!Caster.Drafted || Caster.WorkTagIsDisabled(WorkTags.Violent) || Caster.stances.stunner.Stunned)return;
        var foe=PrayerEnemies(Caster,10).FirstOrDefault();
        if(foe==null)return;
        doubleCell=Arrivals(foe.Position,1.5f,false).Where(c=>FieldReaches(Caster.Position,c,Caster.Map))
            .DefaultIfEmpty(foe.Position).First();
        PrayerHit(foe,"blessedStrike",RadiantDamage,Ordained>=17?16:8);
    }
    bool CanSwap=>DoubleActive && Ordained>=6 && !CastingSpell && !Caster.stances.stunner.Stunned &&
        swapReady<=PowerTick && doubleCell.InHorDistOf(Caster.Position,12) &&
        Arrivals(doubleCell,1,true).Contains(doubleCell);
    void SwapDouble(){
        if(!CanSwap)return;
        var landing=doubleCell;
        doubleCell=Caster.Position;
        swapReady=PowerTick+360;
        Transport(Caster,landing);
    }
    void DrawDouble(){
        if(flareWardEnd>PowerTick && flareWard>0 && ShowMotion){
            var pos=Caster.DrawPos;
            pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            Stamp(pos,StatusInk.Halo,1.9f,1.9f,PowerTick%360);
        }
        if(doubleEnd<=PowerTick || !VisibleStatus || !DoubleActive || doubleCell.Fogged(Caster.Map))return;
        var center=doubleCell.ToVector3Shifted();
        center.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        Stamp(center,StatusInk.Sigil,1.45f,1.45f,PowerTick%360);
        center.z+=.15f+.045f*Mathf.Sin(PowerTick*.06f);
        SpellPortrait.Draw(Caster,center,Caster.Rotation,SpellPortrait.Echo);
    }

    bool CanProtect(Pawn p,int radius)=>Friendly(p) && InSight(Caster,p,radius);
    Pawn GloryTarget(){
        if(gloryAlly!=null && !gloryAlly.Dead && !gloryAlly.Destroyed)return gloryAlly;
        return Caster.Map.mapPawns.FreeColonistsSpawned.Where(p=>p!=Caster && CanProtect(p,6))
            .OrderBy(p=>p.Position.DistanceToSquared(Caster.Position)).ThenBy(p=>p.thingIDNumber).FirstOrDefault();
    }
    bool FlareFor(Pawn patient,float damage){
        if(!PathIs(C.Cleric,3,"Light") || !CanProtect(patient,9))return false;
        bool manual=flareReadyEnd>PowerTick && flareAlly==patient;
        if(!manual){
            if(flareReadyEnd>PowerTick)return false;
            float hp=patient.health.summaryHealth.SummaryHealthPercent;
            int risk=patient.Downed || hp<.35f || damage>=20?1:hp<.7f || damage>=12?2:damage>=6?3:4;
            if(!Auto("wardingFlare",risk,Charges("wardingFlare",FlareMax)<=1))return false;
            // Keep the last use for someone in immediate danger.
            if(risk>1 && Charges("wardingFlare",FlareMax)==1 && Caster.Map.mapPawns.FreeColonistsSpawned
                .Any(p=>p!=patient && CanProtect(p,9) && (p.Downed || p.health.summaryHealth.SummaryHealthPercent<.35f)))return false;
        }
        if(!SpendCharge("wardingFlare",FlareMax))return false;
        flareReadyEnd=0;flareAlly=null;
        return true;
    }
    void DivineIntervene(ref DamageInfo hit,ref bool absorbed){
        if(!Caster.Spawned || Caster.Faction!=Faction.OfPlayer || hit.Amount<=0 || !hit.Def.ExternalViolenceFor(Caster))return;
        if(flareWardEnd>PowerTick && flareWard>0)BlockImpact(ref hit,ref absorbed,ref flareWard,"Warding Flare");
        if(absorbed || hit.Instigator is not Pawn foe || !foe.Spawned || foe.Map!=Caster.Map || !foe.HostileTo(Caster) ||
            hit.Def.isExplosive || TypedResistance.IsSpellImpact(Caster,hit))return;
        foreach(var source in ReactionSources.For(Caster.Map).Divine){
            var pawn=source.Caster;
            if(pawn.Map!=Caster.Map || !pawn.IsFreeColonist || source.reactionUntil>PowerTick || source.KnightRank<15 && source.Ordained<3 || !source.Ready || pawn.stances.stunner.Stunned ||
               !pawn.Position.InHorDistOf(Caster.Position,9))continue;
            bool glory=source.gloriousDefense && source.KnightRank>=15 && source.Oath==GloryOath && pawn!=Caster &&
                source.CanProtect(Caster,6) && source.GloryTarget()==Caster;
            if(!glory && (foe.Position.Fogged(foe.Map) || !GenSight.LineOfSight(pawn.Position,foe.Position,pawn.Map,true) || !source.FlareFor(Caster,hit.Amount)))continue;
            source.reactionUntil=PowerTick+360;
            hit.SetAmount(hit.Amount*(glory?(100-source.GloryProtection)/100f:.5f));
            SpellBursts.AccentAt(glory?Signature.Glory:Signature.Flash,Caster);
            MartialLabel(glory?"Glorious Defense":"Warding Flare");
            if(glory){
                if(pawn.Position.AdjacentTo8WayOrInside(foe.Position) && !pawn.WorkTagIsDisabled(WorkTags.Violent))
                    source.PrayerHit(foe,"pledgedStrike",RadiantDamage,12);
            }else if(source.Ordained>=6){
                // Apply the initial buffer as part of the flare. Only a later
                // hit can break an already visible ward.
                flareWardEnd=PowerTick+360;
                float limit=source.FlareProtection;
                flareWard=limit-ReduceImpact(ref hit,ref absorbed,limit);
            }
            return;
        }
    }
    void AimProtection(bool glory){
        bool Valid(Pawn p)=>Ready && CanProtect(p,glory?6:9);
        Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetSelf=true,canTargetBuildings=false,
            validator=t=>Valid(t.Thing as Pawn)},t=>{
                if(t.Thing is not Pawn p || !Valid(p))return;
                if(glory)gloryAlly=p==Caster?null:p;
                else {flareAlly=p;flareReadyEnd=PowerTick+360;}
            });
    }
    IEnumerable<CombatAction> DivineFinishActions(){
        if(KnightRank>=14)yield return new CombatAction{
            Id="restoringTouch",Name="Restoring Touch",Kind=TrayKind.Martial,Icon=132,CanAuto=false,
            Description=RestoreTouchText,
            Disabled=HeroProblem(C.Paladin)??(Charges("hands",5*KnightRank)<5?"Requires 5 points.":null),
            Count=$"{Charges("hands",5*KnightRank)}/{5*KnightRank}",
            Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetPawns=true,canTargetSelf=true,canTargetBuildings=false,
                validator=t=>HeroTarget(C.Paladin,t.Thing as Pawn,restoring:true)
            },t=>UseHeroPower(C.Paladin,t.Pawn,restoring:true))
        };
        if(KnightRank>0)yield return new CombatAction{
            Id="handsPoison",Name="Lay on Hands · Purify",Kind=TrayKind.Martial,Icon=132,CanAuto=false,
            Description="Spend 5 points to remove food poisoning and toxic buildup from yourself or an adjacent ally. Shares a 6s cooldown with healing.",
            Disabled=HeroProblem(C.Paladin)??(Charges("hands",5*KnightRank)<5?"Requires 5 points.":null),
            Count=$"{Charges("hands",5*KnightRank)}/{5*KnightRank}",Use=()=>ActivateHero(C.Paladin,-5)
        };
        if(PathIs(C.Cleric,3,"Light"))yield return new CombatAction{
            Id="wardingFlare",Name="Warding Flare",Kind=TrayKind.Reactions,Icon=46,CanReserve=true,
            Description="Choose yourself or an ally within 9 cells. Halve the next direct enemy hit within 6s. Only a trigger spends a use."+
                (Ordained>=6?$"\nA {FlareProtection}-point ward absorbs the remaining blow and lasts 6s.":"")+"\n"+ChargeForecast("wardingFlare"),
            Policy="Intercept hits of 20 / 12 / 6 damage or threats to injured allies. Reserve the last use for critical danger.",
            Count=$"{Charges("wardingFlare",FlareMax)}/{FlareMax}",
            Disabled=!Ready || Charges("wardingFlare",FlareMax)==0?"Unavailable":reactionUntil>PowerTick?Remaining(reactionUntil):null,
            Use=()=>AimProtection(false)
        };
        if(KnightRank>=15 && Oath==GloryOath){
            yield return new CombatAction{
                Id="gloryGuard",Name="Glorious Defense",Kind=TrayKind.Reactions,Icon=FeatureArt.Champion,
                CanAuto=false,Toggle=true,Count=gloriousDefense?"On":"Off",
                Description=$"Reduce a direct hit against your protected ally within 6 cells by {GloryProtection}%. If the attacker is adjacent to you, strike back for 12 radiant damage. Uses your reaction every 6s.",
                Use=()=>gloriousDefense=!gloriousDefense
            };
            yield return new CombatAction{
                Id="gloryAlly",Name="Choose ward",Kind=TrayKind.Reactions,Icon=28,CanAuto=false,
                Description="Select one ally to guard. Choose yourself to protect the nearest colonist automatically.\nProtecting   ·   "+
                    (gloryAlly==null || gloryAlly.Dead?"Nearest":gloryAlly.LabelShort),
                Use=()=>AimProtection(true)
            };
        }
        if(Ordained>=6 && DoubleActive)yield return new CombatAction{
            Id="swapDouble",Name="Trickster's Transposition",Kind=TrayKind.Martial,Icon=62,CanAuto=false,
            Description="Swap places with your double within 12 cells. Its position must be clear. Cooldown 6s.",
            Disabled=CanSwap?null:swapReady>PowerTick?Remaining(swapReady):"Cannot swap here.",Use=SwapDouble
        };
    }
}
