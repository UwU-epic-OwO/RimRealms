using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    const string RecoveryPool="recoveryDice";
    int fieldReady,boonReady;
    bool standEnabled=true,standPending;
    void ExposeRecoveryFeats(){
        Scribe_Values.Look(ref fieldReady,"rrFieldReady");
        Scribe_Values.Look(ref boonReady,"rrBoonReady");
        Scribe_Values.Look(ref standEnabled,"rrLastStand",true);
        Scribe_Values.Look(ref standPending,"rrStandPending");
    }

    // Only inventory supplies are available. A carried hauling job owns its cargo.
    Thing FieldMedicine(Pawn patient,out int count){
        count=0;
        if(Caster.inventory==null)return null;
        Thing selected=null;
        float lowest=float.MaxValue;
        foreach(var item in Caster.inventory.innerContainer){
            if(item.Destroyed || item.stackCount<=0 || !item.def.IsMedicine ||
                patient?.playerSettings!=null && !MedicalCareUtility.AllowsMedicine(patient.playerSettings.medCare,item.def))continue;
            count+=item.stackCount;
            float potency=item.GetStatValue(StatDefOf.MedicalPotency);
            if(potency<lowest){selected=item;lowest=potency;}
        }
        return selected;
    }
    Hediff_Injury FieldWound(Pawn p){
        if(!CanTreat(p))return null;
        Hediff_Injury best=null;
        foreach(var h in p.health.hediffSet.hediffs){
            if(h is not Hediff_Injury wound || !SafeInjury(wound) || !wound.TendableNow(false))continue;
            if(best==null || wound.BleedRate>best.BleedRate ||
               wound.BleedRate==best.BleedRate && wound.Severity>best.Severity)best=wound;
        }
        return best;
    }
    bool CanTreat(Pawn p)=>p is {Spawned:true,Dead:false} && Caster.Spawned && p.Map==Caster.Map &&
        p.Faction==Caster.Faction && !p.HostileTo(Caster) && p.RaceProps.IsFlesh &&
        (p==Caster || InSight(Caster,p,1.5f)) && WorstWound(p)!=null;
    string FieldLock(string id){
        if(!Ready || CastingSpell || Caster.stances?.stunner.Stunned==true)return "Unavailable";
        if(id=="firstAid" && (Caster.WorkTagIsDisabled(WorkTags.Caring) ||
            !Caster.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)))return "Cannot provide medical care";
        bool boon=id=="recoverVitality";
        int due=boon?boonReady:fieldReady;
        if(due>PowerTick)return "Ready in "+Remaining(due);
        if(!boon)return FieldMedicine(null,out _)==null?"Carry medicine in inventory":null;
        if(Charges(RecoveryPool,10)==0)return "No recovery dice remaining";
        return CanTreat(Caster)?null:"No fresh injuries";
    }
    bool Treat(string id,Pawn patient){
        string feat=id switch{"firstAid"=>"Healer","recoverVitality"=>"Boon of Recovery",_=>null};
        if(feat==null || !Active || !Build.HasFeat(feat) || FieldLock(id)!=null)return false;
        if(id=="recoverVitality"){
            if(patient!=Caster || !CanTreat(Caster) || !HealWounds(patient,Rand.RangeInclusive(1,10)))return false;
            SpendCharge(RecoveryPool,10);
            boonReady=PowerTick+360;
        }else{
            var wound=FieldWound(patient);
            var medicine=FieldMedicine(patient,out _);
            if(wound==null || medicine==null)return false;
            // DoTend would choose a fresh batch including diseases. Tend this injury only.
            float max=medicine.def.GetStatValueAbstract(StatDefOf.MedicalQualityMax);
            float quality=Math.Min(max,TendUtility.CalculateBaseTendQuality(Caster,patient,medicine.def)+.05f*Proficiency);
            wound.Tended(quality,max,0);
            medicine.SplitOff(1).Destroy();
            fieldReady=PowerTick+360;
        }
        CombatFeedback.Play(BattleCue.Heal,patient.DrawPos,patient.Map);
        return true;
    }
    CombatAction FieldAction(string id,string title,string detail){
        bool boon=id=="recoverVitality";
        int count=0;
        if(!boon)FieldMedicine(null,out count);
        return new CombatAction{
            Id=id,Name=title,Kind=TrayKind.Martial,Icon=boon?59:46,
            Count=boon?$"{Charges(RecoveryPool,10)}/10 · d10":$"{count} meds",
            Description=detail+"\nRecharges in 6 seconds."+(boon?"\n"+ChargeForecast(RecoveryPool):""),
            Disabled=FieldLock(id),CanReserve=true,
            Policy="Treat a downed patient or a wound of at least 10 / 6 / 3 damage.",
            Use=()=>{
                if(boon){Treat(id,Caster);return;}
                Find.Targeter.BeginTargeting(new TargetingParameters{
                    canTargetPawns=true,canTargetBuildings=false,canTargetSelf=true,
                    validator=t=>t.Thing is Pawn p && FieldWound(p)!=null && FieldMedicine(p,out _)!=null
                },t=>Treat(id,t.Thing as Pawn));
            }
        };
    }
    IEnumerable<CombatAction> RecoveryFeatActions(){
        if(Build.HasFeat("Healer"))yield return FieldAction("firstAid","Battle Medic",
            $"Tend your own or an adjacent ally’s most heavily bleeding fresh injury. Add {5*Proficiency} percentage points to tend quality, up to the medicine’s limit. Use one dose of the least potent medicine in your inventory allowed by the patient’s care policy.");
        if(!Build.HasFeat("Boon of Recovery"))yield break;
        yield return FieldAction("recoverVitality","Recover Vitality","Spend one recovery die to mend 1d10 points of your own injuries.");
        yield return new CombatAction{
            Id="lastStand",Name="Last Stand",Kind=TrayKind.Reactions,Icon=59,Toggle=true,CanAuto=false,
            Count=!standEnabled?"Off":Charges("lastStand",1)>0?"Ready":"Spent",
            Description="If downed, heal fresh injuries up to half your class hit points. Cannot undo death or regrow limbs.\n"+ChargeForecast("lastStand"),
            Use=()=>standEnabled=!standEnabled
        };
    }
    bool AutoRecoveryFeats(){
        if(!CanAutomate || CastingSpell)return false;
        bool Try(string id,string feat){
            if(!Auto(id) || !Build.HasFeat(feat) || FieldLock(id)!=null)return false;
            if(id=="recoverVitality" && Charges(RecoveryPool,10)==1 && Reserve(id))return false;
            float limit=Mode(id) switch {AutoMode.Cautious=>10,AutoMode.Balanced=>6,_=>3};
            Pawn best=null;
            void Consider(Pawn p){
                if(!CanTreat(p))return;
                var wound=id=="firstAid"?FieldWound(p):WorstWound(p);
                if(wound==null || id=="firstAid" && (FieldMedicine(p,out int count)==null || count==1 && Reserve(id)))return;
                float weight=wound.Severity+(p.Downed?1000:0);
                if(weight>=limit){best=p;limit=weight;}
            }
            Consider(Caster);
            if(id=="firstAid")
                foreach(var offset in GenAdj.AdjacentCells){
                    var cell=Caster.Position+offset;
                    if(cell.InBounds(Caster.Map))Consider(cell.GetFirstPawn(Caster.Map));
                }
            return best!=null && Treat(id,best);
        }
        return Try("firstAid","Healer") || Try("recoverVitality","Boon of Recovery");
    }
    // Resolve after Barbarian recovery and outside the health tracker's downing callback.
    void TickRecoveryFeats(){
        if(!standPending)return;
        standPending=false;
        if(!Caster.Spawned || !Caster.Downed || Caster.Dead || !standEnabled || AutoPaused || LostTraining ||
            !Build.HasFeat("Boon of Recovery") || Charges("lastStand",1)==0)return;
        if(HealWounds(Caster,(Build.HitPoints+1)/2)){
            rescuePending=false;
            SpendCharge("lastStand",1);
            Cue(BattleCue.Heal);
        }
    }
}
