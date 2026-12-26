using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

// A bound slot is unavailable but has no return timer. Recovery abilities only see the timer lists.
internal sealed class SummonBond : IExposable
{
    internal SummonedPawn creature;
    internal int rank;
    internal bool pact;
    public SummonBond(){}
    public void ExposeData(){
        Scribe_References.Look(ref creature,"creature");
        Scribe_Values.Look(ref rank,"rank");
        Scribe_Values.Look(ref pact,"pact");
    }
    internal string Label=>(pact?(rank>5?"Arcanum ":"Pact "):"")+"R"+rank;
}

public sealed partial class OriginComp
{
    List<string> sustainedSpells;
    internal static bool CanSustain(string id)=>IsSpirit(id) || id is "animate" or "earth" or "fey";
    internal bool Sustain(string id)=>CanSustain(id) && sustainedSpells?.Contains(id)==true;
    internal bool CanChangeBond=>!CastingSpell && !Approaching;
    internal void ToggleBond(string id){
        if(!CanSustain(id) || !CanChangeBond)return;
        if(Sustain(id))sustainedSpells.Remove(id);
        else (sustainedSpells??=new()).Add(id);
    }
    internal string BondHint(string id){
        int rank=Pages[DivineIndex(id)].rank;
        string recovery=rank<=5 && PactEligible(id,rank)?"6 hours for Pact slots or 24 hours for shared slots":"24 hours";
        return "Hold a slot until dismissal or loss. Recovery then takes "+recovery+". Free casts are timed. Changes apply to future casts.";
    }
    internal void BondMenu(string id){
        if(!CanChangeBond){Messages.Message(DisplayText.Get("Finish the current cast first."),Caster,MessageTypeDefOf.RejectInput,false);return;}
        Find.WindowStack.Add(ChoiceMenu.Create(new List<FloatMenuOption>{
            new(DisplayText.Get("24 hours · normal recovery"),()=>{if(Sustain(id))ToggleBond(id);}),
            new(DisplayText.Get("Long-term · hold one slot until lost or dismissed"),()=>{if(!Sustain(id))ToggleBond(id);})
        }));
    }
    int HeldSlots(int rank,bool pact=false){
        int count=0;
        if(spells?.bonds!=null)foreach(var bond in spells.bonds)
            if(bond.pact==pact && (pact && rank<=5 && bond.rank<=5 || bond.rank==rank))count++;
        return count;
    }
    int SharedUnavailable(int rank)=>(spells?.Used(rank)??0)+HeldSlots(rank);
    int PaySummon(string id,int rank,SummonedPawn pawn){
        if(!Sustain(id))return PayCast(id,rank);
        bool pact=PactAvailable(id,rank);
        var bond=new SummonBond{creature=pawn,rank=pact && rank<=5?PactTier:rank,pact=pact};
        (Ledger.bonds??=new()).Add(bond);
        pawn.SustainFor(Caster,bond.Label);
        TalentRelease(id,rank);
        return bond.rank;
    }
    internal void EndBond(SummonedPawn pawn){
        var bonds=spells?.bonds;
        if(bonds==null)return;
        for(int i=bonds.Count-1;i>=0;i--){
            var bond=bonds[i];
            if(pawn!=null ? bond.creature!=pawn : bond.creature is {Destroyed:false,Dead:false})continue;
            bonds.RemoveAt(i);
            if(bond.pact && bond.rank>5)spells.arcanumDue[bond.rank]=PowerTick+SlotDay;
            else if(bond.pact)(spells.pactDue??=new()).Add(PowerTick+SlotDay/4);
            else PaySlot(bond.rank);
        }
    }
}
