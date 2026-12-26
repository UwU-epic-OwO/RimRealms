using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    int PactLevel=>build?.Rank(PathClass.Warlock)??0;
    int PactTier=>Math.Min(5,(PactLevel+1)/2);
    int PactCapacity=>PactLevel switch {0=>0,1=>1,<11=>2,<17=>3,_=>4};
    int ArcanumTop=>Math.Min(9,(PactLevel+1)/2);
    IEnumerable<int> RayRanks
    {
        get{
            int last=SlotRows[CasterLevel].Length;
            for(int i=2;i<=last;i++)yield return i;
            if(PactTier>last && PactTier>=2 && WarlockSpell("ray"))yield return PactTier;
        }
    }
    int PactUsed=>spells?.pactDue?.Count??0;

    // An Arcanum pays only for a native spell of its own rank, never an upcast.
    bool PactEligible(string id,int rank)
    {
        if(PactLevel==0 || rank<1 || rank>ArcanumTop || string.IsNullOrEmpty(id) || Ritual(id,rank))return false;
        int i=SpellLists.Index(id);
        return i>=0 && WarlockSpell(id) && (rank<=5 ? (id!="ray" || rank==PactTier) : Pages[i].rank==rank);
    }
    bool PactAvailable(string id,int rank)=>PactEligible(id,rank) &&
        (rank<=5 ? PactUsed+HeldSlots(rank,true)<PactCapacity : (spells?.arcanumDue[rank]??0)==0 && HeldSlots(rank,true)==0);
    bool GiftReserved=>CastingSpell && spells.rank>0 && GiftCast(spells.cast,spells.rank,false)!=null;
    bool PactReserved=>spells!=null && !GiftReserved && PactAvailable(spells.cast,spells.rank);
    int PactLeft(int rank)
    {
        int left=rank<=5 ? PactCapacity-PactUsed-HeldSlots(rank,true) : (spells?.arcanumDue[rank]??0)==0 && HeldSlots(rank,true)==0?1:0;
        if(PactReserved && (rank<=5?spells.rank<=5:spells.rank==rank))left--;
        return Math.Max(0,left);
    }

    // A pact slot always releases at its tier. Show that tier once, even when spent,
    // and preserve independent lower-rank gifts or usable shared slots.
    bool OfferRank(string id,int rank){
        if(GiftCast(id,rank,false)!=null)return true;
        if(PactEligible(id,rank)){
            if(rank>=6 || rank==PactTier)return true;
            if(PactAvailable(id,rank))return false;
        }
        return Capacity(rank)>0;
    }

    // A mastered spell remains available with every ordinary slot spent.
    // Keep the reserve policy separate from counts shown in rank menus.
    bool LastCastUse(string id,int rank)=>rank>0 && CastSlots(id,rank,out bool unlimited)<=1 && !unlimited;
    int CastSlots(string id,int rank)=>CastSlots(id,rank,out _);
    int CastSlots(string id,int rank,out bool unlimited){
        var gift=rank>0?GiftCast(id,rank,false):null;
        unlimited=gift==MasteryCost;
        return SlotsLeft(rank)+(gift!=null?1:0)+(PactEligible(id,rank)?PactLeft(rank):0);
    }
    // Match PayCast without reserving a slot or consuming a free use.
    int PreviewSpellRank(string id,int rank){
        if(Ritual(id,rank))return Pages[SpellLists.Index(id)].rank;
        return rank>0 && rank<PactTier && PactAvailable(id,rank) && GiftCast(id,rank,false)==null?PactTier:rank;
    }
    string CastCost(string id,int rank)
    {
        if(rank>0 && GiftCast(id,rank,false) is string gift)return DisplayText.Get(gift);
        if(PactEligible(id,rank) && (PactLeft(rank)>0 || Capacity(rank)==0))
            return rank<=5?$"Pact R{PactTier}  {PactLeft(rank)}/{PactCapacity}":$"Arcanum R{rank}  {PactLeft(rank)}/1";
        return $"R{rank}  {SlotsLeft(rank)}/{Capacity(rank)}";
    }

    // Called only after a successful release, once the warmup reservation is clear.
    int PayCast(string id,int rank)
    {
        // Rituals retain base potency. They neither spend charges nor trigger cantrip benefits.
        if(Ritual(id,rank))return Pages[SpellLists.Index(id)].rank;
        if(rank==0){WizardRelease(id,rank);return rank;}
        bool gift=GiftCast(id,rank,true)!=null;
        TalentRelease(id,rank);
        if(gift)return rank;
        if(!PactAvailable(id,rank)){PaySlot(rank);return rank;}
        if(rank>5){
            Ledger.arcanumDue[rank]=PowerTick+SlotDay;
            return rank;
        }
        (Ledger.pactDue??=new()).Add(PowerTick+SlotDay/4);
        return PactTier;
    }

    int CunningLimit=>PactLevel==20?PactCapacity:(PactCapacity+1)/2;
    string CunningProblem=>PactLevel<2 || !SpellReady || CastingSpell?"Caster unavailable":
        spells?.cunningDue>0?"Magical Cunning · "+SlotTime(spells.cunningDue-PowerTick):
        PactUsed==0?"No spent Pact slots":null;

    void UseCunning()
    {
        if(CunningProblem!=null)return;
        int count=Math.Min(PactUsed,CunningLimit);
        spells.pactDue.RemoveRange(PactUsed-count,count);
        spells.cunningDue=PowerTick+SlotDay;
        Cue(BattleCue.Grace);
    }

    CombatAction CunningAction()=>new(){
        Id="magicalCunning",Name="Magical Cunning",Kind=TrayKind.Spells,Icon=FeatureArt.Recovery,CanReserve=true,Policy="In combat at zero slots / a full recovery worth spent / any spent slot.",
        Count=spells?.cunningDue>0?"0/1":"1/1",Disabled=CunningProblem,
        Description=$"Recover up to {CunningLimit} spent Pact slots once every 24 colony hours. Mystic Arcanum is unaffected.",
        Use=UseCunning
    };

    int PactCount(bool capacity)
    {
        if(PactLevel==0)return 0;
        int count=capacity?PactCapacity:PactLeft(1);
        for(int i=6;i<=ArcanumTop;i++)count+=capacity?1:PactLeft(i);
        return count;
    }
    void PactSummary(List<string> parts)
    {
        if(PactLevel==0)return;
        parts.Add($"Pact R{PactTier} {PactLeft(1)}/{PactCapacity}");
        for(int i=6;i<=ArcanumTop;i++)parts.Add($"Arcanum R{i} {PactLeft(i)}/1");
    }
    void PactForecast(List<string> lines)
    {
        if(PactLevel==0)return;
        lines.Add("Pact slots return after 6h. Eligible spells use Pact slots first.");
        if(spells?.cunningDue>0)lines.Add("Magical Cunning · "+SlotTime(spells.cunningDue-PowerTick));
        if(PactUsed>0)lines.Add("Pact · "+string.Join(", ",spells.pactDue.Select(t=>SlotTime(t-PowerTick))));
        for(int i=6;i<=ArcanumTop;i++)
            if(spells?.arcanumDue[i]>0)lines.Add($"Arcanum R{i} · "+SlotTime(spells.arcanumDue[i]-PowerTick));
    }
}
