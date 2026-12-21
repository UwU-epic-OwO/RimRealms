using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Briars have a fixed Plants rating but no human story or memory traits.
// Vanilla gates both skill learning and periodic decay through CanGainXP.
[StaticConstructorOnStartup]
internal static class BriarSkills
{
    static BriarSkills(){
        new Harmony("rimrealms.briar.skills").Patch(AccessTools.Method(typeof(Pawn_SkillTracker),"CanGainXP"),
            postfix:new HarmonyMethod(typeof(BriarSkills),nameof(FixedSkills)));
    }
    static void FixedSkills(Pawn ___pawn,ref bool __result){
        if(___pawn is SummonedPawn spirit && spirit.def.defName==SummonedPawn.Briar)__result=false;
    }
}

public sealed partial class SummonedPawn
{
    internal const string Briar="RimRealms_Briar", Hound="RimRealms_Hellhound",
        BrassBody="RimRealms_Sentinel";
    internal bool NativeSpiritBody=>def.defName is Seraph or Skywyrm or Briar or Hound or BrassBody or Terra;
    internal bool LivingSpirit=>def.defName is Seraph or Skywyrm or Briar or Hound;
    internal bool HasWildBody=>def.defName is Briar or Hound;
    bool Sound(string name,bool presentOnly=false){
        foreach(var part in RaceProps.body.AllParts)
            if(part.def.defName==name)return !health.hediffSet.PartIsMissing(part) &&
                (presentOnly || health.hediffSet.GetPartHealth(part)>=part.def.GetMaxHealth(this)*.5f);
        return false;
    }
    string WildOrgan=>def.defName==Briar?"RR_BriarCrown":"RR_EmberTail";
    internal bool GiftOrganReady=>def.defName switch{
        Skywyrm=>Sound("RR_FlameSac") && Sound("AnimalJaw"),
        Briar or Hound=>Sound(WildOrgan),
        BrassBody=>GuardFunctional,
        Terra=>EarthFunctional,
        _=>true
    };
    internal bool CanCarryCargo=>def.defName switch{
        Skywyrm or Briar or Hound=>Sound("AnimalJaw"),
        BrassBody=>ConstructCanHaul,
        Terra=>EarthCanHaul,
        _=>true
    };
    internal string OrganName=>def.defName switch{
        Skywyrm=>"Flame sac and jaw",Briar=>"Flowering antlers",Hound=>"Ember tail",BrassBody=>"Crystal and arm",_=>"Core and fist"
    };
    internal string Duties=>def.defName switch{
        Skywyrm=>"Breathe fire",Briar=>"Sow, harvest and cut plants",Hound=>"Fight home-area fires",
        BrassBody=>"Interpose for adjacent allies",_=>"Mine designated rock"
    };
    internal string HaulParts=>def.defName switch{
        Skywyrm or Briar or Hound=>"Jaw",BrassBody=>"Both arms",_=>"One fist"
    };
    internal string MissingSprite=>def.defName switch{
        Briar or Hound when !Sound(WildOrgan,true)=>(def.defName==Briar?"briar":"hellhound")+"_bare",
        Terra when TerraParts!=""=>"earthnew"+TerraParts,
        BrassBody when SentinelParts!=""=>"constructnew"+SentinelParts,
        Skywyrm when Plumage!=""=>"skywyrm"+Plumage,
        Seraph when Plumage!=""=>"seraph"+Plumage,
        _=>""
    };
    // Keep work interruption local to the summon. Never cancel combat or movement orders.
    internal void UpdateBodyWork(){
        var job=CurJob?.def;
        if(job==null)return;
        bool hauling=job==JobDefOf.HaulToCell || job==JobDefOf.HaulToContainer;
        bool special=job==JobDefOf.Sow || job==JobDefOf.Harvest || job==JobDefOf.CutPlant ||
            job==JobDefOf.CutPlantDesignated || job==JobDefOf.HarvestDesignated || job==JobDefOf.BeatFire || job==JobDefOf.Mine;
        if(hauling && !CanCarryCargo || special && !GiftOrganReady)
            jobs.EndCurrentJob(JobCondition.InterruptForced);
    }
}

// The vanilla animal hauler remains responsible for finding storage, reservation and delivery.
public sealed class CanHaulSummon : ThinkNode_Conditional
{
    protected override bool Satisfied(Pawn pawn)=>pawn is SummonedPawn p && !p.Drafted && p.CanCarryCargo;
}

public sealed class SpiritWildWork : ThinkNode_JobGiver
{
    static readonly string[] crops={"GrowerHarvest","PlantsCut","GrowerSow"}, fires={"FightFires"};
    protected override Job TryGiveJob(Pawn pawn)=>pawn is SummonedPawn p?FindWork(p):null;
    internal static Job FindWork(SummonedPawn p){
        if(!p.Spawned || p.Drafted || !p.HasWildBody || !p.GiftOrganReady || p.Downed)return null;
        foreach(string name in p.def.defName==SummonedPawn.Briar?crops:fires){
            var def=DefDatabase<WorkGiverDef>.GetNamed(name);
            var worker=(WorkGiver_Scanner)def.Worker;
            if(worker.MissingRequiredCapacity(p)!=null || worker.ShouldSkip(p,false))continue;
            Job job=null;
            if(def.scanThings){
                var things=worker.PotentialWorkThingsGlobal(p)??p.Map.listerThings.ThingsMatching(worker.PotentialWorkThingRequest);
                var best=things.Where(t=>t.Spawned && !t.IsForbidden(p) && worker.HasJobOnThing(p,t) &&
                    p.CanReach(t,worker.PathEndMode,Danger.Some)).OrderBy(t=>p.Position.DistanceToSquared(t.Position)).FirstOrDefault();
                if(best!=null)job=worker.JobOnThing(p,best);
            }else{
                foreach(var cell in worker.PotentialWorkCellsGlobal(p)){
                    if(cell.IsForbidden(p) || !worker.HasJobOnCell(p,cell) || !p.CanReach(cell,worker.PathEndMode,Danger.Some))continue;
                    job=worker.JobOnCell(p,cell);
                    if(job!=null)break;
                }
            }
            if(job!=null){job.workGiverDef=def;return job;}
        }
        return null;
    }
}
