using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Summoned actors share the native player-controlled subhuman path. The
// original corpse, its implants and its inventory never become the servant.
public sealed partial class SummonedPawn : Pawn
{
    Corpse anchor;
    Pawn summoner;
    const string Helper="RimRealms_UnseenServant";
    bool Peaceful=>def.defName==Helper;
    bool primal;
    int expires;
    string heldSlot;
    internal bool Sustained=>heldSlot!=null;
    internal string BondLabel=>Sustained?heldSlot+" held until dismissal or loss":null;
    internal void SustainFor(Pawn caster,string slot){
        summoner=caster;
        heldSlot=slot;
    }
    string Lifetime=>SpiritId=="steed"?"Bound steed":primal?"Primal companion":BondLabel??$"{Math.Max(0,expires-GenTicks.TicksGame)/2500f:0.#} h left";
    internal string ContractSummary=>(anchor!=null?"Bound dead":primal?"Primal companion":"Summon")+
        (summoner==null?"":" · "+summoner.LabelShort)+" · "+Lifetime;
    bool Expired=>!Sustained && GenTicks.TicksGame>=expires;
    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        if(!dissolving && (summoner!=null || anchor!=null))Detach();
        if(Sustained){
            heldSlot=null;
            summoner?.GetComp<OriginComp>()?.EndBond(this);
        }
        base.Destroy(mode);
    }
    bool dissolving;
    const string Kind="RimRealms_BoundDead";

    const string Fey="RimRealms_Fey";
    const string Earth="RimRealms_Earth";
    bool IsEarth=>def.defName==Earth;
    bool IsFey=>def.defName==Fey;

    static SummonedPawn Create(Pawn caster,string kind,Corpse body=null)
    {
        var species=PawnKindDef.Named(kind);
        if(species.race.thingClass!=typeof(SummonedPawn))
            throw new System.InvalidOperationException("RimRealms requires a dedicated summon body for "+kind);
        var request=new PawnGenerationRequest(species,caster.Faction,
            tile:caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
            mustBeCapableOfViolence:kind!=Helper,allowPregnant:false,allowFood:false,allowAddictions:false,
            fixedBiologicalAge:kind==Seraph || kind==SpiritWolf || kind is "RimRealms_Steed" or "RimRealms_Phantom" or "RimRealms_Insect" or "RimRealms_Dragon"?3:30,fixedGender:body?.InnerPawn.gender,forceNoBackstory:true,
            forbidAnyTitle:true,forceNoGear:true);
        var pawn=(SummonedPawn)PawnGenerator.GeneratePawn(request);
        pawn.anchor=body;
        if(body==null)pawn.summoner=caster;
        pawn.Name=new NameSingle((kind==Helper?"Unseen servant ":kind==Earth?"Earth ":kind==Fey?"Fey ":"Thrall ")+(pawn.thingIDNumber%1000));
        MutantUtility.SetPawnAsMutantInstantly(pawn,DefDatabase<MutantDef>.GetNamed(kind),RotStage.Fresh);
        // Core only filters subhumans out of its census with Anomaly active.
        // An ancient spirit is on loan, so use guest status on Core maps.
        if(!ModsConfig.AnomalyActive && pawn.RaceProps.Humanlike)pawn.guest.SetGuestStatus(Faction.OfAncients);
        return pawn;
    }

    internal static SummonedPawn Conjure(Pawn caster,IntVec3 cell){
        var pawn=Create(caster,Helper);
        GenSpawn.Spawn(pawn,cell,caster.Map);
        return pawn;
    }

    internal static SummonedPawn CallFey(Pawn caster,IntVec3 cell){
        var pawn=Create(caster,Fey);
        pawn.expires=GenTicks.TicksGame+60000;
        pawn.skills.GetSkill(SkillDefOf.Plants).Level=12;
        pawn.skills.GetSkill(SkillDefOf.Melee).Level=10;
        pawn.skills.GetSkill(SkillDefOf.Shooting).Level=6;
        GenSpawn.Spawn(pawn,cell,caster.Map);
        return pawn;
    }

    internal static SummonedPawn CallEarth(Pawn caster,IntVec3 cell){
        var pawn=Create(caster,Earth);
        pawn.expires=GenTicks.TicksGame+60000;
        pawn.skills.GetSkill(SkillDefOf.Mining).Level=14;
        pawn.skills.GetSkill(SkillDefOf.Construction).Level=12;
        pawn.skills.GetSkill(SkillDefOf.Melee).Level=12;
        pawn.skills.GetSkill(SkillDefOf.Shooting).Level=4;
        GenSpawn.Spawn(pawn,cell,caster.Map);
        return pawn;
    }

    internal static SummonedPawn Raise(Pawn caster,Corpse body,int expiry){
        var pawn=Create(caster,Kind,body);
        pawn.expires=expiry;
        pawn.skills.GetSkill(SkillDefOf.Melee).Level=8;
        pawn.skills.GetSkill(SkillDefOf.Shooting).Level=6;
        GenSpawn.Spawn(pawn,body.Position,body.Map);
        return pawn;
    }

    public override void SpawnSetup(Map map,bool respawningAfterLoad)
    {
        base.SpawnSetup(map,respawningAfterLoad);
        if(!Peaceful)drafter??=new Pawn_DraftController(this);
        if(RaceProps.Humanlike)SummonWork.Apply(this);
    }

    public override void ExposeData(){
        base.ExposeData();
        ExposeSeraph();
        Scribe_Values.Look(ref champion,"rrChampion");
        Scribe_Values.Look(ref powerReady,"rrGiftReady");
        Scribe_Values.Look(ref powerOff,"rrGiftOff");
        Scribe_References.Look(ref summoner,"rrSummoner");
        Scribe_References.Look(ref anchor,"rrAnchor");
        Scribe_Values.Look(ref primal,"rrPrimal");
        Scribe_Values.Look(ref expires,"rrExpires");
        Scribe_Values.Look(ref heldSlot,"rrHeldSlot");
    }
    public override string GetInspectString()=>Peaceful
        ? base.GetInspectString()+$"\nUnseen Servant · {summoner?.LabelShort} · Firefighting, basic tasks, hauling and cleaning"
        : SpiritId!=null ? base.GetInspectString()+$"\n{def.LabelCap} · {summoner?.LabelShort} · {Lifetime}"+(string.IsNullOrEmpty(SpiritPowerText)?"":"\n"+SpiritPowerText)
        : IsFey || IsEarth ? base.GetInspectString()+$"\n{(IsEarth?"Summon Elemental":"Summon Fey")} · {summoner?.LabelShort} · {Lifetime}\n{SpiritPowerText}"
        : base.GetInspectString()+$"\nAnimate Dead · {Lifetime}";
    protected override void TickInterval(int delta){
        bool lost=SpiritId!=null || Peaceful || IsFey || IsEarth
            ? summoner==null || summoner.Destroyed || summoner.Dead || summoner.Faction!=Faction.OfPlayer ||
              (primal ? summoner.GetComp<OriginComp>()?.Companion!=this : SpiritId!=null ? Expired || summoner.GetComp<OriginComp>()?.Spirit(SpiritId)!=this
               : IsEarth ? Expired || summoner.GetComp<OriginComp>()?.OwnsEarth(this)!=true
               : IsFey ? Expired || summoner.GetComp<OriginComp>()?.OwnsFey(this)!=true
                     : summoner.GetComp<OriginComp>()?.OwnsServant(this)!=true)
            : anchor==null || anchor.Destroyed || anchor.GetComp<ReposeComp>() is not {Bound:true} binding ||
           binding.Servant!=this || Expired;
        if(lost || Downed || Faction!=Faction.OfPlayer){
            Dissolve();
            return;
        }
        base.TickInterval(delta);
        if(Spawned && SpiritId=="simulacrum")this.GetComp<OriginComp>().TickEcho();
        if(Spawned && SpiritId!=null)TickSpiritPower(delta);
    }
    public override void Kill(DamageInfo? dinfo,Hediff exactCulprit=null)=>Dissolve();

    void Detach(){
        dissolving=true;
        if(primal)summoner?.GetComp<OriginComp>()?.LoseSpirit(this);
        else if(SpiritId!=null)summoner?.GetComp<OriginComp>()?.ForgetSpirit(this);
        else if(IsEarth)summoner?.GetComp<OriginComp>()?.ForgetEarth(this);
        else if(IsFey)summoner?.GetComp<OriginComp>()?.ForgetFey(this);
        else summoner?.GetComp<OriginComp>()?.ForgetServant(this);
        if(anchor!=null && !anchor.Destroyed && anchor.GetComp<ReposeComp>() is ReposeComp binding && binding.Servant==this)
            binding.Unbind();
    }
    internal void Dissolve(){
        if(dissolving || Destroyed)return;
        Detach();
        if(MapHeld!=null){
            var cell=PositionHeld;
            if(Spawned)jobs?.StopAll();
            if(carryTracker?.CarriedThing!=null)carryTracker.TryDropCarriedThing(cell,ThingPlaceMode.Near,out _);
            equipment?.DropAllEquipment(cell,false);
            apparel?.DropAll(cell,false);
            inventory?.DropAllNearPawn(cell,false);
            if(Spawned)CombatFeedback.Play(BattleCue.Release,DrawPos,Map,false);
        }
        // Vanishing skips Pawn.Kill, corpse creation and death memories. Clean
        // apparel stays clean and already tainted gear retains its own history.
        Destroy(DestroyMode.Vanish);
    }

    internal bool CanEquip(Thing item)=>!Peaceful && RaceProps.Humanlike && SpiritId!="beast" && item!=null && item.Spawned && item.Map==Map && !item.Position.Fogged(Map) &&
        (item is Apparel ? ApparelUtility.HasPartsToWear(this,item.def) : item.def.IsWeapon && item.def.equipmentType==EquipmentType.Primary) &&
        this.CanReserveAndReach(item,PathEndMode.Touch,Danger.Deadly);
    internal bool OrderGear(Thing item)=>CanEquip(item) && jobs.TryTakeOrderedJob(
        JobMaker.MakeJob(item is Apparel?JobDefOf.Wear:JobDefOf.Equip,item),JobTag.Misc);
    public override IEnumerable<Gizmo> GetGizmos(){
        if(!Spawned || Faction!=Faction.OfPlayer || Downed)yield break;
        if(Peaceful){
            yield return new Command_Action{
                defaultLabel="Dismiss",defaultDesc="Release this servant and drop its cargo here.",
                icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Recovery),action=Dissolve
            };
            yield break;
        }
        // Pawn.GetGizmos also requests a DLC-specific entity codex entry.
        yield return new Command_Toggle{
            defaultLabel=Drafted?"Undraft":"Draft",defaultDesc=SpiritId!=null?def.description:IsEarth?"Take direct control or resume mining, construction and basic colony work.":IsFey?"Take direct control or resume growing, cutting plants and basic colony work.":"Take direct control or resume firefighting, basic tasks, hauling and cleaning.",
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Attack),
            hotKey=KeyBindingDefOf.Command_ColonistDraft,isActive=()=>Drafted,
            toggleAction=()=>drafter.Drafted=!Drafted
        };
        foreach(var g in PawnAttackGizmoUtility.GetAttackGizmos(this))yield return g;
        if(Aspect!=null)yield return SpiritToggle();
        if(def.defName==Seraph)yield return WingCommand();
        if(SpiritId=="simulacrum")foreach(var command in this.GetComp<OriginComp>().EchoCommands())yield return command;
        if(equipment!=null)foreach(var g in equipment.GetGizmos())yield return g;
        if(RaceProps.Humanlike && SpiritId!="beast")yield return new Command_Action{
            defaultLabel="Equip gear",defaultDesc="Choose clothing, armor or a weapon on the ground.",
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Armor),
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetItems=true,
                canTargetPawns=false,canTargetBuildings=false,validator=t=>CanEquip(t.Thing)},t=>OrderGear(t.Thing))
        };
        yield return new Command_Action{
            defaultLabel="Dismiss",defaultDesc=primal?"Dismiss your primal companion. Calling it again costs a spell slot.":"End the binding and drop all equipment here."+(Sustained?" Start "+heldSlot+" recovery.":""),
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Recovery),action=Dissolve
        };
    }
}
