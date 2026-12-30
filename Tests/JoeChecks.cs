using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void JoeChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        check(Heritage.NativeEnabled && Ancestry.Native(DefDatabase<GeneDef>.GetNamed("RR_Stocky")),
            "Core supplies native genes alongside Joe's xenotypes");
        if(!SetupControls.NativeLineages && Caster.genes?.Xenotype==XenotypeDefOf.Baseliner && familyOrigins?.Count is not >0)
            check(!HasHeritage("Human"),"Provider compatibility leaves vanilla baseliners unchanged");
        if(!ModsConfig.IsActive("rimrealms.bestiary") && ModsConfig.IsActive("DankPyon.Medieval.Overhaul")){
            foreach(var (id,tag) in new[]{("AncientTroll",CreatureType.Giant),("RusticMimic",CreatureType.Monstrosity),("RoyalMimic",CreatureType.Monstrosity)}){
                var def=ThingDef.Named("DankPyon_"+id);
                check(Creatures.Mapping(def)?.types==tag && !Creatures.BeastForm(def),id+" classified without Bestiary");
            }
            check(Bestiary.Entries.Length==0 && DefDatabase<QuestScriptDef>.GetNamedSilentFail("RR_TheLostVault")==null,
                "External monster profiles do not enable native encounters");
        }
        Pawn Make(string kind,bool hostile=false){
            var x=DefDatabase<XenotypeDef>.GetNamed("Joe_"+kind+"_Xeno");
            if(reload)return map.mapPawns.FreeColonistsSpawned.First(p=>p.genes?.Xenotype==x);
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(hostile?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                hostile?(Faction.OfPirates??Find.FactionManager.AllFactions.First(f=>f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer))):Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                fixedBiologicalAge:26,allowPregnant:false,forcedXenotype:x));
            var spot=GenRadial.RadialCellsAround(Caster.Position,7,false).First(c=>c.InBounds(map)&&c.Standable(map)&&!c.Fogged(map)&&c.GetFirstPawn(map)==null&&GenSight.LineOfSight(Caster.Position,c,map,true));
            GenSpawn.Spawn(p,spot,map);
            log(kind+" "+p.def.defName+" "+p.genes.Xenotype.defName+" "+p.GetComp<OriginComp>()?.HeritageName);
            return p;
        }
        var war=Make("Warforged");
        var dead=Make("Undead");
        check(Creatures.Of(war).Warforged && Creatures.Of(war).CanHeal && !Unliving(war),"Living Warforged");
        check(Creatures.Of(dead).JoeUndead && !Creatures.Of(dead).CanHeal && Unliving(dead) &&
            dead.GetComp<OriginComp>().WarforgedRepairCommand()==null,"Undead exclude ordinary healing and repair");
        foreach(var (kind,family) in new[]{("HillDwarf","Dwarf"),("MountainDwarf","Dwarf"),("Orc","Orc"),("Loxodon","Loxodon"),("TorduneLoxo","Loxodon"),("Tabaxi","Tabaxi"),("Shifter","Shifter")}){
            var a=Make(kind).GetComp<OriginComp>();
            check(a.HasHeritage(family),kind+" heritage");
            if(family=="Loxodon"){
                check(a.LoxodonTrunk && (a.Lineage(family)=="Tordune")==kind.StartsWith("Tordune"),kind+" trunk and scent range");
                if(!reload)a.UseJoePower(ScentId);
                check(a.scentEnd>PowerTick,kind+" Keen Smell");
            }
            if(kind=="Tabaxi"){
                if(!reload)a.UseJoePower(AgilityId);
                check(a.agilityEnd>PowerTick,"Feline Agility");
            }
            if(kind=="Shifter"){
                if(!reload)a.UseJoePower(ShiftId);
                check(a.shiftEnd>PowerTick && a.TempHP>0,"Shifting");
            }
        }
        if(reload){
            check(map.mapPawns.FreeColonistsSpawned.Any(p=>Creatures.Of(p).Warforged && p.health.hediffSet.HasHediff(HediffDef.Named("BionicArm")) && !p.health.hediffSet.HasHediff(HediffDef.Named("BadBack"))),"Returned Warforged reloads with bionic");
            return;
        }
        Hediff Injury(Pawn p){
            var h=HediffMaker.MakeHediff(HediffDef.Named("Bruise"),p,p.RaceProps.body.corePart);
            h.Severity=6;
            p.health.AddHediff(h);
            return h;
        }
        var w=Injury(war);
        check(HealWounds(war,10) && w.Severity<=0,"Heal Warforged injury");
        w=Injury(dead);
        check(!HealWounds(dead,10) && w.Severity>0 && StrikeTarget("negativeFlood",dead),"Undead require negative energy");
        CastStrike("negativeFlood",dead,5);
        check(w.Severity<=0 && dead.GetComp<OriginComp>().TempHP==48,"Negative energy repairs undead and grants temporary HP");
        CheckJoeRepair(check,Make("Warforged"));
        CheckJoeReturn(check,war,dead);
        build=new Progression{XP=355000};
        for(int i=1;i<=2;i++)if(!build.Take(PathClass.Cleric,build.NeedsTraining(PathClass.Cleric)?build.AvailableTrainings(PathClass.Cleric).First():"","",""))throw new Exception("Cleric");
        Caster.stances.SetStance(new Stance_Mobile());
        Invalidate();
        Make("Warforged",true);
        check(!ReviewArea("turnDead").Any() && !ReviewUse("turnDead"),"Turning excludes allied undead and enemy Warforged");
        var enemy=Make("Undead",true);
        check(enemy.HostileTo(Caster) && !enemy.Downed && InSight(Caster,enemy,8),"Hostile undead in sight and in range");
        check(ReviewArea("turnDead").SequenceEqual(new[]{enemy}),"Turn targets hostile undead");
        for(int i=0;i<32 && !enemy.GetComp<OriginComp>().Controlled(Condition.Stunned);i++){
            devotionLock=0;
            RestoreCharge("channel");
            check(ReviewUse("turnDead"),"Turn Undead cast");
        }
        check(enemy.GetComp<OriginComp>().Controlled(Condition.Stunned),"Failed Wisdom save stuns hostile undead");
    }
}
