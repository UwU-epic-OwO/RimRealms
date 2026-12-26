using System;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class SummonedPawn
{
    internal bool CanBindPlanar(Pawn owner)=>summoner==owner && !primal && !Sustained && !Dead && !Downed &&
        (IsFey || IsEarth || SpiritId is "celestial" or "fiend") &&
        expires>GenTicks.TicksGame && expires-GenTicks.TicksGame<=60000;
    internal void ExtendCall(int ticks)=>expires=GenTicks.TicksGame+ticks;
    internal int CallLifetime=>expires-GenTicks.TicksGame;
}

public sealed partial class OriginComp
{
    internal static (string id,string name,int rank,int icon,string school,string detail)[] CallPages=>new (string,string,int,int,string,string)[]{
        ("findSteed","Find Steed",2,670,"Conjuration","A spirit horse answers your call. It hauls up to 210 kg and fights beside you when drafted. It can carry a rider in caravans or with Giddy-Up. You may have one such steed."),
        ("phantomSteed","Phantom Steed",3,671,"Illusion","A phantom horse gallops at 13 cells per second before modifiers. It carries up to 125 kg, but is less durable than a spirit steed. It can carry a rider in caravans or with Giddy-Up. You may conjure one phantom."),
        ("giantInsect","Giant Insect",4,672,"Conjuration","Call an armored megaspider with a powerful cutting claw. Draft it to fight or let it haul. Only one giant insect can serve you."),
        ("animateObjects","Animate Objects",5,673,"Transmutation","Select a loose stack of at least 5 steel. Five units become a guardian that intercepts attacks and hauls cargo. It shares your construct limit."),
        ("planarAlly","Planar Ally",6,674,"Conjuration","Offer 500 silver to call a winged celestial lion. Choose three days of healing light or one day with a champion who intercepts blows aimed at adjacent allies. Both use your celestial limit."),
        ("summonDragon","Summon Dragon",5,709,"Conjuration","A sapphire skywyrm answers your call. It hauls with its jaws and soars on two sound wings. Fire breath requires a working jaw and breath sac. While drafted, it breathes fire in a 9-cell cone toward the nearest visible foe every 6 seconds. Each enemy caught in the flames takes 24 fire damage. You can command one dragon at a time."),
        ("simulacrum","Simulacrum",7,708,"Illusion","You shape ice into an apprentice with your current skill levels. It can cook, build, craft, research and tend wounds. While drafted, it lashes a foe within 14 cells every 6 seconds for 12 psychic damage. On a failed DC 15 Wisdom save, the foe is stunned for 2 seconds. It copies your prepared single-target attack spells through rank 3 that need no concentration or materials, along with enabled Sneak Attack and Radiant Strike. It has six spell points for its lifetime. Each cast costs its rank. Cantrips are free."),
        ("planarBinding","Planar Binding",5,675,"Abjuration","Extend your own summoned elemental, fey, celestial or fiend to five colony days of service. Choose its cell when it has one day or less remaining. Sustained summons cannot be bound.")
    };
    internal static string CallClasses(string id)=>id switch{
        "summonDragon"=>"Sorcerer Wizard","simulacrum"=>"Wizard",
        "findSteed"=>"Paladin","phantomSteed"=>"Wizard","giantInsect"=>"Druid",
        "animateObjects"=>"Bard Sorcerer Wizard","planarAlly"=>"Cleric",
        "planarBinding"=>"Bard Cleric Druid Wizard",_=>""
    };
    internal static bool CallSpell(string id)=>CallClasses(id).Length>0;
    static string CallDuration(string id)=>id switch{
        "findSteed"=>"Until dismissed or lost","planarAlly"=>"1 or 3 colony days","planarBinding"=>"5 colony days",_=>"24 colony hours"
    };
    static string CallKind(string id)=>id switch{
        "summonDragon"=>"dragon","simulacrum"=>"simulacrum",
        "findSteed"=>"steed","phantomSteed"=>"phantom","giantInsect"=>"insect","planarAlly"=>"celestial","animateObjects"=>"construct",_=>null
    };
    Thing AnimationSteel(IntVec3 cell)=>cell.GetThingList(Caster.Map).FirstOrDefault(t=>t.def==ThingDefOf.Steel && t.stackCount>=5 &&
        !t.IsForbidden(Faction.OfPlayer) && !t.IsBurning() && !Caster.Map.reservationManager.IsReserved(t));
    bool CallAim(string id,IntVec3 cell){
        if(!CallSpell(id) || !Caster.Spawned || Caster.Faction!=Faction.OfPlayer)return false;
        var map=Caster.Map;
        if(!cell.InBounds(map) || !Caster.Position.InHorDistOf(cell,12) || cell.Fogged(map) ||
            !GenSight.LineOfSight(Caster.Position,cell,map,true))return false;
        if(id=="planarBinding")return cell.GetFirstPawn(map) is SummonedPawn s && s.CanBindPlanar(Caster);
        return Spirit(CallKind(id))==null && cell.Standable(map) && cell.GetFirstPawn(map)==null &&
            !cell.ContainsStaticFire(map) && (id!="animateObjects" || AnimationSteel(cell)!=null);
    }
    void CastCall(string id,IntVec3 cell,int rank){
        if(!CallAim(id,cell))return;
        if(id=="planarBinding"){
            ((SummonedPawn)cell.GetFirstPawn(Caster.Map)).ExtendCall(300000);
            CombatFeedback.Play(BattleCue.Grace,cell.ToVector3Shifted(),Caster.Map);
            return;
        }
        var steel=id=="animateObjects"?AnimationSteel(cell):null;
        var servant=SummonedPawn.BindSpirit(Caster,CallKind(id),cell);
        (spiritsBound??=new()).Add(servant);
        if(steel!=null)steel.SplitOff(5).Destroy();
        if(id=="planarAlly"){
            servant.champion=allyGuard;
            if(!allyGuard)servant.ExtendCall(180000);
        }
        if(id=="findSteed")servant.ExtendCall(int.MaxValue-PowerTick);
    }
}
