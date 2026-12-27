using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class GuildLedger
{
    internal Site delve;
    internal Thing vessel;
    internal int rebirth,exploreAt;
    internal int delveExpiry;
    internal bool Lich=>job==GuildJob.Lich;
    GuildStair entrance;
    internal Map Depths {
        get {
            var surface=site?.Map;
            if(surface==null)return null;
            if(entrance?.Map!=surface)
                entrance=surface.listerThings.ThingsOfDef(ThingDef.Named("RR_Stair")).OfType<GuildStair>().FirstOrDefault();
            return entrance?.PocketMap;
        }
    }
    void ExposeDepths(){
        ExposeGates();
        ExposeFinds();
        Scribe_References.Look(ref delve,"delve");
        Scribe_References.Look(ref vessel,"phylactery");
        Scribe_Values.Look(ref rebirth,"rebirth");
        Scribe_Values.Look(ref exploreAt,"exploreAt");
        Scribe_Values.Look(ref delveExpiry,"delveExpiry");
    }
    void DelveTick(){
        CheckGates();
        if(delve==null)return;
        if(!delve.Spawned){delve=null;return;}
        if(delve.HasMap || Now<delveExpiry)return;
        Find.WorldObjects.Remove(delve);
        delve=null;
    }
    internal bool Locate(Map home,Thing board=null){
        DelveTick();
        if(HasLead || Now<exploreAt || !home.IsPlayerHome || home.Tile.LayerDef.isSpace ||
            !Find.Storyteller.difficulty.allowViolentQuests || GuildCompany.Register().HostileTo(Faction.OfPlayer))return false;
        if(portalMode){
            exploreGate=Deliver(board,false);
            if(exploreGate==null)return false;
            find=null;
            exploreAt=Now+7*60000;
            delveExpiry=Now+18*60000;
            return true;
        }
        if(!TileFinder.TryFindNewSiteTile(out var where,home.Tile,1,5,false,null,0,false,TileFinderMode.Near,
            false,false,validator:t=>stage!=GuildStage.Offered || t!=tile))return false;
        delve=SiteMaker.MakeSite(DefDatabase<SitePartDef>.GetNamed("RR_GuildDelve"),where,null);
        Find.WorldObjects.Add(delve);
        find=null;
        exploreAt=Now+7*60000;
        delveExpiry=Now+18*60000;
        return true;
    }

    // The soul vessel can be broken first. Killing the lich first starts a two-hour
    // window. The original pawn keeps its identity and spent resources on resurrection.
    bool LichDefeated(Map map){
        if(vessel==null || vessel.Destroyed){
            rebirth=0;
            if(leader is {Dead:false,Destroyed:false})leader.Kill(null);
            return leader==null || leader.Dead || leader.Destroyed;
        }
        if(leader!=null && !leader.Dead){rebirth=0;return false;}
        if(rebirth==0){
            rebirth=Now+5000;
            Find.LetterStack.ReceiveLetter(Title,"RR_SoulClock".Translate(),LetterDefOf.ThreatSmall,leader?.Corpse??vessel);
        }else if(Now>=rebirth){
            // A destroyed body cannot be resurrected. The vessel supplies a new one.
            if(leader?.Corpse==null && vessel.Map==map){
                // Re-form outside the sealed vault, even when the center is standable.
                var cell=GenRadial.RadialCellsAround(vessel.Position,8f,false).FirstOrDefault(c=>
                    c.InBounds(map) && !c.AdjacentTo8WayOrInside(vessel.Position) && c.Standable(map) &&
                    c.GetFirstPawn(map)==null && c.GetEdifice(map)==null && !c.GetThingList(map).Any(t=>t is Building_Trap));
                if(cell==default){rebirth=Now+600;return false;}
                leader=GuildCompany.Spawn(map,cell,
                    Faction.OfAncientsHostile,PathClass.Wizard,level,false,"Necromancer");
                if(leader!=null)leader.Name=new NameSingle("RR_LichName".Translate());
            }else if(leader?.Corpse?.MapHeld==map)
                ResurrectionUtility.TryResurrect(leader,new ResurrectionParams{restoreMissingParts=true,gettingScarsChance=0f});
            if(leader?.Spawned==true && !leader.Dead){
                GuildUndead.Prepare(leader);
                if(leader.GetLord()==null)LordMaker.MakeNewLord(leader.Faction,new LordJob_DefendPoint(leader.Position,6f,14f),map,new[]{leader});
                Messages.Message("RR_Risen".Translate(),leader,MessageTypeDefOf.ThreatBig);
                rebirth=0;
            }else rebirth=Now+600;
        }
        return false;
    }
}
