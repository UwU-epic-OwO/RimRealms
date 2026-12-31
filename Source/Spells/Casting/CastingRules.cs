using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static bool NeedsVoice(string id)=>id is not ("magicalSilence" or "minorIllusion" or "mislead" or "sequester" or "steel" or "psychicScream" or "hypnoticPattern" or "iceKnife");
    const float ComponentMinimum=.25f;
    static bool NeedsHands(string id)=>id is not ("wish" or "stopTime" or "speakDead" or "contactPlane" or "communeNature" or "recallWord" or "divineWord" or "faerieFire" or "scorchingSmite" or "ensnaringStrike" or "shiningSmite" or "irresistibleDance" or "mindWhip" or "lightningArrow" or "mockery" or "mindSliver" or "command" or "whispers" or "pwk" or "pws" or "pwh" or "word" or "massWord" or "lifePrayer" or "misty" or "door" or "teleport" or "circle");
    // Rank zero denotes a slotless ritual only for spells in this list.
    internal static bool OptionalRitual(string id)=>DivinationRitual(id) || UtilityRitual(id) || BoonRitual(id) ||
        id is "alarm" or "familiar" or "script" or "purifyFood" or "unseen" or "messenger" or "repose" or
        "magicMouth" or "silence" or "tinyHut" or "phantomSteed" or "waterBreathing" or "forbiddance" or "instantSummons";
    internal static bool Ritual(string id,int rank)=>rank==0 && OptionalRitual(id);
    static bool ReusableFocus(string id)=>IsSpirit(id) || id is "summonDragon" or "planarShift" or "greatGate" or "forbiddance" or "contingency" or "holyAura" or "bless" or "earth";
    internal static string Components(string id){
        string result=!NeedsVoice(id)?"S":NeedsHands(id)?"V · S":"V";
        int cost=SilverCost(id);
        if(cost>0)result+=" · M  "+cost+" silver"+(ReusableFocus(id)?" focus":"");
        return result;
    }
    static float CastingSpeed(string id,float talking,float hands)=>
        Math.Min(1.5f,!NeedsVoice(id)?hands:NeedsHands(id)?Math.Min(talking,hands):talking);
    // A mental spell needs no speech. Spell Breaker can specifically cast Shield to clear Silence.
    bool SilenceBlocks(string id)=>NeedsVoice(id) && !MentalCast(id) &&
        !(id=="shield" && PathIs(PathClass.Wizard,10,"Abjuration"));
    bool BorrowedHands=>FormSuppliesCasting;
    float CapacityForSpell(string id)=>MentalCast(id) || BorrowedHands?1f:CastingSpeed(id,
        Caster.health.capacities.GetLevel(PawnCapacityDefOf.Talking),
        Caster.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation));
    string ComponentProblem(string id){
        if(BlockedByConfusion)return "Befuddled";
        if(FormBlocksCasting)return "This form cannot cast spells.";
        if(MentalCast(id))return null;
        if(Silenced && SilenceBlocks(id))return "Silenced · "+Remaining(SilenceUntil);
        if(BorrowedHands)return null;
        if(NeedsVoice(id) && Caster.health.capacities.GetLevel(PawnCapacityDefOf.Talking)<ComponentMinimum)
            return "Verbal · requires 25% Talking";
        if(NeedsHands(id) && Caster.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation)<ComponentMinimum)
            return "Somatic · requires 25% Manipulation";
        return null;
    }
    int Warmup(string id,int rank=-1){
        int ticks=Ritual(id,rank)?600:BaseWarmup(id);
        ticks=TalentWarmup(id,ticks);
        return (int)Math.Ceiling(ticks/Math.Max(ComponentMinimum,CapacityForSpell(id)));
    }

    // The three-argument overload runs during OnGUI. Map meshes belong in the frame
    // update, even while paused or when the pointer is over an invalid destination.
    // Bind every targeting stage to the pawn and its command state, including paused frames.
    void AimWithCaster(TargetingParameters targets,Action<LocalTargetInfo> cast,
        Action<LocalTargetInfo> onGuiAction=null,Action<LocalTargetInfo> onUpdateAction=null){
        AimWithOwner(Caster,targets,cast,onGuiAction,onUpdateAction,()=>RejectSpell());
    }
    internal static void AimWithOwner(Pawn owner,TargetingParameters targets,Action<LocalTargetInfo> cast,
        Action<LocalTargetInfo> onGuiAction=null,Action<LocalTargetInfo> onUpdateAction=null,Action reject=null){
        bool drafted=owner.Drafted;
        var map=owner.Map;
        bool Valid()=>owner.Spawned && !owner.Dead && !owner.Downed && !owner.InMentalState &&
            owner.Map==map && Find.CurrentMap==map && owner.Drafted==drafted && Find.Selector.IsSelected(owner);
        Find.Targeter.BeginTargeting(targets,t=>{
            if(Valid())cast(t);
            else reject?.Invoke();
        },highlightAction:null,targetValidator:null,caster:owner,onGuiAction:onGuiAction,onUpdateAction:t=>{
            if(!Valid()){Find.Targeter.StopTargeting();return;}
            onUpdateAction?.Invoke(t);
        });
    }
    void RejectSpell(string id=null,int rank=0){
        var reason=id!=null && Caster.Spawned?CastProblem(id,rank):null;
        Messages.Message(reason==null?"RR_CastUnavailable".Translate().ToString():DisplayText.Get(reason),
            MessageTypeDefOf.RejectInput,false);
    }
    void TargetSpell(string id,TargetingParameters targets,Action<LocalTargetInfo> cast,
        Action<LocalTargetInfo> gui=null,Action<LocalTargetInfo> preview=null){
        AimWithCaster(targets,cast,
            onGuiAction:gui??(t=>{
                if(t.Thing!=null && t.Thing.Spawned && Caster.Spawned && t.Thing.Map==Caster.Map &&
                   !InCastPosition(id,t.Thing))GenUI.DrawMouseAttachment(null,"RR_ApproachCast".Translate());
                else if(t.Pawn!=null && (TouchCast(id) || AreaPrayer(id)))GenUI.DrawMouseAttachment(null,t.Pawn.LabelShortCap);
            }),onUpdateAction:t=>{
                if(!Caster.Spawned || Find.CurrentMap!=Caster.Map)return;
                PreviewCastRange(id);
                preview?.Invoke(t);
            });
    }
    void PreviewCastRange(string id){
        if(!Caster.Spawned || Find.CurrentMap!=Caster.Map)return;
        float radius=ManualRange(id);
        if(radius>0 && radius<55)GenDraw.DrawRadiusRing(Caster.Position,radius);
    }
    // Scale only ranged attacks aimed at one pawn. Leave blasts, touch,
    // healing, movement and the radius of persistent effects alone.
    static bool SniperAttack(string id)=>id is "bolt" or "ray" or "guiding" or "sacred" ||
        StrikeSingle(id) && StrikeRange(id)>1 && id is not ("elementalism" or "gustWind");
    float ManualRange(string id){
        float baseRange=BaseSpellRange(id);
        return SniperAttack(id) && FeatOn("Spell Sniper")?baseRange*1.5f:baseRange;
    }
    float AutoReach(string id)=>AttackMode(id)==AutoMode.Eager
        ? Math.Max(24f,ManualRange(id.StartsWith("ray",StringComparison.Ordinal)?"ray":id))
        : 8*(int)Mode(id);
    static float BaseSpellRange(string id)=>id switch{
        "hand"=>12,
        _ when SoulSpell(id)=>SoulRange(id),
        _ when AnimalSpell(id)=>12,
        _ when StrikeSpell(id)=>StrikeRange(id)==1?1.5f:StrikeRange(id),
        _ when BoonSpell(id)=>BoonRange(id),
        _ when ControlSpell(id)=>ControlRange(id),
        _ when UtilitySpell(id)=>UtilityRange(id),
        "bolt" or "ray" or "guiding" or "strike" or "sun"=>24,
        "revivify"=>6,
        "mistForm" or "inflict" or "chill" or "drain" or "guidance"=>1.5f,
        _=>ReturnSpell(id)?1.5f:Reach(id)
    };
    bool InCastPosition(string id,Thing target)=>target!=null && target.Spawned && target.Map==Caster.Map &&
        (target.Position==Caster.Position || Caster.Position.InHorDistOf(target.Position,ManualRange(id)) &&
        GenSight.LineOfSight(Caster.Position,target.Position,Caster.Map,true));
    bool VisiblePawn(Pawn p)=>p!=null && p.Spawned && !p.Dead && Caster.Spawned &&
        p.Map==Caster.Map && !p.Position.Fogged(p.Map) && CanPerceive(p);
    // Manual aiming may finish a downed enemy or aid a downed ally. Automatic and
    // hostile target searches never enter this scope and still skip helpless targets.
    [ThreadStatic] static Pawn manualDownedTarget;
    static bool ManualAllowsDowned(Pawn p)=>p!=null && manualDownedTarget==p;
    static bool DamagingControl(string id)=>id is "mockery" or "mindSliver" or "symbol" or "befuddlement" or "whispers" or "synapticStatic" or "psychicScream";
    static bool MindControlDowned(string id)=>id=="command" || id!="projectImage" && (CharmSpell(id) || FearSpell(id));
    static bool PhysicalHold(string id)=>id is "hold" or "holdMonster" or "sleep" or "forcecage" or "imprisonment" or "sequester" or "maze" or "banishment" or "irresistibleDance";
    bool ManualTarget(string id,Thing target){
        if(target is TrainingDummy dummy && PracticeTarget(id,dummy))return true;
        if(ReturnSpell(id))return ReturnCandidate(id,target as Corpse);
        if(ProjectileAttack(id) && target is not Pawn)return target!=null && ValidAttackObject(id,target);
        if(target is not Pawn p || !VisiblePawn(p))return false;
        var previous=manualDownedTarget;
        if(p.Downed)manualDownedTarget=p;
        try{
            if(id=="magicalSilence")return DivineTarget(id,p,false);
            if(id=="haste")return HasteTarget(p);
            if(id=="armor")return ArmorTarget(p);
            if(p.Downed && PhysicalHold(id))return false;
            if(p.Downed && ControlSpell(id) && !DamagingControl(id) && !MindControlDowned(id))return false;
            if(id is "bolt" or "ray")return p!=Caster && p.Position!=Caster.Position;
            return DivineCandidate(id,p,false);
        }finally{manualDownedTarget=previous;}
    }

    static bool Medical(string id)=>id is "word" or "cure" or "spare" or "massWord" or "massCure" or
        "heal" or "massHeal" or "lifePrayer" or "regenerate" or "antidote" or "restore" or "greater";
    bool Patient(Pawn p)=>VisiblePawn(p) && Creatures.Of(p).CanHeal && (RimDndMod.Included(p) || p is SummonedPawn {LivingSpirit:true});
    // Wildlife retaliation can start before the faction hostility check agrees.
    // Only count a real attack on this pawn, never a nearby neutral animal.
    bool AnimalAttackingCaster(Pawn p)=>p.Faction==null && p.RaceProps.Animal &&
        (p.mindState?.enemyTarget==Caster || p.CurJobDef==JobDefOf.AttackMelee && p.CurJob.targetA.Thing==Caster);
    bool TouchCast(string id)=>BaseSpellRange(id)>0 && BaseSpellRange(id)<=1.5f;
    // Allow manual targeting of a building on an otherwise unwalkable cell.
    static bool ManualBuildingSpell(string id)=>id is "shatter" or "disintegrate" or "mending" or "knock" or "stoneShape" or "bolt" or "ray" || Blast(id);
    static bool DamagingBuildingSpell(string id)=>id is "shatter" or "disintegrate" or "bolt" or "ray" || Blast(id);
    // Allow valid manual casts on friendly buildings without a confirmation prompt.
    string FriendlyBuildingWarning(string id,Thing target)=>null;
    // Explicit manual attacks may select wildlife between retaliation jobs. Never
    // expand the pool searched by autocast or hostile adventurers.
    bool DirectedAttack(Pawn p)=>OffensiveCandidate(p) || Caster.Faction==Faction.OfPlayer &&
        VisiblePawn(p) && p!=Caster && (ManualAllowsDowned(p) || !p.Downed) && !p.IsPrisonerOfColony && !p.IsSlaveOfColony &&
        p.Faction!=Caster.Faction && (p.Faction==null || p.Faction.RelationKindWith(Caster.Faction)==FactionRelationKind.Neutral);
    bool OffensiveCandidate(Pawn p)=>VisiblePawn(p) && p!=Caster && (ManualAllowsDowned(p) || !p.Downed) &&
        (p.HostileTo(Caster) || AnimalAttackingCaster(p) || p==OrderedTarget() && p.Faction==null && p.RaceProps.Animal);
    bool DivineCandidate(string id,Pawn p,bool automatic){
        if(!VisiblePawn(p))return false;
        if(id is "pwh" or "pws")return !automatic && WordCandidate(id,p);
        if(FormSpell(id) || id=="pwk")return !automatic && FormCandidate(id,p);
        if(IsSpirit(id))return !automatic && p==Caster && Spirit(id)==null;
        if(id=="earth")return !automatic && p==Caster && !HasEarth;
        if(id=="fey")return !automatic && p==Caster && !HasFey;
        if(id=="familiar")return !automatic && p==Caster && !HasFamiliar;
        if(id=="unseen")return !automatic && p==Caster && !HasServant;
        if(automatic && AutoDefense(id))return AutoDefenseCandidate(id,p);
        if(automatic && AutoOffense(id))return AutoOffenseCandidate(id,p);
        if(SoulSpell(id))return !automatic && SoulTarget(id,p);
        if(AnimalSpell(id))return !automatic && AnimalTarget(id,p);
        if(StrikeSpell(id))return !automatic && StrikeTarget(id,p);
        if(BoonSpell(id))return !automatic && BoonTarget(id,p);
        if(ControlSpell(id))return !automatic && ControlTarget(id,p);
        if(UtilitySpell(id))return (id is "rebuke" or "magicalSilence" || !automatic) && UtilityTarget(id,p);
        if(GraveSpell(id))return !automatic && id!="animate" && GraveCandidate(id,p);
        if(CombatPrayer(id))return !automatic && PrayerCandidate(id,p);
        if(id=="sacred")return OffensiveCandidate(p) && (!automatic || p.Position.InHorDistOf(Caster.Position,8*(int)Mode(id)));
        return (!automatic && Medical(id)?Patient(p):Friendly(p)) && Eligible(id,p) &&
            (!automatic || MendPriority(p)>=4-(int)Mode(id) && (id!="massWord" || SecondPatient(p,true)));
    }
}
