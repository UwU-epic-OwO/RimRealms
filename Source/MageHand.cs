using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    int HandLimit=>PathIs(PathClass.Fighter,18,"Psi Warrior")?25:Trickster(3)?10:5;
    int HandCount(Thing item){
        if(!Caster.Spawned || item?.Spawned!=true || item.Map!=Caster.Map ||
           item.def.category!=ThingCategory.Item || !item.def.EverHaulable || item is Corpse ||
           item.IsForbidden(Faction.OfPlayer) || item.IsForbidden(Caster) || item.Map.reservationManager.IsReserved(item) ||
           item.Position==Caster.Position || item.Position.Fogged(item.Map) ||
           !Caster.Position.InHorDistOf(item.Position,12f) || item.IsBurning() ||
           !GenSight.LineOfSight(Caster.Position,item.Position,item.Map,true))return 0;
        float mass=item.GetStatValue(StatDefOf.Mass);
        float limit=HandLimit;
        if(!(mass>=0 && mass<=limit))return 0;
        return mass*item.stackCount<=limit ? item.stackCount : (int)(limit/mass);
    }

    IntVec3 HandLanding(Thing item){
        var map=Caster.Map;
        foreach(var cell in GenRadial.RadialCellsAround(Caster.Position,1.5f,true)){
            if(cell!=item.Position && cell.InBounds(map) && cell.Standable(map) &&
               !cell.Fogged(map) && !cell.ContainsStaticFire(map) && cell.GetEdifice(map)==null &&
               (cell==Caster.Position || GenSight.LineOfSight(Caster.Position,cell,map,true)) &&
               !cell.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item))return cell;
        }
        return IntVec3.Invalid;
    }

    bool HandControl(Thing item){
        if(!Trickster(3) || item is not Building building || !Caster.Spawned || !building.Spawned ||
           building.Map!=Caster.Map || building.Faction!=Caster.Faction || building.IsForbidden(Caster) ||
           building.Position.Fogged(building.Map) || building.IsBurning() || building.Map.reservationManager.IsReserved(building) ||
           !Caster.Position.InHorDistOf(building.Position,12f) ||
           !GenSight.LineOfSight(Caster.Position,building.Position,building.Map,true))return false;
        return building is Building_Door door && !door.Open && door.PawnCanOpen(Caster) ||
            building.def.defName=="PowerSwitch" && building.TryGetComp<CompFlickable>()?.WantsFlick()==true;
    }
    void AimHand()=>Find.Targeter.BeginTargeting(new TargetingParameters{
        canTargetPawns=false,canTargetBuildings=Trickster(3),canTargetItems=true,
        validator=t=>HandControl(t.Thing) || HandCount(t.Thing)>0 && HandLanding(t.Thing).IsValid
    },t=>BeginHand(t.Thing));

    bool BeginHand(Thing item){
        if(CastProblem("hand",0)!=null || !HandControl(item) && (HandCount(item)==0 || !HandLanding(item).IsValid))return false;
        var s=Ledger;
        s.cast="hand";s.rank=0;s.handItem=item;s.destination=item.Position;s.origin=Caster.Position;
        PlanMeta("hand",0);
        int ticks=Warmup("hand",0);
        s.release=PowerTick+ticks;
        Caster.stances.SetStance(new SpellWarmup(ticks,Caster){focusTarg=item});
        Cue(BattleCue.Focus);
        return true;
    }

    bool ReleaseHand(){
        var item=spells.handItem;
        if(HandControl(item) && item.Position==spells.destination && CastProblem("hand",0,true)==null){
            CancelCast(true);
            if(item is Building_Door door)door.StartManualOpenBy(Caster);
            else item.TryGetComp<CompFlickable>().DoFlick();
            (divineReady??=new())["hand"]=PowerTick+120;
            CombatFeedback.Play(BattleCue.Dash,item.DrawPos,Caster.Map);
            return true;
        }
        int count=HandCount(item);
        if(count==0 || item.Position!=spells.destination || CastProblem("hand",0,true)!=null){
            CancelCast();
            return false;
        }
        var landing=HandLanding(item);
        var source=item.Position;
        CancelCast(landing.IsValid);
        if(!landing.IsValid)return false;
        var parcel=item.SplitOff(count);
        if(parcel.Spawned)parcel.DeSpawn();
        if(!GenPlace.TryPlaceThing(parcel,landing,Caster.Map,ThingPlaceMode.Direct)){
            if(parcel==item || !item.TryAbsorbStack(parcel,true))
                GenSpawn.Spawn(parcel,source,Caster.Map);
            return false;
        }
        if(Trickster(13))handDistractionEnd=PowerTick+600;
        (divineReady??=new())["hand"]=PowerTick+120;
        CombatFeedback.Play(BattleCue.Dash,landing.ToVector3Shifted(),Caster.Map);
        return true;
    }
}
