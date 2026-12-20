using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void MenagerieChecks(Action<bool,string> check){
        if(!ModsConfig.IsActive("mooloh.dndmenagerie"))return;
        void Group(CreatureType type,params string[] ids){
            foreach(var id in ids){
                var race=PawnKindDef.Named("DND_"+id).race;
                var profile=Creatures.Mapping(race);
                check(profile!=null && profile.types==type && !Creatures.BeastForm(race) &&
                    race.tools.Count>0 && race.race.body!=null && race.race.Animal,
                    "Menagerie body and targeting · "+id);
            }
        }
        Group(CreatureType.Construct,"AnimatedDiningChair","AnimatedStool","AnimatedToolCabinet",
            "GolemStone","GolemSteel","GolemFlesh");
        Group(CreatureType.Dragon,"FaerieDragon");
        Group(CreatureType.Aberration,"Beholder","Flumph","GibberingMouther","Spectator");
        Group(CreatureType.Monstrosity,"Annihilator","RustMonster","Basilisk","DisplacerBeast","Medusa","Owlbear");

        Pawn Spawn(string id){
            var kind=PawnKindDef.Named("DND_"+id);
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,Faction.OfPlayer,tile:Caster.Map.Tile,
                forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false));
            var spot=Arrivals(Caster.Position,20,false).First(c=>!c.Roofed(Caster.Map) && !c.GetThingList(Caster.Map).Any());
            GenSpawn.Spawn(p,spot,Caster.Map);
            var v=Creatures.Of(p);
            check(!v.Temporary && !v.CanReward && !CanBond(p) && !Unliving(p) &&
                v.CombatPower==kind.combatPower && p.GetComp<SkywyrmComp>()==null &&
                p.verbTracker.AllVerbs.Any(a=>a.tool!=null),"Provider melee and ownership · "+id);
            return p;
        }
        void Touch(string id,string capacity){
            var p=Spawn(id);
            check(p.def.tools.Count(t=>t.capacities.Any(c=>c.defName==capacity))==1 &&
                Creatures.Of(p).CanHeal,"Single native touch attack · "+id);
        }
        Touch("RustMonster","DND_RustTouchTool");
        Touch("Annihilator","DND_DisintegrationTouchTool");
        var steel=Spawn("GolemSteel");
        check(!Patient(steel) && !Creatures.Of(steel).CanHeal &&
            steel.RaceProps.body.defName=="DND_GolemWithSwordBody","Steel golem keeps sword and rejects wound healing");
        var eye=Spawn("Beholder");
        var rays=eye.verbTracker.AllVerbs.Select(a=>a.verbProps.defaultProjectile?.defName)
            .Where(name=>name?.StartsWith("DND_Beholder",StringComparison.Ordinal)==true).ToArray();
        check(rays.Length==8 && rays.Distinct().Count()==8,"Eight distinct native beholder rays");
    }
}
