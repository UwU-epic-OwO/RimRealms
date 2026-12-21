using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class RegrowthProperties : CompProperties
{
    public RegrowthProperties(){compClass=typeof(RegrowthComp);}
}

public sealed class RegrowthComp : ThingComp
{
    Pawn Beast=>(Pawn)parent;
    bool Hydra=>parent.def.defName=="RimRealms_Hydra";
    const string Head="RR_HydraHead";
    int pulse,regrowing,suppression,volley;
    internal int Heads=>Beast.RaceProps.body.AllParts.Count(p=>p.def.defName==Head && !Beast.health.hediffSet.PartIsMissing(p));
    internal int Jaws=>Beast.RaceProps.body.AllParts.Count(p=>p.def.defName=="AnimalJaw" && !Beast.health.hediffSet.PartIsMissing(p));
    internal string PowerName=>Hydra?"Many heads":"Regeneration";
    internal string Status=>(Hydra?$"{Heads} heads · {Jaws} jaws · ":"")+
        (suppression>0?$"Regeneration suppressed for {(suppression+59)/60}s":
         regrowing>0?$"Regrowth in {(720-regrowing+59)/60}s":Hydra?"Fire slows regrowth":"Fire and acid halt healing");

    public override void PostExposeData(){
        Scribe_Values.Look(ref pulse,"rrRegenPulse");
        Scribe_Values.Look(ref suppression,"rrRegenBlocked");
        Scribe_Values.Look(ref regrowing,"rrRegrowthProgress");
        Scribe_Values.Look(ref volley,"rrBiteCooldown");
    }
    public override void PostPostApplyDamage(DamageInfo dinfo,float totalDamageDealt){
        base.PostPostApplyDamage(dinfo,totalDamageDealt);
        var family=TypedResistance.Family(dinfo.Def);
        if(totalDamageDealt>0 && ((family&DamageFamily.Fire)!=0 || !Hydra && (family&DamageFamily.Acid)!=0)){
            regrowing=0;
            suppression=600;
        }
    }

    public override void CompTickInterval(int delta){
        var p=Beast;
        if(!p.Spawned || p.Dead || p.GetComp<OriginComp>()?.HasForm==true)return;
        if(Hydra){
            // A shared nerve center keeps the other heads alive after decapitation.
            if(Heads==0){p.Kill(null);return;}
            volley=Math.Max(0,volley-delta);
        }
        int active=Math.Max(0,delta-suppression);
        suppression=Math.Max(0,suppression-delta);
        pulse+=active;
        if(pulse>=60){
            int seconds=pulse/60;
            pulse%=60;
            if(!Hydra)OriginComp.MendTroll(p,seconds*5);
            var set=p.health.hediffSet;
            var part=Hydra?set.GetMissingPartsCommonAncestors().Select(h=>h.Part)
                .FirstOrDefault(x=>(x?.def.defName==Head || x?.parent?.def.defName==Head) &&
                    !OriginComp.ProtectedBranch(set,x)):OriginComp.TrollLimb(p);
            if(part==null)regrowing=0;
            else if((regrowing+=seconds*60)>=720){
                regrowing=0;
                OriginComp.RegrowMonsterPart(p,part);
                CombatFeedback.Play(BattleCue.Heal,p.DrawPos,p.Map);
            }
        }
        if(Hydra && volley==0 && p.CurJobDef==JobDefOf.AttackMelee && p.CurJob.targetA.Thing is Pawn victim)
            Strike(victim);
    }

    internal bool Strike(Pawn target){
        var p=Beast;
        if(!Hydra || volley>0 || p.Dead || !p.Spawned || p.Downed || !p.Awake() || !p.ageTracker.Adult ||
            p.stances.stunner.Stunned || p.Faction==Faction.OfPlayer && p.training?.HasLearned(TrainableDefOf.Release)!=true ||
            target==null || !target.Spawned || p.Map!=target.Map || !p.HostileTo(target) ||
            target.IsPrisoner || target.Downed || target.IsPsychologicallyInvisible() ||
            target.GetComp<OriginComp>()?.Controlled(Condition.Veiled)==true ||
            !p.Position.AdjacentTo8WayOrInside(target.Position) || !GenSight.LineOfSight(p.Position,target.Position,p.Map,true))return false;
        int extra=Jaws-1;
        if(extra<=0)return false;
        volley=360;
        CombatFeedback.Play(BattleCue.Fury,p.DrawPos,p.Map);
        var bite=DefDatabase<DamageDef>.GetNamed("Bite");
        for(int i=0;i<extra && p.Spawned && !p.Downed && target.Spawned && !target.Downed;i++)
            target.TakeDamage(new DamageInfo(bite,9,.15f,-1,p));
        return true;
    }
}

public sealed partial class OriginComp
{
    internal static void MendTroll(Pawn pawn,int amount)=>HealWounds(pawn,amount);
    internal static BodyPartRecord TrollLimb(Pawn pawn)=>RegrowthPart(pawn);
    internal static void RegrowMonsterPart(Pawn pawn,BodyPartRecord part){
        var set=pawn.health.hediffSet;
        if(part.parent==null || !NaturalPath(set,part.parent) || ProtectedBranch(set,part))return;
        foreach(var marker in set.hediffs.OfType<Hediff_MissingPart>().Where(h=>WithinPart(h.Part,part)).ToArray())
            if(set.hediffs.Contains(marker))pawn.health.RemoveHediff(marker);
    }
}
