using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Added at definition load to individual, nonstacking melee weapons including modded ones.
// The enchantment travels with the weapon through trade, disarm, death and save/load.
public sealed class GuildEnchantment : ThingComp
{
    internal bool ember;
    public override void PostExposeData()=>Scribe_Values.Look(ref ember,"rrEmber");
    public override string TransformLabel(string label)=>ember?"RR_EmberLabel".Translate(label).ToString():label;
    public override string CompInspectStringExtra()=>ember?"RR_EmberEffect".Translate().ToString():null;
    internal static bool Eligible(ThingDef d)=>d.IsMeleeWeapon && d.stackLimit==1 && !d.destroyOnDrop &&
        !d.HasModExtension<GuildReward>() && d.thingClass!=null && typeof(ThingWithComps).IsAssignableFrom(d.thingClass);
    internal static bool Bind(Pawn worker,Thing rune,Thing weapon){
        if(worker?.Spawned!=true || worker.Dead || worker.Downed || worker.Faction!=Faction.OfPlayer ||
            rune?.def.defName!="RR_EmberRune" || rune.Map!=worker.Map || worker.equipment?.Primary!=weapon ||
            !worker.Position.AdjacentTo8WayOrInside(rune.Position) ||
            weapon?.TryGetComp<GuildEnchantment>() is not {ember:false} comp)return false;
        rune.SplitOff(1).Destroy();
        comp.ember=true;
        Messages.Message("RR_Bound".Translate(weapon.LabelCap),worker,MessageTypeDefOf.PositiveEvent);
        return true;
    }
}

public sealed class GuildRune : ThingWithComps
{
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        foreach(var option in base.GetFloatMenuOptions(pawn))yield return option;
        if(!pawn.IsColonistPlayerControlled)yield break;
        var weapon=pawn.equipment?.Primary;
        if(weapon?.TryGetComp<GuildEnchantment>() is not {ember:false}){
            yield return new FloatMenuOption("RR_NeedWeapon".Translate(),null);
            yield break;
        }
        if(pawn.CanReserveAndReach(this,PathEndMode.Touch,Danger.Deadly))
            yield return new FloatMenuOption("RR_Bind".Translate(weapon.LabelCap),
                ()=>pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_GuildUse"),this,weapon)));
    }
}

public sealed class GuildUseDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(180).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            var target=job.targetA.Thing;
            if(target is GuildChest chest)chest.Open(pawn);
            else if(!GuildEnchantment.Bind(pawn,target,job.targetB.Thing))EndJobWith(JobCondition.Incompletable);
        });
    }
}

[StaticConstructorOnStartup]
internal static class HoldingCapacity
{
    static HoldingCapacity(){
        // CE supplies its own inventory capacity. Its offsets live in the optional XML patch.
        var h=new Harmony("rimrealms.holding");
        h.Patch(AccessTools.Method(typeof(MassUtility),nameof(MassUtility.Capacity)),
            postfix:new HarmonyMethod(typeof(HoldingCapacity),nameof(Add)));
    }
    static void Add(Pawn __0,StringBuilder __1,ref float __result){
        if(__result<=0 || __0.apparel==null)return;
        foreach(var item in __0.apparel.WornApparel){
            if(item.def.defName!="RR_Holding")continue;
            __result+=35;
            __1?.AppendLine().Append("  + ").Append(item.LabelCap).Append(" +35 kg");
            break;
        }
    }
}
