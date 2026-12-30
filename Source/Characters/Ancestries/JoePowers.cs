using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Supplement the provider's powers without granting genes or replacing a body.
    const string ScentId="joeScent",AgilityId="joeAgility",ShiftId="joeShift";
    int scentEnd,agilityEnd,shiftEnd,agilityStillSince,nextJoeScan;
    void ExposeJoe(){
        Scribe_Values.Look(ref scentEnd,"rrJoeScent");
        Scribe_Values.Look(ref agilityEnd,"rrJoeAgility");
        Scribe_Values.Look(ref shiftEnd,"rrJoeShift");
        Scribe_Values.Look(ref agilityStillSince,"rrJoeStill");
    }
    static int ScentRange(string path)=>path=="Tordune"?16:12;
    internal static string JoeDescription(string family,string path)=>family switch{
        "Loxodon"=>$"An active trunk gene increases carrying capacity by 25%. Use Keen Smell to reveal hidden enemies within {ScentRange(path)} cells for 30 seconds.",
        "Tabaxi"=>"Feline Agility doubles movement speed for 6 seconds. Stand still for 6 seconds afterward to regain it.",
        "Shifter"=>"Shifting sharpens your instincts for 60 seconds. Gain temporary hit points and shorten melee recovery by 25%.",
        _=>""
    };
    bool LoxodonTrunk=>HasHeritage("Loxodon") &&
        DefDatabase<GeneDef>.GetNamedSilentFail("Joe_LoxoTrunk_Gene") is GeneDef trunk &&
        string.Equals(trunk.modContentPack?.PackageIdPlayerFacing,"JoeOwnage.5eXenos",StringComparison.OrdinalIgnoreCase) &&
        Caster.genes?.HasActiveGene(trunk)==true;
    internal double JoeFactor(string stat)=>stat switch{
        "CarryingCapacity" when LoxodonTrunk=>1.25,
        "MoveSpeed" when agilityEnd>PowerTick && HasHeritage("Tabaxi")=>2,
        "MeleeCooldownFactor" when shiftEnd>PowerTick && HasHeritage("Shifter")=>.75,
        _=>1
    };
    IEnumerable<CombatAction> JoeActions(){
        if(HasHeritage("Loxodon")){
            int range=ScentRange(Lineage("Loxodon"));
            yield return RacialAction(ScentId,"Keen Smell",
                $"Reveal hostile creatures within {range} cells for 30 seconds. Scent carries through walls and breaks invisibility and magical veils.",
                49,HeritageBonus,!LoxodonTrunk?"Requires an active trunk gene.":GiantProblem(ScentId,HeritageBonus,scentEnd),
                ()=>UseJoePower(ScentId),$"Trigger on a hidden enemy within {range/2} / {range*3/4} / {range} cells.");
        }
        if(HasHeritage("Shifter")){
            yield return RacialAction(ShiftId,"Shifting",
                $"For 60 seconds gain {4*HeritageBonus} temporary hit points and shorten melee recovery by 25%. A stronger pool takes precedence.",
                FeatureArt.Surge,HeritageBonus,GiantProblem(ShiftId,HeritageBonus,shiftEnd),
                ()=>UseJoePower(ShiftId),"Shift when a hostile closes within 2 / 4 / 8 cells.");
        }
        if(HasHeritage("Tabaxi")){
            yield return new CombatAction{
                Id=AgilityId,Name="Feline Agility",Kind=TrayKind.Martial,Icon=FeatureArt.Haste,
                Description=JoeDescription("Tabaxi",null),Policy="While moving, sprint near an enemy within 6 / 9 / 12 cells.",
                Count=agilityEnd==0?"Ready":agilityEnd>PowerTick?Remaining(agilityEnd):
                    agilityStillSince==0?"Rest":Remaining(agilityStillSince+360),
                Disabled=!HeritageReady?"Unavailable.":agilityEnd>PowerTick?"Already sprinting.":
                    agilityEnd!=0?"Stand still to regain Feline Agility.":null,
                Use=()=>UseJoePower(AgilityId)
            };
        }
    }
    void UseJoePower(string id){
        if(!HeritageReady)return;
        if(id==AgilityId){
            if(!HasHeritage("Tabaxi") || agilityEnd!=0)return;
            agilityEnd=PowerTick+360;
            SpellBursts.AccentAt(Signature.Step,Caster);
        }else if(id==ShiftId){
            if(!HasHeritage("Shifter") || shiftEnd>PowerTick || !SpendCharge(id,HeritageBonus))return;
            shiftEnd=PowerTick+3600;
            GrantTemp(4*HeritageBonus,"Shifting",shiftEnd);
            SpellBursts.AncestryAt(Caster,"Shifter");
        }else if(id==ScentId){
            if(!LoxodonTrunk || scentEnd>PowerTick || !SpendCharge(id,HeritageBonus))return;
            scentEnd=PowerTick+1800;
            SpellBursts.FolkSense(Caster,id,ScentRange(Lineage("Loxodon")));
            SenseFoes(ScentRange(Lineage("Loxodon")),true,true);
            return;
        }else return;
        Invalidate();
    }
    void TickJoe(){
        if(agilityEnd>0 && PowerTick>=agilityEnd){
            // Negative marks recovery, so invalidate the stat cache only once.
            agilityEnd=-1;
            Invalidate();
        }
        if(agilityEnd<0){
            if(!Caster.Spawned || Caster.pather.Moving)agilityStillSince=0;
            else if(agilityStillSince==0)agilityStillSince=PowerTick;
            else if(PowerTick-agilityStillSince>=360)agilityStillSince=agilityEnd=0;
        }
        if(shiftEnd>0 && PowerTick>=shiftEnd){shiftEnd=0;Invalidate();}
        if(scentEnd>0 && PowerTick>=scentEnd)scentEnd=0;
        if(nextJoeScan>PowerTick || !Caster.Spawned || scentEnd==0 && !Delegated && policies?.Count is not >0)return;
        nextJoeScan=PowerTick+30;
        if(!HeritageReady)return;
        if(scentEnd>0 && LoxodonTrunk)SenseFoes(ScentRange(Lineage("Loxodon")),true,true);
        if(!CanAutomate)return;
        string id=HeritageName switch{"Tabaxi"=>AgilityId,"Shifter"=>ShiftId,"Loxodon"=>ScentId,_=>null};
        if(id==null || Mode(id)==AutoMode.Off)return;
        int mode=(int)Mode(id);
        if(id==AgilityId){
            if(agilityEnd==0 && Caster.pather.Moving && SenseFoes(3+3*mode,false))UseJoePower(id);
            return;
        }
        int remaining=Charges(id,HeritageBonus);
        if(remaining<=0 || remaining==1 && Reserve(id))return;
        if(id==ShiftId && shiftEnd==0 && SenseFoes(1<<mode,false))UseJoePower(id);
        if(id==ScentId && scentEnd==0 && LoxodonTrunk &&
            SenseFoes(ScentRange(Lineage("Loxodon"))*(mode+1)/4,true))UseJoePower(id);
    }
}
