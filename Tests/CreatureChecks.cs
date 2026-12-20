using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal Pawn MixedColony(Action<bool,string> check,Action<string> report,bool reload){
        var map=Caster.Map;
        if(!reload){
            TrainRanger(7);
            IntVec3 Spot()=>Arrivals(Caster.Position,20,false).First(c=>!c.Roofed(map) && !c.GetThingList(map).Any());
            Pawn Spawn(string kind,Faction faction=null,string xenotype=null,float? age=null){
                var request=new PawnGenerationRequest(PawnKindDef.Named(kind),faction,tile:map.Tile,
                    forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                    fixedBiologicalAge:age,forcedXenotype:xenotype==null?null:DefDatabase<XenotypeDef>.GetNamed(xenotype));
                var p=PawnGenerator.GeneratePawn(request);
                GenSpawn.Spawn(p,Spot(),map);
                report("Spawned "+p.def.defName+" · "+p.def.modContentPack.Name);
                return p;
            }
            Spawn("Wolf_Timber");
            var partner=Spawn("Wolf_Timber",Faction.OfPlayer);
            check(BondAnimal(partner),"Ranger bonds an ordinary wolf");
            var wolf=SummonedPawn.BindSpirit(Caster,"beast",Spot());
            var lion=SummonedPawn.BindSpirit(Caster,"celestial",Spot());
            spiritsBound=new(){wolf,lion};
            var body=Spawn("Pirate",Faction.OfPirates);
            body.Kill(null);
            check(body.Corpse.GetComp<ReposeComp>().Bind(Caster),"Bind dead on the mixed map");
            Spawn("DND_GolemStone",Faction.OfPlayer);
            Spawn("DND_FaerieDragon",Faction.OfPlayer);
            Spawn("AA_DecayDrake",Faction.OfPlayer);
            Spawn(SkywyrmComp.Race,Faction.OfPlayer,null,6);
            Spawn("Colonist",Faction.OfPlayer,"RR_TestDragonborn",28);
            var joe=Spawn("Colonist",Faction.OfPlayer,"Joe_Dragonborn_Xeno",26);
            check(joe.GetComp<OriginComp>().AssumeInnateForm("Wolf_Timber",6000),"External Dragonborn assumes a wolf form");
        }
        Pawn[] pawns=map.mapPawns.AllPawnsSpawned.ToArray();
        Pawn FindRace(string name)=>pawns.First(p=>p.def.defName==name);
        var beast=FindRace("RimRealms_SpiritWolf");
        check(Companion!=null && CreatureDetails().Any() && Companion.GetComp<OriginComp>().CompanionOwner==this &&
            Creatures.Of(Companion).Is(CreatureType.Beast) && Creatures.Of(beast).Is(CreatureType.Beast) &&
            Creatures.Of(beast).Temporary && !Creatures.Of(beast).CanReward &&
            pawns.Any(p=>p.def.defName=="Wolf_Timber" && p.Faction==null && Creatures.Of(p).CanReward),"Wild, companion and summoned wolves have distinct contracts");
        var lionPawn=FindRace(SummonedPawn.Seraph);
        check(Spirit("celestial")==lionPawn && Creatures.Of(lionPawn).Is(CreatureType.Celestial) &&
            lionPawn is SummonedPawn {WingsSound:true},"Winged lion keeps its body and bond");
        var native=FindRace(SkywyrmComp.Race);
        check(native.GetComp<SkywyrmComp>() is {Wings:true,BreathOrgans:true} &&
            !native.GetComp<OriginComp>().IsBeast && !Creatures.Of(native).CanReward,"Native skywyrm retains its own anatomy and rules");
        var golem=FindRace("DND_GolemStone");
        var dead=FindRace("RimRealms_BoundDead");
        check(!Unliving(golem) && Unliving(dead) && !Creatures.Of(golem).CanHeal &&
            Creatures.Of(golem).Is(CreatureType.Construct) && !Creatures.Of(dead).CanReward,"Golem and bound undead have distinct spell targeting");
        foreach(string name in new[]{"DND_FaerieDragon","AA_DecayDrake"}){
            var p=FindRace(name);
            check(Creatures.Of(p).Is(CreatureType.Dragon) && !CanBond(p) && p is not SummonedPawn &&
                p.GetComp<SkywyrmComp>()==null && !p.GetComp<OriginComp>().IsBeast && p.def.race.body==p.RaceProps.body,"External dragon preserves anatomy · "+name);
        }
        foreach(string id in new[]{"RR_TestDragonborn","Joe_Dragonborn_Xeno"}){
            var person=pawns.First(p=>p.genes?.Xenotype?.defName==id);
            var c=person.GetComp<OriginComp>();
            bool joe=id=="Joe_Dragonborn_Xeno";
            if(joe){
                check(c.Creature.ancestry?.concept=="Dragonborn" && c.IsBeast && !c.IsPerson && c.FormBlocksCasting &&
                    c.FormRace==ThingDef.Named("Wolf_Timber") && person.RaceProps.Humanlike,"Wolf form changes targeting and casting while preserving identity");
                if(reload)c.EndForm();
            }
            check(person.abilities.AllAbilitiesForReading.Count(a=>a.def.defName=="FireSpew")==1,"One native breath ability · "+id);
            if(!joe || reload)check(c.IsPerson && !c.IsBeast && c.Protection().Factor(DamageFamily.Fire)==(joe?1f:.5f),
                "Single fire defense owner · "+id);
        }
        check(pawns.All(p=>p.AllComps.OfType<OriginComp>().Count()==1),"One profile component per pawn");
        return lionPawn;
    }
}
