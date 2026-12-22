using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

internal sealed partial class CharacterSheet
{
    internal static void ShowGate(Pawn p)=>BookFor(p).ShowSchool("Conjuration","gate");
    internal static void ShowEarth(Pawn p)=>BookFor(p).ShowSchool("Conjuration","earth");
}

public sealed partial class OriginComp
{
    internal void ProbeTravelReload(Action<bool,string> check){
        check(HasEarth && earth.Spawned && earth.workSettings.WorkIsActive(WorkTypeDefOf.Mining),"Restored earth elemental");
        check(focusField?.id=="gate" && focusField.gateOrigin==Caster.Position,"Restored portal");
        CheckGateOrders(check,Caster);
        var circle=Caster.Map.listerBuildings.allBuildingsColonist.OfType<TransitCircle>().Single();
        check(circle.bound && circle.charged && circle.target.Valid && circle.Hold.innerContainer.Single().stackCount==5,
            "Restored permanent circle, destination and cargo");
        var ally=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,Caster.Map.Tile);
        check(circle.Hold.innerContainer.TryAdd(ally,false) && circle.Problem()==null,"Add traveler to saved freight "+circle.Problem());
        check(circle.Depart() && circle.Spawned && !circle.charged && ally.GetCaravan()?.Tile==circle.target &&
            ally.inventory.innerContainer.Any(t=>t.def==ThingDefOf.Steel && t.stackCount==5),"Bound passage to foreign base with supplies");
        Find.WindowStack.WindowOfType<FloatMenu>()?.Close();
        Find.WindowStack.WindowOfType<ChoiceMenu>()?.Close();
        var goal=focusField.center;
        var group=spells.party;
        check(spells.cast=="teleport" && group?.Count==2 && ReleaseSpell() && Caster.Position==goal &&
            group.All(p=>p.Position.InHorDistOf(goal,3)) && SlotsLeft(7)==0,"Restored party cast");
        check(Traverse(focusField,Caster) && Caster.Position==focusField.gateOrigin,"Return through saved portal");
        var orders=FloatMenuMakerMap.GetOptions(new(){Caster},focusField.center.ToVector3Shifted(),out _);
        check(orders.Any(o=>o.Label.Contains("Use arcane gate") && !o.Disabled),"Live portal right-click order");
        ProbeDestinationUI(check);
    }
    internal void ProbeTravel(Action<bool,string> check){
        spells=new SpellState();
        divineReady=null;
        Caster.stances.SetStance(new Stance_Mobile());
        DestinationChecks.Run(check,Caster.Map);
        ArrivalChecks.Run(check,Caster.Map);
        ProbeHand(check);
        ProbeEarth(check);
        for(int n=10;n<=13;n++)check(Advance(PathClass.Wizard,"","","",null),"Travel Wizard "+n);
        ProbeLoadout("circle","gate","teleport");
        ProbeCircle(check);
        var map=Caster.Map;
        var origin=Caster.Position;
        var group=Arrivals(origin,1.5f,false).Take(2).Select(c=>{
            var ally=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,map.Tile);
            GenSpawn.Spawn(ally,c,map);
            ally.health.AddHediff(HediffDefOf.Anesthetic);
            return ally;
        }).ToArray();
        try{
            var goal=GenRadial.RadialCellsAround(origin,16,false).First(c=>!origin.InHorDistOf(c,8) &&
                GroundTarget("gate",c) && Arrivals(c,3,false).Count()>=3);
            check(group.Length==2 && group.All(Traveller),"Rescue party");
            check(BeginGround("gate",6,goal) && ReleaseSpell() && Actions().Any(a=>a.Id=="traverseGate"),"Open gate");
            var gate=focusField;
            CheckGateOrders(check,group[0]);
            int slots=SlotsLeft(7);
            check(Traverse(gate,group[0]) && group[0].Position==goal,"Outbound gate");
            check(!BeginGround("teleport",7,goal,null,group),"Distant passenger");
            check(Traverse(gate,group[0]) && group[0].Position.InHorDistOf(origin,1.5f) && SlotsLeft(6)==0,"Return through gate");
            check(SummonEarth() && BeginGround("teleport",7,goal,null,group),"Save transport warmup");
            demo.bound=true;
            var freight=ThingMaker.MakeThing(ThingDefOf.Steel);
            freight.stackCount=5;
            TransporterUtility.InitiateLoading(new[]{demo.Hold});
            check(demo.Hold.innerContainer.TryAdd(freight,false),"Save loaded permanent circle");
            GameDataSaveLoader.SaveGame("TravelCheck");
            demo.Unload();
            freight.Destroy();
            demo.bound=false;
            CancelCast();
            earth.Dissolve();
            EndConcentration();
            check(!Traverse(gate,Caster),"Closed portal");
            check(BeginGround("teleport",7,goal,null,group),"Start Teleport");
            spells.party[0]=null;
            check(!ReleaseSpell() && SlotsLeft(7)==slots && Caster.Position==origin,"No partial Teleport");
            check(BeginGround("teleport",7,goal,null,group) && ReleaseSpell() && Caster.Position==goal &&
                group.All(p=>p.Position!=goal && p.Position.InHorDistOf(goal,3)) &&
                group[0].Position!=group[1].Position && SlotsLeft(7)==slots-1,"Group Teleport");
        }finally{
            foreach(var p in group)p.Destroy();
            Caster.Position=origin;
            Caster.Notify_Teleported();
            divineReady=null;
        }
    }
}
