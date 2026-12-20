using System;
using System.Linq;
using RimWorld;
using Verse;
namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeDivinations(Action<bool,string> check){
        foreach(var p in DivinationPages){
            int i=DivineIndex(p.id);
            check(i>=0 && GroundSpell(p.id) && GroundRange(p.id)==DivinationRange(p.id) &&
                OptionalRitual(p.id)==DivinationRitual(p.id) && DivinationClasses(p.id).Split(' ').All(
                    name=>SpellLists.Required((PathClass)Enum.Parse(typeof(PathClass),name),"",i)>0),
                "Divination catalog "+p.name);
        }
        check(DivinationAim("augury",Caster.Position) && !DivinationAim("locateObject",IntVec3.Invalid),
            "Divinations require valid explored origins");
        check(OracleLife(Caster).Contains(Caster.LabelShort) && OracleHistory(Caster).Contains(Caster.LabelShort),"Scrying and lore recognize the subject");
        check(LifeStory(Caster).First()==OracleHistory(Caster) && LifeStory(Caster).Count()>1,"Testimony reports a real biography");
        check(Enumerable.Range(1,128).Any(site=>KnowsLead(42,site)) &&
            Enumerable.Range(1,128).Any(site=>!KnowsLead(42,site)),"Site leads are occasional and tied to each informant");
        check(SaveAbility("scrying")==Ability.WIS && !CanRetry("scrying"),"Scrying uses one Wisdom save");
        var address=sendingAddress;
        sendingAddress="RR_MissingContact";
        check(!CanCallFaction(Caster.Faction) && !CanSendRemote() && !BoonTarget("sending",Caster),
            "Sending refuses stale addresses and self diplomacy");
        sendingAddress=address;
        var queue=new IncidentQueue();
        var now=GenTicks.TicksGame;
        var map=Caster.Map;
        queue.Add(IncidentDefOf.TraderCaravanArrival,now+15000,new IncidentParms{target=map},0);
        queue.Add(IncidentDefOf.RaidEnemy,now+9000,new IncidentParms{target=map,points=720},0);
        queue.Add(IncidentDefOf.RaidEnemy,now+120000,new IncidentParms{target=map},0);
        var next=Prophecy.Scheduled(map,now,60000,queue);
        check(next.Count==2 && next.First().Threat && next.Last().Trade && next.First().detail.Contains("720") &&
            Prophecy.Omen(next).Contains("Weal and woe"),"Augury orders and distinguishes imminent raid and trade");
        check(Prophecy.Scheduled(map,now,7*60000,queue).Count==3 && queue.Count==3,"Weekly vision preserves incident queue");
        check(Prophecy.Window(0,11,4.6f,6)?.start==660000 && Prophecy.Window(660000,11,4.6f,6)?.start==0 &&
            Prophecy.Window(936000,11,4.6f,6)?.start==360000,"Cassandra initial, active and closed cycle bounds");
        foreach(var id in new[]{"augury","commune","divination","contactPlane"}){
            var reading=new ProphecyWindow(this,id,map,()=>{});
            check(reading!=null && Prophecy.Oracle(id),"Prophecy report · "+id);
        }
        var state=(spells,divineReady,toLearn,unprepared);
        try{
            spells=new SpellState();divineReady=null;toLearn=unprepared=null;
            int before=SlotsLeft(2);
            check(BeginGround("augury",0,Caster.Position) && ReleaseSpell() && SlotsLeft(2)==before &&
                Find.WindowStack.WindowOfType<ProphecyWindow>()!=null,"Ritual Augury opens a reading without spending a slot");
        }finally{
            Find.WindowStack.WindowOfType<ProphecyWindow>()?.Close();
            (spells,divineReady,toLearn,unprepared)=state;
        }
        var eyeCell=GenRadial.RadialCellsAround(Caster.Position,6,false).First(c=>c.InBounds(map) &&
            !c.Fogged(map) && c.Standable(map) && !c.GetThingList(map).Any());
        map.fogGrid.Refog(CellRect.SingleCell(eyeCell));
        try{
            check(eyeCell.Fogged(map) && DivinationAim("arcaneEye",eyeCell) && !DivinationAim("clairvoyance",eyeCell),
                "Arcane Eye alone can seek an unexplored origin");
            check(EyeReveal(map,eyeCell)>0 && !eyeCell.Fogged(map) && EyeReveal(map,eyeCell)==0,"Arcane Eye reveals each cell once");
        }finally{if(eyeCell.Fogged(map))map.fogGrid.Unfog(eyeCell);}
        var sample=ThingMaker.MakeThing(ThingDefOf.Steel);
        sample.stackCount=3;
        check(ObjectLore(sample).First()==OracleItem(sample),"Identify reads ordinary items without optional DLC components");
        check(OracleItem(sample).Contains("silver") && !OracleSubject("identify",sample),"Identify values stacks and refuses unspawned targets");
    }
}
