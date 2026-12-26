using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class MeteorFlights
{
    // Freeze the simulation and move only the volley clock. Use the real saved
    // map component, spell budget, injury pipeline, roll history and terrain.
    internal void ProbeFlight(bool reload,Action<bool,string> check){
        RimDndMod.Settings.showSaveHistory=true;
        Pawn Spawn(IntVec3 pos,bool wizard=false){
            var pawn=wizard?PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25)):
                PawnGenerator.GeneratePawn(PawnKindDef.Named("Elephant"),null,map.Tile);
            GenSpawn.Spawn(pawn,pos,map);
            pawn.health.Reset();
            return pawn;
        }
        int Saves(int id)=>SaveHistory.Current.Rows.Count(r=>r.targetId==id && r.ability==Ability.DEX);
        if(!reload){
            check(Pending==0,"Existing colony has no residual landings");
            var center=GenRadial.RadialCellsAround(map.Center,65,true).First(p=>
                (p-IntVec3.East*11).Standable(map) &&
                GenRadial.RadialCellsAround(p,10,true).All(c=>c.InBounds(map) && !c.Fogged(map) &&
                    c.GetEdifice(map)==null && !c.Roofed(map) && c.GetFirstPawn(map)==null));
            foreach(var cell in GenRadial.RadialCellsAround(center,10,true)){
                if(cell.GetPlant(map) is Plant plant)plant.Destroy();
                map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
            }
            var caster=Spawn(center-IntVec3.East*11,true);
            caster.drafter.Drafted=true;
            var comp=caster.GetComp<OriginComp>();
            comp.PilotStart("meteorSwarm",center,check,_=>{});
            comp.FireMeteor(check);
            check(Pending==1 && flights[0].next==1 && flights[0].mask==127 && flights[0].damage==160,
                "One rock landed immediately and six remain at full spell power");
            // A separate low-damage cast keeps an overlap victim alive to check
            // deduplication across a real save. Isolate its first roll from the main cast.
            var overlap=Spawn(center+IntVec3.East*2);
            Release(caster,center,14,8,false);
            check(Pending==2 && flights[1].struck.SequenceEqual(new[]{overlap.thingIDNumber}) &&
                Saves(overlap.thingIDNumber)==1 && !overlap.Dead,"Second cast recorded its own first save");
            return;
        }
        check(Pending==2 && flights.All(f=>f.next==1 && f.mask==127 && f.caster!=null) &&
              flights[0].damage==160 && flights[1].damage==8 && flights[1].struck.Count==1,
              "Mid-flight reload retained two independent volleys, timing, power and struck pawn IDs");
        var main=flights[0];
        var small=flights[1];
        var wizard=main.caster;
        var aim=main.aim;
        int firstId=small.struck.Single();
        check(wizard.GetComp<OriginComp>().MeteorPaid && Saves(firstId)==1 && !main.struck.Contains(firstId),
            "Reload did not replay the opening strike or spend another slot");
        void At(int age){
            main.start=small.start=GenTicks.TicksGame-age;
            MapComponentTick();
        }
        var entering=Spawn(aim+IntVec3.South*9);
        var leaving=Spawn(aim+IntVec3.East*6);
        var behind=Spawn(aim+IntVec3.West*6+IntVec3.North*2);
        var wall=GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel),
            aim+IntVec3.West*5+IntVec3.North*2,map);
        int sounds=CombatFeedback.SoundSequence;
        At(7);
        check(main.next==1 && small.next==1 && main.struck.Count==0 && sounds==CombatFeedback.SoundSequence,"Nothing lands a tick early");
        leaving.Position=aim+IntVec3.South*8;
        entering.Position=aim+IntVec3.East*6;
        At(8);
        check(main.next==2 && main.struck.Contains(entering.thingIDNumber) &&
            !main.struck.Contains(leaving.thingIDNumber) && !small.struck.Contains(leaving.thingIDNumber),
            "Second meteor samples the current occupants of its own crater");
        check(main.struck.Contains(firstId) && small.struck.Count(n=>n==firstId)==1 && Saves(firstId)==2,
            "Overlapping craters allow one save per cast across reload");
        sounds=CombatFeedback.SoundSequence;
        At(12);
        check(CombatFeedback.SoundSequence==sounds+2,"Each newly landed rock emits one sound, even with no victim");
        check(!main.struck.Contains(behind.thingIDNumber) && !small.struck.Contains(behind.thingIDNumber) &&
              main.next==3,"New cover blocks the third meteor independently");
        wall.Destroy();
        var neighborTiles=new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(map.Tile,neighborTiles);
        var settlement=(Settlement)WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.Settlement);
        settlement.Tile=neighborTiles.First(t=>Find.WorldPathGrid.Passable(t) && !Find.WorldObjects.AnyWorldObjectAt(t));
        settlement.SetFaction(Faction.OfPlayer);
        settlement.Name="Meteor check";
        Find.WorldObjects.Add(settlement);
        var other=GetOrGenerateMapUtility.GetOrGenerateMap(settlement.Tile,new IntVec3(120,1,120),WorldObjectDefOf.Settlement);
        wizard.DeSpawn();
        GenSpawn.Spawn(wizard,CellFinder.RandomClosewalkCellNear(other.Center,other,25),other);
        var fourth=Spawn(aim+MeteorPattern.Sites[3].Offset);
        At(21);
        check(main.struck.Contains(fourth.thingIDNumber) && Saves(fourth.thingIDNumber)>0 &&
              other.GetComponent<MeteorFlights>().Pending==0,"Moving the caster leaves the attack on the original map");
        wizard.Kill(null);
        var fifth=Spawn(aim+MeteorPattern.Sites[4].Offset);
        At(26);
        check(main.struck.Contains(fifth.thingIDNumber) && Saves(fifth.thingIDNumber)>0 && wizard.Dead,
            "A released meteor still hits after its caster dies");
        At(37);
        check(Pending==2 && main.next==6 && small.next==6,"Last pair remains pending");
        At(43);
        At(44);
        check(Pending==0 && main.next==7 && small.next==7 && Saves(firstId)==2 &&
            Saves(leaving.thingIDNumber)==0,"Both volleys finish once, spare the gap and clear their queues");
    }
}

public sealed partial class OriginComp
{
    internal bool MeteorPaid=>spells.Used(9)==1 && PilotPaid("meteorSwarm");
    internal void FireMeteor(Action<bool,string> check)=>check(ReleaseSpell() && MeteorPaid,"One ninth-rank slot pays for the entire volley");
}
