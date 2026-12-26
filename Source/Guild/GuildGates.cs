using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GuildLedger
{
    internal bool portalMode;
    internal GuildStair missionGate,exploreGate;
    internal bool HasLead=>delve?.Spawned==true || exploreGate?.Spawned==true;
    void ExposeGates(){
        Scribe_Values.Look(ref portalMode,"rrPortalMode");
        Scribe_References.Look(ref missionGate,"rrMissionGate");
        Scribe_References.Look(ref exploreGate,"rrExploreGate");
    }
    internal GuildStair Deliver(Thing board,bool contract){
        if(!GuildAccess.Usable(board) || board.Map.Tile.LayerDef.isSpace)return null;
        var map=board.Map;
        var cell=GenRadial.RadialCellsAround(board.Position,12,false).FirstOrDefault(c=>c.InBounds(map) &&
            c.Standable(map) && !c.Fogged(map) && !c.ContainsStaticFire(map) && c.GetEdifice(map)==null &&
            !c.GetThingList(map).Any(t=>t is Building or Blueprint or Frame or Pawn) &&
            map.reachability.CanReach(board.Position,c,Verse.AI.PathEndMode.OnCell,TraverseParms.For(TraverseMode.PassDoors)));
        if(!cell.IsValid || cell==default){
            Messages.Message("RR_NoGate".Translate(),MessageTypeDefOf.RejectInput);
            return null;
        }
        var gate=(GuildStair)GenSpawn.Spawn(ThingDef.Named("RR_Waygate"),cell,map);
        gate.contractGate=contract;
        FleckMaker.ThrowDustPuff(cell.ToVector3Shifted(),map,2f);
        Find.LetterStack.ReceiveLetter(contract?Title:"RR_GuildDelveTitle".Translate(),"RR_GateArrives".Translate(),
            LetterDefOf.NeutralEvent,gate);
        return gate;
    }
    internal void CheckGates(){
        if(exploreGate!=null && (!exploreGate.Spawned || (!exploreGate.PocketMapExists && Now>=delveExpiry))){
            if(exploreGate.Spawned && !exploreGate.LoadInProgress)exploreGate.Retire();
            if(!exploreGate.Spawned)exploreGate=null;
        }
    }
}

public sealed partial class GuildStair
{
    internal bool contractGate;
    bool HomeGate=>def.defName=="RR_Waygate";
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref contractGate,"rrContractGate");
    }
    public override string GetInspectString(){
        if(!HomeGate)return base.GetInspectString();
        var g=GuildLedger.CurrentLedger;
        var name=contractGate?(g.missionGate==this?g.Title:"RR_GateFinished".Translate().ToString()):
            "RR_GuildDelveTitle".Translate().ToString();
        return (name+"\n"+base.GetInspectString()).Trim();
    }
    internal bool Empty=>!LoadInProgress && exit?.LoadInProgress!=true && (PocketMap==null ||
        !PocketMap.mapPawns.AllPawnsSpawned.Any(p=>p.Faction==Faction.OfPlayer || p.IsPrisonerOfColony ||
            p.carryTracker?.CarriedThing is Pawn carried && carried.Faction==Faction.OfPlayer));
    internal void Retire(){
        if(!Spawned || !HomeGate || !Empty)return;
        if(PocketMap!=null)PocketMapUtility.DestroyPocketMap(PocketMap);
        pocketMap=null;
        exit=null;
        DeSpawn();
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var cmd in base.GetGizmos())yield return cmd;
        if(!HomeGate)yield break;
        var g=GuildLedger.CurrentLedger;
        var close=new Command_Action{
            defaultLabel="RR_GateClose".Translate(),defaultDesc="RR_GateConfirm".Translate(),groupable=false,
            icon=ContentFinder<UnityEngine.Texture2D>.Get("Things/Guild/Waystone"),
            action=()=>Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_GateConfirm".Translate(),()=>{
                if(!Empty || g.missionGate==this)return;
                Retire();
                if(g.exploreGate==this)g.exploreGate=null;
            },true))
        };
        if(!Empty || g.missionGate==this)close.Disable("RR_GateOccupied".Translate());
        yield return close;
    }
}
