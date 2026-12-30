using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.QuestGen;
using Verse;
using Verse.AI;
using Verse.Grammar;

namespace RimDND;

internal static class GuildBadge
{
    internal static ThingDef Def=>ThingDef.Named("RR_GuildBadge");
    internal static IEnumerable<Thing> Available(Pawn pawn,ThingDef def){
        if(pawn.inventory!=null)
            foreach(var item in pawn.inventory.innerContainer)
                if(item.def==def)yield return item;
        if(!pawn.Spawned)yield break;
        foreach(var item in pawn.Map.listerThings.ThingsOfDef(def))
            if(!item.IsForbidden(pawn) && !item.Position.Fogged(pawn.Map) &&
                pawn.CanReserveAndReach(item,PathEndMode.Touch,Danger.Some))yield return item;
    }
    internal static bool Check(OriginComp comp,out Thing badge){
        badge=null;
        if(comp.HasClassLevels || !AdventureRules.Now.badges)return true;
        badge=Available((Pawn)comp.parent,Def).FirstOrDefault();
        if(badge!=null)return true;
        Messages.Message("RR_MissingBadge".Translate(),comp.parent,MessageTypeDefOf.RejectInput,false);
        return false;
    }
    internal static void Spend(Thing item){
        if(item!=null)item.SplitOff(1).Destroy();
    }
    internal static Thing Create(int count=1){
        var item=ThingMaker.MakeThing(Def);
        item.stackCount=count;
        return item;
    }
    internal static bool Roll(int percent,int rate)=>AdventureRules.Now.badges && rate>0 &&
        Rand.Chance(Math.Min(1,percent*rate/10000f));
}

public sealed partial class SetupControls
{
    int pendingBadges;
    Quest relief;
    void BadgeData(){
        Scribe_Values.Look(ref pendingBadges,"rrPendingBadges");
        Scribe_References.Look(ref relief,"rrBadgeQuest");
    }
    void StartBadges(){
        pendingBadges=local.balance.badges?local.balance.start:0;
        DeliverBadges();
    }
    void DeliverBadges(){
        if(pendingBadges<=0)return;
        var map=Find.Maps.FirstOrDefault(m=>m.IsPlayerHome)??Find.CurrentMap;
        if(map==null)return;
        var where=map.mapPawns.FreeColonistsSpawned.FirstOrDefault()?.Position??MapGenerator.PlayerStartSpot;
        if(!where.InBounds(map))where=map.Center;
        var item=GuildBadge.Create(pendingBadges);
        if(GenPlace.TryPlaceThing(item,where,map,ThingPlaceMode.Near))pendingBadges=0;
        else pendingBadges=item.Destroyed?0:item.stackCount;
    }

    internal bool NeedsRelief(){
        if(!local.balance.badges || !local.balance.recovery || pendingBadges>0)return false;
        var people=PawnsFinder.AllMapsAndWorld_Alive.Concat(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)
            .Where(p=>p.Faction==Faction.OfPlayer).Distinct().ToList();
        if(people.Any(p=>p.GetComp<OriginComp>() is {} c && (c.HasClassLevels || c.ClassSuspended) ||
            p.inventory?.innerContainer.Any(t=>t.def==GuildBadge.Def)==true || p.carryTracker?.CarriedThing?.def==GuildBadge.Def))return false;
        var eligible=people.Where(p=>p.Spawned && p.GetComp<OriginComp>()?.CanAdvance==true).ToList();
        return eligible.Any(p=>p.Map.IsPlayerHome) && !eligible.Any(p=>GuildBadge.Available(p,GuildBadge.Def).Any());
    }
    public override void GameComponentTick(){
        if(GenTicks.TicksGame%2500!=0)return;
        DeliverBadges();
        CheckRelief();
    }
    internal void CheckRelief(){
        if(!NeedsRelief()){
            if(relief is {Historical:false})relief.End(QuestEndOutcome.Unknown);
            relief=null;
            return;
        }
        if(relief is {Historical:false})return;
        var slate=new Slate();
        slate.Set("points",100f);
        relief=QuestUtility.GenerateQuestAndMakeAvailable(DefDatabase<QuestScriptDef>.GetNamed("RR_BadgeRelief"),slate);
        if(relief!=null)QuestUtility.SendLetterQuestAvailable(relief);
    }
    internal Gizmo Delivery(Pawn pawn){
        if(relief is not {Historical:false} || pawn.Map?.IsPlayerHome!=true)return null;
        return new Command_Action{
            defaultLabel="RR_ReliefAction".Translate(),defaultDesc="RR_ReliefTerms".Translate(),
            icon=GuildBadge.Def.uiIcon,groupable=false,action=()=>{
                foreach(var def in new[]{ThingDefOf.WoodLog,ThingDefOf.Steel}){
                    int count=def==ThingDefOf.Steel?25:50;
                    if(GuildBadge.Available(pawn,def).Sum(t=>t.stackCount)<count)continue;
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        "RR_SupplyConfirm".Translate(def.LabelCap,count),()=>Supply(pawn,def,count)));
                    return;
                }
                Messages.Message("RR_NeedGoods".Translate(),pawn,MessageTypeDefOf.RejectInput,false);
            }
        };
    }
    internal bool Supply(Pawn pawn,ThingDef def,int count){
        if(relief is not {Historical:false} || !NeedsRelief() || !pawn.Spawned || !pawn.Map.IsPlayerHome ||
            pawn.GetComp<OriginComp>()?.CanAdvance!=true)return false;
        var items=GuildBadge.Available(pawn,def).ToArray();
        if(items.Sum(t=>t.stackCount)<count || !GenPlace.TryPlaceThing(GuildBadge.Create(),pawn.Position,pawn.Map,ThingPlaceMode.Near))return false;
        foreach(var t in items){
            int n=Math.Min(count,t.stackCount);
            t.SplitOff(n).Destroy();
            count-=n;
            if(count==0)break;
        }
        relief.End(QuestEndOutcome.Success);
        relief=null;
        return true;
    }
}

public sealed class QuestNode_Badge : QuestNode
{
    protected override bool TestRunInt(Slate slate)=>Current.Game.GetComponent<SetupControls>().NeedsRelief();
    protected override void RunInt(){
        QuestGen.AddQuestNameRules(new List<Rule>{new Rule_String("rrTitle","RR_ReliefTitle".Translate())});
        QuestGen.AddQuestDescriptionRules(new List<Rule>{new Rule_String("rrTerms","RR_ReliefTerms".Translate())});
        QuestGen.quest.AddPart(new QuestPart_InvolvedFactions{factions=new(){Faction.OfPlayer}});
    }
}
