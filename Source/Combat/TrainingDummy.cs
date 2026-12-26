using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

// Use a real building so ordinary attacks, projectile spells and destructive
// blasts all resolve normally, without spawning a combatant or a defeat reward.
public sealed class TrainingDummy : Building
{
    const int Timeout=360;
    int lastTick,impacts;
    float lastDamage,total;
    DamageDef lastType;
    string overlay;

    internal int Impacts=>impacts;
    internal float Total=>total;

    // Sample the worker's result, including building multipliers and rounding.
    // Practice restores only the HP lost to that hit. Prior damage, hostile
    // attacks, environmental hazards and lethal impacts remain consequential.
    public override void PostApplyDamage(DamageInfo dinfo,float totalDamageDealt){
        if(Spawned && Faction==Faction.OfPlayer && dinfo.Instigator is Pawn user &&
            user.Faction==Faction.OfPlayer && dinfo.Def.harmsHealth){
            if(totalDamageDealt>0)
                HitPoints=Mathf.Min(MaxHitPoints,HitPoints+Mathf.RoundToInt(totalDamageDealt));
            int now=GenTicks.TicksGame;
            if(now-lastTick>Timeout || lastTick>now){impacts=0;total=0;}
            lastTick=now;
            lastType=dinfo.Def;
            lastDamage=totalDamageDealt;
            total+=totalDamageDealt;
            impacts++;
            overlay=impacts==1?total.ToString("0.##"):$"{total:0.##}  ({impacts}×)";
        }
        base.PostApplyDamage(dinfo,totalDamageDealt);
    }

    // One short readout per dummy, even for simultaneous missiles. All
    // readings are for the current session and do not need save data.
    public override void DrawGUIOverlay(){
        base.DrawGUIOverlay();
        if(overlay!=null && GenTicks.TicksGame-lastTick<150 && Spawned && !Position.Fogged(Map))
            GenMapUI.DrawThingLabel(this,overlay);
    }
    public override string GetInspectString(){
        var text=base.GetInspectString();
        string reading=lastType==null?"RR_DummyReady".Translate().ToString():
            "RR_DummyLast".Translate(lastDamage.ToString("0.##"),lastType.LabelCap)+"\n"+
            "RR_DummyGroup".Translate(total.ToString("0.##"),impacts);
        return text.NullOrEmpty()?reading:text+"\n"+reading;
    }

    bool CanPractice(Pawn p)=>Spawned && Faction==Faction.OfPlayer && p.Spawned && p.Map==Map &&
        p.Drafted && p.IsPlayerControlled && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent);

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn p){
        foreach(var option in base.GetFloatMenuOptions(p))yield return option;
        if(!CanPractice(p))yield break;
        if(p.kindDef.canMeleeAttack)
            yield return p.CanReach(this,PathEndMode.Touch,Danger.Deadly)
                ?new FloatMenuOption("RR_DummyStrike".Translate(),()=>Practice(p,false))
                :new FloatMenuOption("RR_DummyNoPath".Translate(),null);
        if(p.equipment?.Primary?.def.IsRangedWeapon==true)
            yield return Shot(p)!=null
                ?new FloatMenuOption("RR_DummyShoot".Translate(),()=>Practice(p,true))
                :new FloatMenuOption("RR_DummyNoShot".Translate(),null);
    }

    Verb Shot(Pawn p){
        var verb=p.TryGetAttackVerb(this,false);
        return verb!=null && !verb.IsMeleeAttack && verb.Available() && verb.CanHitTarget(this)?verb:null;
    }
    void Practice(Pawn p,bool ranged){
        if(!CanPractice(p))return;
        var job=JobMaker.MakeJob(ranged?JobDefOf.AttackStatic:JobDefOf.AttackMelee,this);
        if(ranged){
            job.verbToUse=Shot(p);
            if(job.verbToUse==null)return;
            job.maxNumStaticAttacks=1;
            job.endIfCantShootTargetFromCurPos=true;
        }else{
            if(!p.kindDef.canMeleeAttack || !p.CanReach(this,PathEndMode.Touch,Danger.Deadly))return;
            job.maxNumMeleeAttacks=1;
        }
        p.jobs.TryTakeOrderedJob(job,JobTag.Misc);
    }
}
