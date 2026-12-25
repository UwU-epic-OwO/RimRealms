using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class OriginComp
{
    string primedStrike,elementMode;
    int primeUntil,primeRank,primeDC;
    bool bindVictims;
    Corpse strikeBody;
    bool Primed=>WeaponStrike(primedStrike) && primeUntil>PowerTick;
    static bool WeaponStrike(string id)=>id is "scorchingSmite" or "shiningSmite" or "ensnaringStrike" or "lightningArrow";
    void ExposeStrikeChoices(){
        Scribe_Values.Look(ref primedStrike,"rrPrimedStrike");
        Scribe_Values.Look(ref primeUntil,"rrPrimeUntil");
        Scribe_Values.Look(ref primeRank,"rrPrimeRank");
        Scribe_Values.Look(ref primeDC,"rrPrimeDC");
        Scribe_Values.Look(ref elementMode,"rrElementMode");
        Scribe_Values.Look(ref bindVictims,"rrBindVictims");
        if(Scribe.mode==LoadSaveMode.Saving && strikeBody?.GetComp<ReposeComp>()?.Bound!=true)strikeBody=null;
        Scribe_References.Look(ref strikeBody,"rrStrikeBody");
    }
    void WeaponSpellHit(Pawn victim,bool melee){
        if(victim?.Spawned!=true || victim.Map!=Caster.Map || !victim.HostileTo(Caster) || victim.Dead || victim.Downed)return;
        if(Primed && (melee?primedStrike!="lightningArrow":primedStrike is not ("scorchingSmite" or "shiningSmite"))){
            string id=primedStrike;
            primedStrike=null;
            StrikePulse(id,victim,primeRank,primeDC,0);
        }
        if(victim.Spawned && !victim.Dead && !victim.Downed)MinorElementalHit(victim);
    }
    bool BindVictim(Corpse body){
        if(!bindVictims || Caster.Faction!=Faction.OfPlayer || !Caster.Spawned || Caster.Dead ||
            strikeBody?.GetComp<ReposeComp>()?.Bound==true || !ReturnCandidate("animate",body) ||
            body.InnerPawn is SummonedPawn || body.InnerPawn.Faction==Caster.Faction ||
            !body.GetComp<ReposeComp>().Bind(Caster))return false;
        strikeBody=body;
        MoteMaker.ThrowText(body.DrawPos,body.Map,DisplayText.Get("Bound · one day"));
        return true;
    }
    IEnumerable<CombatAction> StrikeOptions(){
        if(Primed){
            var page=Pages[DivineIndex(primedStrike)];
            yield return new CombatAction{Id="endWeaponSpell",Name="Release "+page.name,Icon=page.icon,Kind=TrayKind.Spells,
                Count="Armed · "+Remaining(primeUntil),Description="Dismiss this weapon blessing. The slot stays spent.",
                CanAuto=false,Use=()=>primedStrike=null};
        }
        if(Caster.Faction==Faction.OfPlayer && (AvailablePage(DivineIndex("negativeFlood")) && Prepared("negativeFlood") ||
           AvailablePage(DivineIndex("fingerDeath")) && Prepared("fingerDeath"))){
            yield return new CombatAction{Id="bindVictims",Name="Bind the fallen",Kind=TrayKind.Spells,Icon=367,
                CanAuto=false,Toggle=true,Count=(bindVictims?"On":"Off")+(strikeBody?.GetComp<ReposeComp>()?.Bound==true?" · 1/1":" · 0/1"),
                Description="Finger of Death and Negative Energy Flood bind a slain humanlike foe for one day. Only one such servant can be bound at a time. Gentle Repose protects the dead.",
                Use=()=>bindVictims=!bindVictims};
        }
    }

    bool AimSpecialStrike(string id,int rank){
        if(WeaponStrike(id)){if(!BeginSpell(id,rank,Caster))RejectSpell(id,rank);return true;}
        if(id=="conjureMinor"){BeginGround(id,rank,Caster.Position);return true;}
        if(id is not ("elementalism" or "disintegrate"))return false;
        void Ground(string mode){
            TargetSpell(id,new TargetingParameters{
                canTargetLocations=true,canTargetPawns=false,canTargetBuildings=mode=="breach",
                validator=t=>t.Map==Caster.Map && SpecialSite(id,mode,t.Cell)
            },t=>{if(!BeginSpecialStrike(id,rank,mode,t.Cell))RejectSpell(id,rank);},
            gui:t=>{
                string warning=FriendlyBuildingWarning(id,t.Thing);
                if(warning!=null)GenUI.DrawMouseAttachment(null,warning);
                else if(t.Thing is Building)GenUI.DrawMouseAttachment(null,t.Thing.LabelCap.ToString());
            });
        }
        void Creature()=>TargetSpell(id,new TargetingParameters{
            canTargetPawns=true,canTargetBuildings=false,validator=t=>ManualTarget(id,t.Thing)
        },t=>OrderCast(id,rank,t.Thing));
        var choices=new List<FloatMenuOption>();
        if(id=="elementalism"){
            choices.Add(new("Air · push a foe",Creature));
            choices.Add(new(DisplayText.Get("Water · quench one fire"),()=>Ground("water")));
            choices.Add(new(DisplayText.Get("Fire · kindle a flame"),()=>Ground("fire")));
            choices.Add(new(DisplayText.Get("Earth · clear loose filth"),()=>Ground("earth")));
        }else{
            choices.Add(new("Creature · force damage",Creature));
            choices.Add(new(DisplayText.Get("Breach · damage a wall or door"),()=>Ground("breach")));
        }
        Find.WindowStack.Add(ChoiceMenu.Create(choices));
        return true;
    }
    bool SpecialSite(string id,string mode,IntVec3 cell){
        var map=Caster.Map;
        if(!Caster.Spawned || !cell.InBounds(map) || cell.Fogged(map) || !Caster.Position.InHorDistOf(cell,StrikeRange(id)) ||
            !GenSight.LineOfSight(Caster.Position,cell,map,true))return false;
        if(id=="disintegrate")return mode=="breach" && cell.GetEdifice(map) is Building b &&
            (b is Building_Door || b.def.defName=="Wall" || b.def.building?.isNaturalRock==true) &&
            b.def.useHitPoints && b.def.destroyable;
        if(id!="elementalism")return false;
        return mode switch{
            "water"=>cell.ContainsStaticFire(map),
            "fire"=>cell.Standable(map) && !cell.ContainsStaticFire(map) && cell.GetFirstPawn(map)==null &&
                FireUtility.ChanceToStartFireIn(cell,map)>0,
            "earth"=>cell.GetThingList(map).Any(t=>t is Filth),
            _=>false
        };
    }
    bool BeginSpecialStrike(string id,int rank,string mode,IntVec3 cell){
        if(CastProblem(id,rank)!=null || !SpecialSite(id,mode,cell))return false;
        var s=Ledger;
        elementMode=mode;
        s.cast=id;s.rank=rank;s.target=null;s.destination=cell;s.origin=Caster.Position;
        s.handItem=id=="disintegrate"?cell.GetEdifice(Caster.Map):null;
        PlanMeta(id,rank);
        int ticks=Warmup(id,rank);
        s.release=PowerTick+ticks;
        Caster.stances.SetStance(new SpellWarmup(ticks,Caster){focusTarg=cell});
        Cue(BattleCue.Focus);
        return true;
    }
    bool ReleaseSpecialStrike(string id,int rank){
        var map=Caster.Map;
        var cell=spells.destination;
        var obstacle=spells.handItem;
        bool valid=CastProblem(id,rank,true)==null && SpecialSite(id,elementMode,cell) &&
            (id!="disintegrate" || obstacle!=null && obstacle==cell.GetEdifice(map));
        CancelCast(valid);
        if(!valid)return false;
        rank=PayCast(id,rank);
        (divineReady??=new())[id]=PowerTick+360;
        switch(elementMode){
            case "water":foreach(var t in cell.GetThingList(map).OfType<Fire>().ToArray())t.Destroy();break;
            case "earth":foreach(var t in cell.GetThingList(map).OfType<Filth>().ToArray())t.Destroy();break;
            case "fire":FireUtility.TryStartFireIn(cell,map,.35f,Caster);break;
            case "breach":obstacle.TakeDamage(new DamageInfo(DamageDefOf.Blunt,StrikeAmount(id,rank)*10,1f,-1,Caster));break;
        }
        CombatFeedback.Play(elementMode=="fire"?BattleCue.Kindle:BattleCue.Impact,cell.ToVector3Shifted(),map);
        return true;
    }
}
