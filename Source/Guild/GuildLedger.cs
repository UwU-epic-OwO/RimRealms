using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;
using Verse.Grammar;

namespace RimDND;

internal enum GuildJob { Fallen=0, Greymaw=1, Ash=2, Bounty=3, Lich=4, Warg=5, Sabotage=6, Rescue=7, Archive=8, Signal=9,
    Survey=10, Roadblock=11, Watch=12, Salvage=13, RescuePorters=14, Stores=15, Fold=16,
    Dispatch=17, Siege=18, Crossing=19, Seal=20,
    Warrens=21, WarrensRace=22, Mine=23, MineCollapse=24, Stronghold=25, WarCouncil=26,
    Apiary=27, BridgeToll=28, Gunposts=29, HungryVault=30, GreenTide=31 }
internal enum GuildStage { Waiting, Offered, Travel, Assault, Return, Claim, Paid, Failed }

public sealed partial class GuildLedger : GameComponent
{
    internal static GuildLedger CurrentLedger=>Current.Game.GetComponent<GuildLedger>();
    internal GuildStage stage;
    // Only a newly posted board switches payouts. An old offer can still be accepted and claimed.
    bool industryRewards,firstPromotionPaid;
    int badgeRoll=-1;
    internal bool badgeReward;
    internal bool OffersBadge(GuildJob key){
        if(stage!=GuildStage.Offered)return key==job && badgeReward;
        if(badgeRoll<0 || !AdventureRules.Now.badges || AdventureRules.Now.quest<=0)return false;
        int chance=Group(key)>=0 || key==GuildJob.Bounty?10:30;
        return badgeRoll<chance*AdventureRules.Now.quest || (!firstPromotionPaid && !Veteran && reputation+(Group(key)>=0?5:10)>=10);
    }
    // Older boards promised goods alone for the three- and seven-day jobs.
    bool allRepeatSilver;
    internal const string Part="RR_ArcaneComponent";
    internal int MaterialCount(GuildJob key)=>!industryRewards?0:key switch{
        _ when Group(key)==0=>1,_ when Group(key)==1=>2,GuildJob.Warg or GuildJob.Greymaw=>2,
        GuildJob.Archive or GuildJob.Sabotage=>3,_=>0
    };
    internal string PrizeLabel(GuildJob key,string id)=>ThingDef.Named(id).LabelCap.ToString()+
        (id==Part?" ×"+MaterialCount(key):"");
    internal string PrizeNote(GuildJob key)=>Group(key)==2?PrizeLabel(key,Commission):
        MaterialCount(key)>0 && (key==GuildJob.Warg || Group(key)>=0)
        ?PrizeLabel(key,Part):"RR_Prizes".Translate().ToString();
    internal int reputation,deadline,level;
    internal GuildJob job;
    // Stable bits survive sold items and destroyed sites. Append new job IDs only.
    int closed,cursor,earned;
    internal int swiftUntil;
    internal bool Hunt=>job is GuildJob.Greymaw or GuildJob.Bounty or GuildJob.Warg;
    internal bool Underground=>FrontierRun.Is(job) || NewJob(job) || job is GuildJob.Lich or GuildJob.Sabotage or GuildJob.Rescue or GuildJob.Archive or GuildJob.Signal;
    internal Thing storeA,storeB;
    internal int storesBroken;
    internal TaggedString StoreProgress=>"RR_StoreBroken".Translate((storesBroken&1)+((storesBroken>>1)&1));
    internal bool Veteran=>reputation>=10;
    internal int Silver=>frontier?.silver??PayFor(job,level);
    internal int PayFor(GuildJob key,int rank)=>BasePay(key)*(Math.Clamp(rank,3,20)+1)/4;
    internal static int ContractXP(GuildJob key,int rank){
        int day=Experience.WorkCap(Math.Clamp(rank,3,19));
        return Group(key)>=0?day/2:key is GuildJob.Lich or GuildJob.Signal?day*3/2:day;
    }
    internal int XP=>frontier?.xp??ContractXP(job,level);
    int BasePay(GuildJob key)=>key switch{
        _ when FrontierRun.Is(key)=>FrontierRun.Veteran(key)?560:240,
        GuildJob.Lich or GuildJob.Signal=>750,GuildJob.Ash or GuildJob.Sabotage or GuildJob.Archive=>500,
        _ when Group(key)>0 && !allRepeatSilver=>0,_ when Group(key)>=0=>150,_=>300};
    internal bool Bonus=>rescued && !Escort || (Hunt && swiftUntil>0 && stage is GuildStage.Return or GuildStage.Claim);
    internal int Renown=>Group(job)>=0?5:Bonus?15:10;
    internal bool Closed(GuildJob key)=>(closed & (1<<(int)key))!=0;
    internal PlanetTile tile=PlanetTile.Invalid;
    internal Site site;
    internal Quest quest;
    internal Pawn leader,captive;
    internal List<Pawn> party=new();
    internal bool rescued;
    internal string prize;
    internal IntVec3 mark=IntVec3.Invalid;
    internal int strike,next;
    internal static int Now=>Find.TickManager.TicksGame;
    internal string Title=>JobTitle(job);
    internal const int Duration=18*60000;
    // Cursor indexes this rotation. Keep the repeatable fallback last.
    internal static readonly GuildJob[] Jobs={GuildJob.Fallen,GuildJob.Greymaw,GuildJob.Ash,GuildJob.Lich,
        GuildJob.Warg,GuildJob.Sabotage,GuildJob.Rescue,GuildJob.Archive,GuildJob.Signal,GuildJob.Bounty};
    internal static int Required(GuildJob key)=>key switch{
        GuildJob.Lich or GuildJob.Signal=>20,GuildJob.Ash or GuildJob.Sabotage or GuildJob.Archive=>10,_ when Group(key)>0=>5*Group(key),_=>0};
    internal bool CanTake(GuildJob key)=>FrontierRun.Is(key)?FrontierRun.Offered(key):
        Find.Storyteller.difficulty.allowViolentQuests && (!fieldOrders || !Retired(key)) && !Closed(key) && reputation>=Required(key) && (!NewJob(key) || Expanded) && Wait(Group(key))==0;
    internal static int LevelFor(Map home,GuildJob key)=>LevelFor(RaidLevels.For(home).party,key);
    internal static int LevelFor(int partyLevel,GuildJob key)=>FrontierRun.Is(key)?FrontierRun.Rank(key):Math.Clamp(partyLevel,
        Required(key) switch{20=>10,10=>7,5=>5,_=>3},20);
    internal PlanetTile Destination(Map home,GuildJob key){
        // A posting has a stable nearby destination at the board being used.
        if(key==job && tile.Valid && !Find.WorldObjects.AnyWorldObjectAt(tile) &&
            Find.WorldGrid.TraversalDistanceBetween(home.Tile,tile)<=5)return tile;
        Rand.PushState(Gen.HashCombineInt(home.uniqueID,deadline+(int)key));
        try{
            return TileFinder.TryFindNewSiteTile(out var target,home.Tile,1,5,false,null,0,false,TileFinderMode.Near,false,false)
                ?target:PlanetTile.Invalid;
        }finally{Rand.PopState();}
    }
    internal bool SelectOffer(Map home,GuildJob key){
        if(stage!=GuildStage.Offered || !CanTake(key))return false;
        var target=portalMode || FrontierRun.Is(key)?home.Tile:Destination(home,key);
        if(!target.Valid)return false;
        tile=target;
        job=key;
        badgeReward=OffersBadge(key);
        alternate=NextRoute(key);
        level=LevelFor(home,key);
        return true;
    }
    internal bool BladeAvailable(GuildJob key)=>key is GuildJob.Fallen or GuildJob.Greymaw or GuildJob.Ash && (earned&4)==0;
    internal string Rules(GuildJob key)=>(key==GuildJob.GreenTide?"RR_DefenseRules":FrontierRun.Is(key)?"RR_FrontierRules":fieldOrders?"RR_FieldRules":key==GuildJob.Rescue?"RR_RescueRules":"RR_GuildRules").Translate();
    internal string ReturnText=>(Escort?"RR_RescueReturn":missionGate!=null?"RR_PortalReturn":"RR_GuildReturn").Translate();
    internal string Brief(GuildJob key,int rank)=>Quiet(key)?("RR_Quiet"+key+"Terms").Translate():
        Field(key)?("RR_Field"+key+"Terms").Translate(rank):key==GuildJob.Signal?
        "RR_SignalTerms".Translate(rank,SignalRadius,SignalSeconds):("RR_"+key+"Terms").Translate(rank);
    internal string Terms=>Brief(job,level)+(frontier!=null?"\n"+frontier.Summary:"")+
        (NewJob(job)?"\n"+RouteHint(job):"")+
        (BladeAvailable(job)?" "+"RR_BonusBlade".Translate().ToString():"")+
        "\n\n"+Rules(job)+
        (missionGate!=null?"\n"+"RR_HomeInstructions".Translate().ToString():"")+"\n\n"+Payment(Silver,Group(job)>=0?5:10)+
        (badgeReward?"\n"+"RR_BadgeExtra".Translate():"")+"\n"+"RR_GuildXP".Translate(XP*AdventureRules.Now.jobs/100)+(FrontierRun.Is(job) || job==GuildJob.Bounty && !industryRewards?"":"\n"+PrizeNote(job));
    internal IEnumerable<string> Choices=>Rewards(job,Bonus);
    internal IEnumerable<string> Rewards(GuildJob key,bool bonus){
            if(FrontierRun.Is(key)){yield return "Silver";yield break;}
            if(Group(key)==2){yield return Commission;yield break;}
            if(industryRewards && (key==GuildJob.Warg || Group(key)>=0)){yield return Part;yield break;}
            if(key==GuildJob.Bounty){yield return "Silver";yield break;}
            // Stable shortlists keep the offer, quest and claim consistent across reloads.
            var options=key switch{
                GuildJob.Fallen=>new[]{(earned&1)==0?"RR_Cinder":"RR_RuneWounding","RR_Holding","RR_Jug"},
                GuildJob.Greymaw=>new[]{(earned&1)==0?"RR_Cinder":"RR_RuneDragonSlayer","RR_RuneOathbow",industryRewards?Part:"RR_Pigments"},
                GuildJob.Ash=>new[]{(earned&2)==0?"RR_Ward":"RR_Seal","RR_RuneFlameTongue","RR_RunePlusTwo"},
                GuildJob.Warg=>new[]{"RR_RuneWarning","RR_RunePlusOne","RR_Cleansing"},
                GuildJob.Sabotage=>new[]{"RR_RuneAdamantine",industryRewards?Part:"RR_RuneResistance","RR_Mending"},
                GuildJob.Rescue=>new[]{"RR_RuneFrostBrand","RR_RuneResistanceCold","RR_Holding"},
                GuildJob.Archive=>new[]{industryRewards?Part:"RR_RuneGlamoured","RR_RuneFreedom","RR_Oil"},
                GuildJob.Signal=>new[]{"RR_RuneDeathWard","RR_RuneSelfRepair","RR_Rod"},
                _=>new[]{"RR_RunePlusThree","RR_RuneDisruption","RR_Jug"}
            };
            foreach(var id in options)yield return id;
            if(bonus && BladeAvailable(key))yield return "RR_DawnOath";
    }
    public GuildLedger(Game game){}
    public override void ExposeData(){
        Scribe_Deep.Look(ref frontier,"rrFrontier");
        Scribe_Values.Look(ref fieldOrders,"rrFieldOrders");
        Scribe_Collections.Look(ref targets,"rrFieldTargets",LookMode.Reference);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)targets??=new();
        ExposeDiplomacy();
        ExposeDepths();
        ExposeRepeats();
        ExposeSignal();
        ExposeArchive();
        Scribe_Values.Look(ref stage,"guildStage");
        Scribe_Values.Look(ref badgeRoll,"rrBadgeRoll",-1);
        Scribe_Values.Look(ref badgeReward,"rrBadgeReward");
        Scribe_Values.Look(ref firstPromotionPaid,"rrFirstPromotionPaid");
        Scribe_Values.Look(ref industryRewards,"industryRewards");
        Scribe_Values.Look(ref allRepeatSilver,"rrAllRepeatSilver");
        Scribe_Values.Look(ref job,"contractType");
        Scribe_Values.Look(ref closed,"closed");
        Scribe_Values.Look(ref earned,"earned");
        Scribe_Values.Look(ref cursor,"cursor");
        Scribe_Values.Look(ref swiftUntil,"swiftUntil");
        Scribe_Values.Look(ref reputation,"guildReputation");
        Scribe_Values.Look(ref deadline,"due");
        Scribe_Values.Look(ref level,"level");
        Scribe_Values.Look(ref tile,"tile",PlanetTile.Invalid);
        Scribe_References.Look(ref site,"site");
        Scribe_References.Look(ref quest,"contract");
        // A dead lich remains the same pawn inside its corpse during the countdown.
        Scribe_References.Look(ref leader,"leader",true);
        Scribe_References.Look(ref captive,"captive");
        Scribe_References.Look(ref storeA,"depotWest");
        Scribe_References.Look(ref storeB,"depotEast");
        Scribe_Values.Look(ref storesBroken,"depotsDestroyed");
        Scribe_Collections.Look(ref party,"party",LookMode.Reference);
        Scribe_Values.Look(ref rescued,"rescued");
        Scribe_Values.Look(ref prize,"prize");
        Scribe_Values.Look(ref mark,"mark",IntVec3.Invalid);
        Scribe_Values.Look(ref strike,"strike");
        Scribe_Values.Look(ref next,"next");
        if(Scribe.mode==LoadSaveMode.PostLoadInit)party??=new();
    }
    internal FrontierRun frontier;
    internal bool Available=>(Find.Storyteller.difficulty.allowViolentQuests || FrontierRun.Is(job) &&
        (frontier?.peaceful??FrontierRun.Offered(job))) && GuildCompany.Existing?.HostileTo(Faction.OfPlayer)!=true;
    void Advance()=>cursor=FrontierRun.Is(job)?cursor:Group(job)>=0?0:(Array.IndexOf(Jobs,job)+1)%(Jobs.Length-1);
    GuildJob Draw(){
        for(int i=0;i<Jobs.Length-1;i++){
            var key=Jobs[(cursor+i)%(Jobs.Length-1)];
            if(CanTake(key))return key;
        }
        return GuildJob.Bounty;
    }
    internal void Open(Map home){
        if(GuildCompany.Register().HostileTo(Faction.OfPlayer))return;
        Refresh();
        if((stage is GuildStage.Paid or GuildStage.Failed) && Now>=deadline)stage=GuildStage.Waiting;
        if(stage!=GuildStage.Waiting || Now<deadline || !Find.Storyteller.difficulty.allowViolentQuests && !FrontierRun.Offered(GuildJob.Warrens) ||
            !home.IsPlayerHome || home.Tile.LayerDef.isSpace)return;
        fieldOrders=true;
        job=Find.Storyteller.difficulty.allowViolentQuests?Draw():GuildJob.Warrens;
        Rand.PushState(Gen.HashCombineInt(home.uniqueID,Now/60000));
        try{
            if(portalMode || FrontierRun.Is(job))tile=home.Tile;
            else if(!TileFinder.TryFindNewSiteTile(out tile,home.Tile,1,5,false,null,0,false,TileFinderMode.Near,false,false)){
                deadline=Now+60000;
                return;
            }
        }finally{Rand.PopState();}
        level=LevelFor(home,job);
        rescued=false;
        strike=next=swiftUntil=0;
        prize=null;
        industryRewards=true;
        badgeRoll=Rand.Range(0,10000);
        allRepeatSilver=true;
        PostRepeats(unusedCycle);
        unusedCycle=false;
        alternate=false;
        stage=GuildStage.Offered;
        badgeReward=OffersBadge(job);
        deadline=Now+7*60000;
    }
    internal void Decline(){
        if(stage!=GuildStage.Offered)return;
        Advance();
        unusedCycle=Expanded;
        stage=GuildStage.Waiting;
        deadline=Now+60000;
    }
    internal bool Accept(Thing board=null){
        Refresh();
        if(stage!=GuildStage.Offered || !Available || !CanTake(job))return false;
        if(job==GuildJob.GreenTide){
            if(!GuildAccess.Usable(board) || !board.Map.IsPlayerHome || board.Map.Tile.LayerDef.isSpace)return false;
        }else if(portalMode || FrontierRun.Is(job)){
            missionGate=Deliver(board,true);
            if(missionGate==null)return false;
        }
        badgeReward=OffersBadge(job);
        if(FrontierRun.Is(job))frontier=FrontierRun.Commit(this,board.Map);
        if(job==GuildJob.GreenTide && !frontier.PrepareRaid(board.Map)){
            frontier=null;
            Messages.Message("RR_NoEntry".Translate(),MessageTypeDefOf.RejectInput);
            return false;
        }
        var slate=new Slate();
        slate.Set("points",500f);
        slate.Set("siteTile",tile);
        quest=QuestUtility.GenerateQuestAndMakeAvailable(DefDatabase<QuestScriptDef>.GetNamed("RR_GuildContract"),slate);
        if(quest==null){
            frontier=null;
            missionGate?.Retire();
            missionGate=null;
            return false;
        }
        RecordStart();
        stage=GuildStage.Travel;
        deadline=Now+Duration;
        QuestUtility.SendLetterQuestAvailable(quest);
        return true;
    }
    public override void GameComponentTick(){
        if(Now%600==0){DiplomacyTick();DelveTick();}
        if(stage==GuildStage.Travel && job==GuildJob.GreenTide && frontier?.Due==true ||
            stage==GuildStage.Assault || (stage is GuildStage.Travel or GuildStage.Offered or GuildStage.Return) && Now%120==0)
            Refresh();
    }
    internal void Refresh(){
        if(stage==GuildStage.Offered){
            if(Now>=deadline || !Available || !portalMode && !FrontierRun.Is(job) && Find.WorldObjects.AnyWorldObjectAt(tile))Decline();
            return;
        }
        if(stage is GuildStage.Travel or GuildStage.Assault or GuildStage.Return){
            // Restore a missing quest timer from acceptance so combat cannot reset the deadline.
            if(quest!=null && quest.GetFirstPartOfType<QuestPart_Delay>()==null){
                deadline=Now+Duration-Math.Max(0,quest.TicksSinceAccepted);
                if(!rescued && captive?.Spawned==true && captive.Faction==null && !captive.IsPrisoner)
                    captive.mindState.WillJoinColonyIfRescued=true;
            }
            if(Now>=deadline || quest?.Historical==true){Close(false);return;}
            if(Escort && stage!=GuildStage.Travel &&
                (captive==null || captive.Dead || captive.Destroyed ||
                rescued && (captive.Faction!=Faction.OfPlayer || captive.IsPrisoner))){
                Close(false);
                return;
            }
            if(!rescued && captive?.Faction==Faction.OfPlayer && !captive.IsPrisoner && !captive.Dead){
                rescued=true;
                if(!Escort)Messages.Message("RR_Freed".Translate(),captive,MessageTypeDefOf.PositiveEvent);
            }
        }
        if(job==GuildJob.GreenTide && stage is GuildStage.Travel or GuildStage.Assault){
            if(frontier==null || !frontier.Defend(this)){Close(false);return;}
            if(stage!=GuildStage.Return)return;
        }
        if(stage==GuildStage.Travel){
            if(site?.Spawned!=true && missionGate?.Spawned!=true || !Available)Close(false);
            return;
        }
        if(stage==GuildStage.Assault){
            var map=missionGate!=null?missionGate.PocketMap:Underground?Depths:site?.Map;
            // An unresolved reference on reload is never evidence of destruction.
            if(map==null){Close(false);return;}
            bool lost=CombatOrder?TargetLost(map):job switch{
                _ when FrontierRun.Is(job)=>frontier==null || frontier.Lost(map),
                GuildJob.Sabotage=>(storesBroken&1)==0 && storeA?.Map!=map || (storesBroken&2)==0 && storeB?.Map!=map,
                GuildJob.Rescue=>captive.MapHeld!=map && !rescued,
                GuildJob.Signal=>SignalLost(map),
                GuildJob.Archive=>ArchiveLost(map),
                _ when NewJob(job)=>Relief(job)?ReliefLost(map):ErrandLost(map),
                _=>leader==null && (!Lich || rebirth==0) || leader is {Dead:false} && leader.MapHeld!=map
            };
            if(lost){Close(false);return;}
            var visitors=map.mapPawns.FreeColonistsSpawned;
            foreach(var pawn in visitors)
                if(pawn!=captive && pawn is not SummonedPawn && !party.Contains(pawn))party.Add(pawn);
            // Map generation precedes the caravan entering at the edge.
            if(party.Count==0)return;
            if((frontier!=null || fieldOrders) && !visitors.Any(p=>party.Contains(p))){
                if(!party.Any(p=>p!=null && !p.Dead && !p.Destroyed))Close(false);
                return;
            }
            if(!visitors.Any(p=>party.Contains(p) && !p.Downed)){
                Close(false);
                return;
            }
            frontier?.Rally(this,map);
            bool won=CombatOrder?TargetsDefeated():job switch{
                _ when FrontierRun.Is(job)=>frontier.Update(this,map),
                GuildJob.Sabotage=>storesBroken==3,
                GuildJob.Rescue=>rescued,
                GuildJob.Signal=>SignalWon(map),
                GuildJob.Archive=>ArchiveWon(map),
                _ when NewJob(job)=>Relief(job)?ReliefWon(map):ErrandWon(map),
                GuildJob.Lich=>LichDefeated(map),
                _=>leader.Dead || leader.Downed
            };
            if(stage!=GuildStage.Assault)return;
            if(won){
                // A scout who left before victory cannot settle from the safety of home.
                if(Now>swiftUntil)swiftUntil=0;
                party.RemoveAll(p=>p?.MapHeld!=map || p.Dead);
                leader=null;
                vessel=null;
                if(job==GuildJob.Signal)ClearSignal();
                if(job==GuildJob.Archive)ClearArchive();
                stage=GuildStage.Return;
                if(NewJob(job)){ClearRelief();ClearErrand();}
                mark=IntVec3.Invalid;

                if(missionGate?.exit?.Spawned==true)
                    Find.LetterStack.ReceiveLetter(Title,ReturnText,LetterDefOf.PositiveEvent,missionGate.exit);
                else Messages.Message(ReturnText,MessageTypeDefOf.PositiveEvent);
            }else if(frontier==null && leader!=null)GuildEncounter.Strike(this,map);
        }
        if(stage!=GuildStage.Return)return;
        if(site?.Spawned!=true)site=null;
        bool Alive(Pawn p)=>p!=null && !p.Dead && !p.Destroyed && p.Faction==Faction.OfPlayer;
        if(!party.Any(Alive) || Now>=deadline){Close(false);return;}
        if(Escort && captive.MapHeld?.IsPlayerHome!=true)return;
        if(!party.Any(p=>Alive(p) && p.MapHeld?.IsPlayerHome==true))return;
        stage=GuildStage.Claim;
        captive=null;
        if(quest!=null && !quest.Historical)quest.End(QuestEndOutcome.Success);
        deadline=0;
        // The success transition happens once. XP does not depend on a later choice of item.
        int trained=0;
        foreach(var p in party.Where(Alive).Distinct())
            if(p.IsFreeColonist && p.GetComp<OriginComp>() is {Active:true,ClassSuspended:false,Capped:false} hero){
                hero.Award(Now,XP,true,true);
                trained++;
            }
        var target=missionGate?.Spawned==true ? (Thing)missionGate : Board();
        string note=(missionGate!=null?"RR_GateClaim":"RR_GuildClaim").Translate();
        if(NewJob(job) || job==GuildJob.Bounty && industryRewards)note+="\n"+PrizeNote(job);
        if(trained>0)note+="\n\n"+"RR_GuildXPPaid".Translate(trained,XP*AdventureRules.Now.jobs/100);
        Find.LetterStack.ReceiveLetter(Title,note,LetterDefOf.PositiveEvent,target);
    }
    internal Thing Board()=>Find.Maps.Where(m=>m.IsPlayerHome).OrderByDescending(m=>m==missionGate?.Map)
        .SelectMany(m=>m.listerThings.ThingsOfDef(ThingDef.Named("RR_NoticeBoard"))).FirstOrDefault(GuildAccess.Usable);
    internal void ClaimAtBoard(){
        if(stage!=GuildStage.Claim)return;
        var board=Board();
        if(board==null){Messages.Message("RR_RebuildBoard".Translate(),MessageTypeDefOf.RejectInput,false);return;}
        Find.WindowStack.Add(new GuildBoard(board));
    }
    internal bool Pay(Thing board,string reward){
        if(stage!=GuildStage.Claim || !Choices.Contains(reward) || !GuildAccess.Usable(board))return false;
        if(!PlacePayment(board,reward)){
            Messages.Message("RR_PaymentBlocked".Translate(),board,MessageTypeDefOf.RejectInput,false);
            return false;
        }
        earned|=reward switch{"RR_Cinder"=>1,"RR_Ward"=>2,"RR_DawnOath"=>4,_=>0};
        prize=reward;
        bool promoted=!Veteran && reputation+Renown>=10;
        if(promoted && badgeReward)firstPromotionPaid=true;
        reputation+=Renown;
        GuildCompany.Register().TryAffectGoodwillWith(Faction.OfPlayer,Renown);
        if(promoted)Messages.Message("RR_Promoted".Translate(),MessageTypeDefOf.PositiveEvent);
        Close(true);
        return true;
    }
    // Avoid merging into the colony's existing stacks. A partial merge before
    // a placement failure would make the same components collectible again.
    bool PlacePayment(Thing board,string reward){
        var drops=new List<Thing>();
        if(badgeReward)drops.Add(GuildBadge.Create());
        if(reward!="Silver"){
            var item=GuildGoods.Create(reward);
            if(reward==Part)item.stackCount=MaterialCount(job);
            item.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Excellent,ArtGenerationContext.Outsider);
            drops.Add(item);
        }
        for(int balance=Silver;balance>0;){
            var stack=ThingMaker.MakeThing(ThingDefOf.Silver);
            stack.stackCount=Math.Min(balance,stack.def.stackLimit);
            balance-=stack.stackCount;
            drops.Add(stack);
        }
        var map=board.Map;
        var cells=GenRadial.RadialCellsAround(board.Position,8,false).Where(c=>c.InBounds(map) &&
            !c.Fogged(map) && c.Standable(map) && c.GetThingList(map).Count==0 &&
            map.reachability.CanReach(board.Position,c,Verse.AI.PathEndMode.OnCell,
                TraverseParms.For(TraverseMode.PassDoors,Danger.Deadly))).Take(drops.Count).ToArray();
        if(cells.Length<drops.Count)return false;
        for(int i=0;i<drops.Count;i++){
            if(GenPlace.TryPlaceThing(drops[i],cells[i],map,ThingPlaceMode.Direct))continue;
            foreach(var t in drops)if(t.Spawned)t.Destroy();
            return false;
        }
        return true;
    }
    internal void Close(bool won){
        if(frontier==null)RecordOutcome(won);
        frontier=null;
        Advance();
        stage=won?GuildStage.Paid:GuildStage.Failed;
        if(site?.Spawned==true && !site.HasMap)Find.WorldObjects.Remove(site);
        site=null;
        if(missionGate?.PocketMapExists==false)missionGate.Retire();
        missionGate=null;
        if(quest!=null && !quest.Historical)quest.End(won?QuestEndOutcome.Success:QuestEndOutcome.Fail);
        quest=null;
        vessel=null;
        storeA=storeB=null;
        storesBroken=0;
        targets.Clear();
        ClearSignal();
        ClearArchive();
        ClearErrand();
        ClearRelief();
        leader=captive=null;
        party.Clear();
        mark=IntVec3.Invalid;
        deadline=Now+60000;
    }
}

public sealed class QuestNode_Guild : QuestNode
{
    protected override bool TestRunInt(Slate slate)=>GuildLedger.CurrentLedger?.stage==GuildStage.Offered &&
        slate.Get<PlanetTile>("siteTile",PlanetTile.Invalid)==GuildLedger.CurrentLedger.tile;
    protected override void RunInt(){
        var g=GuildLedger.CurrentLedger;
        QuestGen.AddQuestNameRules(new List<Rule>{new Rule_String("rrTitle",g.Title)});
        QuestGen.AddQuestDescriptionRules(new List<Rule>{new Rule_String("rrTerms",g.Terms)});
        if(g.missionGate==null && g.job!=GuildJob.GreenTide){
            g.site=SiteMaker.MakeSite(DefDatabase<SitePartDef>.GetNamed(g.Underground?"RR_GuildDelve":"RR_GuildSite"),
                g.tile,g.Underground?null:BestiaryGuards.Outlaws??Faction.OfAncientsHostile);
            g.site.customLabel=g.Title;
            Find.WorldObjects.Add(g.site);
        }
        QuestGen.quest.AddPart(new GuildTarget());
        QuestGen.quest.AddPart(new QuestPart_Delay{
            inSignalEnable=QuestGen.quest.InitiateSignal,delayTicks=GuildLedger.Duration,isBad=true,
            expiryInfoPart="RR_ReturnDue".Translate(),expiryInfoPartTip="RR_DueDate".Translate()
        });
        // A single vanilla reward row previews the guaranteed pay. Keep only the
        // remembered display data, never a second deliverable stack.
        if(g.Silver>0){
            var preview=ThingMaker.MakeThing(ThingDefOf.Silver);
            preview.stackCount=g.Silver;
            var silver=new Reward_Items{items=new(){preview}};
            silver.Notify_Used();
            silver.items.Clear();
            QuestGen.quest.AddPart(new QuestPart_Choice{choices=new(){new QuestPart_Choice.Choice{rewards=new(){silver}}}});
        }
        QuestGen.quest.AddPart(new QuestPart_InvolvedFactions{factions=new(){GuildCompany.Register()}});
    }
}

public sealed class GuildTarget : QuestPart
{
    public override string DescriptionPart {
        get {
            var g=GuildLedger.CurrentLedger;
            if(g.quest!=quest)return null;
            if(g.CombatOrder)return g.stage==GuildStage.Assault?g.TargetProgress:g.stage==GuildStage.Return?g.ReturnText:null;
            if(g.frontier!=null)return g.stage==GuildStage.Assault?g.frontier.Progress:g.stage==GuildStage.Return?g.ReturnText:null;
            if(!GuildLedger.NewJob(g.job))return null;
            return g.stage==GuildStage.Assault?g.RepeatProgress:g.stage==GuildStage.Return?g.ReturnText:null;
        }
    }
    public override IEnumerable<GlobalTargetInfo> QuestLookTargets {
        get{
            var g=GuildLedger.CurrentLedger;
            if(g.quest!=quest)yield break;
            if(g.stage==GuildStage.Assault && g.CombatOrder){
                foreach(var t in g.targets)if(t?.Spawned==true)yield return t;
                if(g.storeA?.Spawned==true)yield return g.storeA;
                if(g.storeB?.Spawned==true)yield return g.storeB;
            }
            if(g.missionGate?.Spawned==true)yield return g.missionGate;
            else if(g.site?.Spawned==true)yield return g.site;
        }
    }
    public override IEnumerable<GlobalTargetInfo> QuestSelectTargets=>QuestLookTargets;
}
