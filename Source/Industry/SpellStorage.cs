using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// One record follows the actual weapon or garment. The paid effect outlives its maker.
public sealed class SpellStorage : GameComponent
{
    public SpellStorage(Game game){}
    internal sealed class Record : IExposable
    {
        public Record(){}
        internal Thing gear;
        internal int maker,expires;
        internal string spell;
        public void ExposeData(){
            Scribe_References.Look(ref gear,"gear");
            Scribe_Values.Look(ref maker,"maker");
            Scribe_Values.Look(ref expires,"expires");
            Scribe_Values.Look(ref spell,"spell");
        }
        internal bool Live=>gear!=null && !gear.Destroyed && expires>GuildLedger.Now;
        internal string Summary=>"RR_StoredSpell".Translate(Name(spell),gear.LabelCap,(expires-GuildLedger.Now).ToStringTicksToPeriod());
    }
    List<Record> active=new();
    static readonly string[] Choices={"longstrider","falseLife","antidote"};
    internal static SpellStorage CurrentStore=>Current.Game.GetComponent<SpellStorage>();
    static string Name(string id)=>DisplayText.Get(OriginComp.Pages[SpellLists.Index(id)].name);
    public override void ExposeData(){
        if(Scribe.mode==LoadSaveMode.Saving)Prune();
        Scribe_Collections.Look(ref active,"rrStoredItems",LookMode.Deep);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)active??=new();
    }
    void Prune()=>active.RemoveAll(x=>x?.Live!=true);
    public override void GameComponentTick(){
        if(active.Count>0 && GuildLedger.Now%250==0)Prune();
    }
    internal Record On(Thing gear)=>active.FirstOrDefault(r=>r.Live && r.gear==gear);
    Record Retire(Pawn p){
        int capacity=p.GetComp<OriginComp>().ArtificerRank>=18?2:1;
        return active.Count(r=>r.Live && r.maker==p.thingIDNumber)>=capacity?
            active.First(r=>r.Live && r.maker==p.thingIDNumber):null;
    }
    static bool Supports(Thing t)=>t is Apparel || t.def.IsWeapon;
    internal bool CanStore(Pawn p,Thing gear,string id)=>gear?.Spawned==true && Supports(gear) &&
        gear.def.defName!="Apparel_PackTurret" && gear.TryGetComp<WorkTune>()!=null && gear.stackCount==1 &&
        gear.Map==p.Map && p.IsColonistPlayerControlled && !p.Drafted && !gear.IsBurning() && !gear.IsForbidden(p) &&
        Choices.Contains(id) && On(gear)==null && p.GetComp<OriginComp>()?.CanInscribe(id)==true;
    internal Command StoreCommand(Thing gear){
        if(!Supports(gear) || gear.def.defName=="Apparel_PackTurret" || On(gear)!=null ||
            !gear.Map.mapPawns.FreeColonistsSpawned.Any(p=>p.GetComp<OriginComp>()?.ArtificerRank>=11))return null;
        return new Command_Action{defaultLabel="RR_StoreSpell".Translate(),defaultDesc="RR_StoreHelp".Translate(),
            icon=gear.def.uiIcon,groupable=false,action=()=>{
                if(!gear.Spawned)return;
                var list=new List<FloatMenuOption>();
                foreach(var p in gear.Map.mapPawns.FreeColonistsSpawned)
                    foreach(string id in Choices){
                        if(!CanStore(p,gear,id) || !p.CanReserveAndReach(gear,PathEndMode.Touch,Danger.Some))continue;
                        list.Add(new FloatMenuOption(p.LabelShortCap+" · "+Name(id),()=>{
                            var old=Retire(p);
                            void Start(){
                                var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_StoreSpell"),gear,old?.gear);
                                job.dutyTag=id;
                                p.jobs.TryTakeOrderedJob(job);
                            }
                            if(old==null)Start();
                            else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_RetireSpell".Translate(old.Summary),Start));
                        }));
                    }
                if(list.Count>0)Find.WindowStack.Add(new FloatMenu(list));
                else Messages.Message("RR_StoreHelp".Translate(),MessageTypeDefOf.RejectInput,false);
            }};
    }
    internal bool Store(Pawn p,Thing gear,string id,Thing replaced){
        if(!CanStore(p,gear,id))return false;
        var old=Retire(p);
        if(old!=null && old.gear!=replaced)return false;
        p.GetComp<OriginComp>().PayInscription(id);
        if(old!=null)active.Remove(old);
        active.Add(new Record{gear=gear,maker=p.thingIDNumber,spell=id,expires=GuildLedger.Now+60000});
        return true;
    }
    static bool Held(Pawn p,Thing gear)=>p.equipment?.Primary==gear || gear is Apparel a && a.Wearer==p;
    internal IEnumerable<Gizmo> Releases(Pawn p){
        if(active.Count==0)yield break;
        var c=p.GetComp<OriginComp>();
        foreach(var r in active){
            if(!r.Live || !Held(p,r.gear))continue;
            var cmd=new Command_Action{groupable=false,defaultLabel="RR_ReleaseSpell".Translate(Name(r.spell)),
                defaultDesc=r.Summary,icon=r.gear.def.uiIcon,action=()=>{
                    var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_ReleaseSpell"),p,r.gear);
                    job.dutyTag=r.spell;
                    job.count=r.expires;
                    p.jobs.TryTakeOrderedJob(job);
                }};
            if(!c.CanReleaseItem(r.spell))cmd.Disable("RR_ReleaseBlocked".Translate());
            yield return cmd;
            if(c.ArtificerRank>=20)yield return new Command_Toggle{defaultLabel="RR_LastReserve".Translate(),
                defaultDesc="RR_ReserveHelp".Translate(r.Summary),icon=r.gear.def.uiIcon,groupable=false,
                isActive=()=>c.reserveGear==r.gear.thingIDNumber,
                toggleAction=()=>c.reserveGear=c.reserveGear==r.gear.thingIDNumber?0:r.gear.thingIDNumber};
        }
    }
    internal bool Release(Pawn p,Job job,bool apply){
        var c=p.GetComp<OriginComp>();
        var r=On(job.targetB.Thing);
        if(r==null || r.spell!=job.dutyTag || r.expires!=job.count || !Held(p,r.gear) || !c.CanReleaseItem(r.spell))return false;
        if(apply){
            active.Remove(r);
            c.reserveGear=0;
            c.ReleaseItem(r.spell);
        }
        return true;
    }
    internal bool Sacrifice(Pawn p,int gear){
        var r=active.FirstOrDefault(r=>r.Live && r.gear.thingIDNumber==gear && Held(p,r.gear));
        if(r==null)return false;
        active.Remove(r);
        Messages.Message("RR_RetireSpell".Translate(r.Summary),p,MessageTypeDefOf.NeutralEvent,false);
        return true;
    }
}

public sealed partial class OriginComp
{
    internal int reserveGear;
    internal bool CanInscribe(string id)=>ArtificerRank>=11 && Ready && !CastingSpell &&
        Caster.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
        (SpellSources[SpellLists.Index(id)]&(1<<(int)PathClass.Artificer))!=0 && Prepared(id) &&
        SlotsLeft(Pages[SpellLists.Index(id)].rank)>0;
    internal void PayInscription(string id)=>PaySlot(Pages[SpellLists.Index(id)].rank);
    internal bool CanReleaseItem(string id)=>Caster.IsColonistPlayerControlled && !Caster.Downed && Caster.Awake() &&
        !CastingSpell && !Caster.InMentalState && id switch{
            "longstrider"=>!HasBoon(id),
            "antidote"=>Caster.RaceProps.IsFlesh && !PoisonWard,
            "falseLife"=>TempHP<16,
            _=>false
        };
    internal void ReleaseItem(string id){
        if(id=="longstrider")CastBoon(id,Caster,1);
        else if(id=="falseLife")GrantTemp(16,"False Life",PowerTick+1800);
        else{
            ClearRemedies(id,Caster);
            poisonWardEnd=PowerTick+2500;
            StatDefOf.ToxicResistance.Worker.ClearCacheForThing(Caster);
        }
    }
    void LastReserve(ref DamageInfo hit,ref bool absorbed){
        if(reserveGear==0 || hit.Amount<15 || hit.Instigator is not Pawn attacker || !attacker.HostileTo(Caster) ||
            !DirectImpact(hit) || ArtificerRank<20 || !ArcaneReaction ||
            !SpellStorage.CurrentStore.Sacrifice(Caster,reserveGear))return;
        reserveGear=0;
        reactionUntil=PowerTick+360;
        hit.SetAmount(Math.Max(0,hit.Amount-20));
        absorbed=hit.Amount<=0;
    }
}

public sealed class StorageDriver : JobDriver
{
    bool Release=>job.def.defName=="RR_ReleaseSpell";
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>Release || pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        var store=SpellStorage.CurrentStore;
        if(Release){
            this.FailOn(()=>!store.Release(pawn,job,false));
            yield return Toils_General.Wait(60).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(()=>store.Release(pawn,job,true));
        }else{
            this.FailOn(()=>!store.CanStore(pawn,job.targetA.Thing,job.dutyTag));
            yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
            yield return Toils_General.Wait(250).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
            yield return Toils_General.Do(()=>{
                if(!store.Store(pawn,job.targetA.Thing,job.dutyTag,job.targetB.Thing))EndJobWith(JobCondition.Incompletable);
            });
        }
    }
}
