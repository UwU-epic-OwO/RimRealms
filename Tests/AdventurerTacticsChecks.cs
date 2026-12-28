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
        OriginComp Raider(C path,int cell,int rank=14,string branch=null){
            var c=Spawn(cell).GetComp<OriginComp>();
            check(c.MakeAdventurer(path,rank,branch) && c.HostileAdventurer && c.Ready,"Raid tactics · "+path+" "+rank+" "+branch);
            return c;
        }
        try{
            var target=Spawn(0,false);
            var duelist=Raider(C.Fighter,1,10,"Battle Master");
            var hit=new DamageInfo(DamageDefOf.Blunt,16f,instigator:target);
            int dice=duelist.DiceLeft;
            check(duelist.TryParry(ref hit) && hit.Amount==0 && duelist.DiceLeft==dice-1,
                "Battle Master parries a heavy blow with a superiority die");
            check(duelist.AdventurerTactics(target,1) && duelist.ArmedPrecision && duelist.DiceLeft==dice-1,
                "Precision reserves a die for release");
            var ally=target.GetComp<OriginComp>();
            ally.build=AdventurerDraft(C.Fighter,5,false,Enumerable.Repeat(10,6).ToArray(),"Champion");
            ally.Invalidate();
            check(!ally.DelegateMartial(duelist.Caster,3),"Undrafted pawns cannot be delegated");
            target.drafter.Drafted=true;
            var order=target.CurJob;
            check(!ally.DelegateMartial(target,3) && !ally.DelegateMartial(duelist.Caster,1) &&
                ally.Balance("surge")==1,"Conservative delegation holds the last Surge and rejects friendly targets");
            check(ally.DelegateMartial(duelist.Caster,2) && ally.Balance("surge")==0 && ally.surgeUntil>PowerTick &&
                !ally.DelegateMartial(duelist.Caster,3) && target.CurJob==order && ally.Mode("surge")==AutoMode.Off,
                "Delegation spends exactly one Surge without rewriting orders or player policies");
            check(!ally.DelegateReaction("parry",1,true,1) && !ally.DelegateReaction("parry",3,false,2) &&
                ally.DelegateReaction("parry",3,true,3) && !ally.DelegateReaction("quickToss",1,false,3) &&
                !ally.DelegateReaction("paladinSmite",1,false,1) && !ally.DelegateReaction("paladinSmite",1,true,2),
                "Delegated reaction thresholds, reserves and restricted action set");
            target.drafter.Drafted=false;
            ally.build=null;
            ally.Invalidate();
            duelist.Caster.Destroy();
            var zealot=Raider(C.Barbarian,1,12,"Zealot");
            var priest=Raider(C.Cleric,2,10,"War");
            check(priest.AdventurerTactics(target,4) && priest.guidedUntil>PowerTick &&
                zealot.guidedBy?.Contains(priest)==true && target.GetComp<OriginComp>().guidedBy?.Contains(priest)!=true,
                "Guided Strike applies only to faction allies");
            check(zealot.AdventurerTactics(target,1) && zealot.AdventurerTactics(target,1) &&
                priest.inspiredUntil>PowerTick && zealot.Charges("zealPresence",1)==0,
                "Zealot inspires the raiding party");
            zealot.Caster.Destroy();
            priest.Caster.Destroy();
            var knight=Raider(C.Paladin,1,10,GloryOath);
            check(knight.AdventurerTactics(target,1) && knight.pledgeEnd>PowerTick,"Glory paladin activates Peerless Athlete");
            knight.Caster.Destroy();
            var monk=Raider(C.Monk,1);
            check(monk.AdventurerTactics(target,1) && monk.Running(C.Monk) && monk.Charges("focus",14)==13,
                "Open Hand raider commits one Focus to Flurry in melee");
            var heavy=new DamageInfo(DamageDefOf.Blunt,24f,instigator:target);
            check(monk.Deflect(ref heavy) && heavy.Amount<24 && monk.reactionUntil==PowerTick+360 &&
                !monk.Deflect(ref heavy) && monk.Mode("deflect")==AutoMode.Off,
                "Hostile monk blocks a heavy attack using shared reaction recovery and no player policy");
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
            fighter.Caster.equipment.DropAllEquipment(fighter.Caster.Position,false);
            check(!fighter.AdventurerTactics(target,25) && fighter.Balance("surge")==1,
                "A stationary unarmed fighter saves Action Surge outside melee reach");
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
