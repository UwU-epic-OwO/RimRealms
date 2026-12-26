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
        // Prefer a visible drop beside the caster. Use their feet only in cramped rooms.
        foreach(var cell in GenRadial.RadialCellsAround(Caster.Position,1.5f,false).Append(Caster.Position)){
            if(cell!=item.Position && cell.InBounds(map) && cell.Standable(map) && (cell==Caster.Position || cell.GetFirstPawn(map)==null) &&
               !cell.Fogged(map) && !cell.ContainsStaticFire(map) && cell.GetEdifice(map)==null &&
               (cell==Caster.Position || GenSight.LineOfSight(Caster.Position,cell,map,true)) &&
               !cell.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item))return cell;
        }
        return IntVec3.Invalid;
    }

    bool HandControl(Thing item){
        if(item is not Building building || (building is not ImmovableRod && !Trickster(3)) || !Caster.Spawned || !building.Spawned ||
           building.Map!=Caster.Map || building.Faction!=Caster.Faction || building.IsForbidden(Caster) ||
           building.Position.Fogged(building.Map) || building.IsBurning() || building.Map.reservationManager.IsReserved(building) ||
           !Caster.Position.InHorDistOf(building.Position,12f) ||
           !GenSight.LineOfSight(Caster.Position,building.Position,building.Map,true))return false;
        return building is ImmovableRod || building is Building_Door door && !door.Open && door.PawnCanOpen(Caster) ||
            building.def.defName=="PowerSwitch" && building.TryGetComp<CompFlickable>()?.WantsFlick()==true;
    }
    Thing HandPick(IntVec3 cell){
        if(!Caster.Spawned || !cell.IsValid || !cell.InBounds(Caster.Map) || cell.Fogged(Caster.Map))return null;
        Thing control=null;
        foreach(var thing in cell.GetThingList(Caster.Map)){
            if(thing is ImmovableRod && HandControl(thing))return thing;
            if(HandCount(thing)>0 && HandLanding(thing).IsValid)return thing;
            if(HandControl(thing))control=thing;
        }
        return control;
    }
    bool HandEligible(Thing thing)=>HandControl(thing) || HandCount(thing)>0 && HandLanding(thing).IsValid;
    TargetingParameters HandTargets()=>new(){
        canTargetPawns=false,canTargetBuildings=true,canTargetLocations=true,
        canTargetItems=true,mapObjectTargetsMustBeAutoAttackable=false,
        validator=t=>t.Map==Caster.Map && (t.HasThing?HandEligible(t.Thing):HandPick(t.Cell)!=null)
    };
    Thing HandAt(LocalTargetInfo t)=>t.HasThing?t.Thing:HandPick(t.IsValid?t.Cell:UI.MouseCell());
    void AimHand()=>TargetSpell("hand",HandTargets(),t=>{
        var item=HandAt(t);
        void Cast(){if(item==null || !BeginHand(item))RejectSpell("hand");}
        if(item is ImmovableRod rod)rod.Confirm(Cast);
        else Cast();
    },gui:t=>{
        var item=HandAt(t);
        string label=item is ImmovableRod?"RR_ReleaseRod".Translate().ToString():item==null?"RR_HandHint".Translate(HandLimit).ToString():
            HandControl(item)?item.LabelCap.ToString():item.LabelNoCount+" × "+HandCount(item);
        GenUI.DrawMouseAttachment(null,label);
    },preview:t=>{
        var item=HandAt(t);
        if(item==null)return;
        GenDraw.DrawTargetHighlight(item);
        if(item is ImmovableRod rod)rod.Preview();
        if(!HandControl(item))GenDraw.DrawTargetHighlight(HandLanding(item));
    });

    bool BeginHand(Thing item){
        if(CastProblem("hand",0)!=null || !HandControl(item) && (HandCount(item)==0 || !HandLanding(item).IsValid))return false;
        var s=Ledger;
        s.handItem=item;s.destination=item.Position;
        StartWarmup("hand",0,item);
        return true;
    }

    bool ReleaseHand(){
        var item=spells.handItem;
        if(HandControl(item) && item.Position==spells.destination && CastProblem("hand",0,true)==null){
            CancelCast(true);
            var pos=item.DrawPos;
            if(item is ImmovableRod rod)rod.Release();
            else if(item is Building_Door door)door.StartManualOpenBy(Caster);
            else item.TryGetComp<CompFlickable>().DoFlick();
            StartSpellCooldown("hand",0);
            Caster.Map.GetComponent<SpellBursts>().Fetch(Caster.DrawPos,pos);
            CombatFeedback.Play(BattleCue.Dash,pos,Caster.Map);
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
        StartSpellCooldown("hand",0);
        Caster.Map.GetComponent<SpellBursts>().Fetch(source.ToVector3Shifted(),landing.ToVector3Shifted());
        CombatFeedback.Play(BattleCue.Dash,landing.ToVector3Shifted(),Caster.Map);
        return true;
    }
}
