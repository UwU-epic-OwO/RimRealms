using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed partial class GuildBoard
{
    internal void StudySamples(){Switch(3);filter=5;}
    void SelectJob(GuildLedger g,GuildJob key){
        selected=key;
        Route(g);
        rightScroll=Vector2.zero;
        height=0;
    }
    static string Unavailable(GuildLedger g,GuildJob key){
        int ticks=g.Wait(GuildLedger.Group(key));
        return ticks>0?"RR_GroupWait".Translate(ticks.ToStringTicksToPeriod()):
            "RR_JobLocked".Translate(GuildLedger.Required(key));
    }
    void JobPicker(Rect r,GuildLedger g,int group){
        int i=0;
        float col=(r.width-6)/2;
        foreach(var k in g.ByPreference(group)){
            var b=new Rect(r.x+i%2*(col+6),r.y+i/2*43,col,40);
            string name=GuildLedger.JobTitle(k);
            if(g.Retry(k))name=T("RR_RetryJob")+" · "+name;
            if(Control(b,name,selected==k))SelectJob(g,k);
            TooltipHandler.TipRegion(b,GuildLedger.Brief(k,Level(k)));
            i++;
        }
    }
    static string StudyHint(ThingDef def)=>(Discoveries.Known(def)?"RR_Studied":"RR_NotStudied")
        .Translate(Discoveries.Project(def).LabelCap);
    void CommissionMenu(GuildLedger g){
        var choices=new List<FloatMenuOption>();
        foreach(var id in GuildLedger.CommissionItems){
            var def=ThingDef.Named(id);
            choices.Add(new FloatMenuOption(def.LabelCap+"   ·   "+StudyHint(def),()=>g.PickCommission(id)){
                tooltip=new TipSignal(def.description)});
        }
        Find.WindowStack.Add(new FloatMenu(choices));
    }
    void StudyRow(Rect r,GuildLedger g,ThingDef def){
        Fill(r,Row);
        Widgets.DefIcon(new Rect(r.x+7,r.y+7,42,42),def);
        Label(new Rect(r.x+58,r.y+3,r.width-98,26),def.LabelCap,Paper);
        Label(new Rect(r.x+58,r.y+29,r.width-68,25),StudyHint(def),Muted);
        Widgets.InfoCardButton(r.xMax-29,r.y+10,def);
        TooltipHandler.TipRegion(new Rect(r.x,r.y,r.width-35,54),def.description);
        bool material=def.defName==GuildLedger.Part;
        float w=(r.width-24)/3;
        Rect Box(int i)=>new(r.x+6+i*(w+6),r.y+61,w,42);
        if(g.Expanded && g.stage==GuildStage.Offered && g.Available){
            int group=material?(g.CanTake(GuildJob.Salvage)?1:0):2;
            var key=g.FirstChoice(group);
            if(Control(Box(0),g.CanTake(key)?T("RR_WorkTab"):Unavailable(g,key))){
                if(!material)g.PickCommission(def.defName);
                Switch(0);
                SelectJob(g,key);
            }
        }else Label(Box(0),T("RR_WorkTab"),Muted,false,TextAnchor.MiddleCenter);
        if(g.Available){
            if(Control(Box(1),T("RR_DelveTab")))PreviewFind(def.defName);
        }else Label(Box(1),T("RR_DelveTab"),Muted,false,TextAnchor.MiddleCenter);
        if(Control(Box(2),T("RR_OrderSupplies")))Current.Game.GetComponent<SupplyOrder>().Command(board).action();
    }
}
