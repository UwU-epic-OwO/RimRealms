using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    int nextDrink;
    bool Drinking=>Caster.CurJobDef?.defName=="RR_UseSupply";
    // A real job pays the same use time, cooldown and inventory cost as a manual drink.
    // Target C marks automatic self-use so disabling Delegate can interrupt it.
    internal bool KeepDrinking(MagicSupply item){
        if(item==null || !item.InBag(Caster) || !Ready || CastingSpell || HasForm ||
            Caster.stances?.stunner?.Stunned==true || Caster.IsPrisoner)return false;
        if(item.Berry && Caster.foodRestriction?.CurrentFoodPolicy?.Allows(item.def)==false)return false;
        if(HostileAdventurer)return !GuildAlly && Caster.HostileTo(Faction.OfPlayer);
        return Delegated && AutomationReady && delegateLevel>=2 && (delegateLevel==3 ||
            Caster.inventory.innerContainer.TotalStackCountOfDef(item.def)>1);
    }
    bool WantsDrink(MagicSupply item,bool threat){
        if(!KeepDrinking(item) || !CanSupply(item.Id,Caster.Position))return false;
        bool eager=HostileAdventurer || delegateLevel==3;
        return item.Id switch{
            "RR_PotionHealing"=>WorstWound(Caster)?.Severity>=(eager?4:6) || BleedingPatient(Caster),
            "RR_PotionAntitoxin"=>Caster.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup)?.Severity>=.15f,
            "RR_Goodberry"=>Caster.needs.food.CurLevelPercentage<.4f && WorstWound(Caster)!=null,
            "RR_PotionStoneblood"=>threat && TempHP==0,
            "RR_PotionInvisible"=>threat && eager && Caster.health.summaryHealth.SummaryHealthPercent<.5f && FocusFree,
            "RR_PotionSight"=>threat && Caster.Map.glowGrid.GroundGlowAt(Caster.Position)<.3f,
            "RR_PotionStride"=>threat && eager && (HostileAdventurer || delegateMovement!=0),
            _=>false
        };
    }
    bool TryDrink(bool threat){
        if(PowerTick<nextDrink || Caster.inventory?.innerContainer is not {Count:>0} bag ||
            (!HostileAdventurer && (!Delegated || delegateLevel<2)) || CastingSpell || Drinking ||
            Caster.stances.FullBodyBusy || Caster.jobs.jobQueue.Count!=0 || Caster.CurJob?.playerForced==true ||
            Caster.pather.Moving || !Ready || HasForm)return false;
        var job=Caster.CurJobDef;
        if(job!=null && job!=JobDefOf.Wait_Combat && job!=JobDefOf.Wait && job!=JobDefOf.AttackStatic &&
            job!=JobDefOf.AttackMelee)return false;
        nextDrink=PowerTick+60;
        MagicSupply choice=null;
        int best=0;
        for(int i=0;i<bag.Count;i++){
            if(bag[i] is not MagicSupply item || item.Scroll || !item.CanUse(Caster,true))continue;
            int score=item.Id switch{
                "RR_PotionHealing"=>7,"RR_PotionAntitoxin"=>6,"RR_Goodberry"=>5,
                "RR_PotionInvisible"=>4,"RR_PotionStoneblood"=>3,"RR_PotionSight"=>2,_=>1
            };
            if(score<=best || !WantsDrink(item,threat))continue;
            choice=item;best=score;
        }
        if(choice==null)return false;
        var drink=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_UseSupply"),choice,Caster,Caster);
        drink.count=1;
        Caster.jobs.StartJob(drink,JobCondition.InterruptForced);
        if(!Drinking)return false;
        nextDrink=PowerTick+360;
        return true;
    }
}
