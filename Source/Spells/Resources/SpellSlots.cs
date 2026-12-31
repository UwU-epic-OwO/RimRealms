using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C = RimDND.PathClass;

namespace RimDND;

// One pending cast on the pawn owns exactly one reservation. Persist it alongside the spend ledger.
public sealed class SpellState : IExposable
{
    // Each entry is the absolute game tick at which one slot becomes eligible.
    internal readonly List<int>[] returns=new List<int>[10];
    internal List<SummonBond> bonds;
    internal int Used(int rank)=>returns[rank]?.Count??0;
    internal void Spend(int rank,int due)=>(returns[rank]??=new()).Add(due);
    internal int arcaneDue,cunningDue;
    internal List<int> pactDue;
    internal readonly int[] arcanumDue=new int[10];
    internal int grantedHasteUntil,hasteVersion;
    internal Pawn hasteSource;
    internal int boltReady, rayReady, armorReady, hasteReady, shieldReady, hasteUntil, shieldUntil;
    internal float shield;
    internal string cast,chosenForm;
    internal int rank, release;
    internal RimWorld.Planet.PlanetTile worldTile=RimWorld.Planet.PlanetTile.Invalid;
    internal Thing handItem;
    internal List<Pawn> party;
    internal IntVec3 origin, destination=IntVec3.Invalid;
    internal Pawn target,twin;
    internal Pawn counterTarget;
    internal int counterDue,counterCastEnd;
    internal Thing objectTarget;
    // A missing cross-reference after a load must not redirect a projectile to
    // the ground cell that supplied its original preview.
    internal bool aimedAtObject;
    internal int meta,metaPrice;
    internal IntVec3 passengerLanding=IntVec3.Invalid;
    internal Corpse body;
    internal int remedy=-1;
    internal int nextRaidCast;
    internal bool automatic, hostile, charisma, weaving, adventurerCast;

    public void ExposeData()
    {
        if(Scribe.mode!=LoadSaveMode.Saving || bonds?.Count>0)
            Scribe_Collections.Look(ref bonds,"rrSummonBonds",LookMode.Deep);
        Scribe_Values.Look(ref meta,"rrMeta");
        Scribe_Values.Look(ref metaPrice,"rrMetaPrice");
        Scribe_References.Look(ref twin,"rrMetaTwin");
        if(Scribe.mode!=LoadSaveMode.Saving || pactDue?.Count>0)
            Scribe_Collections.Look(ref pactDue,"rrPactDue",LookMode.Value);
        for(int rank=6;rank<=9;rank++)Scribe_Values.Look(ref arcanumDue[rank],"rrArcanumDue"+rank);
        Scribe_Values.Look(ref cunningDue,"rrCunningDue");
        Scribe_Values.Look(ref arcaneDue,"rrArcaneDue");
        for(int i=1;i<returns.Length;i++){
            if(Scribe.mode==LoadSaveMode.Saving && Used(i)==0)continue;
            Scribe_Collections.Look(ref returns[i],"rrSlotReturns"+i,LookMode.Value);
            if(Scribe.mode!=LoadSaveMode.LoadingVars || returns[i]!=null)continue;
            int legacy=0;
            Scribe_Values.Look(ref legacy,"used"+i);
            for(int j=0;j<Math.Min(legacy,4);j++)Spend(i,0);
        }
        Scribe_Values.Look(ref boltReady,"boltReady");
        Scribe_Values.Look(ref rayReady,"rayReady");
        Scribe_Values.Look(ref armorReady,"armorReady");
        Scribe_Values.Look(ref hasteReady,"hasteReady");
        Scribe_Values.Look(ref hasteUntil,"hasteUntil");
        if(Scribe.mode==LoadSaveMode.Saving && hasteVersion==0)hasteVersion=1;
        Scribe_Values.Look(ref hasteVersion,"rrHasteVersion",0);
        Scribe_Values.Look(ref grantedHasteUntil,"rrGrantedHasteUntil");
        Scribe_References.Look(ref hasteSource,"rrHasteSource");
        if(Scribe.mode==LoadSaveMode.LoadingVars && hasteVersion==0){
            // Old saves stored Haste only on the casting pawn.
            if(grantedHasteUntil==0 && hasteUntil>0)grantedHasteUntil=hasteUntil;
            hasteVersion=1;
        }
        Scribe_Values.Look(ref shieldReady,"shieldReady");
        Scribe_Values.Look(ref shieldUntil,"shieldUntil");
        Scribe_Values.Look(ref shield,"shield");
        Scribe_Values.Look(ref cast,"cast");
        Scribe_Values.Look(ref chosenForm,"rrChosenForm");
        Scribe_Values.Look(ref rank,"rank");
        // Before companions gained a fast cast their pending rank-1 cast was always free.
        if(cast is "unseen" or "familiar" && rank==1){
            bool fast=Scribe.mode==LoadSaveMode.Saving;
            Scribe_Values.Look(ref fast,"rrFastCompanion");
            if(Scribe.mode==LoadSaveMode.LoadingVars && !fast)rank=0;
        }
        Scribe_Values.Look(ref release,"release");
        Scribe_Values.Look(ref origin,"origin");
        Scribe_Values.Look(ref worldTile,"rrWorldTile",RimWorld.Planet.PlanetTile.Invalid);
        Scribe_References.Look(ref handItem,"handItem");
        Scribe_Collections.Look(ref party,"rrParty",LookMode.Reference);
        Scribe_Values.Look(ref destination,"rrDestination",IntVec3.Invalid);
        Scribe_References.Look(ref target,"target");
        Scribe_References.Look(ref counterTarget,"counterTarget");
        Scribe_Values.Look(ref counterDue,"counterDue");
        Scribe_Values.Look(ref counterCastEnd,"counterCastEnd");
        Scribe_References.Look(ref objectTarget,"rrSpellObjectTarget");
        if(Scribe.mode==LoadSaveMode.Saving && objectTarget!=null)aimedAtObject=true;
        Scribe_Values.Look(ref aimedAtObject,"rrAimedAtObject");
        Scribe_Values.Look(ref passengerLanding,"rrPassengerLanding",IntVec3.Invalid);
        Scribe_References.Look(ref body,"body");
        Scribe_Values.Look(ref remedy,"rdRemedy",-1);
        Scribe_Values.Look(ref weaving,"weaving");
        Scribe_Values.Look(ref automatic,"automatic");
        Scribe_Values.Look(ref nextRaidCast,"rrNextRaidCast");
        Scribe_Values.Look(ref adventurerCast,"rrAdventurerCast");
        Scribe_Values.Look(ref hostile,"hostile");
        Scribe_Values.Look(ref charisma,"charisma");
    }
}

public sealed partial class OriginComp
{
    SpellState spells;
    SpellState Ledger => spells ??= new SpellState();

    // Indexed by effective caster level, one digit per slot rank. Pact magic has a separate pool.
    static readonly string[] SlotRows = {
        "", "2", "3", "42", "43", "432", "433", "4331", "4332", "43331", "43332",
        "433321", "433321", "4333211", "4333211", "43332111", "43332111",
        "433321111", "433331111", "433332111", "433332211"
    };

    int ArcaneFighter => build?.Subclass(C.Fighter) == "Eldritch Knight" ? Fighter : 0;
    int ArcaneRogue => build?.Subclass(C.Rogue) == "Arcane Trickster" ? build.Rank(C.Rogue) : 0;
    int Sorcerer => build?.Rank(C.Sorcerer) ?? 0;

    int CasterLevel
    {
        get
        {
            if (build == null) return 0;
            int full = Wizard + Sorcerer + build.Rank(C.Cleric) + build.Rank(C.Druid) + build.Rank(C.Bard);
            int half = (build.Rank(C.Paladin)+1)/2 + (build.Rank(C.Ranger)+1)/2 + (build.Rank(C.Artificer)+1)/2;
            int a = ArcaneFighter, b = ArcaneRogue;
            if (full+half == 0 && (a == 0 || b == 0)) return (a+b+2)/3;
            return full + half + a/3 + b/3;
        }
    }

    // Access follows class rank, not the shared slot table.
    int ArcaneRank => Math.Max((Math.Max(Wizard,Sorcerer)+1)/2,(Math.Max(ArcaneFighter,ArcaneRogue)+5)/6);
    int Capacity(int rank)
    {
        string row = SlotRows[CasterLevel];
        return rank < 1 || rank > row.Length ? 0 : row[rank-1]-'0';
    }
    internal int SlotsLeft(int rank) => rank is <1 or >9 ? 0 :
        Math.Max(0, Capacity(rank) - SharedUnavailable(rank) - (spells?.rank == rank && !GiftReserved && !PactReserved && !Ritual(spells.cast,rank) ? 1 : 0));

    public int MaxSlots => CountSlots(true);
    public int Slots => CountSlots(false);
    int CountSlots(bool capacity)
    {
        int count = PactCount(capacity);
        for (int rank=1;rank<=SlotRows[CasterLevel].Length;rank++)
            count += capacity ? Capacity(rank) : SlotsLeft(rank);
        return count;
    }
    internal string SlotSummary
    {
        get
        {
            var parts = new List<string>();
            for (int rank=1;rank<=SlotRows[CasterLevel].Length;rank++)
                parts.Add($"R{rank} {SlotsLeft(rank)}/{Capacity(rank)}");
            PactSummary(parts);
            if(spells?.bonds?.Count>0)parts.Add(spells.bonds.Count+" held");
            return string.Join(" · ",parts);
        }
    }
    void PaySlot(int rank)
    {
        if (rank == 0) return;
        Ledger.Spend(rank,PowerTick+SlotDay);
    }

    int Recoverable
    {
        get
        {
            if (spells != null && Wizard >= 2 && !recovered)
                for (int i=Math.Min(5,(Wizard+1)/2);i>=1;i--)
                    if (spells.Used(i)>0) return i;
            return 0;
        }
    }
    void Recover()
    {
        int rank = Recoverable;
        if (!Ready || rank == 0 || Raging) return;
        // Keep the soonest natural return. Recover the slot that would wait longest.
        var timers=spells.returns[rank];
        timers.RemoveAt(timers.Count-1);
        spells.arcaneDue=PowerTick+SlotDay;
        Cue(BattleCue.Grace);
        MartialLabel($"+1 rank {rank} slot");
    }
}
