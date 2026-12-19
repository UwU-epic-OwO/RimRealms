using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    int patronWardEnd,patronInsightEnd,freeStepEnd,hexEnd;
    float patronWard;
    Pawn mindLink;

    bool Patron(string name,int level=3)=>PactLevel>=level && build.Subclass(PathClass.Warlock)==name;
    void ExposePatron()
    {
        Scribe_Values.Look(ref patronWardEnd,"rrPatronWardEnd");
        Scribe_Values.Look(ref patronWard,"rrPatronWard");
        Scribe_Values.Look(ref patronInsightEnd,"rrPatronInsight");
        Scribe_Values.Look(ref freeStepEnd,"rrFreeStep");
        Scribe_Values.Look(ref hexEnd,"rrHexEnd");
        Scribe_References.Look(ref mindLink,"rrMindLink");
    }

    void PatronWard(int amount)
    {
        patronWard=patronWardEnd>PowerTick?Math.Max(patronWard,amount):amount;
        patronWardEnd=PowerTick+1800;
    }
    void PatronHit(ref DamageInfo hit,ref bool absorbed)
    {
        if(!Active || absorbed || hit.Amount<=0 || !hit.Def.ExternalViolenceFor(Caster))return;
        if(patronWardEnd>PowerTick && patronWard>0)BlockImpact(ref hit,ref absorbed,ref patronWard);
        if(absorbed || !DirectImpact(hit))return;
        if(PactLevel>=6 && Linked(hit.Instigator as Pawn))hit.SetAmount(hit.Amount*.75f);
        if(Patron("Archfey",6))freeStepEnd=PowerTick+600;
    }
    string PatronFree(string id,int rank,bool spend)
    {
        if(id!="misty" || rank!=2 || !Patron("Archfey"))return null;
        if(freeStepEnd>PowerTick){
            if(spend)freeStepEnd=0;
            return "Free step";
        }
        int cap=Math.Max(1,SaveMod(Ability.CHA));
        int left=Charges("feySteps",cap);
        if(left==0)return null;
        if(spend)SpendCharge("feySteps",cap);
        return $"Fey steps {left}/{cap}";
    }
    void WarlockRelease(string id,int rank)
    {
        if(rank==0 || PactLevel==0 || !WarlockSpell(id))return;
        if(Patron("Archfey")){
            if(id=="misty")PatronWard(8);
            if(PactLevel>=14 && id is "mirror" or "hold")freeStepEnd=PowerTick+600;
        }
        if(Patron("Celestial",10))PatronWard(PactLevel);
    }

    bool Linked(Pawn p)=>p!=null && p==mindLink && hexEnd>PowerTick && Patron("Great Old One");
    int PatronDC(Pawn target)=>Linked(target) && PactLevel>=10?2:0;
    bool MentalCast(string id)=>Patron("Great Old One") && id is "hold" or "mirror";
    bool PatronTarget(Pawn p)=>p!=null && p!=Caster && p.HostileTo(Caster) && !p.Dead && !p.Downed &&
        p.Spawned && Caster.Spawned && p.Map==Caster.Map && !p.Position.Fogged(p.Map) && InSight(Caster,p,18);
    IEnumerable<CombatAction> PatronActions()
    {
        if(PactLevel<3)yield break;
        string unavailable=!SpellReady || CastingSpell?"Caster unavailable":null;
        if(PactLevel>=9){
            yield return new CombatAction{
                Id="contactPatron",Name="Contact Patron",Kind=TrayKind.Spells,Icon=FeatureArt.Book,CanReserve=true,Policy=CombatPolicy,
                Count=patronInsightEnd>PowerTick?Remaining(patronInsightEnd):$"{Charges("contactPatron",1)}/1",
                Description="Raise spell save DC by 2 for 30 seconds. "+ChargeForecast("contactPatron"),
                Disabled=unavailable??(Charges("contactPatron",1)==0?"Patron unavailable":null),
                Use=()=>{
                    if(SpellReady && !CastingSpell && SpendCharge("contactPatron",1)){
                        patronInsightEnd=PowerTick+1800;
                        Cue(BattleCue.Grace);
                    }
                }
            };
        }
        bool hell=Patron("Fiend",14);
        if(!hell && !Patron("Great Old One"))yield break;
        string key=hell?"hurlHell":"awakenMind";
        yield return new CombatAction{
            Id=key,Name=hell?"Hurl Through Hell":"Awakened Mind",Kind=TrayKind.Spells,Icon=hell?FeatureArt.Bolt:FeatureArt.Book,
            CanReserve=true,Policy=CombatPolicy,Count=$"{Charges(key,1)}/1",
            Description=(hell?"Deal 30 psychic damage and stun a visible enemy for 3 seconds.":
                "Link to a visible enemy for 30 seconds and deal 10 psychic damage. Additional patron benefits apply as you level.")+
                " Range 18. "+ChargeForecast(key),
            Disabled=unavailable??(Caster.WorkTagIsDisabled(WorkTags.Violent)?"Incapable of violence":
                Charges(key,1)==0?"No uses remaining":null),
            Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetPawns=true,canTargetBuildings=false,validator=t=>PatronTarget(t.Thing as Pawn)
            },t=>StrikePatron(t.Thing as Pawn,hell))
        };
    }
    bool StrikePatron(Pawn p,bool hell){
        string key=hell?"hurlHell":"awakenMind";
        if(!SpellReady || CastingSpell || Caster.WorkTagIsDisabled(WorkTags.Violent) || !PatronTarget(p) || !SpendCharge(key,1))return false;
        if(hell)p.stances?.stunner.StunFor(180,Caster);
        else{
            mindLink=p;
            hexEnd=PowerTick+1800;
            if(PactLevel>=14 && HasFey && fey.Spawned && fey.Map==Caster.Map)HealWounds(fey,20);
        }
        SpellHit(p,key,new DamageInfo(RadiantDamage,hell?30:PactLevel>=14 && HasFey && fey.Spawned && fey.Map==Caster.Map?24:10,.3f,-1,Caster));
        return true;
    }
}
