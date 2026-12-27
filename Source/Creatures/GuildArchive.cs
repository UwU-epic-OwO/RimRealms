using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class GuildLedger
{
    GuildArchive archive;
    bool archiveCopied;

    void ExposeArchive(){
        Scribe_References.Look(ref archive,"rrArchiveLedger");
        Scribe_Values.Look(ref archiveCopied,"rrArchiveCopied");
    }
    void ClearArchive(){
        archive=null;
        archiveCopied=false;
    }

    internal void StartArchive(Map map,Faction faction){
        var cell=map.Center+new IntVec3(0,0,17);
        if(!cell.Standable(map) || cell.GetEdifice(map)!=null){Close(false);return;}
        foreach(var (z,role) in new[]{(10,PathClass.Fighter),(14,PathClass.Rogue)}){
            var post=map.Center+new IntVec3(0,0,z);
            if(!post.Standable(map) || post.GetEdifice(map)!=null){Close(false);return;}
            var guard=GuildCompany.Spawn(map,post,faction,role,level,false);
            if(guard==null){Close(false);return;}
            LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(post,2f,10f),map,new[]{guard});
        }
        archive=(GuildArchive)GenSpawn.Spawn(ThingDef.Named("RR_GuildArchive"),cell,map);
        stage=GuildStage.Assault;
        Find.LetterStack.ReceiveLetter(Title,"RR_ArchiveArrival".Translate(),LetterDefOf.ThreatSmall,archive);
    }

    bool ArchiveLost(Map map){
        if(archiveCopied || archive?.Map==map)return false;
        Messages.Message("RR_ArchiveLost".Translate(),MessageTypeDefOf.NegativeEvent);
        return true;
    }
    bool ArchiveWon(Map map)=>archiveCopied;

    internal bool CanCopy(GuildArchive target,Pawn p)=>job==GuildJob.Archive && stage==GuildStage.Assault &&
        Now<deadline && !archiveCopied && target==archive && target.Spawned && p.Map==target.Map &&
        p.IsColonistPlayerControlled && !p.Downed && party.Contains(p) &&
        p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

    internal bool CopyLedger(GuildArchive target,Pawn p){
        if(!CanCopy(target,p) || !p.CanReachImmediate(target,PathEndMode.Touch))return false;
        // Credit only the finished job. The original may disappear after the copy.
        archiveCopied=true;
        archive=null;
        Messages.Message("RR_ArchiveCopied".Translate(),p,MessageTypeDefOf.PositiveEvent);
        return true;
    }
}

public sealed class GuildArchive : Building
{
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        foreach(var option in base.GetFloatMenuOptions(pawn))yield return option;
        bool Ready()=>GuildLedger.CurrentLedger.CanCopy(this,pawn) &&
            pawn.CanReserveAndReach(this,PathEndMode.Touch,Danger.Deadly);
        if(!Ready())yield break;
        yield return new FloatMenuOption("RR_CopyLedger".Translate(),()=>{
            if(Ready())pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_CopyLedger"),this));
        });
    }
}

public sealed class CopyLedgerDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        var target=job.targetA.Thing as GuildArchive;
        this.FailOn(()=>target==null || !GuildLedger.CurrentLedger.CanCopy(target,pawn));
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(180,TargetIndex.A).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch)
            .WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            if(!GuildLedger.CurrentLedger.CopyLedger(target,pawn))EndJobWith(JobCondition.Incompletable);
        });
    }
}
