using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed class DestinationHistory : GameComponent
{
    HashSet<long> visited=new();
    public DestinationHistory(Game game){}
    static long Key(PlanetTile tile)=>((long)tile.Layer.LayerID<<32)|(uint)tile.tileId;
    internal bool Knows(PlanetTile tile)=>visited.Contains(Key(tile));
    internal void Visit(PlanetTile tile)=>visited.Add(Key(tile));
    public override void ExposeData(){
        Scribe_Collections.Look(ref visited,"rimDndVisitedTiles",LookMode.Value);
        visited??=new();
    }
    public override void GameComponentTick(){
        if(Find.TickManager.TicksGame%60!=0)return;
        foreach(var caravan in Find.WorldObjects.Caravans)
            if(caravan.IsPlayerControlled && !caravan.pather.Moving && caravan.Tile.Valid)
                Visit(caravan.Tile);
    }
}

internal static class WorldDestinations
{
    static DestinationHistory History=>Current.Game.GetComponent<DestinationHistory>();
    internal static void RecordVisit(PlanetTile tile){
        if(tile.Valid)History.Visit(tile);
    }
    internal static string Problem(PlanetTile origin,PlanetTile target,bool circle){
        if(!target.Valid || !Find.WorldGrid.InBounds(target))return "Choose a world tile.";
        if(target.Layer!=origin.Layer)return "Choose a tile on the same layer.";
        if(target==origin)return "Choose another tile.";
        if(!target.LayerDef.canFormCaravans || !Find.WorldPathGrid.Passable(target))
            return "Caravans cannot travel here.";
        if(circle){
            var town=Find.WorldObjects.SettlementAt(target);
            if(town?.Faction==null || town.def==WorldObjectDefOf.Camp || town.def.isTempIncidentMapOwner)
                return "Choose a permanent faction settlement.";
        }
        return null;
    }
    internal static int Odds(PlanetTile target){
        var town=Find.WorldObjects.SettlementAt(target);
        if(town?.Faction==Faction.OfPlayer || (town?.trader!=null && town.EverVisited) || History.Knows(target))return 100;
        return town!=null || Find.WorldObjects.AnySiteAt(target)?95:80;
    }
    internal static int Accuracy(PlanetTile target,bool circle)=>circle?100:Odds(target);
    internal static string Label(PlanetTile target){
        string name=Find.WorldObjects.SettlementAt(target)?.LabelCap ?? Find.WorldObjects.SiteAt(target)?.LabelCap;
        return name==null?"Tile "+target.tileId:name+" (tile "+target.tileId+")";
    }
    internal static PlanetTile Resolve(PlanetTile target){
        int odds=Odds(target);
        if(odds==100 || Rand.Range(0,100)<odds)return target;
        return Nearby(target);
    }
    internal static PlanetTile Nearby(PlanetTile target){
        var seen=new HashSet<PlanetTile>{target};
        var fringe=new List<PlanetTile>{target};
        var neighbors=new List<PlanetTile>();
        var landings=new List<PlanetTile>();
        for(int distance=1;distance<=3;distance++){
            var next=new List<PlanetTile>();
            foreach(var tile in fringe){
                Find.WorldGrid.GetTileNeighbors(tile,neighbors);
                foreach(var other in neighbors){
                    if(other.Layer!=target.Layer || !seen.Add(other))continue;
                    next.Add(other);
                    if(Find.WorldPathGrid.Passable(other) && !Find.WorldObjects.AnyWorldObjectAt(other))
                        landings.Add(other);
                }
            }
            fringe=next;
        }
        return landings.Count==0?target:landings.RandomElement();
    }
    internal static void Choose(PlanetTile origin,bool circle,Action<PlanetTile> accept,SheetStyle style=null){
        bool returnToMap=!WorldRendererUtility.WorldRendered;
        CameraJumper.TryJump(origin);
        Find.WorldSelector.ClearSelection();
        string Preview(PlanetTile tile)=>Label(tile)+" — "+Accuracy(tile,circle)+"% on target";
        Find.WorldTargeter.BeginTargeting(info=>{
            var tile=info.Tile;
            string problem=Problem(origin,tile,circle);
            if(problem!=null){
                Messages.Message(DisplayText.Get(problem),MessageTypeDefOf.RejectInput,false);
                return false;
            }
            string risk=Accuracy(tile,circle)<100?"A miss places the party on open ground up to three tiles away.":"Your party will arrive at the selected destination.";
            if(Find.WorldObjects.SettlementAt(tile)?.Faction?.HostileTo(Faction.OfPlayer)==true)
                risk+=" Hostile settlement. Arrival does not start an attack.";
            Find.WindowStack.Add(new PassageWindow(tile,circle,()=>accept(tile),
                returnToMap?"Choose destination":"Cast Teleport",risk,style));
            return true;
        },true,closeWorldTabWhenFinished:returnToMap,
            extraLabelGetter:info=>Problem(origin,info.Tile,circle)??Preview(info.Tile),
            originForClosest:origin,showCancelButton:true);
    }
}
