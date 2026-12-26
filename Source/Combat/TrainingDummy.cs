using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

// Only the defenses persist. Never register a practice victim with the map,
// pawn generation, relationships, combat XP or injury/death hooks.
public sealed class TrainingDummy : Building
{
    const int Timeout=360;
    static ThingDef trainingDef;
    internal static List<Thing> Installed(Map map)=>
        map.listerThings.ThingsOfDef(trainingDef??=ThingDef.Named("RimRealms_TrainingDummy"));
    internal static bool OnRange(Pawn source,Map map)=>source?.Faction==Faction.OfPlayer && Installed(map).Count!=0;
    int lastTick,impacts;
    float lastDamage,total;
    DamageDef lastType;
    string overlay;
    string lastSave;
    PracticeTorso torso;
    int lastSaveTick;
    internal readonly DummyDefenses Defenses=new();
    internal bool Simulates(Pawn source)=>Defenses.creature && Spawned && Faction==Faction.OfPlayer &&
        source!=null && source.Faction==Faction.OfPlayer;

    public override void ExposeData(){
        base.ExposeData();
        Defenses.ExposeData();
    }

    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var gizmo in base.GetGizmos())yield return gizmo;
        if(Faction==Faction.OfPlayer)yield return new Command_Action{
            defaultLabel="RR_DummySetup".Translate(),defaultDesc="RR_DummySetupHelp".Translate(),
            icon=TexButton.OpenInspectSettings,action=()=>Find.WindowStack.Add(new DummyWindow(this))
        };
    }

    internal void ClearReadings(){
        total=lastDamage=0;impacts=0;lastType=null;lastSave=overlay=null;
    }

    void PrepareReading(){
        int now=GenTicks.TicksGame;
        if(now-lastTick>Timeout || now<lastTick)ClearReadings();
        lastTick=now;
    }

    internal void SaveResult(SaveRoll roll){
        // A hold or a completely negated spell has no subsequent damage event.
        PrepareReading();
        lastType=null;
        lastSaveTick=lastTick;
        lastSave="RR_DummySave".Translate(Defenses.Name(roll.ability),roll.die,
            roll.modifier.ToString("+0;-0;+0"),roll.dc,(roll.Passed?"RR_DummyPass":"RR_DummyFail").Translate());
        overlay=RimDndMod.Settings.showSaveText?lastSave:null;
        if(RimDndMod.Settings.showSaveHistory)SaveHistory.Current?.Record(roll);
    }

    // Sample the strike before DamageWorker applies structural multipliers or
    // clips the number to remaining building HP. This is one uniform armor layer.
    public override void PreApplyDamage(ref DamageInfo dinfo,out bool absorbed){
        if(dinfo.Instigator is Pawn user && Simulates(user) && dinfo.Def.harmsHealth){
            absorbed=true;
            Measure(user,dinfo);
            return;
        }
        base.PreApplyDamage(ref dinfo,out absorbed);
    }

    internal float Measure(Pawn user,DamageInfo hit){
        user.GetComp<OriginComp>()?.PracticeModifiers(this,ref hit);
        float amount=hit.Amount;
        var type=hit.Def;
        if(!hit.IgnoreArmor && amount>0 && type.armorCategory!=null && ExtendedArmor.Enabled){
            amount=(torso??=new PracticeTorso(Defenses)).Measure(this,hit,ref type);
            Record(type,amount);
            return amount;
        }
        float rating=Defenses.Armor(type.armorCategory?.armorRatingStat);
        // With no apparel, vanilla reads the pawn only for the discarded metal
        // effect flag. It never wears the attacker's gear or rolls their armor.
        if(rating>0 && !hit.IgnoreArmor)
            MageArmor.Roll(ref amount,hit.ArmorPenetrationInt,rating,null,ref type,user,out _);
        Record(type,amount);
        return amount;
    }

    void Record(DamageDef type,float damage){
        PrepareReading();
        if(lastTick!=lastSaveTick)lastSave=null;
        lastType=type;
        lastDamage=damage;
        total+=damage;
        impacts++;
        overlay=impacts==1?total.ToString("0.##"):$"{total:0.##}  ({impacts}×)";
    }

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
            Record(dinfo.Def,totalDamageDealt);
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
        string reading=Defenses.Summary;
        if(lastType!=null)reading+="\n"+"RR_DummyLast".Translate(lastDamage.ToString("0.##"),lastType.LabelCap);
        if(impacts>0)reading+="\n"+"RR_DummyGroup".Translate(total.ToString("0.##"),impacts);
        if(lastSave!=null)reading+="\n"+lastSave;
        else if(impacts==0)reading+="\n"+"RR_DummyReady".Translate();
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
