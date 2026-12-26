using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed class GuildAccess : ThingComp
{
    internal static bool Usable(Thing board)=>board?.Spawned==true && board.Map.IsPlayerHome &&
        board.Faction==Faction.OfPlayer && board.TryGetComp<GuildAccess>()!=null &&
        board.TryGetComp<CompPowerTrader>()?.PowerOn!=false && !board.IsBrokenDown();
    public override IEnumerable<Gizmo> CompGetGizmosExtra(){
        if(!Usable(parent))yield break;
        yield return new Command_Action{defaultLabel="RR_Guild".Translate(),defaultDesc="RR_GuildHelp".Translate(),
            icon=ThingDef.Named("RR_NoticeBoard").uiIcon,groupable=false,action=()=>{
                if(!Usable(parent))return;
                GuildLedger.CurrentLedger.Open(parent.Map);
                Find.WindowStack.Add(new GuildBoard(parent));
            }};
    }
}

internal sealed class GuildBoard : Window
{
    readonly Thing board;
    Vector2 scroll;
    float height;
    public override Vector2 InitialSize=>new(690,650);
    internal GuildBoard(Thing board){
        this.board=board;
        forcePause=true;
        doCloseX=true;
        closeOnClickedOutside=true;
        absorbInputAroundWindow=true;
    }
    public override void DoWindowContents(Rect rect){
        if(!GuildAccess.Usable(board)){Close();return;}
        var g=GuildLedger.CurrentLedger;
        rect=rect.ContractedBy(8);
        Text.Font=GameFont.Medium;
        Widgets.Label(new Rect(rect.x,rect.y,rect.width,36),"RR_Guild".Translate());
        Text.Font=GameFont.Small;
        Widgets.Label(new Rect(rect.x,rect.y+36,rect.width,28),"RR_Standing".Translate(g.reputation,g.Veteran?"II":"I"));
        rect.yMin+=70;
        var area=new Rect(0,0,rect.width-18,Mathf.Max(height,rect.height));
        Widgets.BeginScrollView(rect,ref scroll,area);
        var list=new Listing_Standard();
        list.Begin(new Rect(0,0,area.width,4000));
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
            case GuildStage.Waiting:
                list.Label("RR_NoJobs".Translate());
                break;
            case GuildStage.Offered:
            case GuildStage.Travel:
            case GuildStage.Assault:
                list.Label(g.Terms);
                list.Gap();
                if(g.stage==GuildStage.Offered){
                    if(list.ButtonText("RR_Sign".Translate()) && g.Accept())Close();
                    if(list.ButtonText("RR_Decline".Translate())){g.Decline();Close();}
                    if(g.job!=GuildJob.Bounty){
                        list.GapLine();
                        foreach(var name in g.Choices)Reward(list,ThingDef.Named(name),false);
                    }
                }else if(g.site!=null && list.ButtonText("RR_ShowSite".Translate())){
                    Close();
                    CameraJumper.TryJumpAndSelect(g.site);
                }
                break;
            case GuildStage.Return:list.Label("RR_GuildReturn".Translate());break;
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
        height=list.CurHeight+10;
        list.End();
        Widgets.EndScrollView();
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
