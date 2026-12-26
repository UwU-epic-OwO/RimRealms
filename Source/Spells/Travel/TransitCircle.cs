using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed class TransitCircle : Building,IRenameable
{
    internal PlanetTile target=PlanetTile.Invalid;
    internal Pawn wizard;
    internal bool gathering,bound,charged;
    int due;
    bool giftConfirmed;
    string title;
    internal CompTransporter Hold=>GetComp<CompTransporter>();
    static ThingDef Seal=>ThingDef.Named("RimRealms_Circle");
    public string BaseLabel=>gathering?"Teleport · "+(wizard?.LabelShort??"gathering point"):def.label;
    public string RenamableLabel {get=>title??BaseLabel;set=>title=value;}
    public string InspectLabel=>RenamableLabel;
    public override string LabelNoCount=>RenamableLabel;
    sealed class Rename : Dialog_Rename<TransitCircle>{internal Rename(TransitCircle c):base(c){}}
    // Only the middle cell owns the building. The other eight cells must fit its art.
    internal static bool OpenSeal(Map map,IntVec3 center){
        foreach(var cell in CellRect.CenteredOn(center,1)){
            if(!cell.InBounds(map) || cell.Fogged(map) || !cell.Standable(map) ||
                cell.GetEdifice(map)!=null || cell.ContainsStaticFire(map))return false;
            foreach(var thing in cell.GetThingList(map))
                if(thing is Building or Blueprint or Frame or Corpse || thing.def.category==ThingCategory.Item ||
                    thing is Plant plant && plant.def.plant.IsTree)return false;
        }
        foreach(var other in map.listerThings.ThingsOfDef(Seal))
            if(Math.Abs(other.Position.x-center.x)<3 && Math.Abs(other.Position.z-center.z)<3)return false;
        return !GenSpawn.WouldWipeAnythingWith(center,Rot4.North,Seal,map,_=>true);
    }
    internal static bool CanPlace(Pawn p,IntVec3 c){
        var map=p.Map;
        return map!=null && c.InBounds(map) && c.InHorDistOf(p.Position,6) && OpenSeal(map,c) &&
            (p.Position==c || GenSight.LineOfSight(p.Position,c,map,true));
    }
    internal static void Preview(Pawn pawn,IntVec3 center){
        if(!center.InBounds(pawn.Map))return;
        var color=CanPlace(pawn,center)?new Color(.35f,1f,.83f,.88f):new Color(1f,.29f,.19f,.84f);
        GhostDrawer.DrawGhostThing(center,Rot4.North,Seal,null,color,AltitudeLayer.Blueprint);
        GenDraw.DrawFieldEdges(CellRect.CenteredOn(center,1).ClipInsideMap(pawn.Map).Cells.ToList(),color);
    }
    internal static TransitCircle Place(Pawn p,IntVec3 c,PlanetTile tile,bool gather){
        var seal=(TransitCircle)ThingMaker.MakeThing(Seal);
        seal.SetFaction(Faction.OfPlayer);
        seal.target=tile;
        seal.gathering=gather;
        seal.charged=!gather;
        if(gather){
            seal.wizard=p;
            // The party's caravan capacity is enforced separately at departure.
            seal.Hold.massCapacityOverride=10000;
        }
        GenSpawn.Spawn(seal,c,p.Map);
        CombatFeedback.Play(BattleCue.Raise,seal.DrawPos,p.Map);
        Find.Selector.ClearSelection();
        Find.Selector.Select(seal);
        return seal;
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref target,"rrDestination",PlanetTile.Invalid);
        Scribe_Values.Look(ref title,"rrName");
        Scribe_References.Look(ref wizard,"rrWizard");
        Scribe_Values.Look(ref gathering,"rrGathering");
        Scribe_Values.Look(ref bound,"rrBound");
        Scribe_Values.Look(ref charged,"rrCharged");
        Scribe_Values.Look(ref giftConfirmed,"rrGiftConfirmed");
        Scribe_Values.Look(ref due,"rrDeparture");
        if(Scribe.mode==LoadSaveMode.PostLoadInit && gathering)Hold.massCapacityOverride=10000;
    }
    internal static Command_Action Button(string label,string description,Action use,string reason=null){
        var button=new Command_Action{defaultLabel=DisplayText.Get(label),defaultDesc=DisplayText.Get(description),action=use,
            groupable=false,icon=label switch{
                "Load"=>ContentFinder<Texture2D>.Get("UI/Commands/LoadTransporter"),
                "Unload"=>CompTransporter.CancelLoadCommandTex,
                "Destination"=>TexButton.ShowWorldFeatures,
                "Bind circle"=>DivineArt.Icon(56),
                "Recharge"=>TexButton.Reload,
                "Send gift"=>TexButton.Drop,
                "Rename"=>TexButton.Rename,
                "Dismiss" or "Stop departure" or "Cancel Teleport"=>TexButton.CloseXBig,
                _=>DivineArt.Icon(55)
            }};
        if(reason!=null)button.Disable(reason);
        return button;
    }
    string Route=>target.Valid?WorldDestinations.Label(target)+" · "+WorldDestinations.Accuracy(target,!gathering)+"% on target":"Choose a destination";
    float Load=>CollectionsMassCalculator.MassUsage(Hold.innerContainer,IgnorePawnsInventoryMode.DontIgnore,false,false);
    float Limit=>CollectionsMassCalculator.Capacity(Hold.innerContainer.OfType<Pawn>().ToList(),null);
    public override string GetInspectString(){
        var note=gathering?"Board "+(wizard?.LabelShort??"the caster")+" and up to eight companions.":"";
        if(gathering)note+=$"\nCaravan load {Load:0.#} / {Limit:0.#} kg";
        else note=(bound?"Permanent":"Single use")+(charged?" · Ready":" · Requires a new inscription");
        if(due>0)note+=" · Departing in "+Math.Max(0,(due-GenTicks.TicksGame+59)/60)+"s";
        return (Route+"\n"+note+"\n"+base.GetInspectString()).TrimEnd();
    }
    internal void LoadParty(){
        if(Spawned && due==0)Find.WindowStack.Add(new Dialog_LoadTransporters(Map,new List<CompTransporter>{Hold}));
    }
    internal void Unload(){
        due=0;
        if(!Hold.CancelLoad(Map))Hold.CleanUpLoadingVars(Map);
    }
    internal string Problem(){
        if(!Spawned || Faction!=Faction.OfPlayer)return "The circle is unavailable.";
        if(WorldDestinations.Problem(Map.Tile,target,!gathering) is string reason)return reason;
        if(!gathering && !charged)return "Recharge this circle first.";
        if(Hold.AnythingLeftToLoad)return "Wait for loading to finish or cancel the load.";
        var contents=Hold.innerContainer;
        if(contents.Count==0)return "Load travelers or supplies first.";
        var people=contents.OfType<Pawn>().ToList();
        if(people.Any(p=>p.Dead || p is SummonedPawn))return "Unload dead or magically bound passengers.";
        if(gathering){
            if(wizard==null || !people.Contains(wizard))return "Include the caster in the load.";
            if(wizard.GetComp<OriginComp>().JourneyProblem() is string issue)return issue;
            if(people.Count>9)return "Choose at most eight companions.";
            if(Load>Limit+.001f)return $"Caravan overloaded by {Load-Limit:0.#} kg.";
        }else if(Hold.OverMassCapacity)return "The load exceeds 500 kg.";
        if(people.Count==0){
            var town=Find.WorldObjects.SettlementAt(target);
            if(town?.Faction==Faction.OfPlayer && town.Map!=null)return null;
            return town!=null && TransportersArrivalAction_GiveGift.CanGiveGiftTo(new[]{Hold},town)
                ?null:"Send a mobile colonist or choose a base that accepts cargo.";
        }
        if(!people.Any(p=>p.IsFreeColonist && !p.Downed && !p.InMentalState))return "Include a mobile colonist to lead the caravan.";
        if(contents.Any(t=>t is not Pawn) && !people.Any(p=>p.inventory!=null))return "No passenger can hold the cargo.";
        return null;
    }
    bool Gift=>!gathering && !Hold.innerContainer.OfType<Pawn>().Any() && Find.WorldObjects.SettlementAt(target)?.Faction!=Faction.OfPlayer;
    void Confirm(){
        if(Problem()!=null)return;
        bool sendingGift=Gift;
        string detail=sendingGift?"Give all loaded cargo to this faction as a gift? This cannot be undone.":
            gathering?"Cast Teleport using one rank 7 slot?"+(WorldDestinations.Odds(target)<100?" A miss can land the party up to three tiles away.":""):
            "Send this load through the circle?";
        Find.WindowStack.Add(new PassageWindow(target,!gathering,()=>{
            if(!Spawned || due!=0 || Problem()!=null || sendingGift!=Gift)return;
            giftConfirmed=sendingGift;
            due=GenTicks.TicksGame+(gathering?wizard.GetComp<OriginComp>().JourneyTime:60);
        },Gift?"Send gift":gathering?"Cast Teleport":"Send",detail,wizard?.GetComp<OriginComp>()?.PawnStyle));
    }
    internal bool Depart(){
        due=0;
        bool approved=giftConfirmed;
        giftConfirmed=false;
        if(Problem() is string reason){
            Messages.Message(DisplayText.Get(reason),MessageTypeDefOf.RejectInput,false);
            return false;
        }
        var contents=Hold.innerContainer;
        var people=contents.OfType<Pawn>().ToList();
        var town=Find.WorldObjects.SettlementAt(target);
        if(people.Count==0){
            if(Gift!=approved)return false;
            if(Gift){
                var gift=new ActiveTransporterInfo();
                contents.TryTransferAllToContainer(gift.innerContainer,false);
                new TransportersArrivalAction_GiveGift(town).Arrived(new(){gift},target);
            }else{
                var map=town.Map;
                var cell=map.listerBuildings.allBuildingsColonist.OfType<TransitCircle>().FirstOrDefault(c=>c.bound)?.Position
                    ??map.mapPawns.FreeColonistsSpawned.FirstOrDefault()?.Position??map.Center;
                if(!contents.TryDropAll(cell,map,ThingPlaceMode.Near))return false;
            }
        }else{
            // Keep everything in a real owner until all stacks have a carrier.
            foreach(var item in contents.Where(t=>t is not Pawn).ToList()){
                var carrier=people.Where(p=>p.inventory!=null).OrderByDescending(p=>MassUtility.Capacity(p)-MassUtility.GearAndInventoryMass(p)).First();
                if(!contents.TryTransferToContainer(item,carrier.inventory.innerContainer,false))return false;
            }
            if(gathering)wizard.GetComp<OriginComp>().SpendJourney();
            foreach(var pawn in people)contents.Remove(pawn);
            Hold.CancelLoad(Map);
            var caravan=CaravanMaker.MakeCaravan(people,Faction.OfPlayer,Map.Tile,true);
            TravelArrival.Jump(caravan,target,!gathering);
        }
        Hold.CleanUpLoadingVars(Map);
        CombatFeedback.Play(BattleCue.Dash,DrawPos,Map);
        charged=false;
        if(!bound)Destroy();
        return true;
    }
    protected override void Tick(){
        base.Tick();
        if(!Spawned)return;
        if(due>0 && GenTicks.TicksGame>=due){Depart();return;}
        if((charged || due>0) && this.IsHashIntervalTick(12) && Map==Find.CurrentMap && Find.CameraDriver.CurrentViewRect.Contains(Position)){
            float angle=GenTicks.TicksGame*.6f;
            for(int i=0;i<3;i++){
                var p=DrawPos+Vector3Utility.FromAngleFlat(angle+i*120)*1.16f;
                var spark=FleckMaker.GetDataStatic(p,Map,FleckDefOf.LightningGlow,.45f);
                spark.instanceColor=new Color(.47f,.94f,1f);
                Map.flecks.CreateFleck(spark);
            }
        }
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        if(Faction!=Faction.OfPlayer)yield break;
        if(due>0){
            yield return Button("Stop departure","Keep the load here.",()=>due=0);
            yield break;
        }
        yield return Button("Destination","Choose a new destination and preview the odds.",()=>WorldDestinations.Choose(Map.Tile,!gathering,t=>{if(Spawned)target=t;}));
        yield return Button("Load",gathering?"Select the caster, up to eight companions and their supplies.":"Choose passengers and supplies. Supplies alone are a gift at foreign bases.",LoadParty);
        string problem=Problem();
        yield return Button(problem==null && Gift?"Send gift":gathering?"Cast Teleport":"Send",Route,Confirm,problem);
        if(Hold.LoadingInProgressOrReadyToLaunch || Hold.innerContainer.Count>0)
            yield return Button("Unload","Cancel all loading jobs and release the passengers and cargo.",Unload);
        if(!gathering && (!bound || !charged)){
            bool bind=!bound;
            yield return Button(bind?"Bind circle":"Recharge",bind?"A caster works for four colony hours and spends 500 silver to make this circle permanent.":"Spend one rank 5 slot and 50 silver for another journey.",()=>Assign(bind));
        }
        yield return Button("Rename","Name this seal.",()=>Find.WindowStack.Add(new Rename(this)));
        yield return Button("Dismiss","Unload everything and erase this seal.",()=>Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
            "Erase "+RenamableLabel+" and release its contents?",()=>{if(Spawned){Unload();if(Hold.innerContainer.Count==0)Destroy();}},true)));
    }
    void Assign(bool bind){
        var list=new List<FloatMenuOption>();
        foreach(var p in Map.mapPawns.FreeColonistsSpawned){
            if(p.GetComp<OriginComp>() is not OriginComp c || !c.AvailablePage(SpellLists.Index("circle")) || !c.Prepared("circle"))continue;
            string issue=p.Drafted?"Undraft first":c.InscriptionProblem(bind);
            list.Add(new FloatMenuOption(DisplayText.Get(p.LabelShortCap+(issue==null?"":" · "+issue)),issue!=null?null:()=>{
                var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RimRealms_Inscribe"),this);
                job.count=bind?1:0;
                p.jobs.TryTakeOrderedJob(job);
            }));
        }
        if(list.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(list));
        else Messages.Message(DisplayText.Get("Requires a caster with Teleportation Circle prepared."),MessageTypeDefOf.RejectInput,false);
    }
}

public sealed class InscribeDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        var seal=job.targetA.Thing as TransitCircle;
        var c=pawn.GetComp<OriginComp>();
        bool bind=job.count==1;
        this.FailOn(()=>seal?.Spawned!=true || seal.gathering || seal.bound==bind || !bind && seal.charged || pawn.Drafted);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        var toil=Toils_General.Wait(bind?10000:360,TargetIndex.A);
        toil.WithProgressBarToilDelay(TargetIndex.A);
        yield return toil;
        var finish=ToilMaker.MakeToil();
        finish.initAction=()=>{
            if(c.InscriptionProblem(bind) is string issue){
                Messages.Message(DisplayText.Get(issue),MessageTypeDefOf.RejectInput,false);
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            c.Inscribe(bind);
            if(bind)seal.bound=true;
            else seal.charged=true;
            CombatFeedback.Play(BattleCue.Raise,seal.DrawPos,seal.Map);
        };
        finish.defaultCompleteMode=ToilCompleteMode.Instant;
        yield return finish;
    }
}
