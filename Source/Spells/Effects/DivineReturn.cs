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
            canTargetPawns=false,canTargetBuildings=false,canTargetItems=true,mapObjectTargetsMustBeAutoAttackable=false,
            canTargetCorpses=true,onlyTargetCorpses=true,
            validator=t=>ManualTarget(id,t.Thing)
        },t=>{
            var target=t.Thing;
            if(id!="reincarnate" || target is not Corpse corpse || !RebirthOptions(corpse.InnerPawn).Any()){
                OrderCast(id,rank,target);
                return;
            }
            Find.WindowStack.Add(ChoiceMenu.Create(new List<FloatMenuOption>{
                new(DisplayText.Get("Keep current ancestry"),()=>OrderCast(id,rank,target)),
                new(DisplayText.Get("Random new ancestry (permanent)"),()=>OrderCast(id,rank,target,remedy:NewAncestry))
            },"Reincarnate"));
        });
    }
    // Negative values are never hediff IDs. The existing approach job and warmup both save remedy.
    const int NewAncestry=-2;
    internal static IEnumerable<XenotypeDef> RebirthOptions(Pawn p){
        if(!SetupControls.NativeLineages || p?.def!=ThingDefOf.Human || p.genes is not { } g ||
            g.hybrid || g.UniqueXenotype || g.Xenogenes.Count!=0 || p.GetComp<OriginComp>() is not OriginComp c ||
            c.familyOrigins?.Count>0 || c.HasForm)yield break;
        var old=g.Xenotype;
        if(old==null || old!=XenotypeDefOf.Baseliner && !AncestryGeneration.Families.Any(f=>f.native==old))yield break;
        if(old.genes!=null && old.genes.Any(d=>!g.HasEndogene(d)))yield break;
        foreach(var gene in g.Endogenes){
            if(old.genes?.Contains(gene.def)==true)continue;
            if(gene.def.endogeneCategory is not (EndogeneCategory.Melanin or EndogeneCategory.HairColor) ||
               gene.def.modContentPack?.IsOfficialMod!=true)yield break;
        }
        if(old!=XenotypeDefOf.Baseliner)yield return XenotypeDefOf.Baseliner;
        foreach(var f in AncestryGeneration.Families)
            if(f.native!=old && f.native.inheritable && f.Choices(RimDndMod.Settings).Contains(f.native))yield return f.native;
    }
    internal void Rebirth(XenotypeDef next){
        if(next==null || !RebirthOptions(Caster).Contains(next))return;
        var genes=Caster.genes;
        var previous=genes.Xenotype.genes;
        // Preserve personal pigmentation and hair. Change only genes supplied by the ancestry.
        foreach(var g in genes.Endogenes.ToArray())
            if(previous?.Contains(g.def)==true && next.genes?.Contains(g.def)!=true)genes.RemoveGene(g);
        if(next.genes!=null)foreach(var def in next.genes)
            if(!genes.HasEndogene(def))genes.AddGene(def,false);
        genes.SetXenotypeDirect(next);
        chosenFamily=chosenPath=null;
        naturalColors=false;
        RefreshPalette();
        trayKinds=null;
        ResetPreparation();
        CharacterSheet.RefreshLineage(Caster);
        Invalidate();
        Caster.Drawer?.renderer?.SetAllGraphicsDirty();
    }
    bool BeginReturn(string id,int rank,Corpse body,bool changeAncestry=false,bool adventurer=false)
    {
        if(!ReturnSpell(id) || CastProblem(id,rank)!=null || !ReturnTarget(id,body))return false;
        if(id is not ("repose" or "animate" or "createUndead") && !ReturnPlan(body.InnerPawn,rank>=7 || id=="reincarnate",out _)){
            MoteMaker.ThrowText(body.DrawPos,body.Map,DisplayText.Get("Cannot safely revive this body"));
            return false;
        }
        var s=Ledger;
        s.body=body;s.target=null;s.hostile=false;
        s.remedy=id=="reincarnate" && changeAncestry?NewAncestry:-1;
        StartWarmup(id,rank,Caster,BattleCue.Grace,adventurer:adventurer);
        return true;
    }
    bool ReleaseReturn(string id,int rank)
    {
        var body=spells.body;
        if(CastProblem(id,rank,true)!=null || !ReturnTarget(id,body)){
            // The body may have expired or been hauled away during warmup.
            // CancelCast owns the sound. Never disclose a new corpse location.
            if(id is not ("repose" or "animate" or "createUndead") &&
                body?.Spawned==true && body.Map==Caster.Map && InCastPosition(id,body))
                SpellBursts.RestoreAt(body,"failedReturn",audible:false);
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
            StartSpellCooldown(id,id=="animate"?PaySummon(id,rank,magic.Servant):PayCast(id,rank));
            if(id=="repose")SpellBursts.RestoreAt(body,id);
            else SpellBursts.Manifest(magic.Servant,id);
            MoteMaker.ThrowText(body.DrawPos,body.Map,DisplayText.Get(id=="createUndead"?"Create Undead · 3 days":id=="animate"?Sustain(id)?"Animate Dead · Slot held":"Animate Dead · 1 day":"Gentle Repose · 10 days"));
            return true;
        }
        if(!ReturnPlan(body.InnerPawn,rank>=7 || id=="reincarnate",out var restore)){
            SpellBursts.RestoreAt(body,"failedReturn",audible:false);
            CancelCast();return false;
        }
        Pawn p=body.InnerPawn;
        bool fieldRescue=spells.adventurerCast && id=="revivify";
        bool change=id=="reincarnate" && spells.remedy==NewAncestry;
        CancelCast(true);
        if(!RebuildBody(p,restore)){
            SpellBursts.RestoreAt(body,"failedReturn");
            return false;
        }
        if(change && RebirthOptions(p).TryRandomElement(out var next))p.GetComp<OriginComp>().Rebirth(next);
        PayMaterial(id);
        ApparelCare.ClearTaint(p);
        StartSpellCooldown(id,PayCast(id,rank));
        if(p.Spawned){
            if(fieldRescue)RejoinParty(p);
            SpellBursts.RestoreAt(p,id);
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
