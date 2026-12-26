using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

internal static class TravelArrival
{
    internal static void Jump(Caravan caravan,PlanetTile target,bool circle){
        var actual=circle?target:WorldDestinations.Resolve(target);
        if(actual!=target)Messages.Message(DisplayText.Get("Teleport went astray. The party arrived at "+WorldDestinations.Label(actual)+"."),caravan,MessageTypeDefOf.CautionInput,false);
        WorldDestinations.RecordVisit(actual);
        Move(caravan,actual);
    }
    internal static void Move(Caravan caravan,PlanetTile target){
        caravan.pather.StopDead();
        caravan.Tile=target;
        caravan.Notify_Teleported();

        var settlement=Find.WorldObjects.SettlementAt(target);
        if(settlement?.Faction==Faction.OfPlayer && settlement.Map is Map map){
            EnterHome(caravan,map);
            return;
        }

        var options=new List<FloatMenuOption>();
        foreach(var obj in Find.WorldObjects.ObjectsAt(target)){
            if(obj is Caravan other && other!=caravan && other.IsPlayerControlled){
                options.Add(new FloatMenuOption(DisplayText.Get("CommandMergeCaravans".Translate()+" ("+other.LabelCap+")"),
                    ()=>Merge(caravan,other)));
            }else if(obj is Settlement || obj is Site){
                options.AddRange(obj.GetFloatMenuOptions(caravan));
            }
        }
        if(options.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(options));
        Messages.Message(DisplayText.Get(caravan.LabelCap+" arrived at "+WorldDestinations.Label(target)+"."),caravan,MessageTypeDefOf.PositiveEvent,false);
    }

    static void Merge(Caravan caravan,Caravan other){
        if(!caravan.Spawned || !other.Spawned || caravan.Tile!=other.Tile ||
            !caravan.IsPlayerControlled || !other.IsPlayerControlled)return;
        var selector=Find.WorldSelector;
        selector.ClearSelection();
        selector.Select(caravan,false);
        selector.Select(other,false);
        CaravanMergeUtility.TryMergeSelectedCaravans();
    }

    static void EnterHome(Caravan caravan,Map map){
        const CaravanDropInventoryMode unload=CaravanDropInventoryMode.UnloadIndividually;
        foreach(var building in map.listerBuildings.allBuildingsColonist){
            if(building is not TransitCircle {bound:true} || !building.Spawned)continue;
            var cells=GenRadial.RadialCellsAround(building.Position,5,true)
                .Where(c=>c.InBounds(map) && c.Standable(map) && !c.Fogged(map) &&
                    !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null &&
                    (c==building.Position || GenSight.LineOfSight(building.Position,c,map,true))).ToList();
            if(cells.Count<caravan.PawnsListForReading.Count)continue;
            int next=0;
            CaravanEnterMapUtility.Enter(caravan,map,p=>cells[next++],unload);
            if(next>0)SpellBursts.CircleAt(map,building.Position);
            return;
        }
        CaravanEnterMapUtility.Enter(caravan,map,CaravanEnterMode.Edge,unload);
    }
}
