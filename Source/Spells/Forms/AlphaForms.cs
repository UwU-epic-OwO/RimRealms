using System;
using RimWorld;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    // Match the verified provider, never a similarly named race from another pack.
    // No VEF ability, infection, reproduction or incident component is added to the pawn.
    static string AlphaBody(ThingDef race)=>Creatures.Mapping(race)?.packageId=="sarg.alphaanimals"?race.defName:null;
    static int AlphaRecoveryTicks(string id)=>id switch{
        "AA_EngorgedTentacularAberration"=>40,"AA_Behemoth"=>60,"AA_UnblinkingEye"=>100,_=>0
    };
    static string AlphaShot(string id)=>id switch{
        "AA_UnblinkingEye"=>"Gaze","AA_Mantrap"=>"Acid","AA_GreenGoo"=>"Spit","AA_RedGoo"=>"Barb",_=>null
    };
    internal static string AlphaPowerFor(ThingDef race){
        var body=AlphaBody(race);
        var shot=AlphaShot(body);
        string name=shot==null?null:("RR_Alpha"+shot).Translate().ToString();
        int ticks=AlphaRecoveryTicks(body);
        if(ticks==0)return name;
        string recovery="RR_AlphaRegeneration".Translate((60f/ticks).ToString("0.#"));
        return name==null?recovery:name+" · "+recovery;
    }
    internal void TickAlphaForm(int delta){
        // Only replenish the borrowed pool. Switching bodies cannot erase earlier damage.
        if(form==null || form.vitality<=0 || form.vitality>=form.entryLife || delta<=0)return;
        int ticks=AlphaRecoveryTicks(AlphaBody(FormRace));
        if(ticks>0 && BorrowedPowers)
            form.vitality=Math.Min(form.entryLife,form.vitality+(float)delta/ticks);
    }

    const int AlphaRange=20;
    bool AlphaReady(string shot)=>shot!=null && BorrowedReady && AlphaShot(AlphaBody(FormRace))==shot &&
        (shot!="Gaze" || Caster.health.capacities.CapableOf(PawnCapacityDefOf.Sight)) &&
        !Caster.WorkTagIsDisabled(WorkTags.Violent);
    bool AlphaTarget(string shot,Pawn target)=>OffensiveCandidate(target) &&
        !target.IsPrisoner && !target.IsPsychologicallyInvisible() && target.GetComp<OriginComp>()?.Controlled(Condition.Veiled)!=true &&
        target.Position.DistanceToSquared(Caster.Position)>=(shot=="Gaze"?1:4) &&
        target.Position.InHorDistOf(Caster.Position,AlphaRange) &&
        GenSight.LineOfSight(Caster.Position,target.Position,Caster.Map,true) &&
        (shot is not ("Spit" or "Barb") || target.RaceProps.IsFlesh &&
        target.GetStatValue(StatDefOf.ToxicResistance)<1 && target.GetComp<OriginComp>()?.VenomFactor!=0);

    internal bool AlphaFormAttack(Pawn target)=>AlphaFormAttack(AlphaShot(AlphaBody(FormRace)),target);
    bool AlphaFormAttack(string shot,Pawn target){
        if(!AlphaReady(shot) || !AlphaTarget(shot,target))return false;
        wyrmReady=PowerTick+360;
        Caster.rotationTracker.FaceTarget(target);
        Caster.stances.SetStance(new Stance_Cooldown(42,target,null));
        var type=shot switch{"Gaze"=>D.Fire,"Acid"=>D.Acid,_=>D.Poison};
        StrikeTrace(Caster.Position,target,type,true);
        if(type==D.Poison){
            // One directed volley replaces the provider's scatter burst.
            float toxin=(shot=="Barb"?.18f:.24f)*Math.Clamp(1-target.GetStatValue(StatDefOf.ToxicResistance),0f,1f)
                *(target.GetComp<OriginComp>()?.VenomFactor??1f);
            if(shot=="Barb")ExtendedCritical.BorrowedStrike(Caster,target,new DamageInfo(DamageDefOf.Stab,12,.25f,-1,Caster));
            if(!target.Dead && target.Spawned && toxin>0)HealthUtility.AdjustSeverity(target,HediffDefOf.ToxicBuildup,toxin);
        }else{
            var wound=type==D.Fire?DamageDefOf.Burn:DefDatabase<DamageDef>.GetNamed("AcidBurn");
            target.TakeDamage(new DamageInfo(wound,type==D.Fire?24:20,.35f,-1,Caster));
        }
        return true;
    }
    internal Command_Action AlphaFormCommand(){
        if(!BorrowedPowers || AlphaShot(AlphaBody(FormRace)) is not string shot)return null;
        var icon=shot switch{"Gaze"=>"fireShield","Acid"=>"acidSplash","Barb"=>"sicknessRay",_=>"poisonSpray"};
        var command=new Command_Action{
            defaultLabel=("RR_Alpha"+shot).Translate(),groupable=false,
            defaultDesc=("RR_Alpha"+shot+"Desc").Translate()+"\n"+"RR_AlphaRecharge".Translate(),
            icon=FeatureArt.Texture(Pages[DivineIndex(icon)].icon,out var uv),iconTexCoords=uv,
            action=()=>HeritageTarget(p=>AlphaReady(shot) && AlphaTarget(shot,p),p=>AlphaFormAttack(shot,p),AlphaRange)
        };
        if(!AlphaReady(shot))command.Disable(wyrmReady>PowerTick?Remaining(wyrmReady):"RR_AlphaBusy".Translate().ToString());
        return command;
    }
}
