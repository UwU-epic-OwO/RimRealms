using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ReviewSave(bool reload,Action<bool,string> check){
        if(!reload){
            build=new Progression{XP=355000};
            Read();
            for(int n=1;n<=20;n++){
                string feat=n switch{4=>"Durable",8=>"Healer",19=>"Boon of Recovery",_=>""};
                if(!Advance(C.Monk,n==1?Progression.Trainings(C.Monk)[0]:"","",n==3?"Warrior of Mercy":"",null,feat))
                    throw new Exception("Mercy "+n);
            }
            fieldReady=PowerTick+360;
            SpendCharge(RecoveryPool,10);
            standEnabled=critOn=blessedOn=valorDamage=false;
        }
        var b=Read();
        int Natural(int i)=>b.Base[i]+Math.Min(3,b.Child[i]+b.Adult[i]);
        check(build.Rank(C.Monk)==20 && b.Scores[1]==Natural(1)+4 && b.Scores[4]==Natural(4)+4,"Body and Mind applies once");
        check(!standEnabled && !critOn && !blessedOn && !valorDamage,"Review toggles preserved");
        check(fieldReady>PowerTick && Charges(RecoveryPool,10)==9 && RecoveryFeatActions().Count()==3,"Epic recovery timer and recovery actions preserved");
        if(!reload)GameDataSaveLoader.SaveGame("ReviewCheck");
    }
    internal void ProbeRecoveryFeats(Action<bool,string> check){
        var state=(build,usedCharges,fieldReady,boonReady,standPending,standEnabled,pausedAutomation);
        var cut=(Hediff_Injury)HediffMaker.MakeHediff(HediffDef.Named("Cut"),Caster,Caster.RaceProps.body.corePart);
        var inventory=Caster.inventory.innerContainer;
        var previous=inventory.Where(x=>x.def.IsMedicine).ToArray();
        var previousCare=Caster.playerSettings.medCare;
        var meds=ThingMaker.MakeThing(ThingDefOf.MedicineIndustrial);
        meds.stackCount=2;
        try{
            foreach(var held in previous)inventory.Remove(held);
            pausedAutomation=false;
            usedCharges=null;fieldReady=boonReady=0;
            build=new Progression{XP=355000};
            for(int n=1;n<=19;n++){
                string feat=n switch{4=>"Durable",8=>"Healer",19=>"Boon of Recovery",_=>""};
                if(!build.Take(C.Barbarian,n==1?Progression.Trainings(C.Barbarian)[0]:"","",n==3?"Berserker":"",null,feat))
                    throw new Exception("Recovery feats "+n);
            }
            Caster.stances.SetStance(new Stance_Mobile());
            check(RecoveryFeatActions().Count()==3 && !Treat("durable",Caster),"Durable is passive");
            cut.Severity=10;
            Caster.health.AddHediff(cut);
            Caster.playerSettings.medCare=MedicalCareCategory.Best;
            check(!Treat("firstAid",Caster) && fieldReady==0,"Battle Medic needs inventory medicine");
            check(inventory.TryAdd(meds,false),"Prepare industrial medicine");
            Caster.playerSettings.medCare=MedicalCareCategory.HerbalOrWorse;
            check(!Treat("firstAid",Caster) && meds.stackCount==2 && fieldReady==0,"Battle Medic respects care policy");
            Caster.playerSettings.medCare=MedicalCareCategory.NormalOrWorse;
            float original=cut.Severity;
            check(Treat("firstAid",Caster) && cut.Severity==original && !cut.TendableNow() && meds.stackCount==1 &&
                fieldReady==PowerTick+360,"Battle Medic tends with industrial medicine without healing or spending Hit Dice");
            fieldReady=0;
            check(!Treat("firstAid",Caster) && meds.stackCount==1,"Already treated injury preserves medicine");
            check(Treat("recoverVitality",Caster) && Charges(RecoveryPool,10)==9 && boonReady==PowerTick+360,"Recover Vitality uses separate dice");
            standEnabled=true;standPending=true;
            TickRecoveryFeats();
            check(!standPending && Charges("lastStand",1)==1,"Standing pawn preserves Last Stand");
        }finally{
            Caster.playerSettings.medCare=previousCare;
            if(!meds.Destroyed)meds.Destroy();
            foreach(var held in previous)inventory.TryAdd(held,false);
            if(Caster.health.hediffSet.hediffs.Contains(cut))Caster.health.RemoveHediff(cut);
            (build,usedCharges,fieldReady,boonReady,standPending,standEnabled,pausedAutomation)=state;
            Invalidate();
        }
    }
}
