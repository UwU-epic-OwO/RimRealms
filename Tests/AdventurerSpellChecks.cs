using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void AdventurerSpellChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var classes=(C[])Enum.GetValues(typeof(C));
        var allowed=classes.SelectMany(RaidKit).Distinct().ToList();
        var legal=allowed.Where(id=>SpellLists.Index(id)>=0 && classes.Any(c=>RaidKit(c).Contains(id) &&
            ClassCatalog.Options(c).Any(branch=>SpellLists.Required(c,branch,SpellLists.Index(id))>0))).ToList();
        log($"Hostile spells · {legal.Count}/{allowed.Count} accessible · unreachable {string.Join(", ",allowed.Except(legal))}");
        check(legal.Count==allowed.Count && !legal.Contains("pwk") && legal.All(id=>SilverCost(id)==0 || ReusableFocus(id)),
            "Raid spell choices have legal class sources and no consumable costs");
        var spawned=new List<Pawn>();
        var center=GenRadial.RadialCellsAround(Caster.Position,64,false).First(c=>
            c.DistanceToSquared(Caster.Position)>900 && Enumerable.Range(0,11).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null && cell.GetCover(map)==null;
            }) && !map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.InHorDistOf(c,7)));
        Pawn Spawn(int offset,bool hostile=true){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(hostile?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                hostile?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(p,center+IntVec3.East*offset,map);
            spawned.Add(p);
            return p;
        }
        OriginComp Raider(C path,int level){
            var c=Spawn(10).GetComp<OriginComp>();
            check(c.MakeAdventurer(path,level) && c.Ready && !c.AvailablePage(SpellLists.Index("pwk")),"Hostile spell list · "+path);
            return c;
        }
        try{
            var victim=Spawn(0,false);
            foreach(var path in new[]{C.Bard,C.Sorcerer,C.Druid,C.Warlock,C.Wizard,C.Cleric}){
                var c=Raider(path,9);
                c.TryRaidSpell(victim);
                log($"{path} chooses {c.spells?.cast}");
                check(c.CastingSpell && c.spells.adventurerCast && c.spells.target==victim && !Blast(c.spells.cast) &&
                    RaidKit(path).Contains(c.spells.cast),"Single isolated opponent warrants a targeted spell · "+path);
                c.CancelCast();
                c.Caster.Destroy();
            }
            foreach(var (path,branch,id) in new[]{
                (C.Rogue,"Arcane Trickster","mirror"), (C.Wizard,"Illusion","mirror"),
                (C.Cleric,"Trickery","mirror"), (C.Wizard,"Abjuration","falseLife"),
                (C.Fighter,"Eldritch Knight","magicMissile"), (C.Druid,"Stars","guiding")}){
                var c=Spawn(10).GetComp<OriginComp>();
                check(c.MakeAdventurer(path,9,branch),"Hostile spellcasting · "+branch);
                c.TryRaidSpell(victim);
                log($"{branch} chooses {c.spells?.cast}");
                check(c.spells?.cast==id && c.spells.adventurerCast,"Signature choice · "+branch);
                if(id=="mirror" || id=="falseLife")
                    check(c.ReleaseSpell() && (id=="mirror"?c.images>=3:c.TempHP==16),"Self defense resolves · "+branch);
                else c.CancelCast();
                c.Caster.Destroy();
            }
            var restrained=Spawn(7);
            var protector=Raider(C.Wizard,9);
            var controller=victim.GetComp<OriginComp>();
            controller.held=restrained;
            try{
                check(protector.ChallengeHold(mageKit) && protector.spells.target==victim && protector.spells.cast=="magicMissile",
                    "Visible Hold Person caster draws Magic Missile");
                protector.CancelCast();
            }finally{controller.held=null;restrained.Destroy();protector.Caster.Destroy();}
            var other=Spawn(1,false);
            var mage=Raider(C.Wizard,9);
            int before=mage.SlotsLeft(4);
            mage.TryRaidSpell(victim);
            check(mage.spells?.cast=="iceStorm" && mage.spells.adventurerCast,"Packed enemies justify Ice Storm");
            var ally=Spawn(2);
            check(!mage.SafeRaidBlast("iceStorm",center) && !mage.SafeRaidBlast("shatter",center),"Friendly pawn vetoes either blast");
            check(!mage.ReleaseSpell() && mage.SlotsLeft(4)==before,"Moving ally cancels area spell with full refund");
            ally.Destroy();
            var recovery=new Stance_Cooldown(120,victim,null);
            mage.Caster.stances.SetStance(recovery);
            mage.TryRaidSpell(victim);
            check(mage.spells.weaving && mage.Caster.stances.curStance==recovery,"Area casting preserves weapon recovery");
            check(mage.spells?.cast=="iceStorm" && mage.ReleaseSpell() && mage.SlotsLeft(4)==before-1,"Safe Ice Storm spends exactly one slot");
            check(mage.spells.nextRaidCast==PowerTick+360,"Area spells leave a six-second opening");
            mage.Caster.Destroy();
            var healer=Raider(C.Cleric,15);
            var friend=Spawn(9);
            log("Holy Aura eligibility · "+(healer.CastProblem("holyAura",8)??"ready"));
            healer.TryRaidSpell(victim);
            log("Cleric selects "+healer.spells?.cast);
            check(healer.spells?.cast=="holyAura" && healer.ReleaseSpell() && friend.GetComp<OriginComp>().holyEnd>PowerTick,
                "High-level Cleric wards nearby allies");
            check(healer.spells.nextRaidCast==PowerTick+90 && healer.CastProblem("holyAura",8)!=null,
                "Enemy can switch spells after 1.5 seconds while the first spell stays on cooldown");
        }finally{
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
        }
    }
}
