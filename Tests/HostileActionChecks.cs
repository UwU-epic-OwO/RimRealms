using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void HostileActionChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var spawned=new List<Pawn>();
        // The raid decision scans 24 cells from each specialist. A colony
        // spread across the map can offer a closer legal target than our dummy.
        var colony=map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        var center=GenRadial.RadialCellsAround(Caster.Position,60,false).First(c=>
            c.DistanceToSquared(Caster.Position)>900 && colony.All(p=>!p.Position.InHorDistOf(c+IntVec3.East*5,29)) &&
            Enumerable.Range(0,10).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null && cell.GetCover(map)==null;
            }));
        Pawn Spawn(int i,bool enemy=true){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(enemy?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                enemy?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                // An ancestry activation can legitimately consume the first decision.
                // Exercise those openings separately in CheckCombatBrains.
                forcedXenotype:ModsConfig.BiotechActive?XenotypeDefOf.Baseliner:null,
                allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(p,center+IntVec3.East*i,map);
            spawned.Add(p);
            return p;
        }
        OriginComp Raider(C path,int cell){
            var c=Spawn(cell).GetComp<OriginComp>();
            check(c.MakeAdventurer(path,2) && c.HostileAdventurer && c.Ready && !c.CanAdvance && !c.CanAutomate,"Hostile "+path+" uses independent decisions");
            return c;
        }
        Hediff Injury(Pawn p){
            var h=HediffMaker.MakeHediff(HediffDef.Named("Bruise"),p,p.RaceProps.body.corePart);
            h.Severity=6;
            p.health.AddHediff(h);
            return h;
        }
        int oldCap=RimDndMod.Settings.enemySpellCap;
        try{
            var victim=Spawn(0,false);
            var mage=Raider(C.Wizard,8);
            mage.TickHostileAdventurer(1);
            check(mage.spells?.cast=="magicMissile","Wizard prefers a prepared leveled attack");
            var policy=RimDndMod.Settings.Copy();
            policy.bannedSpells.Add("magicMissile");
            RimDndMod.Settings.Use(policy);
            check(!mage.EnemySpellAllowed("magicMissile") && !mage.ReleaseSpell(),"Ban at unchanged cap stops a warmup");
            policy.bannedSpells.Clear();
            RimDndMod.Settings.Use(policy);
            check(mage.EnemySpellAllowed("magicMissile"),"Cleared ban without changing rank");
            RimDndMod.Settings.enemySpellCap=0;
            mage.nextAdventurerDecision=0;
            mage.TickHostileAdventurer(1);
            log($"Wizard · {mage.CastProblem("bolt",0,true)} {mage.spells?.cast} aimed at {mage.spells?.target?.Position}, expected {victim.Position}");
            check(mage.spells?.cast=="bolt" && mage.spells.target==victim && !mage.AdventurerCastValid("pwk",victim),"Wizard begins Fire Bolt only");
            var blocker=Spawn(4);
            check(!mage.ReleaseSpell() && mage.Cooldown("bolt")<=PowerTick,"Moving ally cancels unsafe fire without cost");
            blocker.Destroy();
            mage.nextAdventurerDecision=0;
            mage.TickHostileAdventurer(1);
            check(mage.ReleaseSpell() && mage.Cooldown("bolt")>PowerTick,"Safe Fire Bolt launches and goes on cooldown");
            RimDndMod.Settings.enemySpellCap=oldCap;
            foreach(var shot in mage.Caster.Position.GetThingList(map).OfType<ArcaneBolt>().ToList())shot.Destroy();
            mage.Caster.Destroy();
            var barbarian=Raider(C.Barbarian,6);
            log($"Rage opener ancestry={barbarian.HeritageName} visible={barbarian.VisibleRaidFoe(victim)} ready={barbarian.HeroProblem(C.Barbarian)}");
            barbarian.TickHostileAdventurer(1);
            check(barbarian.Raging && barbarian.Charges("rage",2)==1,"Enemy Rage consumes a real charge");
            var fighter=Raider(C.Fighter,1);
            var wound=Injury(fighter.Caster);
            fighter.TickHostileAdventurer(1);
            check(wound.Severity<=0 && fighter.Charges("wind",2)==1,"Enemy Second Wind closes injury");
            fighter.nextAdventurerDecision=0;
            fighter.TickHostileAdventurer(1);
            check(fighter.Charges("surge",1)==0 && fighter.Surging,
                "Enemy Action Surge spends a charge on six-second self haste without needing a melee target");
            var healer=Raider(C.Cleric,7);
            var patient=Spawn(5);
            wound=Injury(patient);
            int before=healer.SlotsLeft(1);
            healer.TickHostileAdventurer(1);
            check(healer.spells?.cast=="word" && healer.spells.target==patient && healer.SlotsLeft(1)==before-1 && healer.SharedUnavailable(1)==0,
                "Enemy healer reserves one slot for the ally during warmup");
            var second=Raider(C.Cleric,9);
            second.TickHostileAdventurer(1);
            check(!second.CastingSpell,"Second healer avoids duplicate commitment");
            check(healer.ReleaseSpell() && wound.Severity<6 && healer.SlotsLeft(1)==before-1,"Healing Word pays one slot on release");
        }finally{
            RimDndMod.Settings.enemySpellCap=oldCap;
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
        }
    }
}
