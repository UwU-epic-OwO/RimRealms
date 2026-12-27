using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class ServiceStat : StatPart
{
    // Return either a factor or an additive offset. Only consult the item or job being evaluated.
    float Modifier(Thing subject,out string name,out bool offset){
        name=null;
        offset=false;
        var stat=parentStat;
        if(subject is Pawn p){
            var job=p.CurJob;
            if(stat==StatDefOf.MoveSpeed){
                if(p.apparel==null)return 0;
                float value=0;
                foreach(var a in p.apparel.WornApparel)
                    if(a.GetComp<WorkTune>() is {mode:Adjustment.Joints,left:>0} t)value-=t.MovePenalty*.25f;
                if(value>0){offset=true;name="AdjustJoints";}
                return value;
            }
            if(job==null)return 0;
            if(stat==StatDefOf.WorkSpeedGlobal && p.GetComp<WorkTune>() is {mode:Adjustment.Overdrive,left:>0} drive &&
                drive.Works && WorkTune.Productive(p)){name="AdjustOverdrive";return 1.25f;}
            if(stat==StatDefOf.CarryingCapacity && p.GetComp<WorkTune>() is {mode:Adjustment.Cargo,left:>0} cargo &&
                cargo.Works && WorkTune.Hauling(p)){name="AdjustCargo";return 1.2f;}
            if(stat==StatDefOf.ConstructionSpeed && job.def==JobDefOf.Repair && job.targetA.Thing is Building_TurretGun &&
                WorkTune.Expert(p,"Artillerist",5)){name="QuickService";return 10f/7;}
            if(stat==StatDefOf.MedicalTendSpeed && job.def==JobDefOf.TendPatient && job.targetB.Thing is Medicine &&
                WorkTune.Expert(p,"Alchemist",5)){name="Pharmacist";return 4f/3;}
            if(stat==StatDefOf.ResearchSpeed && job.def==JobDefOf.Research &&
                job.targetA.Thing?.TryGetComp<WorkTune>()?.Bearing(Adjustment.Instruments)==true){name="AdjustInstruments";return 1.15f;}
            if(stat==StatDefOf.PlantWorkSpeed && (job.def==JobDefOf.Sow || job.def==JobDefOf.Harvest || job.def==JobDefOf.HarvestDesignated)
                && p.Spawned && job.targetA.Cell.InBounds(p.Map) && job.targetA.Cell.GetEdifice(p.Map) is Building b &&
                b.GetComp<CompPowerTrader>()?.PowerOn==true && b.GetComp<WorkTune>()?.Bearing(Adjustment.Access)==true){
                name="AdjustAccess";return 1.25f;
            }
            if(stat.defName=="MedicalOperationSpeed" && job.bill is Bill_Medical &&
                job.targetA.Pawn?.CurrentBed()?.GetComp<WorkTune>()?.Bearing(Adjustment.Surgical)==true){
                name="AdjustSurgical";return 1.15f;
            }
            return 0;
        }
        if(subject?.TryGetComp<WorkTune>() is not {left:>0} tune)return 0;
        switch(tune.mode){
            case Adjustment.Sharp when stat==StatDefOf.ArmorRating_Sharp:name="AdjustSharp";return 1.1f;
            case Adjustment.Blunt when stat==StatDefOf.ArmorRating_Blunt:name="AdjustBlunt";return 1.1f;
            case Adjustment.Door when stat==StatDefOf.DoorOpenSpeed:name="AdjustDoor";return 1.25f;
            case Adjustment.Sterile when stat==StatDefOf.MedicalTendQualityOffset:name="AdjustSterile";offset=true;return .05f;
            case Adjustment.Sights when stat==StatDefOf.ShootingAccuracyTurret:name="AdjustSights";return 1.1f;
            case Adjustment.Align when stat==StatDefOf.AccuracyMedium || stat==StatDefOf.AccuracyLong:
                name="AdjustAlign";return 1.1f;
        }
        return 0;
    }
    public override void TransformValue(StatRequest req,ref float val){
        float change=Modifier(req.Thing,out _,out bool offset);
        if(change!=0)val=offset?val+change:val*change;
    }
    public override string ExplanationPart(StatRequest req){
        float change=Modifier(req.Thing,out string name,out bool offset);
        return name==null?null:("RR_"+name).Translate()+"   "+(offset?"+":"×")+change.ToString("0.###");
    }
}
