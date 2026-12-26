using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed class GuildAccess : ThingComp
{
    internal static bool Usable(Thing board)=>board?.Spawned==true && board.Map.IsPlayerHome &&
        board.Faction==Faction.OfPlayer && board.def.defName=="RR_NoticeBoard" && !board.IsBrokenDown();
    public override IEnumerable<Gizmo> CompGetGizmosExtra(){
        if(!Usable(parent))yield break;
        yield return new Command_Action{defaultLabel="RR_Guild".Translate(),defaultDesc="RR_GuildHelp".Translate(),
            icon=parent.def.uiIcon,groupable=false,action=()=>{
                if(!Usable(parent))return;
                GuildLedger.CurrentLedger.Open(parent.Map);
                Find.WindowStack.Add(new GuildBoard(parent));
            }};
    }
}

internal sealed class GuildBoard : Window
{
    readonly Thing board;
    readonly Faction guild;
    readonly SheetStyle style;
    readonly string[] pages={"RR_WorkTab","RR_DelveTab","RR_RelationsTab"};
    Vector2 scroll;
    float height;
    internal int page;
    bool preview;
    public override Vector2 InitialSize=>new(720,668);
    internal GuildBoard(Thing board){
        this.board=board;
        guild=GuildCompany.Register();
        style=SheetStyle.For(RimDndMod.Settings.theme);
        forcePause=true;
        doCloseX=true;
        closeOnClickedOutside=true;
        absorbInputAroundWindow=true;
    }
    public override void DoWindowContents(Rect rect){
        if(!GuildAccess.Usable(board)){Close();return;}
        using var palette=style.Enter();
        style.Paint(rect.size);
        if(!SheetStyle.Vanilla)Widgets.DrawBoxSolid(rect.ContractedBy(7),new Color(.012f,.023f,.03f,.65f));
        var g=GuildLedger.CurrentLedger;
        rect=rect.ContractedBy(21);
        Text.Font=GameFont.Medium;
        Widgets.Label(new Rect(rect.x,rect.y,rect.width,36),"RR_Guild".Translate());
        Text.Font=GameFont.Small;
        var old=GUI.color;
        GUI.color=style.Muted;
        Widgets.Label(new Rect(rect.x,rect.y+34,rect.width,28),"RR_Standing".Translate(g.reputation,g.Veteran?"II":"I",
            ("RR_"+guild.PlayerRelationKind).Translate(),guild.PlayerGoodwill));
        GUI.color=old;
        float w=rect.width/pages.Length;
        for(int i=0;i<pages.Length;i++){
            var tab=new Rect(rect.x+i*w,rect.y+65,w-3,36);
            Widgets.DrawBoxSolid(tab,i==page?style.Selected:style.Row);
            Widgets.DrawHighlightIfMouseover(tab);
            var anchor=Text.Anchor;
            Text.Anchor=TextAnchor.MiddleCenter;
            Widgets.Label(tab,pages[i].Translate());
            Text.Anchor=anchor;
            if(Widgets.ButtonInvisible(tab)){page=i;scroll=Vector2.zero;height=0;}
        }
        rect.yMin+=118;
        var area=new Rect(0,0,rect.width-18,Mathf.Max(height,rect.height));
        Widgets.BeginScrollView(rect,ref scroll,area);
        var list=new Listing_Standard();
        list.Begin(new Rect(0,0,area.width,6000));
        if(page==2)Relations(list,g);
        else if(guild.HostileTo(Faction.OfPlayer) && g.stage!=GuildStage.Claim)list.Label("RR_Peace".Translate());
        else if(page==1)Dungeon(list,g);
        else Contracts(list,g);
        height=list.CurHeight+10;
        list.End();
        Widgets.EndScrollView();
    }
    void Relations(Listing_Standard list,GuildLedger g){
        list.Label("RR_RelationsText".Translate());
        list.GapLine();
        list.Label("RR_NeedSilver".Translate());
        if(list.ButtonText("RR_SendSilver".Translate())){
            if(!g.Tribute(board))Messages.Message("RR_NoTribute".Translate(),MessageTypeDefOf.RejectInput,false);
            else g.Open(board.Map);
        }
        if(guild.HostileTo(Faction.OfPlayer))return;
        list.Gap();
        if(g.stage is GuildStage.Travel or GuildStage.Assault or GuildStage.Return or GuildStage.Claim)
            list.Label("RR_Busy".Translate());
        else if(list.ButtonText("RR_Feud".Translate()))
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_FeudConfirm".Translate(),()=>g.Denounce(),true));
    }
    void Dungeon(Listing_Standard list,GuildLedger g){
        list.Label("RR_DelveText".Translate());
        list.GapLine();
        if(g.delve?.Spawned==true){
            if(list.ButtonText("RR_ShowSite".Translate())){Close();CameraJumper.TryJumpAndSelect(g.delve);}
        }else if(g.exploreAt>GuildLedger.Now)list.Label("RR_NextDue".Translate((g.exploreAt-GuildLedger.Now).ToStringTicksToPeriod()));
        else if(list.ButtonText("RR_Locate".Translate())){
            if(g.Locate(board.Map)){Close();CameraJumper.TryJumpAndSelect(g.delve);}
            else Messages.Message("RR_NoLead".Translate(),MessageTypeDefOf.RejectInput,false);
        }
    }
    internal void ShowQuest(Quest quest){
        Close();
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests);
        ((MainTabWindow_Quests)MainButtonDefOf.Quests.TabWindow).Select(quest);
    }
    void Contracts(Listing_Standard list,GuildLedger g){
        if(g.stage!=GuildStage.Waiting){
            Text.Font=GameFont.Medium;
            list.Label(g.Title);
            Text.Font=GameFont.Small;
        }
        if(g.deadline>0){
            var label=g.stage switch{
                GuildStage.Offered=>"RR_OfferDue",GuildStage.Travel=>"RR_ArriveDue",
                GuildStage.Return=>"RR_ReturnDue",_=>"RR_NextDue"};
            list.Label(label.Translate(Mathf.Max(0,g.deadline-GuildLedger.Now).ToStringTicksToPeriod()));
        }
        list.GapLine();
        switch(g.stage){
            case GuildStage.Waiting:list.Label("RR_NoJobs".Translate());break;
            case GuildStage.Offered:
                list.Label(g.Terms);
                list.Gap();
                if(list.ButtonText("RR_Sign".Translate()) && g.Accept()){ShowQuest(g.quest);return;}
                if(list.ButtonText("RR_Decline".Translate())){g.Decline();Close();return;}
                if(g.job!=GuildJob.Bounty){
                    if(list.ButtonText("RR_TabPreview".Translate()))preview=!preview;
                    if(preview)foreach(var name in g.Choices)Reward(list,ThingDef.Named(name),false);
                }
                break;
            case GuildStage.Travel:
            case GuildStage.Assault:
            case GuildStage.Return:
                list.Label(g.stage==GuildStage.Return?"RR_GuildReturn".Translate().ToString():g.Terms);
                if(g.quest!=null && list.ButtonText("RR_SeeQuest".Translate()))ShowQuest(g.quest);
                if(g.site?.Spawned==true && list.ButtonText("RR_ShowSite".Translate())){
                    Close();
                    CameraJumper.TryJumpAndSelect(g.site);
                }
                break;
            case GuildStage.Claim:
                list.Label("RR_GuildClaim".Translate());
                list.Label("RR_ContractPay".Translate(g.Silver,g.Renown));
                foreach(var name in g.Choices){
                    if(Reward(list,ThingDef.Named(name),true) && g.Pay(board,name)){Close();break;}
                }
                break;
            case GuildStage.Paid:list.Label("RR_Paid".Translate(ThingDef.Named(g.prize).LabelCap));break;
            case GuildStage.Failed:list.Label("RR_Failed".Translate());break;
        }
    }
    static bool Reward(Listing_Standard list,ThingDef def,bool claim){
        list.Gap();
        var row=list.GetRect(38);
        Widgets.DefIcon(new Rect(row.x,row.y,36,36),def);
        row.xMin+=46;
        bool choose=claim && Widgets.ButtonText(row,def.LabelCap);
        if(!claim)Widgets.Label(row,def.LabelCap);
        if(def!=ThingDefOf.Silver)list.Label(def.description);
        return choose;
    }
}
