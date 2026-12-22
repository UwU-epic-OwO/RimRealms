using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static bool ReturnSpell(string id)=>id is "reincarnate" or "createUndead" or "animate" or "repose" or "revivify" or "raise" or "resurrect" or "trueReturn";
    static bool WithinReturnWindow(string id,int age,RotStage stage)=>age>=0 && id switch{
        "revivify"=>age<=3600 && stage==RotStage.Fresh,
        "reincarnate"=>age<=600000,
        "raise"=>age<=600000 && stage==RotStage.Fresh,
        "resurrect"=>age<=3600000 && stage!=RotStage.Dessicated,
        "trueReturn"=>true,
        _=>false
    };
    bool ReturnTarget(string id,Corpse body)=>ReturnCandidate(id,body) && InCastPosition(id,body);
    // Joe's revenants already have a provider-owned returning soul. Even the
    // strongest return must not create a second claimant for the original body.
    internal static bool CorpseEligible(string id,Pawn p){
        var view=Creatures.Of(p);
        if(view.JoeUndead || !view.CanHeal)return false;
        return !view.Warforged || id is not ("animate" or "createUndead");
    }
    bool ReturnCandidate(string id,Corpse body)
    {
        if(body==null || body is UnnaturalCorpse || !body.Spawned || body.Map!=Caster.Map ||
            body.Position.Fogged(body.Map) || body.InnerPawn is not Pawn p || p.Discarded || !p.Dead ||
            p.Corpse!=body || !CorpseEligible(id,p) || !RimDndMod.Included(p) ||
            id is not ("animate" or "createUndead" or "repose") && (p.Faction!=Caster.Faction || p.HostileTo(Caster)))return false;
        var repose=body.GetComp<ReposeComp>();
        if(id is "animate" or "createUndead"){
            if(!p.RaceProps.Humanlike || p.IsMutant || repose==null || repose.ActiveAt(PowerTick) || repose.Bound)return false;
        }else if(id=="repose"){
            if(repose==null || !repose.Bound && body.GetRotStage()==RotStage.Dessicated)return false;
        }else if(!WithinReturnWindow(id,PowerTick-body.timeOfDeath-(repose?.Elapsed(PowerTick)??0),body.GetRotStage()))return false;
        return true;
    }

    // Core's broad restoration can strip unrelated conditions. Plan only natural
    // missing markers, leaving hidden losses on either side of a replacement intact.
    static bool ReturnPlan(Pawn p,bool rebuild,out List<Hediff> restore)
    {
        restore=new();
        var set=p.health.hediffSet;
        var projected=new HediffSet(p);
        foreach(var h in set.hediffs){
            if(rebuild && h is Hediff_MissingPart && h.Part!=null &&
                !ProtectedBranch(set,h.Part)){
                restore.Add(h);
                continue;
            }
            // Reject hardware that Core itself would forcibly remove on revival.
            bool removed=h.def.forceRemoveOnResurrection || h.def.everCurableByItem &&
                (h.TryGetComp<HediffComp_Immunizable>()!=null || h.IsLethal || h.IsAnyStageLifeThreatening() ||
                 h is Hediff_Injury && !h.IsPermanent());
            if(removed){
                if(Hardware(h))return false;
                continue;
            }
            if(h.CauseDeathNow())return false;
            projected.hediffs.Add(h);
        }
        // Don't ask vanilla to revive a body that would immediately die again.
        // Its last-resort cleanup can otherwise discard implants and mod statuses.
        if(projected.GetBrain()==null)return false;
        if(PawnCapacityUtility.CalculatePartEfficiency(projected,p.RaceProps.body.corePart)<=0)return false;
        foreach(var cap in DefDatabase<PawnCapacityDef>.AllDefsListForReading)
            if(cap.lethalFlesh && PawnCapacityUtility.CalculateCapacityLevel(projected,cap)<=cap.minForCapable)return false;
        return true;
    }
    void AimReturn(string id,int rank)
    {
        TargetSpell(id,new TargetingParameters{
            canTargetPawns=false,canTargetBuildings=false,canTargetItems=true,
            canTargetCorpses=true,onlyTargetCorpses=true,
            validator=t=>ManualTarget(id,t.Thing)
        },t=>OrderCast(id,rank,t.Thing));
    }
    bool BeginReturn(string id,int rank,Corpse body)
    {
        if(!ReturnSpell(id) || CastProblem(id,rank)!=null || !ReturnTarget(id,body))return false;
        if(id is not ("repose" or "animate" or "createUndead") && !ReturnPlan(body.InnerPawn,rank>=7 || id=="reincarnate",out _)){
            MoteMaker.ThrowText(body.DrawPos,body.Map,DisplayText.Get("Cannot safely revive this body"));
            return false;
        }
        var s=Ledger;
        s.cast=id;s.rank=rank;s.body=body;s.target=null;
        PlanMeta(id,rank);
        s.release=PowerTick+Warmup(id,rank);s.origin=Caster.Position;
        s.automatic=s.hostile=s.weaving=false;
        Caster.stances.SetStance(new SpellWarmup(Warmup(id,rank),Caster));
        Cue(BattleCue.Grace);
        return true;
    }
    bool ReleaseReturn(string id,int rank)
    {
        var body=spells.body;
        if(CastProblem(id,rank,true)!=null || !ReturnTarget(id,body)){
            CancelCast();return false;
        }
        if(id is "repose" or "animate" or "createUndead"){
            CancelCast(true);
            var magic=body.GetComp<ReposeComp>();
            if(id is "animate" or "createUndead"){if(!magic.Bind(Caster,id=="createUndead"?3:1))return false;
                if(School("Necromancer",6))magic.Servant.GetComp<OriginComp>()?.GrantTemp(Wizard>=14?45:20,"Undead Thralls",PowerTick+SlotDay);
                if(id=="createUndead"){
                    PayMaterial(id);
                    magic.Servant.GetComp<OriginComp>()?.GrantTemp(60,"Create Undead",PowerTick+3*SlotDay);
                }}
            else magic.Preserve(PowerTick);
            if(id=="animate")PaySummon(id,rank,magic.Servant);
            else PayCast(id,rank);
            (divineReady??=new())[id]=PowerTick+360;
            CombatFeedback.Play(BattleCue.Grace,body.DrawPos,body.Map,true);
            MoteMaker.ThrowText(body.DrawPos,body.Map,DisplayText.Get(id=="createUndead"?"Create Undead · 3 days":id=="animate"?Sustain(id)?"Animate Dead · Slot held":"Animate Dead · 1 day":"Gentle Repose · 10 days"));
            return true;
        }
        if(!ReturnPlan(body.InnerPawn,rank>=7 || id=="reincarnate",out var restore)){
            CancelCast();return false;
        }
        Pawn p=body.InnerPawn;
        CancelCast(true);
        if(!RebuildBody(p,restore))return false;
        PayMaterial(id);
        ApparelCare.ClearTaint(p);
        PayCast(id,rank);
        (divineReady??=new())[id]=PowerTick+360;
        if(p.Spawned){
            CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map,true);
            MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get(Pages[DivineIndex(id)].name));
        }
        return true;
    }
    static bool RebuildBody(Pawn p,List<Hediff> restore,bool relocate=false){
        var set=p.health.hediffSet;
        var prior=restore.Count>0?set.hediffs.ToArray():null;
        if(prior!=null){
            set.hediffs.RemoveAll(restore.Contains);
            set.DirtyCache();
        }
        bool revived=false;
        try{
            revived=ResurrectionUtility.TryResurrect(p,new ResurrectionParams{
                restoreMissingParts=false,gettingScarsChance=0f,dontSpawn=relocate
            });
        }finally{
            if(!revived && p.Dead && prior!=null){
                set.hediffs.Clear();set.hediffs.AddRange(prior);set.DirtyCache();
            }
        }
        return revived;
    }
}
