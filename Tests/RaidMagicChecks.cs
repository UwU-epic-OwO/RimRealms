using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CheckRaidResume(Action<bool,string> check){
        var c=Caster.Map.mapPawns.AllPawnsSpawned.Select(p=>p.GetComp<OriginComp>())
            .Single(p=>p?.spells is {cast:"pwk",adventurerCast:true});
        check(c.raidSiege && c.RaidEscalated && c.raidContact==PowerTick-190 && c.raidLastSeen==PowerTick,
            "Siege role and established combat contact survive reload");
        check(c.nextStructureCheck==PowerTick+70 && c.nextAdventurerDecision==PowerTick+8 &&
            c.lastRaidEscape==PowerTick-110 && c.nextRaidVeil==PowerTick+115,
            "Decision, escape and veil timers survive reload");
        check(c.spells.target?.Drafted==true && c.spells.Used(9)==0 && c.SlotsLeft(9)==0 &&
            c.spells.release>PowerTick && c.Caster.stances.curStance is SpellWarmup,
            "Killing word still reserves one slot and keeps its target and warmup");
        c.spells.release=PowerTick;
        c.CompTickInterval(1);
        check(!c.CastingSpell && c.spells.Used(9)==1 && !c.ReleaseSpell() && c.spells.Used(9)==1,
            "The resumed cast spends exactly one ninth-rank slot");
    }

    internal void RaidMagicChecks(Action<bool,string> verify,Action<string> log){
        int failed=0;
        void check(bool passed,string name){
            if(passed)verify(true,name);
            else{failed++;log("FAILED "+name);}
        }
        var map=Caster.Map;
        for(int t=0;t<200;t++)Find.TickManager.DoSingleTick();
        // Include the wizard at x=-10 and the edges of the 12-cell Fear cone.
        // CenteredOn takes full dimensions. A bystander can veto a safe cast.
        static CellRect Field(IntVec3 origin)=>CellRect.CenteredOn(origin, 21, 17);
        var center=GenRadial.RadialCellsAround(map.Center,70,false).First(c=>
            c.DistanceToSquared(Caster.Position)>900 && Field(c).All(t=>t.InBounds(map) &&
                !t.Fogged(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null && !t.Roofed(map)));
        var things=new List<Thing>();
        foreach(var cell in Field(center)){
            foreach(var thing in cell.GetThingList(map).ToList())
                if(thing is Plant || thing.def.category==ThingCategory.Item)thing.Destroy();
            if(!cell.Standable(map))map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
        }
        Pawn Spawn(int x,int z,bool enemy){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(enemy?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                enemy?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            var position=center+new IntVec3(x,0,z);
            if(!Field(center).Contains(position) || !position.Standable(map))
                throw new Exception("Invalid raid test position "+position);
            GenSpawn.Spawn(p,position,map);
            p.health.Reset();
            p.equipment.DestroyAllEquipment();
            if(!enemy)p.drafter.Drafted=true;
            things.Add(p);return p;
        }
        OriginComp Mage(int x=0){
            var c=Spawn(x,0,true).GetComp<OriginComp>();
            if(!c.MakeAdventurer(C.Wizard,20))throw new Exception("Failed to create wizard");
            return c;
        }
        Building Place(string name,int x){
            var def=ThingDef.Named(name);
            var b=(Building)ThingMaker.MakeThing(def,def.MadeFromStuff?ThingDefOf.Steel:null);
            b.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(b,center+IntVec3.East*x,map);
            things.Add(b);return b;
        }
        void Reset(){
            foreach(var t in things)if(!t.Destroyed)t.Destroy();
            things.Clear();
            // A destroyed wall leaves slag and building materials. Keep the next
            // scenario independent, particularly for area safety checks.
            foreach(var cell in Field(center))
                foreach(var t in cell.GetThingList(map).ToList())
                    if(t.def.category==ThingCategory.Item)t.Destroy();
        }
        int cap=RimDndMod.Settings.enemySpellCap;
        try{
            RimDndMod.Settings.enemySpellCap=9;
            ProbeRaidReactions(check,Spawn); Reset();
            var c=Mage();
            check(c.Armored && c.armorUntil==PowerTick+15000 && !c.raidArmorPending &&
                c.Build.WizardGift("armor",1)=="mastery" && c.spells.Used(1)==0,
                "Archmage enters with six hours of Mage Armor through Spell Mastery");
            Reset();
            c=Spawn(0,0,true).GetComp<OriginComp>();
            check(c.MakeAdventurer(C.Wizard,8) && c.Armored && c.armorUntil==PowerTick+15000 && c.spells.Used(1)==1,
                "Ordinary mage spends a slot for six hours of Mage Armor");
            c.PrepareRaidArmor();
            check(c.spells.Used(1)==1,"Active Mage Armor cannot charge an extra slot");
            Reset();
            RimDndMod.Settings.enemySpellCap=0;
            c=Spawn(0,0,true).GetComp<OriginComp>();
            check(c.MakeAdventurer(C.Wizard,8) && !c.Armored && c.SlotsLeft(1)==4,
                "Cantrip-only raid grants no entry armor");
            RimDndMod.Settings.enemySpellCap=9;
            Reset();
            c=Mage(-6);
            var pair=Spawn(1,0,false); Spawn(2,0,false);
            int uses=c.SlotsLeft(3);
            bool began=c.RaidDisrupt(pair,49);
            log($"Packed targets at {center}, opening cast {c.spells.cast}");
            check(began && c.spells.cast=="fear","Close packed foes draw a Fear cone");
            var crossing=Spawn(-2,0,true);
            check(!c.ReleaseSpell() && c.SlotsLeft(3)==uses,"Friendly crossing the cone cancels Fear without spending");
            crossing.Destroy();
            check(c.RaidDisrupt(pair,49) && c.ReleaseSpell() && c.SlotsLeft(3)==uses-1,"Clear Fear cone spends one slot");
            Reset();
            c=Mage(-6);
            var solo=Spawn(-2,0,false);
            c.Ledger.hasteUntil=PowerTick+300;
            check(!c.RaidDisrupt(solo,16) && c.RaidCover(true) && c.spells.cast=="mirror" &&
                c.ReleaseSpell() && c.HasteConcentrationActive && c.images>0,"Mirror Image protects a concentrating mage");
            c.nextRaidGuard=0;
            check(!c.RaidCover(true),"Do not replace live images with another guard");
            c.Ledger.hasteUntil=0;
            check(c.RaidDisrupt(solo,16) && c.spells.cast=="hold" && c.ReleaseSpell(),"Close pursuer draws Hold Person");
            Reset();
            c=Mage();
            c.raidRecoverUntil=PowerTick+300;
            check(c.RaidCover(true) && c.spells.cast=="blur" && c.ReleaseSpell() && c.HasBoon("blur"),
                "Suppression recovery favors sustained Blur with free concentration");
            Reset();
            c=Mage();
            foreach(var id in new[]{"misty","haste","ethereal","greaterInvis","stopTime","meteorSwarm","pwk","disintegrate","magicMissile"})
                log(id+" prepared="+c.Prepared(id)+" available="+c.AvailablePage(SpellLists.Index(id))+" "+c.CastProblem(id,Pages[SpellLists.Index(id)].rank,automatic:true));
            var attacker=Spawn(-1,0,false);
            void StepInfo(IntVec3 beyond){
                log($"Step {beyond} valid={c.SafeRaidStep(beyond)} cell={c.SafeCell(beyond)} visible={c.GroundTarget("misty",beyond)} threat={c.VisibleRaidFoe(attacker)} ready={c.Ready} host={c.HostileAdventurer} job={c.Caster.CurJob}");
            }
            StepInfo(center+IntVec3.East*6);
            if(ExtendedArmor.Enabled){
                var cover=Place("CE_Embrasure",2);
                var beyond=center+IntVec3.East*6;
                StepInfo(beyond);
                check(c.SafeRaidStep(beyond) && c.BeginGround("misty",2,beyond,adventurer:true) && c.ReleaseSpell() &&
                    c.Caster.Position==beyond,"Misty Step crosses a real CE embrasure with line of sight");
                Reset();c=Mage();attacker=Spawn(-1,0,false);
            }
            c.TickHostileAdventurer(1);
            log($"Selected {c.spells?.cast} {c.spells?.destination}");
            check(c.spells?.cast=="misty" && c.ReleaseSpell() && !c.Caster.Position.InHorDistOf(attacker.Position,4),
                "Autonomous Misty Step opens space against melee");
            Reset();
            c=Mage(-8);
            var patient=Spawn(-7,1,true);
            patient.GetComp<OriginComp>().MakeAdventurer(C.Fighter,10);
            var foe=Spawn(6,0,false);
            c.TickHostileAdventurer(1);
            log("Party choice "+c.spells?.cast);
            check(c.spells?.cast=="haste" && c.spells.target==patient && c.ReleaseSpell() && patient.GetComp<OriginComp>().Hasted,
                "Wizard accelerates a nearby martial ally");
            Reset();
            c=Mage(-8);foe=Spawn(6,0,false);
            c.recentCombat=PowerTick;
            c.TickHostileAdventurer(1);
            log("Invisible choice "+c.spells?.cast);
            check(c.spells?.cast=="greaterInvis" && c.ReleaseSpell() && c.BoonInvisible,"Wizard under fire becomes invisible");
            Reset();
            c=Mage();
            var wall=Place("Wall",3);
            check(!c.SiegeTarget(wall),"Regular raids cannot select walls for disintegration");
            c.raidSiege=true;
            check(c.SiegeTarget(wall) && c.BeginSpecialStrike("disintegrate",6,"breach",wall.Position,adventurer:true)
                && c.ReleaseSpell() && wall.Destroyed,"Breach order destroys a hostile wall through ordinary spell release");
            Reset();
            var arrival=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            c=arrival.GetComp<OriginComp>();
            check(c.MakeAdventurer(C.Wizard,20,"Illusion") && c.raidArmorPending && !c.Armored,
                "Off-map raiders defer approach effects until arrival");
            GenSpawn.Spawn(arrival,center,map);
            things.Add(arrival);
            c.TickHostileAdventurer(1);
            check(c.Armored && !c.raidArmorPending,"First spawned tick activates the prepared defense");
            wall=Place("Wall",3);
            check(!c.SafeRaidStep(center+IntVec3.East*6),"Misty Step respects a solid wall");
            c.raidSiege=true;
            Place("Wall",5);
            var pocket=center+IntVec3.East*4;
            foreach(var side in new[]{IntVec3.North,IntVec3.South}){
                var block=(Building)ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel);
                block.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(block,pocket+side,map);
                things.Add(block);
            }
            var exit=c.PhaseExit(wall);
            check(exit.IsValid && exit.x>pocket.x,"Bypass the sealed pocket between two walls");
            log($"Phase exit {exit} from {center} at {PowerTick}");
            c.Caster.jobs.StartJob(JobMaker.MakeJob(JobDefOf.AttackMelee,wall),Verse.AI.JobCondition.InterruptForced);
            c.nextStructureCheck=0;
            check(exit.IsValid && c.RaidStructures(false) && c.spells.cast=="ethereal" &&
                c.ReleaseSpell() && c.CanPhaseTo(exit),"Siege Illusionist chooses Etherealness on a real wall order");
            c.nextStructureCheck=0;
            check(c.RaidStructures(false) && !wall.Destroyed,"Siege controller steps through without damaging the wall");
            check(c.Caster.Position==exit && c.Caster.Position.x>wall.Position.x,"Ethereal Step reaches the chosen exit");
            Reset();
            c=Mage(-10);
            foe=Spawn(4,0,false);
            c.ContactRaid();
            check(!c.RaidOffense(new[]{"pwk"},foe),"No killing word as the first contact");
            c.raidContact=PowerTick-190;
            check(c.RaidOffense(new[]{"pwk"},foe),"Archmage selects a vulnerable combatant for Power Word Kill");
            if(GenCommandLine.CommandLineArgPassed("rrraidresume")){
                verify(failed==0 && c.CastingSpell,"Valid hostile warmup before save");
                c.raidSiege=true;
                c.nextStructureCheck=PowerTick+70;
                c.nextAdventurerDecision=PowerTick+8;
                c.lastRaidEscape=PowerTick-110;
                c.nextRaidVeil=PowerTick+115;
                GameDataSaveLoader.SaveGame("RaidResume050");
                return;
            }
            foe.drafter.Drafted=false;
            check(!c.ReleaseSpell() && c.SlotsLeft(9)==1 && !c.FinisherTarget(foe),
                "Power Word Kill rechecks combatant status and refunds a cancelled cast");
            Reset();
            c=Mage(-10);
            foe=Spawn(4,0,false);Spawn(5,1,false);var third=Spawn(6,-1,false);
            c.ContactRaid();
            check(!c.Archmage(foe,196),"No ninth-rank opener on arrival");
            c.raidContact=PowerTick-190;
            log($"meteor ready {c.RaidReady("meteorSwarm")} safe {c.SafeMeteor(foe.Position)} escalated {c.RaidEscalated} visible {c.VisibleRaidFoe(foe)}");
            log("Disc "+string.Join(", ",MeteorPattern.Footprint(map,foe.Position).SelectMany(pos=>pos.GetThingList(map)).Where(t=>t is Building or Pawn || t.def.category==ThingCategory.Item).Select(t=>t.def.defName+(t is Pawn p?$" {p.Drafted}/{c.VisibleRaidFoe(p)}":""))));
            map.roofGrid.SetRoof(foe.Position,RoofDefOf.RoofConstructed);
            check(!c.SafeMeteor(foe.Position) && !c.SafeRaidBlast("fireball",foe.Position),
                "Raiders avoid targeting roofed stockrooms with incendiary bursts");
            map.roofGrid.SetRoof(foe.Position,null);
            check(c.Archmage(foe,196) && c.spells.cast=="meteorSwarm","Archmage chooses meteors against an exposed combat squad");
            var ally=Spawn(4,1,true);
            check(!c.ReleaseSpell() && c.SlotsLeft(9)==1,"Ally entering impact pattern cancels meteors without cost");
            ally.Destroy();
            check(c.Archmage(foe,196),"Meteors available again");
            RimDndMod.Settings.enemySpellCap=6;
            check(!c.ReleaseSpell() && !c.Archmage(foe,196),"Rank cap rechecked at release");
            RimDndMod.Settings.enemySpellCap=9;
            third.Destroy();
            c.recentCombat=PowerTick;
            log($"meteor ready {c.RaidReady("meteorSwarm")} safe {c.SafeMeteor(foe.Position)} escalated {c.RaidEscalated} visible {c.VisibleRaidFoe(foe)}");
            check(c.Archmage(foe,196) && c.spells.cast=="stopTime" && c.ReleaseSpell() && StillTime.MovingInTime(c.Caster),
                "Threatened archmage can stop time instead against two visible defenders");
            map.GetComponent<StillTime>().Interrupt(c.Caster);
            Reset();
            c=Mage(-10);
            foe=Spawn(4,0,false);Spawn(5,1,false);Spawn(6,-1,false);
            c.raidContact=PowerTick-190;
            check(c.Archmage(foe,196) && c.ReleaseSpell() && c.SlotsLeft(9)==0,"Meteor Swarm spends a real ninth-rank slot");
            verify(failed==0,$"Tactical errors {failed}");
        }finally{Reset();RimDndMod.Settings.enemySpellCap=cap;}
    }
}
