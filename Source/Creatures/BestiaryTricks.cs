using System.Linq;
using System.Collections.Generic;
using Verse.AI;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class BestiaryTrickProperties : CompProperties
{
    public BestiaryTrickProperties(){compClass=typeof(BestiaryTrickComp);}
}

public sealed class BestiaryTrickComp : ThingComp
{
    Pawn Beast=>parent as Pawn;
    bool Cube=>parent.def.defName=="RimRealms_GelatinousCube";
    bool Cat=>parent.def.defName=="RimRealms_DisplacerBeast";
    int readyAt,scan,digestAt;
    Pawn engulfed;
    internal PawnKindDef sleeper;
    string bait;
    CryptPlan layout;
    internal string PowerName=>Cat?"Displacement":Cube?"Engulf":"Adhesive tongue";
    internal string Status=>!Active?"Unavailable":readyAt>GenTicks.TicksGame?$"Ready in {(readyAt-GenTicks.TicksGame+59)/60}s":
        Cat?"Evade one direct attack":Cube?"DC 14 DEX · 3 acid pulses":"DC 14 STR · grapple for 4s";

    bool Active=>Beast is {Spawned:true,Dead:false,Downed:false} p && p.Awake() && p.ageTracker.Adult &&
        p.stances.stunner.Stunned==false && p.GetComp<OriginComp>()?.HasForm!=true &&
        (Cat || p.Faction!=Faction.OfPlayer || p.training?.HasLearned(TrainableDefOf.Release)==true) &&
        (Cat || p.health.hediffSet.GetNotMissingParts().Any(x=>x.def.defName=="RR_GelTendril"));

    public override void PostExposeData(){
        Scribe_Defs.Look(ref sleeper,"rrSleeper");
        if(Beast==null){
            Scribe_Values.Look(ref bait,"rrBait");
            Scribe_Values.Look(ref layout,"rrBaitLayout");
        }
        Scribe_Values.Look(ref readyAt,"rrTrickReady");
        Scribe_Values.Look(ref digestAt,"rrDigestAt");
        Scribe_References.Look(ref engulfed,"rrEngulfed");
    }

    internal static bool TryPlaceDisguise(PawnKindDef kind,IntVec3 cell,Map map,GuildFind manifest=null){
        if(!Bestiary.IsMimic(kind) || cell.GetEdifice(map)!=null)return false;
        var trap=GenSpawn.Spawn(ThingDef.Named("RR_MimicChest"),cell,map).TryGetComp<BestiaryTrickComp>();
        trap.sleeper=kind;
        trap.Disguise(manifest);
        return true;
    }

    void Disguise(GuildFind manifest){
        if(manifest==null)return;
        bait=manifest.east;
        layout=manifest.plan;
    }
    ChestOffer Offer(){
        // Older saves only stored the sleeping creature. Recover the east offer from its own expedition.
        if(bait==null && GuildLedger.CurrentLedger is {find:{generated:true} find} g &&
            (g.exploreGate?.PocketMap==parent.Map || g.delve?.Map?.listerThings.AllThings.OfType<GuildStair>()
                .Any(s=>s.PocketMap==parent.Map)==true))Disguise(find);
        return bait==null?new ChestOffer(parent,ChestSlot.Legacy,default,null,null):
            new ChestOffer(parent,ChestSlot.East,layout,bait,GuildLoot.Local(layout).a);
    }
    public override string CompInspectStringExtra()=>Beast==null && parent.Spawned?Offer().Inspect():null;
    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn pawn){
        if(Beast!=null || !parent.Spawned)yield break;
        foreach(var option in Offer().Options(pawn))yield return option;
    }
    internal bool Open(Pawn pawn){
        if(Beast!=null || !parent.Spawned || pawn.Map!=parent.Map || pawn.Downed || !pawn.IsColonistPlayerControlled ||
            !pawn.CanReachImmediate(parent,PathEndMode.Touch))return false;
        var attacker=Reveal();
        if(pawn.GetComp<OriginComp>()?.SpotAmbush(attacker)!=true)
            attacker.meleeVerbs.TryMeleeAttack(pawn,null,false);
        return true;
    }

    // The chest is a dormant site hazard. No hidden world pawn needs food or a job.
    internal Pawn Reveal(){
        if(!parent.Spawned || Beast!=null)return null;
        var map=parent.Map;
        var pos=parent.Position;
        var ambusher=PawnGenerator.GeneratePawn(new PawnGenerationRequest(sleeper??PawnKindDef.Named("RimRealms_Mimic"),
            null,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
            developmentalStages:DevelopmentalStage.Adult));
        parent.Destroy(DestroyMode.Vanish);
        GenSpawn.Spawn(ambusher,pos,map);
        ambusher.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,
            forced:true,forceWake:true,transitionSilently:true);
        CombatFeedback.Play(BattleCue.Fury,ambusher.DrawPos,map);
        MoteMaker.ThrowText(ambusher.DrawPos,map,DisplayText.Get("Mimic!"));
        return ambusher;
    }

    public override void PostPreApplyDamage(ref DamageInfo dinfo,out bool absorbed){
        absorbed=false;
        if(dinfo.Amount<=0 || !dinfo.Def.harmsHealth || !parent.Spawned)return;
        if(Beast==null){
            var attacker=Reveal();
            absorbed=true;
            attacker.TakeDamage(dinfo);
            return;
        }
        if(!Cat || readyAt>GenTicks.TicksGame || dinfo.Def.isExplosive || dinfo.Instigator is not Pawn foe ||
            !(dinfo.Def.isRanged || dinfo.Def.armorCategory!=null) || !Active || !foe.HostileTo(Beast) ||
            foe.GetComp<OriginComp>()?.SeesDisguise(Beast)==true)return;
        absorbed=true;
        readyAt=GenTicks.TicksGame+360;
        CombatFeedback.Play(BattleCue.Focus,parent.DrawPos,parent.Map);
        MoteMaker.ThrowText(parent.DrawPos,parent.Map,DisplayText.Get("Displaced"));
    }

    bool Contact(Pawn target)=>target is {Spawned:true,Dead:false,Downed:false} && target.Map==parent.Map &&
        !target.IsPrisoner && Beast.HostileTo(target) && parent.Position.AdjacentTo8WayOrInside(target.Position);

    internal bool Grasp(Pawn target){
        if(Cat || readyAt>GenTicks.TicksGame || !Active || !Contact(target) ||
            target.GetComp<OriginComp>() is not OriginComp victim || victim.Controlled(Condition.Grappled))return false;
        readyAt=GenTicks.TicksGame+(Cube?480:360);
        CombatFeedback.Play(Cube?BattleCue.Venom:BattleCue.Fury,target.DrawPos,target.Map);
        if(victim.MonsterGrip(Beast,Cube,PowerName) && Cube){
            engulfed=target;
            digestAt=GenTicks.TicksGame;
            Digest();
        }
        return true;
    }

    void Digest(){
        if(!Active || !Contact(engulfed) || engulfed.GetComp<OriginComp>()?.HeldByMonster(Beast)!=true){
            engulfed=null;
            return;
        }
        digestAt=GenTicks.TicksGame+60;
        Corrode(engulfed);
    }

    internal void Corrode(Pawn victim){
        var item=victim.apparel?.WornApparel.FirstOrDefault(x=>x.def.useHitPoints && x.HitPoints>1);
        Thing gear=item;
        if(gear==null && victim.equipment?.Primary is {HitPoints:>1} held && held.def.useHitPoints)gear=held;
        if(gear!=null)gear.HitPoints=System.Math.Max(1,gear.HitPoints-4);
        victim.TakeDamage(new DamageInfo(DefDatabase<DamageDef>.GetNamed("AcidBurn"),7,.35f,-1,Beast));
    }

    internal void Watch(){
        foreach(var pawn in parent.Map.mapPawns.FreeColonistsSpawned){
            if(pawn.Downed || !pawn.Awake() || !pawn.Position.InHorDistOf(parent.Position,16))continue;
            if(pawn.GetComp<OriginComp>()?.DetectChest==true && GenSight.LineOfSight(pawn.Position,parent.Position,parent.Map)){
                Reveal();
                return;
            }
        }
    }

    public override void CompTickInterval(int delta){
        if(!parent.Spawned || Cat)return;
        if(Beast==null){if((scan-=delta)<=0){scan=10;Watch();}return;}
        if(engulfed!=null && GenTicks.TicksGame>=digestAt)Digest();
        if(readyAt>GenTicks.TicksGame || (scan-=delta)>0)return;
        scan=20;
        var foe=Beast.CurJobDef==JobDefOf.AttackMelee?Beast.CurJob.targetA.Thing as Pawn:null;
        foe??=Beast.mindState?.enemyTarget as Pawn;
        if(foe!=null)Grasp(foe);
    }
}

public sealed partial class OriginComp
{
    internal bool MonsterGrip(Pawn source,bool cube,string title){
        if(RollSave(source.thingIDNumber,source.LabelShort,cube?Ability.DEX:Ability.STR,14,title))return false;
        ApplyControl(Condition.Grappled,cube?180:240,source);
        return HeldByMonster(source);
    }
    internal bool HeldByMonster(Pawn source)=>grappler==source && Controlled(Condition.Grappled);
    internal bool SpotAmbush(Pawn source)=>RollSave(source.thingIDNumber,source.LabelShort,Ability.WIS,14,"RR_MimicAmbush".Translate());
    internal bool DetectChest=>OraclePierces || UtilityActive("seeInvisible");
}
