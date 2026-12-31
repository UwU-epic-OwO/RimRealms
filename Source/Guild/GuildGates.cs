using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class GuildLedger
{
    internal bool portalMode=true;
    internal GuildStair missionGate,exploreGate;
    internal bool HasLead=>delve?.Spawned==true || exploreGate?.Spawned==true;
    void ExposeGates(){
        // A 0.6.2 caravan offer or active contract can omit its false flag.
        bool idle=stage is GuildStage.Waiting or GuildStage.Failed or GuildStage.Paid;
        Scribe_Values.Look(ref portalMode,"rrPortalMode",idle,forceSave:true);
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
        var gate=(GuildStair)GenSpawn.Spawn(ThingDef.Named(contract && FrontierRun.Outdoors(job)?"RR_FieldGate":"RR_Waygate"),cell,map);
        gate.contractGate=contract;
        FleckMaker.ThrowDustPuff(cell.ToVector3Shifted(),map,2f);
        Find.LetterStack.ReceiveLetter(contract?Title:"RR_GuildDelveTitle".Translate(),"RR_GateArrives".Translate(),
            LetterDefOf.NeutralEvent,gate);
        return gate;
    }
    // A pawn killed after accepting the transfer can remain on the native
    // passenger list forever. A downed pawn is still a valid rescue target.
    static void ClearDeadPassengers(MapPortal portal){
        if(portal?.Spawned!=true || !portal.LoadInProgress)return;
        var rows=portal.leftToLoad;
        for(int i=rows.Count-1;i>=0;i--){
            var row=rows[i];
            if(row.things.Count==1 && row.things[0] is Pawn {Dead:true} pawn)
                portal.SubtractFromToLoadList(pawn,1);
        }
    }
    internal void CheckGates(){
        ClearDeadPassengers(missionGate?.exit);
        ClearDeadPassengers(exploreGate?.exit);
        if(exploreGate!=null && (!exploreGate.Spawned || (!exploreGate.PocketMapExists && Now>=delveExpiry))){
            if(exploreGate.Spawned && !exploreGate.LoadInProgress)exploreGate.Retire();
            if(!exploreGate.Spawned)exploreGate=null;
        }
    }
}

public sealed partial class GuildStair
{
    internal bool contractGate;
    bool HomeGate=>def.defName is "RR_Waygate" or "RR_FieldGate";
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref contractGate,"rrContractGate");
    }
    public override string GetInspectString(){
        if(!HomeGate)return base.GetInspectString();
        var g=GuildLedger.CurrentLedger;
        var name=contractGate?(g.missionGate==this?g.Title:"RR_GateFinished".Translate().ToString()):
            "RR_GuildDelveTitle".Translate().ToString();
        if(g.missionGate==this && g.stage==GuildStage.Claim)name+=" · "+"RR_GuildClaimNow".Translate();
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
    internal void ConfirmRetire(){
        var g=GuildLedger.CurrentLedger;
        if(!Spawned || !Empty || g.missionGate==this)return;
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_GateConfirm".Translate(),()=>{
            if(!Spawned || !Empty || g.missionGate==this)return;
            Retire();
            if(g.exploreGate==this)g.exploreGate=null;
        },true));
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var cmd in base.GetGizmos())yield return cmd;
        if(!HomeGate)yield break;
        var g=GuildLedger.CurrentLedger;
        if(g.missionGate==this && g.stage==GuildStage.Claim)
            yield return new Command_Action{
                defaultLabel="RR_GuildClaimNow".Translate(),defaultDesc="RR_GateClaim".Translate(),
                icon=ThingDefOf.Silver.uiIcon,action=g.ClaimAtBoard,groupable=false
            };
        var close=new Command_Action{
            defaultLabel="RR_GateClose".Translate(),defaultDesc="RR_GateConfirm".Translate(),groupable=false,
            icon=ContentFinder<UnityEngine.Texture2D>.Get("Things/Guild/Waystone"),
            action=ConfirmRetire
        };
        if(!Empty || g.missionGate==this)close.Disable((g.missionGate==this && g.stage==GuildStage.Claim?
            "RR_GateClaim":"RR_GateOccupied").Translate());
        yield return close;
    }
}

// The vanilla transfer dialog creates a loading lord only on acceptance.
// Draft orders otherwise outrank that lord and leave the entire party waiting.
[StaticConstructorOnStartup]
internal static class GuildPortalOrders
{
    static GuildPortalOrders(){
        var h=new Harmony("rimrealms.guild.return");
        h.Patch(AccessTools.Method(typeof(Site),nameof(Site.ShouldRemoveMapNow)),
            prefix:new HarmonyMethod(typeof(GuildPortalOrders),nameof(KeepBattlefield)));
        h.Patch(AccessTools.Method(typeof(EnterPortalUtility),nameof(EnterPortalUtility.MakeLordsAsAppropriate)),
            prefix:new HarmonyMethod(typeof(GuildPortalOrders),nameof(Depart)));
        h.Patch(AccessTools.Method(typeof(PocketMapExit),nameof(PocketMapExit.OnEntered)),
            postfix:new HarmonyMethod(typeof(GuildPortalOrders),nameof(Arrived)));
    }
    // A caravan can regroup away from its site. Keep this one map and its
    // pocket dungeon until victory, failure or expiry releases the contract.
    static bool KeepBattlefield(MapParent __instance,ref bool __result,ref bool __0){
        if(__instance is not Site site || !site.Spawned || !site.HasMap)return true;
        var g=GuildLedger.CurrentLedger;
        if(g?.site!=site || !g.fieldOrders || g.stage!=GuildStage.Assault)return true;
        __0=false;
        __result=false;
        return false;
    }
    static void Depart(List<Pawn> pawns,MapPortal portal){
        if(portal is not PocketMapExit{entrance:GuildStair})return;
        foreach(var p in pawns)
            if(p.Drafted && p.Map==portal.Map && p.IsPlayerControlled && !p.Downed)p.drafter.Drafted=false;
    }
    static void Arrived(PocketMapExit __instance){
        if(__instance.entrance is not GuildStair stair)return;
        var g=GuildLedger.CurrentLedger;
        if(g.stage==GuildStage.Return && g.missionGate==stair)g.Refresh();
    }
}
