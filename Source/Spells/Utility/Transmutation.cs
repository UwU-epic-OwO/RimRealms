using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

public sealed partial class OriginComp
{
    int enhancePick,sizePick,breathPick,sensePick,stonePick,leapReady;
    int breathUntil,breathReady,breathRank,breathDC,breathType,deafUntil;
    bool deafFocus,launchingLeap;
    static readonly string[] Elements={"Acid","Cold","Fire","Lightning","Thunder"};
    static readonly string[] BreathTypes={"acidArrow","frostRay","produceFlame","shockGrasp","shatter"};
    void ExposeTransmutation(){
        ExposeBarriers();
        Scribe_Values.Look(ref enhancePick,"rrEnhancePick");
        Scribe_Values.Look(ref sizePick,"rrSizePick");
        Scribe_Values.Look(ref sensePick,"rrSensePick");
        Scribe_Values.Look(ref stonePick,"rrStonePick");
        Scribe_Values.Look(ref breathPick,"rrBreathPick");
        Scribe_Values.Look(ref deafFocus,"rrDeafFocus");
        Scribe_Values.Look(ref deafUntil,"rrDeafUntil");
        Scribe_Values.Look(ref leapReady,"rrLeapReady");
        Scribe_Values.Look(ref breathUntil,"rrBreathUntil");
        Scribe_Values.Look(ref breathReady,"rrBreathReady");
        Scribe_Values.Look(ref breathRank,"rrBreathRank");
        Scribe_Values.Look(ref breathDC,"rrBreathDC");
        Scribe_Values.Look(ref breathType,"rrBreathType");
    }
    bool AimTransmutation(string id,int rank){
        string[] labels=id switch{
            "enhance"=>new[]{"Strength · +50% carrying and mining","Dexterity · +35% movement and work speed",
                "Constitution · +50% immunity gain","Intelligence · +50% learning and research",
                "Wisdom · +35% tending quality and surgery success","Charisma · +50% social impact and negotiation"},
            "enlarge"=>new[]{"Enlarge · heavy blows and lifting","Reduce · faster movement and evasion"},
            "blindness"=>new[]{"Blind · −60% shooting and melee accuracy","Deafen · suppress hearing and halve melee dodge"},
            "dragonBreath"=>Elements,
            "stoneShape"=>new[]{"Mend nearby stonework","Carve one stone wall · roofs may collapse"},
            _=>null
        };
        if(labels==null)return false;
        Find.WindowStack.Add(ChoiceMenu.Create(labels.Select((label,i)=>new FloatMenuOption(DisplayText.Get(label),()=>{
            if(CastingSpell || !Caster.Spawned)return;
            switch(id){
                case "enhance":enhancePick=i;break;
                case "enlarge":sizePick=i;break;
                case "blindness":sensePick=i;break;
                case "dragonBreath":breathPick=i;break;
                case "stoneShape":stonePick=i;AimGround(id,rank);return;
            }
            AimSpell(id,rank);
        })).ToList()));
        return true;
    }
    static double Enhanced(int ability,string stat)=>((Ability)ability,stat) switch{
        (Ability.STR,"CarryingCapacity" or "MiningSpeed")=>1.5,
        (Ability.DEX,"MoveSpeed" or "WorkSpeedGlobal")=>1.35,
        (Ability.CON,"ImmunityGainSpeed")=>1.5,
        (Ability.INT,"GlobalLearningFactor" or "ResearchSpeed")=>1.5,
        (Ability.WIS,"MedicalTendQuality" or "MedicalSurgerySuccessChance")=>1.35,
        (Ability.CHA,"SocialImpact" or "NegotiationAbility")=>1.5,
        _=>1
    };
    bool EnhancedSave(Ability ability)=>BenefitFor("enhance") is Benefit b && b.option==(int)ability;
    internal float MagicScale=>BenefitFor("enlarge") is Benefit b?b.option==1?.65f:1.35f:1;
    internal bool Deafened=>deafUntil>PowerTick;
    void RenewDeafness(int until){
        bool changed=!Deafened;
        deafUntil=Math.Max(deafUntil,until);
        if(changed){Caster.health.capacities.Notify_CapacityLevelsDirty();Invalidate();}
    }
    void CheckHearing(){
        if(deafUntil==0 || Deafened)return;
        deafUntil=0;
        Caster.health.capacities.Notify_CapacityLevelsDirty();
        Invalidate();
    }
    bool CanManeuver=>Caster.Spawned && Caster.Faction==Faction.OfPlayer && Caster.Drafted &&
        !Caster.Downed && !Caster.Dead && !Caster.InMentalState && !Caster.stances.stunner.Stunned &&
        !Caster.stances.FullBodyBusy && !CastingSpell && !InAntimagic && Caster.Awake();
    bool LeapSite(string id,int range,IntVec3 cell){
        var map=Caster.Map;
        if(!CanManeuver || leapReady>PowerTick || (id=="borrowedFlight"?range<1 || range!=FormFlightRange || DragonRiding.Riding(Caster):!(ClassLeap(id) || HasBoon(id))) || Caster.carryTracker?.CarriedThing!=null ||
            !Caster.health.capacities.CapableOf(PawnCapacityDefOf.Moving) || !cell.InBounds(map) || cell.Fogged(map) ||
            !cell.Standable(map) || cell.GetFirstPawn(map)!=null || !cell.InHorDistOf(Caster.Position,range))return false;
        if(id=="spiderClimb"){
            var wall=Caster.Position+(cell-Caster.Position)/2;
            return cell.DistanceToSquared(Caster.Position)==4 && wall.GetEdifice(map)?.def.Fillage==FillCategory.Full &&
                !wall.Roofed(map) && !cell.Roofed(map) && !Caster.Position.Roofed(map);
        }
        return !Caster.Position.Roofed(map) && !cell.Roofed(map) &&
            GenSight.LineOfSight(Caster.Position,cell,map,true,c=>!c.Roofed(map));
    }
    void Leap(string id,int range,IntVec3 dest){
        if(!LeapSite(id,range,dest))return;
        var map=Caster.Map;
        leapReady=PowerTick+360;
        Caster.pather.StopDead();
        launchingLeap=true;
        try{
            var flyer=PawnFlyer.MakeFlyer(ThingDefOf.PawnFlyer,Caster,dest,null,null);
            GenSpawn.Spawn(flyer,dest,map);
        }finally{launchingLeap=false;}
    }
    bool CanExhaleAt(IntVec3 cell)=>CanManeuver && breathUntil>PowerTick && breathReady<=PowerTick &&
        cell.InBounds(Caster.Map) && !cell.Fogged(Caster.Map) && cell!=Caster.Position &&
        Caster.Position.InHorDistOf(cell,StrikeRange("dragonBreath")) && GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true);
    IEnumerable<Gizmo> TransmutationCommands(){
        foreach(var cmd in BladeControl())yield return cmd;
        if(!Caster.Spawned || Caster.Faction!=Faction.OfPlayer || !Caster.Drafted)yield break;
        if(boons!=null)foreach(var (id,label,range) in new[]{("jump","Leap",8),("flight","Fly",18),("spiderClimb","Scale wall",2)}){
            if(!HasBoon(id))continue;
            var command=new Command_Action{defaultLabel=DisplayText.Get(label),groupable=false,
                icon=FeatureArt.Texture(Pages[DivineIndex(id)].icon,out var uv),iconTexCoords=uv,
                defaultDesc=DisplayText.Get(id=="spiderClimb"?"Cross one unroofed wall straight ahead. Choose the ground beyond it.":"Leap over open terrain up to "+range+" cells. Roofs and solid walls block the flight."),
                action=()=>AimWithCaster(new TargetingParameters{canTargetLocations=true,canTargetPawns=false,
                    canTargetBuildings=false,validator=t=>t.Map==Caster.Map && LeapSite(id,range,t.Cell)},
                    t=>Leap(id,range,t.Cell),onUpdateAction:t=>{if(Caster.Spawned && Find.CurrentMap==Caster.Map)GenDraw.DrawRadiusRing(Caster.Position,range);})};
            if(!CanManeuver || leapReady>PowerTick)command.Disable(DisplayText.Get(leapReady>PowerTick?Remaining(leapReady):"Cannot move now"));
            yield return command;
        }
        if(breathUntil<=PowerTick)yield break;
        var breath=new Command_Action{defaultLabel=DisplayText.Get(Elements[breathType]+" breath"),groupable=false,
            icon=FeatureArt.Texture(Pages[DivineIndex("dragonBreath")].icon,out var breathUv),iconTexCoords=breathUv,
            defaultDesc=DisplayText.Get("Exhale in a 6-cell cone toward a visible point. Allies can be hit.")+" "+Remaining(breathUntil),
            action=()=>AimWithCaster(PointTargets(),t=>{
                    if(!CanExhaleAt(t.Cell))return;
                    breathReady=PowerTick+360;
                    StrikePulse("dragonBreath",null,breathRank,breathDC,0,aim:t.Cell);
                },onUpdateAction:t=>{if(t.IsValid)PreviewStrikePoint("dragonBreath",t.Cell);})};
        if(!CanManeuver || breathReady>PowerTick)breath.Disable(DisplayText.Get(breathReady>PowerTick?Remaining(breathReady):"Cannot breathe now"));
        yield return breath;
    }
    static bool Carvable(Thing t)=>t is Building && (t.def.defName=="Wall" &&
        t.Stuff?.stuffProps?.categories?.Contains(StuffCategoryDefOf.Stony)==true ||
        t.def.building?.isNaturalRock==true && !t.def.building.isResourceRock);
    static void KnockOpen(Building_Door door){
        BreakLock(door);
        AccessTools.Method(typeof(Building_Door),"DoorOpen").Invoke(door,new object[]{600});
    }
}
[StaticConstructorOnStartup]
static class TransmutationHooks
{
    static TransmutationHooks(){
        var harmony=new Harmony("rimrealms.transmutation");
        harmony.Patch(AccessTools.Method(typeof(PawnRenderNodeWorker),"ScaleFor"),postfix:new HarmonyMethod(typeof(TransmutationHooks),nameof(Scale)));
        harmony.Patch(AccessTools.Method(typeof(PawnCapacityUtility),"CalculateCapacityLevel"),postfix:new HarmonyMethod(typeof(TransmutationHooks),nameof(Hearing)));
    }
    static void Scale(PawnRenderNode __0,PawnDrawParms __1,ref Vector3 __result){
        if(__0.parent==null && __1.pawn?.GetComp<OriginComp>() is OriginComp c){
            __result*=c.MagicScale;
            if(!c.HasForm)__result=Vector3.Scale(__result,Heritage.Stature(__1.pawn))*c.GiantScale;
        }
    }
    static void Hearing(HediffSet __0,PawnCapacityDef __1,ref float __result){
        if(__1==PawnCapacityDefOf.Hearing && __0.pawn?.GetComp<OriginComp>()?.Deafened==true)__result=0;
    }
}
