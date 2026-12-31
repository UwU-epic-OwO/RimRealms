using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;
using Result=Verse.DamageWorker.DamageResult;

namespace RimDND;

[StaticConstructorOnStartup]
static class CombatHooks
{
    static CombatHooks(){
        var h=new Harmony("rimdnd.attributes.combat");
        HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(CombatHooks),name);
        h.Patch(AccessTools.Method(typeof(JobDriver_Wait),"CheckForAutoAttack"),prefix:Hook(nameof(AllowIdleAttack)));
        h.Patch(AccessTools.Method(typeof(AttackTargetFinder),"GetShootingTargetScore"),postfix:Hook(nameof(PreferDelegateTarget)));
        h.Patch(AccessTools.PropertyGetter(typeof(Pawn),nameof(Pawn.CanTakeOrder)),postfix:Hook(nameof(DragonOrders)));
        h.Patch(AccessTools.PropertySetter(typeof(Pawn_DraftController),nameof(Pawn_DraftController.Drafted)),
            postfix:Hook(nameof(ClearSpellOrder)));
        h.Patch(AccessTools.Method(typeof(ArmorUtility),nameof(ArmorUtility.GetPostArmorDamage)),
            transpiler:new HarmonyMethod(typeof(MageArmor),nameof(MageArmor.ApparelPass)));
        h.Patch(AccessTools.Method(typeof(DamageWorker_AddInjury),"FinalizeAndAddInjury",
            new[]{typeof(Pawn),typeof(Hediff_Injury),typeof(DamageInfo),typeof(Result)}),transpiler:Hook(nameof(Injuries)));
        h.Patch(AccessTools.Method(typeof(Pawn_HealthTracker),"MakeDowned"),postfix:Hook(nameof(Fell)));
        h.Patch(AccessTools.Method(typeof(Pawn_PathFollower),"TryEnterNextPathCell"),
            prefix:Hook(nameof(From)),postfix:Hook(nameof(Arrived)),transpiler:Hook(nameof(Steps)));
    }

    static void DragonOrders(Pawn __instance,ref bool __result){
        if(!__result && __instance.Drafted && SkywyrmComp.IsNative(__instance))
            __result=__instance.GetComp<SkywyrmComp>()?.CanDraft==true;
    }

    // Undrafting and redrafting while paused never reaches a pawn tick.
    static void ClearSpellOrder(Pawn_DraftController __instance){
        if(!__instance.Drafted && __instance.pawn?.GetComp<OriginComp>() is OriginComp actor){
            actor.OrderSpells(null);
            actor.ResetDelegatePost();
        }
    }

    // Only weight a legal fire-at-will candidate. Vanilla still owns firing, ammo and forced attacks.
    static void PreferDelegateTarget(IAttackTarget __0,IAttackTargetSearcher __1,Verb __2,ref float __result){
        if(__result>0 && __1 is Pawn {Drafted:true} p && p.CurJobDef==JobDefOf.Wait_Combat &&
            __0 is Pawn target && p.GetComp<OriginComp>() is OriginComp actor && actor.PreferShot(target,__2))
            __result+=35f;
    }

    // Waiting normally attacks adjacent enemies, including a possessed pawn's
    // own controller. Explicit Hunt and Attack orders use dedicated combat jobs.
    static bool AllowIdleAttack(Pawn ___pawn)=>___pawn.MentalState is not CombatMind &&
        (!___pawn.Drafted || ___pawn.GetComp<OriginComp>()?.ChoosingDelegateStep!=true);

    // Vanilla has applied armor and storyteller protection here. Skip the damage
    // bookkeeping as well as the injury when the final wound was prevented.
    static IEnumerable<CodeInstruction> Injuries(IEnumerable<CodeInstruction> instructions,ILGenerator generator){
        var code=new List<CodeInstruction>(instructions);
        var add=AccessTools.Method(typeof(Pawn_HealthTracker),"AddHediff",
            new[]{typeof(Hediff),typeof(BodyPartRecord),typeof(DamageInfo?),typeof(Result)});
        int i=code.FindIndex(x=>x.Calls(add));
        if(i<0){Log.Error("[RimRealms] Injury hook unavailable. Fatal wound protection disabled.");return code;}
        var resume=generator.DefineLabel();
        code[i+1].labels.Add(resume);
        code[i].opcode=OpCodes.Call;
        code[i].operand=AccessTools.Method(typeof(CombatHooks),nameof(AddInjury));
        code.InsertRange(i+1,new[]{new CodeInstruction(OpCodes.Brtrue,resume),
            new CodeInstruction(OpCodes.Ldc_R4,0f),new CodeInstruction(OpCodes.Ret)});
        return code;
    }
    static bool AddInjury(Pawn_HealthTracker health,Hediff wound,BodyPartRecord part,DamageInfo? hit,Result result){
        if(wound is Hediff_Injury && hit.HasValue && hit.Value.Def.ExternalViolenceFor(wound.pawn)){
            float scale=GuildArmor.WoundFactor(wound.pawn,wound.Part,hit.Value.Def);
            if(scale<1f)wound.Severity*=scale;
            if(wound.pawn.GetComp<OriginComp>()?.GuardFatal(wound,result)==true)return false;
        }
        health.AddHediff(wound,part,hit,result);
        return true;
    }
    static void Fell(Pawn ___pawn,DamageInfo? __0){
        if(___pawn.Downed && __0.HasValue && __0.Value.Def.ExternalViolenceFor(___pawn))
            ___pawn.GetComp<OriginComp>()?.QueueRescue();
    }

    // Doors, collisions and path retries have already returned before lastCell
    // is written. Strike before the position change so vanilla melee has reach.
    static IEnumerable<CodeInstruction> Steps(IEnumerable<CodeInstruction> instructions,ILGenerator generator){
        var code=new List<CodeInstruction>(instructions);
        var t=typeof(Pawn_PathFollower);
        var last=AccessTools.Field(t,"lastCell");
        int i=code.FindIndex(x=>x.opcode==OpCodes.Stfld && Equals(x.operand,last));
        if(i<0){Log.Error("[RimRealms] Departure hook unavailable. Leaving reach will not provoke.");return code;}
        var resume=generator.DefineLabel();
        code[i+1].labels.Add(resume);
        code.InsertRange(i+1,new[]{new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldfld,AccessTools.Field(t,"pawn")),
            new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldfld,AccessTools.Field(t,"nextCell")),
            new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(CombatHooks),nameof(Leaving))),
            new CodeInstruction(OpCodes.Brfalse,resume),new CodeInstruction(OpCodes.Ret)});
        return code;
    }
    static bool Leaving(Pawn pawn,IntVec3 next)=>OriginComp.CrossReach(pawn,next,false);
    static void From(Pawn ___pawn,out IntVec3 __state)=>__state=___pawn.Position;
    static void Arrived(Pawn ___pawn,IntVec3 __state){
        if(___pawn.Spawned && ___pawn.Position!=__state)OriginComp.CrossReach(___pawn,__state,true);
    }
}

public sealed partial class OriginComp
{
    bool opportunityOn=true,searingOn=true,undyingOn=true,rescuePending;
    Pawn opportunitySource;
    System.WeakReference<Result> guardedHit;
    void ExposeHooks(){
        Scribe_Values.Look(ref opportunityOn,"rrOpportunity",true);
        Scribe_Values.Look(ref searingOn,"rrSearing",true);
        Scribe_Values.Look(ref undyingOn,"rrUndying",true);
        Scribe_Values.Look(ref rescuePending,"rrRescuePending");
    }
    internal bool GuardFatal(Hediff wound,Result result){
        if(Caster.Dead || !Caster.Spawned)return false;
        if(result!=null && guardedHit!=null && guardedHit.TryGetTarget(out var previous) && previous==result)return true;
        bool ward=deathEnd>PowerTick;
        bool available=!ward && !AutoPaused && Active && !LostTraining;
        bool zeal=available && divineGuard && zealReady==0 && Raging && Zeal(14);
        bool sentinel=available && undyingOn && PathIs(C.Paladin,15,"Oath of the Ancients") && Charges("undying",1)>0;
        var armor=ward?null:GuildArmor.Find(Caster,"DeathWard",ready:true);
        if(!(ward || armor!=null || zeal || sentinel) || !Caster.health.WouldDieAfterAddingHediff(wound))return false;
        if(ward)deathEnd=0;
        else if(armor!=null){armor.readyAt=GuildLedger.Now+60000;ward=true;}
        else if(zeal)zealReady=PowerTick+SlotDay;
        else if(!SpendCharge("undying",1))return false;
        guardedHit=new System.WeakReference<Result>(result);
        Cue(zeal?BattleCue.Fury:BattleCue.Block);
        MartialLabel(ward?"Death Ward":zeal?"Rage of the Gods":"Undying Sentinel",priority:true);
        return true;
    }

    internal void QueueRescue()=>rescuePending=true;
    void ResolveRescue(){
        rescuePending=false;
        if(!Caster.Spawned || Caster.Dead || !Caster.Downed || Caster.Faction!=Faction.OfPlayer || WorstWound(Caster)==null)return;
        OriginComp best=null;
        float distance=float.MaxValue;
        foreach(var pawn in Caster.Map.mapPawns.FreeColonistsSpawned){
            var c=pawn.GetComp<OriginComp>();
            if(c==null || !c.Active || c.LostTraining || !c.searingOn || c.AutoPaused || !c.Patron("Celestial",14) ||
               pawn!=Caster && (!c.Ready || pawn.stances.stunner.Stunned) || !c.Friendly(Caster) ||
               !InSight(pawn,Caster,12) || c.Charges("searing",1)==0)continue;
            float d=pawn.Position.DistanceToSquared(Caster.Position);
            if(d<distance){best=c;distance=d;}
        }
        if(best==null || !HealWounds(Caster,40))return;
        best.SpendCharge("searing",1);
        best.Cue(BattleCue.Heal);
        MartialLabel("Searing Vengeance",priority:true);
    }

    // Only use cantrips the player has enabled. No slot, sorcery points,
    // area effects or forced movement inside the pawn movement callback.
    static readonly string[] WarCantrips={"shockGrasp","eldritch","frostRay","starryWisp","sacred","tollDead","poisonSpray","sorcerousBurst","bolt"};
    bool TryWarCantrip(Pawn foe){
        if(!FeatOn("War Caster") || !CanAutomate || CastingSpell || reactionUntil>PowerTick || !SpellReady)return false;
        for(int priority=(int)AutoMode.Eager;priority>0;priority--){
            foreach(string id in WarCantrips){
                if((int)Mode(id)!=priority || (id=="bolt" && !SafeShot(foe,false)) ||
                    !BeginSpell(id,0,foe,true))continue;
                spells.meta=spells.metaPrice=0;
                spells.twin=null;
                int previous=reactionUntil;
                reactionUntil=PowerTick+360;
                if(!ReleaseSpell()){
                    reactionUntil=previous;
                    return false;
                }
                SpellBursts.AccentAt(Signature.WarCast,Caster,foe,false);
                MartialLabel("War Caster");
                return true;
            }
        }
        return false;
    }

    internal static bool CrossReach(Pawn mover,IntVec3 other,bool entering){
        if(!mover.Spawned || mover.Dead || mover.Downed || mover.Position==other || !mover.HostileTo(Faction.OfPlayer) && !mover.InMentalState ||
           !mover.Position.AdjacentTo8WayOrInside(other))return false;
        var here=mover.Position;
        var map=mover.Map;
        var target=mover.GetComp<OriginComp>();
        if(target==null)return false;
        foreach(var offset in GenAdj.AdjacentCells){
            var cell=here+offset;
            if(!cell.InBounds(map) || cell.AdjacentTo8WayOrInside(other))continue;
            var fighter=cell.GetFirstPawn(map);
            if(fighter==null || !fighter.Drafted || !fighter.HostileTo(mover))continue;
            var c=fighter.GetComp<OriginComp>();
            if(c==null || !c.Active || !c.opportunityOn || c.reactionUntil>PowerTick || !c.CanAutomate || !c.CanPerceive(mover) ||
               fighter.stances.FullBodyBusy || fighter.WorkTagIsDisabled(WorkTags.Violent) ||
               !fighter.health.capacities.CapableOf(PawnCapacityDefOf.Sight) || !GenSight.LineOfSight(cell,here,map,true))continue;
            bool sentinel=c.FeatOn("Sentinel");
            if(entering && (!c.FeatOn("Polearm Master") || fighter.equipment?.Primary?.def.IsMeleeWeapon!=true))continue;
            if(!entering && !sentinel && (target.withdrawUntil>PowerTick || target.stepReady>PowerTick+180))continue;
            if(entering || !c.TryWarCantrip(mover)){
                var verb=fighter.meleeVerbs.TryGetMeleeVerb(mover);
                if(verb==null || !verb.CanHitTarget(mover))continue;
                target.opportunitySource=sentinel?fighter:null;
                try{
                    if(!fighter.meleeVerbs.TryMeleeAttack(mover,verb,false))continue;
                    c.reactionUntil=PowerTick+360;
                    SpellBursts.AccentAt(entering?Signature.Polearm:Signature.Opportunity,fighter,mover,false);
                    c.MartialLabel(entering?"Polearm Master":"Opportunity");
                }finally{target.opportunitySource=null;}
            }
            if(!mover.Spawned || mover.Dead || mover.Downed || mover.Map!=map || mover.Position!=here ||
               mover.pather.debugDisabled || !mover.pather.Moving || !entering && mover.pather.nextCell!=other)return true;
        }
        return false;
    }
}
