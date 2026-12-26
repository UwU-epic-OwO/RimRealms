using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int relentlessDue,volleyPower=8,arcaneChargeEnd,studiedEnd,studiedId,restoreMindDue,smokeDue;
    int openHandMode=1;
    bool adeptPush=true,openHandArmed,empoweredOn=true,restoreMindOn=true;
    void ExposeMartialFinish(){
        Scribe_Values.Look(ref scoutedBuild,"rrScoutedBuild");
        Scribe_Values.Look(ref relentlessDue,"rrRelentlessDue");
        Scribe_Values.Look(ref volleyPower,"rrVolleyPower",8);
        Scribe_Values.Look(ref arcaneChargeEnd,"rrArcaneChargeEnd");
        Scribe_Values.Look(ref studiedEnd,"rrStudiedEnd");
        Scribe_Values.Look(ref studiedId,"rrStudiedId");
        Scribe_Values.Look(ref restoreMindDue,"rrRestoreMindDue");
        Scribe_Values.Look(ref smokeDue,"rrShadowArtsDue");
        Scribe_Values.Look(ref openHandMode,"rrOpenHandMode",1);
        Scribe_Values.Look(ref openHandArmed,"rrOpenHandArmed");
        Scribe_Values.Look(ref adeptPush,"rrAdeptPush",true);
        Scribe_Values.Look(ref empoweredOn,"rrEmpoweredOn",true);
        Scribe_Values.Look(ref restoreMindOn,"rrRestoreMindOn",true);
    }

    // Keep the reserve separate from ordinary dice so a toss or lunge cannot spend it.
    bool RelentlessReady=>Fighter>=15 && BattleMaster && relentlessDue<=PowerTick && DiceLeft==0;
    int DefensiveDice=>RelentlessReady?1:DiceLeft;
    int PrecisionPower=>RelentlessReady?6:DiePower;
    bool SpendManeuver(){
        if(!RelentlessReady)return SpendCharge("dice",DieMax);
        relentlessDue=PowerTick+1800;
        Cue(BattleCue.Guard);
        return true;
    }
    void ArmArcaneCharge(){
        if(PathIs(C.Fighter,15,"Eldritch Knight"))arcaneChargeEnd=PowerTick+360;
    }
    bool ChargeDestination(IntVec3 cell)=>arcaneChargeEnd>PowerTick && ValidMartialUser &&
        !CastingSpell && PathIs(C.Fighter,15,"Eldritch Knight") && Caster.carryTracker?.CarriedThing==null &&
        Caster.Position!=cell && Caster.Position.InHorDistOf(cell,8) && SafeCell(cell) &&
        GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true);
    bool ArcaneCharge(IntVec3 cell){
        if(!ChargeDestination(cell))return false;
        arcaneChargeEnd=0;
        TravelBySpell("chargeBlink",Caster,cell);
        return true;
    }
    internal void StudyMiss(Pawn target){
        if(Fighter<13 || !Ready || target?.Spawned!=true || target.Map!=Caster.Map || target.Dead ||
           target.Downed || !target.HostileTo(Caster))return;
        studiedEnd=PowerTick+360;
        studiedId=target.thingIDNumber;
    }
    void StudiedHit(Pawn target,ref DamageInfo hit){
        if(studiedEnd<=PowerTick || studiedId!=target.thingIDNumber || Fighter<13 || !Ready)return;
        studiedEnd=0;
        hit.SetAmount(hit.Amount*1.25f);
        MoteMaker.ThrowText(target.DrawPos,target.Map,DisplayText.Get("Studied Attacks"));
    }
    bool MartialForceHit(bool melee)=>melee?
        empoweredOn && build?.Rank(C.Monk)>=6 && Caster.equipment?.Primary==null:
        shotMode<ArcaneShots.Length-1 && arcaneShotNext<=PowerTick && PathIs(C.Fighter,7,"Arcane Archer");
    void InspectEnemy(Pawn foe){
        if(!ValidMartialUser || !BattleMaster || Fighter<7 || !MartialEnemy(foe,16) || foe.IsPsychologicallyInvisible())return;
        string defense=foe.GetComp<OriginComp>()?.ResistanceSummary;
        ScoutBuild(foe);
        string hp=string.Format(DisplayText.Get("Health {0}"),foe.health.summaryHealth.SummaryHealthPercent.ToString("P0"));
        Messages.Message(foe.LabelShort+" · "+hp+"\n"+DisplayText.Get(string.IsNullOrEmpty(defense)?"No known resistances.":defense),
            foe,MessageTypeDefOf.NeutralEvent,false);
    }

    bool HeightenedFocus=>build?.Rank(C.Monk)>=10;
    bool RefreshFocus(){
        int max=HeroCapacity(C.Monk);
        if(!ValidMartialUser || max<2 || Charges("focus",max)>=max || !SpendCharge("metabolism",1))return false;
        RestoreCharge("focus");
        Cue(BattleCue.Grace);
        return true;
    }
    void TickMartialFinish(){
        if(restoreMindOn && Caster.MentalState is CombatMind && restoreMindDue<=PowerTick &&
            HeightenedFocus && !AutoPaused && !LostTraining && !Caster.Downed && RemovableMind && CleanTouch(true)){
            restoreMindDue=PowerTick+360;
            Cue(BattleCue.Grace);
        }
    }
    bool AutoMetabolism(){
        if(!Auto("metabolism") || build?.Rank(C.Monk)<2 || Charges("metabolism",1)==0 ||
           Charges("focus",HeroCapacity(C.Monk))>0)return false;
        return Caster.Map.mapPawns.AllPawnsSpawned.Any(p=>MartialEnemy(p,8)) && RefreshFocus();
    }
    bool ShadowDark(IntVec3 cell)=>Caster.Map.glowGrid.PsychGlowAt(cell)==PsychGlow.Dark ||
        PathIs(C.Monk,3,"Warrior of Shadow") && Caster.Map.gasGrid.DensityAt(cell,GasType.BlindSmoke)>0;
    bool ShadowSmoke(){
        if(smokeDue>PowerTick || !ValidMartialUser || CastingSpell || !PathIs(C.Monk,3,"Warrior of Shadow") ||
           !SpendCharge("focus",HeroCapacity(C.Monk)))return false;
        smokeDue=PowerTick+360;
        foreach(var cell in GenRadial.RadialCellsAround(Caster.Position,3,true))
            if(FieldReaches(Caster.Position,cell,Caster.Map))GasUtility.AddGas(cell,Caster.Map,GasType.BlindSmoke,230);
        Cue(BattleCue.Dash);
        return true;
    }
    void OpenHandStrike(Pawn target){
        if(!openHandArmed || !Running(C.Monk) || !PathIs(C.Monk,3,"Warrior of the Open Hand"))return;
        openHandArmed=false;
        if(openHandMode==1)target.stances?.stagger.StaggerFor(180,.35f);
        else if(openHandMode==2)MartialPush(target,Ability.WIS,"Open Hand Technique");
    }
    void MartialPush(Pawn target,Ability stat,string effect){
        if(!target.Spawned || target.Dead || target.Downed || !Caster.Spawned || target.Map!=Caster.Map ||
           target.GetComp<OriginComp>() is not OriginComp other)return;
        var cell=PushDestination(target,2);
        if(cell!=target.Position && !other.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.STR,
            8+Proficiency+SaveMod(stat),effect))Transport(target,cell);
    }
    IntVec3 PushDestination(Pawn p,int distance){
        var diff=p.Position-Caster.Position;
        var step=new IntVec3(Math.Sign(diff.x),0,Math.Sign(diff.z));
        var cell=p.Position;
        for(int n=0;n<distance;n++){
            var next=cell+step;
            if(!next.InBounds(p.Map) || !next.Standable(p.Map) || next.GetFirstPawn(p.Map)!=null ||
                next.GetEdifice(p.Map)!=null || !GenSight.LineOfSight(p.Position,next,p.Map,true))break;
            cell=next;
        }
        return cell;
    }
    IEnumerable<CombatAction> FinishMartialActions(){
        CombatAction Make(C c,string id,string name,int icon,string count,Action use,string disabled=null,bool toggle=false)=>new(){
            Id=id,Name=name,Icon=icon,Count=count,Use=use,Disabled=disabled,Toggle=toggle,CanAuto=false,Kind=TrayKind.Martial,
            Description=ClassCatalog.For(c,build.Subclass(c)).First(x=>x.Name==name).Description
        };
        if(BattleMaster && Fighter>=7)
            yield return Make(C.Fighter,"inspectFoe","Know Your Enemy",FeatureArt.Training,"16",
                ()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                    validator=t=>MartialEnemy(t.Thing as Pawn,16) && !((Pawn)t.Thing).IsPsychologicallyInvisible()},
                    t=>InspectEnemy(t.Pawn),t=>GenDraw.DrawRadiusRing(Caster.Position,16)),ValidMartialUser?null:"Unavailable.");
        if(PathIs(C.Fighter,15,"Eldritch Knight"))
            yield return Make(C.Fighter,"chargeBlink","Arcane Charge",FeatureArt.Haste,arcaneChargeEnd>PowerTick?Remaining(arcaneChargeEnd):"—",
                ()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetLocations=true,canTargetPawns=false,
                    canTargetBuildings=false,validator=t=>ChargeDestination(t.Cell)},t=>ArcaneCharge(t.Cell),t=>GenDraw.DrawRadiusRing(Caster.Position,8)),
                arcaneChargeEnd<=PowerTick?"Use Action Surge first.":!ValidMartialUser || CastingSpell?"Unavailable.":null);
        if(PsiWarrior && Fighter>=7)
            yield return Make(C.Fighter,"adeptPush","Telekinetic Adept",FeatureArt.Attack,adeptPush?"On":"Off",()=>adeptPush=!adeptPush,toggle:true);
        int monk=Build.Rank(C.Monk);
        if(monk<2)yield break;
        int max=HeroCapacity(C.Monk);
        var metabolism=Make(C.Monk,"metabolism","Uncanny Metabolism",FeatureArt.Recovery,$"{Charges("metabolism",1)}/1",
            ()=>RefreshFocus(),!ValidMartialUser?"Unavailable.":Charges("metabolism",1)==0?"No uses left.":Charges("focus",max)>=max?"All Focus available.":null);
        metabolism.CanAuto=true;
        metabolism.Policy="Restore Focus when none remains and a foe is within 8 cells.";
        metabolism.Description+="\n"+ChargeForecast("metabolism");
        yield return metabolism;
        if(monk>=6)
            yield return Make(C.Monk,"empowerHits","Empowered Strikes",FeatureArt.Attack,empoweredOn?"On":"Off",()=>empoweredOn=!empoweredOn,toggle:true);
        if(monk>=10)
            yield return Make(C.Monk,"restoreMind","Self-Restoration",FeatureArt.Recovery,!restoreMindOn?"Off":restoreMindDue>PowerTick?Remaining(restoreMindDue):"On",()=>restoreMindOn=!restoreMindOn,toggle:true);
        if(PathIs(C.Monk,3,"Warrior of Shadow"))
            yield return Make(C.Monk,"shadowSmoke","Shadow Arts",FeatureArt.Armor,smokeDue>PowerTick?Remaining(smokeDue):$"{Charges("focus",max)}/{max}",
                ()=>ShadowSmoke(),!ValidMartialUser || CastingSpell?"Unavailable.":smokeDue>PowerTick?"Recovering":Charges("focus",max)<1?"No uses left.":null);
        if(PathIs(C.Monk,3,"Warrior of the Open Hand")){
            string[] options={"Off","Stagger for 3 seconds","Push up to 2 cells"};
            yield return Make(C.Monk,"openHandMode","Open Hand Technique",FeatureArt.Attack,options[Math.Clamp(openHandMode,0,2)],
                ()=>Find.WindowStack.Add(ChoiceMenu.Create(options.Select((label,i)=>new FloatMenuOption(
                    (i==openHandMode?"✓ ":"")+DisplayText.Get(label),()=>openHandMode=i)).ToList(),"Open Hand Technique")));
        }
    }
}
