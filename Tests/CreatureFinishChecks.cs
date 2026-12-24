using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CreatureFinishChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        IntVec3 Spot()=>Arrivals(Caster.Position,20,false).First(c=>!c.Roofed(map) && !c.GetThingList(map).Any());
        Pawn Spawn(PawnKindDef kind,Faction faction,float age){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:age));
            GenSpawn.Spawn(p,Spot(),map);
            return p;
        }
        var hero=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,27);
        var adventurer=hero.GetComp<OriginComp>();
        adventurer.build=new Progression();
        check(adventurer.build.Take(PathClass.Fighter,"Athletics","Defense"),"Test fighter");
        adventurer.Invalidate();
        int XP()=>adventurer.Build.XP;
        void Strike(Pawn victim,float amount){
            victim.TakeDamage(new DamageInfo(DamageDefOf.Blunt,amount,5f,instigator:hero,
                hitPart:victim.RaceProps.body.corePart,intendedTarget:victim));
        }
        var pirate=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,28);
        pirate.apparel.DestroyAll();
        var c=pirate.GetComp<OriginComp>();
        var arm=pirate.RaceProps.body.AllParts.First(b=>b.def==BodyPartDefOf.Arm && !pirate.health.hediffSet.PartIsMissing(b));
        var implant=pirate.health.AddHediff(HediffDef.Named("BionicArm"),arm);
        var initial=pirate.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToArray();
        var power=c.Creature.CombatPower;
        var before=XP();
        for(int i=0;i<2;i++){
            check(c.AssumeInnateForm("Bear_Grizzly",1200) && c.IsBeast && !c.IsPerson &&
                c.Creature.CombatPower==power,"Borrowed beast keeps original defeat value");
            check(!adventurer.ControlTarget("dominatePerson",pirate) &&
                adventurer.ControlTarget("dominateBeast",pirate)==adventurer.ControlTarget("dominateMonster",pirate),
                "Only Beast and Monster domination match a borrowed bear");
            var vitality=c.CurrentVitality;
            Strike(pirate,5);
            check(c.HasForm && c.CurrentVitality<vitality && pirate.health.hediffSet.hediffs.OfType<Hediff_Injury>().SequenceEqual(initial),
                "Real attack hits only form reserve");
            c.EndForm();
            check(!adventurer.ControlTarget("dominateBeast",pirate) &&
                adventurer.ControlTarget("dominatePerson",pirate)==adventurer.ControlTarget("dominateMonster",pirate),
                "Reversion restores Person targeting");
            check(c.IsPerson && pirate.health.hediffSet.hediffs.Contains(implant) && XP()==before && !c.paidDefeat,
                "Reversion preserves bionic and awards nothing");
        }
        check(c.AssumeInnateForm("Hare",1200),"Fragile enemy form");
        Strike(pirate,9999);
        check(!c.HasForm && pirate.Dead && c.paidDefeat && XP()-before==Experience.Defeat(power),
            "Fatal overflow reverts, kills and awards original CR once");
        var spirit=SummonedPawn.BindSpirit(hero,"beast",Spot());
        check(!CreditTarget(spirit) && !Creatures.Of(spirit).CanReward,"Temporary bodies never qualify for combat or defeat credit");
        spirit.Dissolve();
        var repeat=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,25);
        var repeated=repeat.GetComp<OriginComp>();
        repeated.Contact(hero);
        repeat.Kill(null);
        int after=XP();
        check(repeated.paidDefeat && ResurrectionUtility.TryResurrect(repeat,new ResurrectionParams{gettingScarsChance=0f}) &&
            !repeat.Dead && !CreditTarget(repeat),"A revived foe retains its paid defeat");
        adventurer.creditTick=-1000;
        repeated.Contact(hero);
        check(adventurer.creditTick==-1000 && adventurer.recentCombat==PowerTick,
            "Previously defeated enemies can trigger combat abilities without farming XP");
        repeat.Kill(null);
        check(XP()==after,"Resurrection and repeated death grant no repeat payout");

        void Monster(string id){
            var beast=Spawn(PawnKindDef.Named(id),Faction.OfPirates,5f);
            var victim=beast.GetComp<OriginComp>();
            var view=victim.Creature;
            var pool=Experience.Defeat(view.CombatPower);
            check(view.ExternalDragon==!SkywyrmComp.IsNative(beast) && beast.HostileTo(hero) &&
                CreditTarget(beast) && view.CanReward,"Hostile dragon eligible · "+id);
            int start=XP();
            Strike(beast,9999);
            log($"{id} · {view.CombatPower} power · {XP()-start} / {pool} XP");
            check(beast.Dead && victim.paidDefeat && XP()-start==pool,"Fatal attack pays exactly once · "+id);
            victim.PayDefeat(map);
            check(XP()-start==pool && !CreditTarget(beast),"Repeated notification grants nothing · "+id);
        }
        Monster(SkywyrmComp.Race);
        if(ModsConfig.IsActive("sarg.alphaanimals"))Monster("AA_Behemoth");
        if(ModsConfig.IsActive("mooloh.dndmenagerie"))Monster("DND_FaerieDragon");
    }
}
