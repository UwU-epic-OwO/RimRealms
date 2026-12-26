using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal static void HutPulse(Building hut,ref int alert){
        int now=PowerTick;
        foreach(var thing in GenRadial.RadialDistinctThingsAround(hut.Position,hut.Map,WardRadius("tinyHut"),true)){
            if(thing is not Pawn p || !p.Spawned || p.Dead || p.Faction!=Faction.OfPlayer ||
                p.HostileTo(Faction.OfPlayer) || p.GetComp<OriginComp>() is not {} target ||
                !SpellGeometry.Reaches(hut.Map,hut.Position,p.Position,CellPolicy.Exposed))continue;
            target.hutCover=now+75;
            target.windCover=now+75;
            if(alert<=now)target.GrantTemp(15,"Tiny Hut",now+720);
        }
        if(alert<=now)alert=now+360;
    }
}

public sealed partial class TinyHut : Building_Bed
{
    internal int expires;
    int pulse,alert;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref expires,"rrMagicDeadline");
        Scribe_Values.Look(ref pulse,"rrWardPulse");
        Scribe_Values.Look(ref alert,"rrWardAlert");
    }

    protected override void Tick(){
        base.Tick();
        int now=GenTicks.TicksGame;
        if(!Spawned)return;
        if(now>=expires){Destroy(DestroyMode.Vanish);return;}
        if(now<pulse)return;
        pulse=now+60;
        if(Faction==Faction.OfPlayer)OriginComp.HutPulse(this,ref alert);
    }

    // Only the sleeper gets attack immunity. Never infer occupancy from the
    // area ward, a reserved bed, a pending walk or a lingering climate buff.
    internal static bool Sheltered(Pawn p)=>
        !p.Drafted && p.jobs?.curDriver is JobDriver_LayDown {asleep:true} &&
        p.CurrentBed() is TinyHut hut && hut.Spawned && hut.Faction==p.Faction &&
        hut.expires>GenTicks.TicksGame;

    internal static bool Blocks(Pawn p,DamageInfo hit)=>Sheltered(p) && hit.Def.ExternalViolenceFor(p) &&
        (hit.Instigator is Pawn or Building or Projectile || hit.Def.isRanged || hit.Def.isExplosive);

    public override void DeSpawn(DestroyMode mode=DestroyMode.Vanish){
        if(Spawned && Map==Find.CurrentMap)Map.GetComponent<SpellBursts>().CloseSeal(this,"tinyHut");
        // Vanilla keeps ownership on Vanish to support reinstalling beds.
        // A hut never becomes a minified item or moves to another map.
        if(mode!=DestroyMode.WillReplace){
            for(int i=OwnersForReading.Count-1;i>=0;i--){
                var p=OwnersForReading[i];
                if(p.ownership?.OwnedBed==this)p.ownership.UnclaimBed();
                else CompAssignableToPawn.ForceRemovePawn(p);
            }
        }
        base.DeSpawn(mode);
    }

    public override string GetInspectString(){
        float hours=Math.Max(0,expires-GenTicks.TicksGame)/2500f;
        return "RR_HutTime".Translate(hours.ToString("0.##"))+"\n"+"RR_HutHint".Translate();
    }

    // No permanent assignment, medical, prison or reinstall controls.
    public override IEnumerable<Gizmo> GetGizmos(){yield break;}

    internal bool CanRest(Pawn p)=>Spawned && expires>GenTicks.TicksGame &&
        Faction==Faction.OfPlayer && p.Spawned && p.Map==Map && p.Faction==Faction && p.IsPlayerControlled &&
        !p.Drafted && !p.Downed && p.needs?.rest is {CurLevelPercentage:<1f} &&
        p.ageTracker.CurLifeStage.canVoluntarilySleep && RestUtility.IsValidBedFor(this,p,p,true);

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn p){
        foreach(var option in base.GetFloatMenuOptions(p))yield return option;
        if(!p.IsPlayerControlled || p.Drafted || p.needs?.rest==null)yield break;
        yield return CanRest(p)?new FloatMenuOption("RR_HutRest".Translate(),()=>OrderRest(p)):
            new FloatMenuOption("RR_HutUnavailable".Translate(),null);
    }

    internal bool OrderRest(Pawn p){
        if(!CanRest(p))return false;
        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RimRealms_HutRest"),this);
        job.forceSleep=true;
        return p.jobs.TryTakeOrderedJob(job,JobTag.Misc);
    }
}

// The ordinary bed comp discards sleepers who still own another bed on load.
// A saved temporary slot is valid only while its matching sleep order survives.
public sealed class HutSleepingSlot : CompAssignableToPawn_Bed
{
    protected override void PostPostExposeData(){
        if(Scribe.mode==LoadSaveMode.PostLoadInit)
            assignedPawns.RemoveAll(p=>p?.ownership==null || p.ownership.OwnedBed!=parent &&
                (p.CurJobDef?.driverClass!=typeof(JobDriver_HutRest) || p.CurJob.targetA.Thing!=parent));
    }
    public override void TryUnassignPawn(Pawn pawn,bool sort=true,bool uninstall=false){
        if(pawn.ownership?.OwnedBed==parent)base.TryUnassignPawn(pawn,sort,uninstall);
        else ForceRemovePawn(pawn);
    }
}

public sealed class JobDriver_HutRest : JobDriver_LayDown
{
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(()=>pawn.Drafted || pawn.Downed || pawn.needs?.rest==null);
        yield return Toils_Bed.GotoBed(TargetIndex.A);
        // Native bed toils require the occupied slot to be assigned. Reserve
        // the hut locally, leaving Pawn_Ownership.OwnedBed at home untouched.
        var sleep=Toils_LayDown.LayDown(TargetIndex.A,true,false);
        sleep.AddPreInitAction(()=>{
            if(!Bed.IsOwner(pawn))Bed.CompAssignableToPawn.ForceAddPawn(pawn);
        });
        sleep.AddEndCondition(()=>pawn.needs.rest.CurLevelPercentage>=1f ||
            pawn.needs.food?.Starving==true ? JobCondition.Succeeded:JobCondition.Ongoing);
        sleep.AddFinishAction(()=>{
            if(Bed!=null && Bed.IsOwner(pawn) && pawn.ownership?.OwnedBed!=Bed)
                Bed.CompAssignableToPawn.ForceRemovePawn(pawn);
        });
        yield return sleep;
    }
}
