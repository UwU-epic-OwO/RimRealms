using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed partial class GuildBoard
{
    string desiredFind;
    bool secondRoute;

    internal void PreviewFind(string itemId){
        Switch(1);
        desiredFind=itemId;
        secondRoute=false;
    }
    void DrawFindRail(Rect r){
        var g=GuildLedger.CurrentLedger;
        bool active=g.HasLead;
        string focus=active?g.find?.target:desiredFind;
        float size=65*(1+GuildLoot.Targets.Length);
        float w=r.width-(size>r.height?18:0);
        if(showSelection){
            int index=System.Array.IndexOf(GuildLoot.Targets,focus)+1;
            leftScroll.y=Mathf.Max(0,(index+1)*65-r.height);
            showSelection=false;
        }
        Widgets.BeginScrollView(r,ref leftScroll,new Rect(0,0,w,size));
        if(Card(new(0,0,w,59),T("RR_FindExplore"),T("RR_FindPair"),focus==null) && !active)PreviewFind(null);
        int row=1;
        foreach(var id in GuildLoot.Targets){
            var def=ThingDef.Named(id);
            var card=new Rect(0,65*row++,w,59);
            if(Card(card,GuildLoot.Label(id,id==GuildLedger.Part?2:1),
                (Discoveries.Known(def)?"RR_Studied":"RR_NotStudied").Translate(Discoveries.Project(def).LabelCap),
                focus==id) && !active)PreviewFind(id);
            TooltipHandler.TipRegion(card,active?T("RR_FindBusy"):def.description);
        }
        Widgets.EndScrollView();
    }

    void DrawFinds(Rect r){
        var g=GuildLedger.CurrentLedger;
        bool active=g.HasLead;
        var lot=active?g.find:null;
        string id=active?lot?.target:desiredFind;
        bool portal=active?g.exploreGate?.Spawned==true:g.portalMode;
        bool blocked=!g.Available;
        var routes=g.RoutesFor(id);
        var chosen=lot?.plan??(secondRoute?routes.second:routes.first);
        var foot=new Rect(r.x,r.yMax-38,r.width,38);
        var title=id==null?T("RR_FindExplore"):GuildLoot.Label(id,id==GuildLedger.Part?2:1);
        if(id!=null){
            var def=ThingDef.Named(id);
            Widgets.DefIcon(new Rect(r.x,r.y,34,34),def);
            Widgets.InfoCardButton(r.xMax-26,r.y+7,def);
        }
        Label(new Rect(r.x+(id==null?0:42),r.y,r.width-74,35),title,Paper,true);
        r.yMin+=43;
        Fill(new(r.x,r.y,r.width,1),Line);
        r.yMin+=12;
        r.yMax-=51;
        float w=r.width-19;
        Widgets.BeginScrollView(r,ref rightScroll,new Rect(0,0,w,Mathf.Max(r.height,height)));
        float y=0;
        void TextLine(string s,Color c){
            float h=Text.CalcHeight(s,w)+3;
            Label(new Rect(0,y,w,h),s,c);
            y+=h+8;
        }
        if(blocked && !active)TextLine(T(guild.HostileTo(Faction.OfPlayer)?"RR_Peace":"RR_FindViolence"),Gold);
        if(active){
            TextLine(T(portal?"RR_FindBusy":"RR_FindCaravan"),Gold);
            if(g.exploreAt>GuildLedger.Now)TextLine("RR_FindNext".Translate((g.exploreAt-GuildLedger.Now).ToStringTicksToPeriod()),Muted);
            if(!(portal?g.exploreGate.PocketMapExists:g.delve.HasMap) && g.delveExpiry>GuildLedger.Now)
                TextLine("RR_FindExpiry".Translate((g.delveExpiry-GuildLedger.Now).ToStringTicksToPeriod()),Muted);
            if(lot!=null)TextLine(lot.Title+" · "+lot.Clue,Gold);
        }else{
            TextLine(T(id==null?"RR_FindPickExplore":"RR_FindPickTarget"),Gold);
            float half=(w-8)/2;
            if(Control(new Rect(0,y,half,38),T("RR_FindMap"+routes.first),!secondRoute))secondRoute=false;
            if(Control(new Rect(half+8,y,half,38),T("RR_FindMap"+routes.second),secondRoute))secondRoute=true;
            y+=48;
            chosen=secondRoute?routes.second:routes.first;
        }
        if(lot!=null || !active){
            var local=GuildLoot.Local(chosen);
            if(lot?.westFallback!=true)TextLine(T("RR_FindPath"+chosen),Paper);
            TextLine(T("RR_FindGuards"),Muted);
            TextLine(T("RR_PossibleLoot"),Gold);
            TextLine(T(id==null?"RR_FindOptions":"RR_FindFixed"),Paper);
            TextLine("RR_FindSupplies".Translate(GuildLoot.Materials(chosen)),Paper);
            if(id==null)TextLine("RR_FindHint".Translate(GuildLoot.Label(local.side),GuildLoot.Label(local.rune)),Muted);
        }else TextLine(T("RR_LootHint"),Paper);
        TextLine(T("RR_FindCarry"),Gold);
        TextLine(T(portal?"RR_PortalText":"RR_DelveText"),Muted);
        height=y;
        Widgets.EndScrollView();
        if(active){
            if(Control(foot,T("RR_ShowSite"),primary:true)){
                Close();
                if(portal)CameraJumper.TryJumpAndSelect(g.exploreGate);
                else CameraJumper.TryJumpAndSelect(g.delve);
            }
        }else if(g.exploreAt>GuildLedger.Now)
            Label(foot,"RR_FindNext".Translate((g.exploreAt-GuildLedger.Now).ToStringTicksToPeriod()),Muted);
        else if(!blocked && Control(foot,T(portal?"RR_OpenGate":"RR_Locate"),primary:true)){
            if(!g.Seek(board.Map,board,id,chosen)){
                Messages.Message("RR_NoLead".Translate(),MessageTypeDefOf.RejectInput,false);
                return;
            }
            Close();
            if(portal)CameraJumper.TryJumpAndSelect(g.exploreGate);
            else CameraJumper.TryJumpAndSelect(g.delve);
        }
    }
}
