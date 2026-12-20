using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void AdventurerTacticsChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var spawned=new List<Pawn>();
        var center=GenRadial.RadialCellsAround(Caster.Position,60,false).First(c=>
            c.DistanceToSquared(Caster.Position)>900 && Enumerable.Range(0,10).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null && cell.GetCover(map)==null;
            }));
        Pawn Spawn(int i,bool enemy=true){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(enemy?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                enemy?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(p,center+IntVec3.East*i,map);
            spawned.Add(p);
            return p;
        }
        OriginComp Raider(C path,int cell,int rank=14){
            var c=Spawn(cell).GetComp<OriginComp>();
            check(c.MakeAdventurer(path,rank) && c.HostileAdventurer && c.Ready,"Raid tactics · "+path+" "+rank);
            return c;
        }
        try{
            var target=Spawn(0,false);
            var monk=Raider(C.Monk,1);
            check(monk.AdventurerTactics(target,1) && monk.Running(C.Monk) && monk.Charges("focus",14)==13,
                "Open Hand raider commits one Focus to Flurry in melee");
            monk.StunningHit(target,12);
            check(monk.Charges("focus",14)==12 && target.GetComp<OriginComp>().raidStunSafeUntil>PowerTick,
                "Stunning Strike pays on impact and blocks chained attempts");
            var bard=Raider(C.Bard,2);
            int uses=bard.HeroCapacity(C.Bard);
            check(bard.AdventurerTactics(target,4) && monk.inspiredUntil>PowerTick && bard.Charges("inspire",uses)==uses-1,
                "Valor raider spends Inspiration on a fellow adventurer");
            var ranger=Raider(C.Ranger,3);
            check(ranger.AdventurerTactics(target,9) && ranger.markedPrey==target && ranger.FavoredLeft==ranger.FavoredMax-1,
                "Ranger marks the visible enemy and pays a use");
            check(!ranger.MarkPrey(target),"Live prey cannot consume a second mark");
            var paladin=Raider(C.Paladin,4,20);
            check(paladin.AdventurerTactics(target,16) && paladin.oathEnd>PowerTick && paladin.Charges("oathPower",1)==0,
                "Vengeance capstone activates once");
            check(paladin.AdventurerTactics(target,16) && paladin.vowedFoe==target && paladin.Charges("paladinChannel",3)==2,
                "Vow of Enmity spends a Channel charge on a visible foe");
            check(paladin.ProjectsTo(monk.Caster,6) && !paladin.ProjectsTo(target,6),"Hostile aura respects allegiance");
            var fighter=Raider(C.Fighter,5);
            check(!fighter.TryIndomitable(10) && fighter.TryIndomitable(3) && !fighter.TryIndomitable(1),
                "Champion reserves Indomitable for close saves and respects reaction recovery");
            var barbarian=Raider(C.Barbarian,6,17);
            check(barbarian.AdventurerTactics(target,36) && barbarian.BrutalArmed && !barbarian.reckless,
                "Raging Berserker readies Brutal Strike without changing player settings");
            var sorcerer=Raider(C.Sorcerer,7);
            check(sorcerer.AdventurerTactics(target,49) && sorcerer.Running(C.Sorcerer),
                "Draconic raider activates scales near danger");
            monk.Caster.Destroy();
            var rogue=Raider(C.Rogue,1);
            check(rogue.AdventurerTactics(target,1) && rogue.retreat && rogue.Running(C.Rogue),
                "Cornered Assassin uses evasive Cunning Action");
        }finally{
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
        }
    }
}
