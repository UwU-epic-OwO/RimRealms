using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeGround(Action<bool,string> check){
        ProbeLoadout("misty","door","grease","web","daggers","tentacles","fog");
        var old=spells;
        spells=new SpellState();
        var from=Caster.Position;
        var cell=GenRadial.RadialCellsAround(from,10,false).First(c=>GroundTarget("misty",c));
        check(!BeginGround("misty",2,from) && BeginGround("misty",2,cell),"Empty landing");
        spells.destination=from;
        check(!ReleaseSpell() && SlotsLeft(2)==Capacity(2),"Blocked landing refunds slot");
        check(BeginGround("misty",2,cell) && ReleaseSpell() && Caster.Position==cell,"Misty Step");
        check(BeginGround("door",4,from) && ReleaseSpell() && Caster.Position==from,"Door return");
        divineReady.Remove("door");
        spells.returns[4]?.Clear();
        var friend=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,Caster.Map.Tile);
        GenSpawn.Spawn(friend,cell,Caster.Map);
        try{
            friend.health.AddHediff(HediffDefOf.Anesthetic);
            var goal=GenRadial.RadialCellsAround(from,10,false).First(c=>!from.InHorDistOf(c,5) &&
                GroundTarget("door",c) && PassengerLanding(c).IsValid);
            int slots=SlotsLeft(4);
            check(friend.Downed && BeginGround("door",4,goal,friend),"Downed door passenger");
            spells.target=null;
            check(!ReleaseSpell() && SlotsLeft(4)==slots,"Missing passenger cancels door");
            check(BeginGround("door",4,goal,friend),"Retry door");
            spells.passengerLanding=goal;
            check(!ReleaseSpell() && SlotsLeft(4)==slots,"Shared landing cancels door");
            check(BeginGround("door",4,goal,friend) && ReleaseSpell() && Caster.Position==goal &&
                (friend.Position-goal).LengthHorizontalSquared==1 && SlotsLeft(4)==slots-1,"Door rescue");
            Caster.Position=from;
            Caster.Notify_Teleported();
        }finally{friend.Destroy();}
        check(BeginGround("grease",1,cell) && ReleaseSpell() && greaseField!=null,"Grease");
        spells.hasteUntil=PowerTick+600;spells.grantedHasteUntil=PowerTick+600;spells.hasteSource=Caster;
        check(BeginGround("web",2,from) && ReleaseSpell() && !Hasted && focusField.saves.ContainsKey(Caster.thingIDNumber),"Web checks caster save");
        check(focusField?.id=="web" && greaseField!=null,"Slick independent of concentration");
        EndConcentration();
        check(focusField==null && greaseField!=null,"Drop concentration");
        greaseField=null;
        var map=Caster.Map;
        var far=GenRadial.RadialCellsAround(from,17,false).First(c=>!from.InHorDistOf(c,9) &&
            GroundTarget("daggers",c) && !map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.InHorDistOf(c,5)));
        for(int n=8;n<=9;n++)
            check(Advance(PathClass.Wizard,"","", "",null),"Conjuration Wizard "+n);
        ProbeLoadout("cloudkill","daggers","tentacles","fog");
        foreach(var id in new[]{"cloudkill","daggers","tentacles"}){
            var pawn=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"),null,map.Tile);
            GenSpawn.Spawn(pawn,far,map);
            int rank=Pages[DivineIndex(id)].rank;
            check(BeginGround(id,rank,far) && ReleaseSpell() && focusField.id==id,"Create "+id);
            check(id=="cloudkill"?pawn.health.hediffSet.HasHediff(HediffDefOf.ToxicBuildup):
                pawn.Dead || pawn.health.hediffSet.hediffs.Any(h=>h is Hediff_Injury),"Field effect "+id);
            if(!pawn.Destroyed && !pawn.Dead)pawn.Destroy();
            if(pawn.Corpse!=null)pawn.Corpse.Destroy();
        }
        divineReady.Remove("daggers");
        check(BeginGround("daggers",3,far) && ReleaseSpell() && focusField.rank==3 && DaggerDamage(focusField.rank)==21,"Upcast blades");
        int deadline=focusField.end,pulse=focusField.nextHit,slotsAfter=SlotsLeft(3);
        var shift=GenRadial.RadialCellsAround(far,5,false).First(c=>GroundTarget("daggers",c));
        check(!MoveDaggers(focusField,shift),"No immediate move");
        focusField.nextMove=PowerTick;
        check(MoveDaggers(focusField,shift) && focusField.end==deadline && focusField.nextHit==pulse &&
            SlotsLeft(3)==slotsAfter && !MoveDaggers(focusField,far),"Move preserves duration, slot and pulse");
        focusField.end=PowerTick;
        TickFields();
        check(focusField==null,"Field expiry");
        check(BeginGround("fog",1,far) && ReleaseSpell() && GasUtility.GasDensity(far,map,GasType.BlindSmoke)>0,"Fog creates Core smoke");
        ProbeLoadout("steel");
        spells.returns[5]?.Clear();
        var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        var spot=GenRadial.RadialCellsAround(from,10,false).First(c=>GroundTarget("misty",c) && !from.InHorDistOf(c,5) &&
            GenAdj.CardinalDirections.Any(d=>GroundTarget("misty",c+d)));
        var end=GenAdj.CardinalDirections.Select(d=>spot+d).First(c=>GroundTarget("misty",c));
        GenSpawn.Spawn(enemy,spot,map);
        silenceEnd=PowerTick+600;
        try{
            check(ComponentProblem("steel")==null && ComponentProblem("misty")!=null,"Steel needs gesture alone");
            check(BeginGround("steel",5,end) && ReleaseSpell() && Caster.Position==end && SlotsLeft(5)==0,"Steel Wind Strike lands beside enemy");
            Caster.Position=from;
            Caster.Notify_Teleported();
        }finally{
            silenceEnd=0;
            if(enemy.Spawned)enemy.Destroy();
            if(enemy.Corpse?.Spawned==true)enemy.Corpse.Destroy();
        }
        foreach(var id in new[]{"thunderwave","shatter","lightningBolt","iceStorm","fireball"}){
            int index=DivineIndex(id);
            int rank=Pages[index].rank+(id=="shatter"?1:0);
            ProbeLoadout(id);
            check(Prepared(id) && AutomaticPrayer(id) && Mode(id)==AutoMode.Off && DivineArt.Icon(Pages[index].icon-100)!=null,"Blast remains manual until explicitly enabled "+id);
            spells.returns[rank]?.Clear();
            var aim=id=="thunderwave"?GenRadial.RadialCellsAround(from,3,false).First(c=>GroundTarget(id,c) &&
                BlastCells(id,c).All(q=>q.GetFirstPawn(map)==null)):far;
            var cells=BlastCells(id,aim);
            check(cells.Contains(aim) && !cells.Contains(from) && cells.Distinct().Count()==cells.Count,"Blast footprint "+id);
            Thing wall=null;
            if(id=="shatter"){
                var slot=GenAdj.CardinalDirections.Select(d=>far+d).First(c=>c.Standable(map) && !c.GetThingList(map).Any());
                wall=ThingMaker.MakeThing(ThingDef.Named("Wall"),ThingDefOf.Steel);
                GenSpawn.Spawn(wall,slot,map);
                check(BlastCells(id,aim).Contains(slot),"Shatter reaches an adjacent wall");
            }
            check(Sculpted(Caster),"Evocation spares the caster "+id);
            var dummy=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"),null,map.Tile);
            GenSpawn.Spawn(dummy,aim,map);
            try{
                int slots=SlotsLeft(rank);
                check(BeginGround(id,rank,aim),"Aim "+id);
                spells.destination=IntVec3.Invalid;
                check(!ReleaseSpell() && SlotsLeft(rank)==slots,"No charge on invalid "+id);
                check(BeginGround(id,rank,aim) && ReleaseSpell() && SlotsLeft(rank)==slots-1,"Release "+id);
                if(wall!=null)check(wall.HitPoints<wall.MaxHitPoints,"Shatter damages steel walls");
                check(dummy.Dead || dummy.health.hediffSet.hediffs.Any(h=>h is Hediff_Injury or Hediff_MissingPart),"Damage "+id);
            }finally{
                if(wall?.Spawned==true)wall.Destroy();
                if(dummy.Spawned)dummy.Destroy();
                if(dummy.Corpse?.Spawned==true)dummy.Corpse.Destroy();
            }
        }
        for(int i=0;i<Pages.Length;i++){
            check(!string.IsNullOrEmpty(SpellProse(i)) && SpellFacts(i).Count()>=4 && SpellNotes(i).All(n=>!string.IsNullOrEmpty(n.value)),"Handbook "+Pages[i].name);
        }
        spells=old;
        divineReady=null;
    }
}

internal sealed partial class Spellbook
{
    internal void ProbeFilters(Action<bool,string> check){
        Filter(0,"Conjuration");
        Filter(1,"Rank 2");
        Filter(2,"Wizard");
        Filter(3,"Regular");
        check(indices.Length>=3 && indices.Contains(selected) && indices.All(i=>OriginComp.Pages[i].rank==2 && OriginComp.Pages[i].school=="Conjuration" && tags[i][2].Contains("Wizard") && tags[i][3].Contains("Regular")),"Intersect all four filters");
        ShowSchool("Necromancy","repose");
        Filter(3,"Ritual");
        foreach(string source in new[]{"Cleric","Wizard"}){
            Filter(2,source);
            check(indices.Length==1 && OriginComp.Pages[selected].id=="repose","Shared ritual "+source);
        }
        Filter(3,"Regular");
        check(OriginComp.Pages[selected].id=="repose","Optional ritual stays selected");
        ShowSchool("Abjuration","shield");
        Filter(3,"Reaction");
        check(OriginComp.Pages[selected].id=="shield" && indices.Any(i=>OriginComp.Pages[i].id=="magicalSilence") &&
            indices.All(i=>tags[i][3].Contains("Reaction")),"Reaction filter includes Shield and Counterspell");
    }
}
