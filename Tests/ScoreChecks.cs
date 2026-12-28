using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    Page_ConfigureStartingPawns roster;
    ScoreWindow scores;
    GameInitData priorInit;
    int[] beforeScores, firstOffer;
    void ProbeScores(bool reload,Action<bool,string> check,Action<string> shot,Action<string> report){
        if(frames<12)return;
        var opt=RimDndMod.Settings;
        if(frames==12){
            Find.TickManager.Pause();
            opt.setupAccess=ScoreAccess.Unlimited;opt.joinAccess=ScoreAccess.Once;
            opt.mode=WorldMode.Living;opt.heroicRolls=true;opt.pointBuy=true;opt.buyBudget=27;
            var pawns=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Where(x=>x.Awake() && !x.Downed).OrderBy(p=>p.thingIDNumber).ToList();
            subject=pawns.First();
            var c=subject.GetComp<OriginComp>();
            if(reload){
                check(!c.MayEditScores(false) && c.Read().Base.SequenceEqual(new[]{15,15,15,8,8,8}),"Confirmed point buy persists through reload");
                var other=pawns[1].GetComp<OriginComp>();
                var stored=other.Offer(false);
                check(stored!=null && other.RequestRoll(false).SequenceEqual(stored),"Unconfirmed single offer survives reload");
                report("Score reload complete");UnityEngine.Application.Quit();return;
            }
            opt.joinAccess=ScoreAccess.Locked;
            check(c.RequestRoll(false)==null,"Locked recruitment prevents rolls");
            opt.joinAccess=ScoreAccess.Once;
            opt.mode=WorldMode.Neutral;
            check(!c.MayEditScores(false),"Neutral mode suspends editing");
            opt.mode=WorldMode.ClassesOnly;
            check(c.MayEditScores(false),"Unclassed colonist can allocate before choosing a class");
            opt.mode=WorldMode.Living;
            beforeScores=(int[])c.Read().Base.Clone();
            priorInit=Current.Game.InitData;
            Current.Game.InitData=new GameInitData{
                playerFaction=Faction.OfPlayer,startingPawnCount=pawns.Count,
                startingAndOptionalPawns=pawns,startingPawnKind=PawnKindDefOf.Colonist,
                startingTile=Find.CurrentMap.Tile
            };
            foreach(var p in pawns)Find.GameInitData.startingPossessions[p]=new();
            roster=new Page_ConfigureStartingPawns();
            Find.WindowStack.Add(roster);
            roster.SelectPawn(subject);
        }
        if(reload)return;
        var owner=subject.GetComp<OriginComp>();
        var stack=Find.WindowStack;
        if(frames==22){
            var candidate=CreationStrip.Candidate(roster);
            for(int i=0;i<6;i++){
                string hint=ScoreWindow.AbilityHelp(i);
                check(hint.Length>20 && !hint.Contains("RR_ScoreHelp_") &&
                    hint.Any(c=>c>='一' && c<='龥')==GenCommandLine.CommandLineArgPassed("rrchinese"),
                    "Ability hint "+i+" "+hint);
            }
            check(candidate==subject,"Vanilla page has controls for the selected candidate");
            shot("StartingScores");
            opt.setupAccess=ScoreAccess.Locked;
            owner.OpenScores(true);
            var inspect=stack.WindowOfType<ScoreWindow>();
            inspect.Select(ScoreSource.Buy);
            check(inspect.Values.SequenceEqual(beforeScores) && owner.RequestRoll(true)==null,"Locked starting scores remain visible");
            inspect.Close();
            opt.setupAccess=ScoreAccess.Unlimited;
        }
        if(frames==26){
            var other=Find.GameInitData.startingAndOptionalPawns[1];
            roster.SelectPawn(other);
            check(CreationStrip.Candidate(roster)==other,"Follow vanilla selection changes");
            roster.SelectPawn(subject);
            stack.Add(new RulesWindow());
        }
        if(frames==34)shot("CreationRules");
        if(frames==38){
            stack.WindowOfType<RulesWindow>().Close();
            owner.OpenScores(true);
            scores=stack.WindowOfType<ScoreWindow>();
            scores.Select(ScoreSource.Roll);
            var roll=scores.Values;
            check(roll.All(v=>v>=3 && v<=18) && !roll.SequenceEqual(owner.RequestRoll(true)),"Unlimited setup rerolls");
            scores.Close();
            check(beforeScores.SequenceEqual(owner.Read().Base),"Cancel keeps current scores");
            owner.OpenScores(true);scores=stack.WindowOfType<ScoreWindow>();
            scores.Select(ScoreSource.Roll);scores.Swap(0);scores.Swap(1);
        }
        if(frames==46)shot("RollScores");
        if(frames==49){
            check(scores.Apply() && owner.Read().Base.SequenceEqual(scores.Values),"Rearranged setup roll applied to pawn");
            scores.Close();
            roster.Close();
            Current.Game.InitData=priorInit;
        }
        if(frames==54){
            check(!roster.IsOpen,"Setup strip closes with page");
            check(owner.MayEditScores(false),"Separate recruitment allowance");
            firstOffer=owner.RequestRoll(false);
            check(firstOffer!=null && owner.RequestRoll(false).SequenceEqual(firstOffer),"Single recruitment roll cannot be fished");
            var current=owner.Read().Base;
            check(!owner.CommitScores(false,current,new[]{15,15,15,15,15,15},ScoreSource.Buy) &&
                !owner.CommitScores(false,current,new[]{18,18,18,18,18,18},ScoreSource.Roll),"Over-budget and forged rolls rejected");
            owner.OpenScores();
            scores=stack.WindowOfType<ScoreWindow>();
            scores.Select(ScoreSource.Buy);
            for(int i=0;i<3;i++)for(int n=0;n<7;n++)scores.Adjust(i,1);
            scores.Adjust(4,1);
            check(scores.Values.SequenceEqual(new[]{15,15,15,8,8,8}),"Point budget stops at 27");
        }
        if(frames==61)shot("BuyScores");
        if(frames==64){
            string stories=owner.Read().ChildId+owner.Read().AdultId;
            check(scores.Apply() && !owner.MayEditScores(false) && !scores.Apply(),"One join confirmation");
            scores.Close();
            check(owner.Read().ChildId+owner.Read().AdultId==stories,"Stories remain unchanged");
            opt.joinAccess=ScoreAccess.Unlimited;
            check(owner.MayEditScores(false),"Unlimited policy overrides spent allowance");
            opt.joinAccess=ScoreAccess.Once;
            var next=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Where(x=>x.Awake()&&!x.Downed).OrderBy(p=>p.thingIDNumber).Skip(1).First();
            var other=next.GetComp<OriginComp>();
            check(other.RequestRoll(false)!=null,"Separate offers for different pawns");
            Find.Selector.ClearSelection();Find.Selector.Select(next);
            InspectPaneUtility.OpenTab(typeof(AttributeTab));
        }
        if(frames==71)shot("JoinScores");
        if(frames==75){
            foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error).Take(4))report("Error "+msg.text.Substring(0,Math.Min(msg.text.Length,400)));
            GameDataSaveLoader.SaveGame("ScoreCheck");
            report("Score checks complete");
            UnityEngine.Application.Quit();
        }
    }
}
