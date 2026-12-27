using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Save orders on their own objects. This transient index only visits marked targets.
public sealed class ServiceOrders : MapComponent
{
    public ServiceOrders(Map map):base(map){}
    readonly HashSet<WorkTune> marked=new();
    internal void Index(WorkTune tune){
        if(tune.Marked)marked.Add(tune);
        else marked.Remove(tune);
    }
    internal void Forget(WorkTune tune)=>marked.Remove(tune);
    internal bool Empty=>marked.Count==0;
    internal IEnumerable<Thing> Targets(Pawn p){
        foreach(var t in marked){
            var target=t.OrderTarget;
            if(target?.Spawned==true && target.Map==p.Map)yield return target;
        }
    }
    internal bool Valid(Pawn p,Job job,WorkTune target){
        var source=job.targetC.Thing?.TryGetComp<WorkTune>();
        return source!=null && source.OrderTarget==target.parent &&
            source.MatchesOrder(p,target,(Adjustment)Math.Abs(job.interactableIndex),job.interactableIndex<0);
    }
    internal void Complete(WorkTune t){
        if(t.pending!=Adjustment.None)t.StopOrders();
    }
    internal Job JobFor(Pawn worker,Thing t){
        var target=t.TryGetComp<WorkTune>();
        if(target==null || !worker.CanReserveAndReach(t,PathEndMode.Touch,Danger.Some))return null;
        // A garment, turret or lab carries its own order. Only a charging mech needs an external source.
        if(t is not Pawn && !target.Marked)return null;
        foreach(var source in marked){
            if(source.OrderTarget!=t)continue;
            bool renew=source.pending==Adjustment.None;
            var next=renew?target.mode:source.pending;
            if(!source.MatchesOrder(worker,target,next,renew) || !target.Eligible(worker,next,target.recipe,renew,true))continue;
            var supply=WorkTune.Supply(worker,target.Material,5);
            if(supply==null)return null;
            var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_Service"),t,supply,source.parent);
            job.count=5;
            job.interactableIndex=(int)next*(renew?-1:1);
            job.dutyTag=target.recipe?.defName;
            return job;
        }
        return null;
    }
}

public sealed class WorkGiver_Artifice : WorkGiver_Scanner
{
    public override bool ShouldSkip(Pawn pawn,bool forced=false)=>!pawn.IsColonistPlayerControlled ||
        pawn.Map.GetComponent<ServiceOrders>().Empty;
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)=>pawn.Map.GetComponent<ServiceOrders>().Targets(pawn);
    public override Job JobOnThing(Pawn pawn,Thing t,bool forced=false)=>pawn.Map.GetComponent<ServiceOrders>().JobFor(pawn,t);
}

public sealed partial class OriginComp
{
    internal int hospitalLab;
}

public sealed partial class WorkTune
{
    internal Adjustment pending;
    Thing station;
    Pawn supervisor;
    internal Pawn relayOwner;
    internal string priorityBill;
    bool atCharge;
    internal void EnableCharger(){
        if(parent is not Building_MechCharger || !parent.Spawned || parent.Faction!=Faction.OfPlayer)return;
        atCharge=true;
        RefreshOrder();
    }
    internal int repairUntil,repairJob=-1,coverUntil;
    internal bool Marked=>pending!=Adjustment.None || atCharge || priorityBill!=null;
    internal Thing OrderTarget=>atCharge?(parent as Building_MechCharger)?.CurrentlyChargingMech:parent;
    internal Bill_Production Bill=>(parent as Building_WorkTable)?.BillStack.Bills.OfType<Bill_Production>()
        .FirstOrDefault(b=>b.GetUniqueLoadID()==priorityBill);
    internal bool Priority=>priorityBill!=null && supervisor?.GetComp<OriginComp>()?.hospitalLab==parent.thingIDNumber;
    void ExposeService(){
        Scribe_Values.Look(ref pending,"rrServicePending");
        Scribe_References.Look(ref station,"rrServiceStation");
        Scribe_References.Look(ref relayOwner,"rrRelayOwner");
        Scribe_References.Look(ref supervisor,"rrPriorityOwner");
        Scribe_Values.Look(ref priorityBill,"rrPriorityBill");
        Scribe_Values.Look(ref atCharge,"rrAtCharge");
        Scribe_Values.Look(ref repairUntil,"rrMechPrepared");
        Scribe_Values.Look(ref repairJob,"rrPreparedJob",-1);
        Scribe_Values.Look(ref coverUntil,"rrCoverUntil");
    }
    internal void RefreshOrder()=>parent.Map?.GetComponent<ServiceOrders>().Index(this);
    internal void StopOrders(){
        pending=Adjustment.None;
        priorityBill=null;
        supervisor=null;
        station=null;
        atCharge=false;
        RefreshOrder();
    }
    public override void PostDeSpawn(Map map,DestroyMode mode){
        map.GetComponent<ServiceOrders>()?.Forget(this);
        if(pending!=Adjustment.None)StopOrders();
    }
    internal void SetPriority(Pawn author,Bill_Production bill){
        supervisor=author;
        priorityBill=bill.GetUniqueLoadID();
        author.GetComp<OriginComp>().hospitalLab=parent.thingIDNumber;
        RefreshOrder();
    }
    internal void Queue(Thing bench,Adjustment next){
        pending=next;
        station=bench;
        RefreshOrder();
    }
    internal bool MatchesOrder(Pawn p,WorkTune target,Adjustment next,bool renew){
        if(!Marked || !parent.Spawned || parent.Map!=p.Map || parent.IsForbidden(p) || parent.IsBurning())return false;
        if(!renew){
            if(pending!=next || target!=this || left!=0 || !Expert(p,Clothing?"Armorer":"Artillerist",15))return false;
            return InstalledGun || Clothing && parent is Apparel {WornByCorpse:false} && parent.IsInAnyStorage() && station is Building_WorkTable table &&
                table.Spawned && table.Map==p.Map && table.Faction==Faction.OfPlayer && !table.IsForbidden(p) &&
                table.UsableForBillsAfterFueling() && p.CanReach(table,PathEndMode.Touch,Danger.Some);
        }
        if(target.left!=0 || target.mode!=next || next==Adjustment.None)return false;
        if(atCharge)return parent.Faction==Faction.OfPlayer && Charging && target.parent==OrderTarget &&
            Expert(p,"Battle Smith",15);
        if(!Priority || !Expert(supervisor,"Alchemist",15) || supervisor.Faction!=Faction.OfPlayer || target!=this ||
            Bill is not Bill_Production bill || bill.suspended || bill.repeatMode!=BillRepeatModeDefOf.TargetCount ||
            recipe!=bill.recipe || !bill.PawnAllowedToStartAnew(p) || recipe.FirstSkillRequirementPawnDoesntSatisfy(p)!=null ||
            !bill.ShouldDoNow() || !((Building_WorkTable)parent).UsableForBillsAfterFueling())return false;
        // A high-priority medicine order cannot jump an earlier runnable bill.
        return !bill.billStack.Bills.TakeWhile(b=>b!=bill).Any(b=>b.ShouldDoNow() && b.PawnAllowedToStartAnew(p));
    }
    internal static bool Expert(Pawn p,string path,int level)=>p is {Dead:false} && p.GetComp<OriginComp>() is OriginComp o &&
        o.ArtificerRank>=level && o.Discipline==path;
    internal static Thing Supply(Pawn p,ThingDef def,int count)=>p.Map.listerThings.ThingsOfDef(def)
        .Where(t=>t.stackCount>=count && !t.IsForbidden(p) && !t.IsBurning() &&
            p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Some,1,count))
        .OrderBy(t=>t.Position.DistanceToSquared(p.Position)).FirstOrDefault();
    string ServiceInfo(){
        if(pending!=Adjustment.None)return "RR_PendingService".Translate(Name(pending));
        if(Priority && Bill is Bill_Production bill)return "RR_PriorityInfo".Translate(bill.LabelCap,bill.targetCount);
        if(atCharge)return "RR_AtCharge".Translate();
        if(repairUntil>GuildLedger.Now)return "RR_PreparedInfo".Translate((repairUntil-GuildLedger.Now).ToStringTicksToPeriod());
        if(coverUntil>GuildLedger.Now)return "RR_CoverInfo".Translate((coverUntil-GuildLedger.Now).ToStringTicksToPeriod());
        return null;
    }
    internal IEnumerable<Gizmo> ServiceCommands(){
        if(parent.def.defName=="Turret_TacticalTurret")yield break;
        Command_Action Command(string key,Action action)=>new(){defaultLabel=("RR_"+key).Translate(),
            defaultDesc=("RR_"+key+"Help").Translate(),icon=Material.uiIcon,groupable=false,action=action};
        if(Marked)yield return Command("CancelService",StopOrders);
        if(pending!=Adjustment.None)yield break;
        bool Has(string path,int n=15)=>parent.Map.mapPawns.FreeColonistsSpawned.Any(p=>Expert(p,path,n));
        if(parent.def.defName=="DrugLab" && Has("Alchemist"))yield return Command("Hospital",ChoosePriority);
        if(parent.def.defName is "HandTailoringBench" or "ElectricTailoringBench" && Has("Armorer"))
            yield return Command("Crew",ChooseCrew);
        if(InstalledGun && Has("Artillerist") && Find.Selector.SelectedObjects.OfType<Building_TurretGun>()
            .FirstOrDefault(t=>t.GetComp<WorkTune>()?.InstalledGun==true && t.Faction==Faction.OfPlayer)==parent)
            yield return Command("BatteryService",()=>Group(Find.Selector.SelectedObjects.OfType<Building_TurretGun>()
                .Select(t=>t.GetComp<WorkTune>()).Where(t=>t?.InstalledGun==true).ToList(),false));
        if(parent is Building_MechCharger && !atCharge && Has("Battle Smith"))
            yield return Command("AtCharge",EnableCharger);
        if(parent is Pawn mech && Has("Battle Smith",5) && MechRepairUtility.CanRepair(mech))
            yield return Command("PrepareRepair",()=>FieldRepairs.Prepare(mech));
    }
    static void Show(List<FloatMenuOption> list){
        if(list.Count==0)Messages.Message("RR_NoService".Translate(),MessageTypeDefOf.RejectInput,false);
        else Find.WindowStack.Add(new FloatMenu(list));
    }
    void ChoosePriority(){
        var list=new List<FloatMenuOption>();
        foreach(var b in ((Building_WorkTable)parent).BillStack.Bills.OfType<Bill_Production>())
            if(b.recipe==recipe && b.repeatMode==BillRepeatModeDefOf.TargetCount && b.recipe.products[0].thingDef==ThingDefOf.MedicineIndustrial)
                foreach(var p in parent.Map.mapPawns.FreeColonistsSpawned.Where(p=>Expert(p,"Alchemist",15)))
                    list.Add(new FloatMenuOption(p.LabelShortCap+" · "+b.LabelCap+" ×"+b.targetCount,()=>SetPriority(p,b)));
        Show(list);
    }
    void ChooseCrew(){
        var items=parent.Map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel).OfType<Apparel>()
            .Where(a=>a.IsInAnyStorage() && !a.WornByCorpse && a.GetComp<WorkTune>() is {Clothing:true,left:0,pending:Adjustment.None})
            .GroupBy(a=>a.def).OrderBy(g=>g.Key.label);
        Show(items.Select(g=>new FloatMenuOption(g.Key.LabelCap+" ×"+g.Count(),
            ()=>Group(g.Select(a=>a.GetComp<WorkTune>()).ToList(),true))).ToList());
    }
    void Group(List<WorkTune> targets,bool clothing){
        var list=new List<FloatMenuOption>();
        foreach(Adjustment next in Enum.GetValues(typeof(Adjustment))){
            if(!(clothing?Garment(next):GunMode(next)))continue;
            bool Available(WorkTune t)=>t.parent.Spawned && t.parent.Map==parent.Map && t.left==0 && t.pending==Adjustment.None &&
                !parent.Map.reservationManager.IsReserved(t.parent) && (!clothing || t.parent.IsInAnyStorage()) &&
                parent.Map.mapPawns.FreeColonistsSpawned.Any(p=>Expert(p,clothing?"Armorer":"Artillerist",15) &&
                    t.Eligible(p,next,null,false) && p.CanReserveAndReach(t.parent,PathEndMode.Touch,Danger.Some));
            var batch=targets.Where(Available).ToList();
            if(batch.Count==0)continue;
            string quote="RR_ServiceQuote".Translate(Name(next),batch.Count,batch.Count*5,batch[0].Material.LabelCap,batch.Count*500);
            list.Add(new FloatMenuOption(quote,()=>Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(quote,()=>{
                foreach(var t in batch.Where(Available))t.Queue(clothing?parent:null,next);
            }))){tooltip=new TipSignal(Detail(next))});
        }
        Show(list);
    }
}
