using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed class GuildAccess : ThingComp
{
    internal static bool Usable(Thing board)=>board?.Spawned==true && board.Map.IsPlayerHome &&
        board.Faction==Faction.OfPlayer && board.def.defName=="RR_NoticeBoard" && !board.IsBrokenDown();
    public override IEnumerable<Gizmo> CompGetGizmosExtra(){
        if(!Usable(parent))yield break;
        yield return Current.Game.GetComponent<SupplyOrder>().Command(parent);
        yield return new Command_Action{defaultLabel="RR_Guild".Translate(),defaultDesc="RR_GuildHelp".Translate(),
            icon=parent.def.uiIcon,groupable=false,action=()=>{
                if(!Usable(parent))return;
                GuildLedger.CurrentLedger.Open(parent.Map);
                Find.WindowStack.Add(new GuildBoard(parent));
            }};
    }
}

public enum GuildStyle { Vanilla, Simple, Guild }
internal sealed partial class GuildBoard : Window
{
    readonly Thing board;
    readonly Faction guild;
    readonly string[] pages={"RR_WorkTab","RR_DelveTab","RR_RelationsTab","RR_Catalogue"};
    static readonly string[] items=new[]{"RR_Cinder","RR_DawnOath","RR_EmberRune","RR_Ward","RR_Seal","RR_Holding"}.Concat(GuildGoods.Tools).Concat(GuildGoods.Runes).Append(GuildLedger.Part).ToArray();
    internal int page;
    int filter;
    GuildJob selected;
    Vector2 leftScroll,rightScroll;
    float height;
    int distance;
    FrontierRun.Briefing? threat;
    bool ink,showSelection=true;
    void Route(GuildLedger g){
        distance=-1;
        threat=null;
        if(g.stage!=GuildStage.Offered)return;
        if(g.portalMode || FrontierRun.Is(selected)){distance=0;return;}
        var t=g.Destination(board.Map,selected);
        if(t.Valid)distance=Find.WorldGrid.TraversalDistanceBetween(board.Map.Tile,t);
    }
    readonly int partyLevel;
    internal GuildStyle style;
    bool Native=>style==GuildStyle.Vanilla;
    bool Hall=>style==GuildStyle.Guild;
    Color Paper=>ink?new(.16f,.085f,.037f):Hall?new(1f,.94f,.81f):Color.white;
    Color Gold=>ink?new(.4f,.135f,.048f):Hall?new(1f,.78f,.4f):Native?Color.white:new(.54f,.88f,.95f);
    Color Muted=>ink?new(.29f,.177f,.085f):Hall?new(.85f,.76f,.62f):new(.73f,.79f,.83f);
    Color Base=>Hall?new(.108f,.076f,.057f):new(.075f,.09f,.11f);
    Color Panel=>Hall?new(.154f,.111f,.081f):Native?new(.16f,.16f,.16f):new(.115f,.145f,.17f);
    Color Row=>ink?new(.39f,.19f,.035f,.14f):Hall?new(.226f,.162f,.115f):Native?new(.21f,.21f,.21f):new(.15f,.19f,.22f);
    Color Active=>Hall?(page==1?new(.085f,.24f,.25f):page==2?new(.37f,.11f,.078f):new(.39f,.23f,.105f)):Native?new(.33f,.33f,.29f):new(.13f,.31f,.37f);
    Color Line=>Hall?new(.44f,.307f,.163f):new(.28f,.32f,.34f);
    static string T(string key)=>key.Translate().ToString();
    public override Vector2 InitialSize=>new(Mathf.Min(1090,UI.screenWidth-20),Mathf.Min(738,UI.screenHeight-18));
    internal GuildBoard(Thing board){
        this.board=board;
        guild=GuildCompany.Register();
        style=RimDndMod.Settings.guildStyle;
        var g=GuildLedger.CurrentLedger;
        selected=g.job;
        partyLevel=RaidLevels.For(board.Map).party;
        Route(g);
        forcePause=true;
        doCloseX=true;
        closeOnClickedOutside=true;
        absorbInputAroundWindow=true;
    }
    static void Fill(Rect r,Color color)=>Widgets.DrawBoxSolid(r,color);
    static void Label(Rect r,string s,Color c,bool large=false,TextAnchor anchor=TextAnchor.MiddleLeft){
        var a=Text.Anchor;
        var f=Text.Font;
        var old=GUI.color;
        Text.Font=large?GameFont.Medium:GameFont.Small;
        Text.Anchor=anchor;
        GUI.color=c;
        Widgets.Label(r,s);
        GUI.color=old;
        Text.Anchor=a;
        Text.Font=f;
    }
    bool Control(Rect r,string label,bool active=false,bool primary=false){
        if(Native && !active)return Widgets.ButtonText(r,label);
        bool light=ink;
        ink=false;
        Fill(r,primary?(Hall?new Color(.49f,.225f,.09f):Active):active?Active:Row);
        if(Hall){
            Fill(new(r.x,r.y,r.width,1),Line);
            foreach(float x in new[]{r.x+6,r.xMax-9}){
                Fill(new(x,r.center.y-1,3,3),active || primary?Gold:Line);
            }
        }
        if(primary || active)Fill(new Rect(r.x,r.yMax-2,r.width,2),Gold);
        Widgets.DrawHighlightIfMouseover(r);
        Label(r,label,active?Gold:Paper,false,TextAnchor.MiddleCenter);
        ink=light;
        return Widgets.ButtonInvisible(r);
    }
    void ThemeMenu(){
        var choices=new List<FloatMenuOption>();
        foreach(var key in new[]{GuildStyle.Vanilla,GuildStyle.Simple,GuildStyle.Guild})
            choices.Add(new FloatMenuOption(T("RR_Style"+key),()=>{
                style=RimDndMod.Settings.guildStyle=key;
                RimDndMod.Instance.WriteSettings();
            }));
        Find.WindowStack.Add(new FloatMenu(choices));
    }
    internal void Runes(){filter=4;rightScroll=Vector2.zero;}
    internal void Tools(){filter=3;rightScroll=Vector2.zero;}
    internal void Switch(int i){
        page=i;
        showSelection=true;
        leftScroll=rightScroll=Vector2.zero;
        height=0;
    }
    public override void DoWindowContents(Rect rect){
        if(!GuildAccess.Usable(board)){Close();return;}
        var g=GuildLedger.CurrentLedger;
        if(!Native)Fill(rect,Base);
        var area=rect.ContractedBy(14);
        GUI.BeginGroup(area);
        float w=area.width;
        Label(new(4,0,226,40),T("RR_Guild"),Gold,true);
        Label(new(224,0,w-625,40),"RR_Standing".Translate(g.reputation,g.Veteran?"II":"I",
            ("RR_"+guild.PlayerRelationKind).Translate(),guild.PlayerGoodwill),Muted);
        var travel=new Rect(w-390,3,156,33);
        if(page==0 && FrontierRun.Is(selected) && g.stage is GuildStage.Offered or GuildStage.Travel or GuildStage.Assault or GuildStage.Return)
            Label(travel,T(selected==GuildJob.GreenTide?"RR_Defense":"RR_TravelPortal"),Gold,false,TextAnchor.MiddleCenter);
        else if(Control(travel,T(g.portalMode?"RR_TravelPortal":"RR_TravelCaravan")+"   ▾")){
            void Mode(bool portal){
                g.portalMode=portal;
                if(g.stage==GuildStage.Offered && !portal){
                    var dest=g.Destination(board.Map,selected);
                    if(dest.Valid)g.tile=dest;
                }
                if(g.stage==GuildStage.Waiting){g.Open(board.Map);selected=g.job;}
                Route(g);
            }
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>{
                new(T("RR_TravelCaravan"),()=>Mode(false)),new(T("RR_TravelPortal"),()=>Mode(true))}));
        }
        TooltipHandler.TipRegion(travel,T("RR_ModeHint"));
        var theme=new Rect(w-227,3,177,33);
        if(Control(theme,T("RR_StyleTitle")+"   ·   "+(Hall?T("RR_Hall"):T("RR_Style"+style))+"   ▾"))ThemeMenu();
        TooltipHandler.TipRegion(theme,T("RR_StyleTitle"));
        float step=(w+4)/pages.Length;
        for(int i=0;i<pages.Length;i++)
            if(Control(new(i*step,53,step-4,38),T(pages[i]),page==i))Switch(i);
        float left=Mathf.Clamp(w*.32f,245,342);
        var rail=new Rect(0,103,left,area.height-103);
        var detail=new Rect(left+12,103,w-left-12,rail.height);
        Fill(rail,Panel);
        Fill(detail,Panel);
        Rail(rail.ContractedBy(10),g);
        if(Hall){
            Fill(detail,Line);
            var pageRect=detail.ContractedBy(2);
            float scale=Mathf.Max(pageRect.width,pageRect.height);
            float u=pageRect.width/scale,v=pageRect.height/scale;
            GUI.DrawTextureWithTexCoords(pageRect,ContentFinder<Texture2D>.Get("RimDND/Guild/Paper"),new Rect(1-u,0,u,v));
            ink=true;
        }
        Body(detail.ContractedBy(19),g);
        ink=false;
        GUI.EndGroup();
    }
    int Level(GuildJob key)=>GuildLedger.LevelFor(partyLevel,key);
    bool Card(Rect r,string name,string sub,bool current){
        Fill(r,current?Active:Row);
        if(current)Fill(new(r.x,r.y,3,r.height),Gold);
        Widgets.DrawHighlightIfMouseover(r);
        Label(new(r.x+14,r.y+5,r.width-20,25),name,current?Gold:Paper);
        Label(new(r.x+14,r.y+30,r.width-20,22),sub,Muted);
        return Widgets.ButtonInvisible(r);
    }
    void Rail(Rect r,GuildLedger g){
        if(Hall){
            var art=ContentFinder<Texture2D>.Get("RimDND/Guild/Rooms");
            int strip=page==3?2:page;
            float h=r.width*.324f;
            GUI.DrawTextureWithTexCoords(new Rect(r.x,r.y,r.width,h),art,new Rect(0,(2-strip)/3f+.005f,1,.324f));
            r.yMin+=h+10;
        }
        bool offers=g.stage==GuildStage.Offered;
        bool busy=g.stage is GuildStage.Travel or GuildStage.Assault or GuildStage.Return or GuildStage.Claim;
        string title=page==0?(busy?"RR_GuildActive":"RR_JobList"):pages[page];
        Label(new(r.x+5,r.y,r.width-10,25),T(title),Gold);
        r.yMin+=34;
        if(page==0 && offers && !guild.HostileTo(Faction.OfPlayer)){
            Label(new(r.x+5,r.yMax-29,r.width-8,28),"RR_OfferDue".Translate((g.deadline-GuildLedger.Now).ToStringTicksToPeriod()),Muted);
            r.yMax-=36;
        }
        if(page==1 && !guild.HostileTo(Faction.OfPlayer)){DrawFindRail(r);return;}
        var list=GuildLedger.Jobs.Where(k=>!g.Closed(k) && (!g.Expanded || k!=GuildJob.Bounty))
            .OrderByDescending(k=>g.CanTake(k)).ToList();
        if(g.Expanded && offers){
            int at=list.TakeWhile(k=>g.CanTake(k)).Count();
            foreach(var row in GuildLedger.Groups)
                list.Insert(at++,row.Contains(selected)?selected:g.FirstChoice(GuildLedger.Group(row[0])));
        }
        if(!Find.Storyteller.difficulty.allowViolentQuests)list.Clear();
        if(offers)list.InsertRange(0,FrontierRun.Jobs.Where(FrontierRun.Offered));
        float size=page==0 && offers?list.Count*65:page==3?6*65:148;
        if(page==0 && offers && showSelection){
            int index=list.IndexOf(selected);
            leftScroll.y=Mathf.Max(0,(index+1)*65-r.height);
            showSelection=false;
        }
        float width=r.width-(size>r.height?18:0);
        Widgets.BeginScrollView(r,ref leftScroll,new Rect(0,0,width,size));
        int n=0;
        Rect Next()=>new(0,n++*65,width,59);
        if(page==3){
            foreach(string key in new[]{"RR_GuildAll","RR_GuildArms","RR_GuildGear","RR_GuildTools","RR_GuildEnchantments","RR_StudyList"}){
                int i=n;
                if(Card(Next(),T(key),(i==0?items.Length:i==3?GuildGoods.Tools.Length:i==4?GuildGoods.Runes.Length:i==5?Discoveries.Samples.Length:3)+"  ·  "+T("RR_Catalogue"),filter==i)){
                    filter=i;rightScroll=Vector2.zero;
                }
            }
        }else if(page==2){
            Card(Next(),guild.Name,("RR_"+guild.PlayerRelationKind).Translate()+"  ·  "+guild.PlayerGoodwill,true);
        }else if(page==1){
            Card(Next(),T("RR_GuildDelveTitle"),g.delve?.Spawned==true?g.delve.LabelCap.ToString():T("RR_DelveTab"),true);
        }else if(!guild.HostileTo(Faction.OfPlayer) || g.stage==GuildStage.Claim){
            if(offers){
                foreach(var k in list){
                    int group=GuildLedger.Group(k);
                    if(group>=0 && g.Expanded){
                        bool ready=g.CanTake(k);
                        var summary=ready?"RR_FieldReady".Translate(g.ByPreference(group).Count()).ToString():Unavailable(g,k);
                        int pay=g.PayFor(k,Level(k));
                        if(ready && pay>0)summary+="   ·   "+"RR_GuildPay".Translate(pay);
                        if(Card(Next(),T("RR_Group"+group),summary,selected==k))SelectJob(g,k);
                        continue;
                    }
                    var sub=g.CanTake(k)?"RR_GuildLevel".Translate(Level(k)).ToString()+"   ·   "+"RR_GuildPay".Translate(g.PayFor(k,Level(k))).ToString():
                        "RR_JobLocked".Translate(GuildLedger.Required(k)).ToString();
                    if(Card(Next(),g.JobTitle(k),sub,selected==k))SelectJob(g,k);
                }
            }else if(g.stage!=GuildStage.Waiting)Card(Next(),g.Title,g.Silver>0?"RR_GuildPay".Translate(g.Silver).ToString():g.PrizeNote(g.job),true);
        }
        Widgets.EndScrollView();
    }
    internal void ShowQuest(Quest quest){
        Close();
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests);
        ((MainTabWindow_Quests)MainButtonDefOf.Quests.TabWindow).Select(quest);
    }
    void Body(Rect r,GuildLedger g){
        bool offered=g.stage==GuildStage.Offered;
        bool claim=g.stage==GuildStage.Claim;
        bool active=g.stage is GuildStage.Travel or GuildStage.Assault or GuildStage.Return;
        bool blocked=page<2 && guild.HostileTo(Faction.OfPlayer) && !(page==0 && claim);
        if(!blocked && page==1){DrawFinds(r);return;}
        var key=offered?selected:g.job;
        int group=GuildLedger.Group(key);
        string title=page switch{1=>T("RR_GuildDelveTitle"),2=>guild.Name,3=>T("RR_Catalogue"),
            _=>blocked || g.stage==GuildStage.Waiting?T("RR_WorkTab"):g.JobTitle(key)};
        Label(new(r.x,r.y,r.width,35),title,Paper,true);
        r.yMin+=43;
        Fill(new(r.x,r.y,r.width,1),Line);
        r.yMin+=12;
        var foot=new Rect(r.x,r.yMax-38,r.width,38);
        if(!blocked && page==0 && (offered || active))r.yMax-=51;
        float w=r.width-19;
        Widgets.BeginScrollView(r,ref rightScroll,new Rect(0,0,w,Mathf.Max(r.height,height)));
        float y=0;
        Rect Take(float h,float gap=8){
            Rect row=new(0,y,w,h);
            y+=h+gap;
            return row;
        }
        void LineText(string text,Color c){
            Label(Take(Text.CalcHeight(text,w)+3),text,c);
        }
        void Section(string id){
            y+=6;
            var band=Take(23,5);
            string text=T(id);
            Label(band,text,Gold);
            float start=Text.CalcSize(text).x+14;
            if(start<w)Fill(new(start,band.center.y,w-start,1),Hall?new Color(.49f,.26f,.09f,.42f):Line);
        }
        void Collect(string reward){
            var gate=g.missionGate;
            if(!g.Pay(board,reward))return;
            Close();
            // Never sacrifice left-behind loot or an explorer for convenience.
            if(gate?.Spawned!=true)return;
            if(gate.Empty)gate.ConfirmRetire();
            else Messages.Message("RR_GateAfterPay".Translate(),gate,MessageTypeDefOf.NeutralEvent);
        }
        void Gear(string[] ids,bool catalogue=false){
            bool choosing=!catalogue && page==0 && claim;
            int cols=w>=(choosing?580:460)?2:1;
            float col=(w-8*(cols-1))/cols;
            for(int i=0;i<ids.Length;i+=cols){
                float h=50;
                if(catalogue)
                    for(int j=i;j<Mathf.Min(i+cols,ids.Length);j++)
                        h=Mathf.Max(h,56+Text.CalcHeight(ThingDef.Named(ids[j]).description,col-24));
                var row=Take(h);
                for(int j=i;j<Mathf.Min(i+cols,ids.Length);j++){
                    var d=ThingDef.Named(ids[j]);
                    var card=new Rect((j-i)*(col+8),row.y,col,h);
                    Fill(card,Row);
                    Widgets.DrawHighlightIfMouseover(card);
                    Widgets.DefIcon(new(card.x+8,card.y+6,36,36),d);
                    Label(new(card.x+52,card.y+2,col-(choosing?143:78),43),catalogue?d.LabelCap.ToString():g.PrizeLabel(key,ids[j]),Paper);
                    if(catalogue)Label(new(card.x+12,card.y+42,col-24,h-47),d.description,Muted,false,TextAnchor.UpperLeft);
                    else TooltipHandler.TipRegion(card,d.description);
                    if(choosing){
                        if(Control(new(card.xMax-84,card.y+6,78,38),T("RR_TakeReward"),primary:true) ||
                           Widgets.ButtonInvisible(new(card.x,card.y,card.width-85,card.height)))Collect(d.defName);
                    }else Widgets.InfoCardButton(card.xMax-25,card.y+12,d);
                }
            }
        }
        if(blocked)LineText(T("RR_Peace"),Paper);
        else if(page==3 && filter==5){
            foreach(var sample in Discoveries.Samples)StudyRow(Take(110),g,sample);
        }
        else if(page==3)Gear(items.Where((id,i)=>filter==0 || id!=GuildLedger.Part && filter==(i<3?1:i<6?2:i<6+GuildGoods.Tools.Length?3:4)).ToArray(),true);
        else if(page==2){
            Section("RR_GuildAid");
            LineText(T("RR_RelationsText"),Paper);
            Section("RR_GuildTribute");
            LineText(T("RR_NeedSilver"),Muted);
            if(Control(Take(38),T("RR_SendSilver"),primary:true)){
                if(!g.Tribute(board))Messages.Message("RR_NoTribute".Translate(),MessageTypeDefOf.RejectInput,false);
                else {g.Open(board.Map);selected=g.job;Route(g);}
            }
            if(!guild.HostileTo(Faction.OfPlayer)){
                if(active || claim)LineText(T("RR_Busy"),Muted);
                else if(Control(Take(38),T("RR_Feud")))
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_FeudConfirm".Translate(),()=>g.Denounce(),true));
            }
        }else if(offered || active){
            if(offered && group>=0 && g.Expanded){
                if(group==2 && Control(Take(38),T("RR_PinnedPayout")+"   ·   "+ThingDef.Named(g.Commission).LabelCap+"   ▾",primary:true))CommissionMenu(g);
                JobPicker(Take(84),g,group);
                LineText("RR_PostingWait".Translate((GuildLedger.WaitDays[group]*60000).ToStringTicksToPeriod()),Muted);
            }
            if(offered)LineText(key==GuildJob.GreenTide?T("RR_Defense"):g.portalMode || FrontierRun.Is(key)?T("RR_PortalOffer"):distance<0?T("RR_NoJobs"):"RR_GuildRoute".Translate(distance).ToString(),Muted);
            else LineText("RR_ReturnDue".Translate(Mathf.Max(0,g.deadline-GuildLedger.Now).ToStringTicksToPeriod()),Gold);
            var paragraphs=g.Brief(key,offered?Level(key):g.level)
                .Split(new[]{"\n\n"},System.StringSplitOptions.RemoveEmptyEntries);
            if(GuildLedger.NewJob(key))LineText(g.RouteHint(key),Gold);
            else LineText(paragraphs[0],Paper);
            Section("RR_Objective");
            if(g.stage==GuildStage.Return)LineText(g.ReturnText,Paper);
            else for(int i=GuildLedger.NewJob(key)?0:1;i<paragraphs.Length;i++)LineText(paragraphs[i],Paper);
            if(g.stage==GuildStage.Assault && g.frontier!=null)LineText(g.frontier.Progress,Gold);
            if(FrontierRun.Is(key)){
                var info=g.frontier?.Intel??(threat??=FrontierRun.Preview(board.Map,key,Level(key)));
                if(info.Sides==null)LineText(info.Header,Gold);
                else{
                    Section("RR_ForceReport");
                    var facts=string.Join("\n",new[]{info.Ranks,info.People}.Where(t=>!t.NullOrEmpty()));
                    float titleH=Text.CalcHeight(info.Header,w-24)+3;
                    float factsH=facts.Length==0?0:Text.CalcHeight(facts,w-24)+3;
                    var box=Take(titleH+factsH+16);
                    Fill(box,Row);
                    Fill(new Rect(box.x,box.y,3,box.height),Gold);
                    Label(new Rect(12,box.y+7,w-24,titleH),info.Header,Gold);
                    if(factsH>0)Label(new Rect(12,box.y+8+titleH,w-24,factsH),facts,Paper);
                    if(info.Tactics!=null)LineText(info.Tactics,Paper);
                    LineText(info.Sides,Muted);
                }
            }
            if(g.stage==GuildStage.Assault && g.frontier==null && g.CombatOrder)LineText(g.TargetProgress,Gold);
            else if(g.stage==GuildStage.Assault && GuildLedger.NewJob(key))LineText(g.RepeatProgress,Gold);
            if(g.stage==GuildStage.Assault && key==GuildJob.Sabotage)LineText(g.StoreProgress,Gold);
            if(g.stage==GuildStage.Assault && key==GuildJob.Signal)LineText(g.SignalProgress,Gold);
            if(g.BladeAvailable(key) && g.stage!=GuildStage.Return)LineText(T("RR_BonusBlade"),Muted);
            if(offered)LineText(g.Rules(key),Muted);
            Section("RR_PayHeading");
            LineText(GuildLedger.Payment(offered?g.PayFor(key,Level(key)):g.Silver,group>=0?5:10),Paper);
            LineText("RR_GuildXP".Translate((offered?GuildLedger.ContractXP(key,Level(key)):g.XP)*AdventureRules.Now.jobs/100),Paper);
            if(g.OffersBadge(key))LineText(T("RR_BadgeExtra"),Paper);
            if(!FrontierRun.Is(key) && (key!=GuildJob.Bounty || g.MaterialCount(key)>0)){
                if(g.Rewards(key,false).Skip(1).Any())LineText(T("RR_Prizes"),Muted);
                Gear(g.Rewards(key,!offered && g.Bonus).ToArray());
            }
        }else if(claim){
            LineText(T(g.Silver==0?"RR_CollectGoods":"RR_ChoosePay"),Paper);
            LineText(GuildLedger.Payment(g.Silver,g.Renown),Gold);
            if(FrontierRun.Is(key) || key==GuildJob.Bounty && g.MaterialCount(key)==0){
                if(Control(Take(40),T("RR_GuildClaimNow"),primary:true))Collect("Silver");
            }else if(!g.Choices.Skip(1).Any()){
                var id=g.Choices.Single();
                LineText(g.PrizeLabel(key,id),Paper);
                if(Control(Take(40),T("RR_GuildClaimNow"),primary:true))Collect(id);
            }else{
                Section("RR_GuildPick");
                Gear(g.Choices.ToArray());
            }
        }else{
            LineText(g.stage switch{GuildStage.Paid=>"RR_Paid".Translate(g.PrizeLabel(g.job,g.prize)).ToString(),
                GuildStage.Failed=>T("RR_Failed"),_=>T("RR_NoJobs")},Paper);
            if(g.deadline>GuildLedger.Now)LineText("RR_NextDue".Translate((g.deadline-GuildLedger.Now).ToStringTicksToPeriod()),Muted);
        }
        height=y;
        Widgets.EndScrollView();
        if(blocked)return;
        if(page==0){
            float half=(foot.width-10)/2;
            var left=new Rect(foot.x,foot.y,half,foot.height);
            var right=new Rect(foot.xMax-half,foot.y,half,foot.height);
            if(offered){
                if(distance<0)return;
                if(!g.CanTake(key))Label(foot,Unavailable(g,key),Gold);
                else{
                    Label(left,T("RR_GuildOfferInfo"),Muted);
                    if(Control(right,T("RR_Sign"),primary:true) && g.SelectOffer(board.Map,key) && g.Accept(board))ShowQuest(g.quest);
                }
            }else if(active){
                if(g.missionGate?.Spawned==true && Control(left,T("RR_ShowSite"))){Close();CameraJumper.TryJumpAndSelect(g.missionGate);}
                else if(g.site?.Spawned==true && Control(left,T("RR_ShowSite"))){Close();CameraJumper.TryJumpAndSelect(g.site);}
                if(g.quest!=null && Control(right,T("RR_SeeQuest"),primary:true))ShowQuest(g.quest);
            }
        }
    }
}
