using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Read-only projections. Never run an incident worker, advance the clock, sample the RNG
// or run the storyteller's stateful IncidentCycleUtility just to ask about the future.
internal static class Prophecy
{
    internal const int Day=60000;
    internal static bool Oracle(string id)=>id is "augury" or "divination" or "commune" or "contactPlane";
    internal static int Horizon(string id)=>id=="augury"?Day:7*Day;
    internal sealed class Sign
    {
        internal IncidentDef def;
        internal int wait;
        internal string detail;
        internal bool Threat=>def.category==IncidentCategoryDefOf.ThreatBig || def.category==IncidentCategoryDefOf.ThreatSmall ||
            def==IncidentDefOf.RaidEnemy;
        internal bool Trade=>def==IncidentDefOf.TraderCaravanArrival || def==IncidentDefOf.OrbitalTraderArrival;
        internal string Title=>string.IsNullOrEmpty(def.label)?GenText.SplitCamelCase(def.defName):def.LabelCap.ToString();
    }
    internal static List<Sign> Scheduled(Map map,int now,int horizon,IncidentQueue queue){
        var signs=new List<Sign>();
        if(queue==null || map==null)return signs;
        foreach(QueuedIncident pending in queue){
            var incident=pending?.FiringIncident;
            if(incident?.def==null || incident.parms?.target!=map || pending.FireTick<now ||
                pending.FireTick-now>horizon)continue;
            var p=incident.parms;
            string info=p.faction?.Name??"";
            if(p.points>0)info+=(info.Length>0?" · ":"")+$"{p.points:0} points";
            if(p.raidArrivalMode!=null)info+=" · "+p.raidArrivalMode.LabelCap;
            signs.Add(new Sign{def=incident.def,wait=pending.FireTick-now,detail=info});
        }
        return signs.OrderBy(s=>s.wait).ToList();
    }
    internal static string When(int ticks)=>ticks<250?"imminent":ticks<Day?$"in {ticks/2500f:0.#} hours":$"in {ticks/(float)Day:0.#} days";
    // Vanilla checks 60 intervals per colony day. These are opportunities, never guarantees.
    internal static (int start,int end)? Window(int elapsed,float first,float on,float off){
        int active=Mathf.RoundToInt(on*60),period=active+Mathf.RoundToInt(off*60);
        if(active<=0 || period<active || first<0)return null;
        long begin=Mathf.RoundToInt(first*60)*1000L;
        long cycle=period*1000L;
        if(elapsed>begin)begin+=(elapsed-begin)/cycle*cycle;
        if(elapsed>=begin+active*1000L)begin+=cycle;
        long start=begin-elapsed,end=start+active*1000L;
        if(end>int.MaxValue)return null;
        return ((int)Math.Max(0,start),(int)end);
    }
    static bool Applies(StorytellerCompProperties p,IIncidentTarget target){
        var tags=target.IncidentTargetTags();
        return (p.allowedTargetTags.NullOrEmpty() || tags.Any(p.allowedTargetTags.Contains)) &&
            (p.disallowedTargetTags.NullOrEmpty() || !tags.Any(p.disallowedTargetTags.Contains));
    }
    internal static List<string> Opportunities(Map map,int horizon,bool trade){
        var lines=new List<string>();
        var elapsed=Find.TickManager.TicksSinceSettle;
        foreach(var comp in Find.Storyteller.storytellerComps){
            if(comp?.props==null || !Applies(comp.props,map))continue;
            if(comp.GetType()==typeof(StorytellerComp_OnOffCycle) && comp.props is StorytellerCompProperties_OnOffCycle c){
                bool orbital=c.incident==IncidentDefOf.OrbitalTraderArrival;
                bool caravan=c.incident==IncidentDefOf.TraderCaravanArrival;
                if(trade?!(orbital || caravan):c.IncidentCategory!=IncidentCategoryDefOf.ThreatBig)continue;
                if(c.onDaysNoTreeConnectors!=0 || c.offDaysNoTreeConnectors!=0)continue;
                var interval=Window(elapsed,c.minDaysPassed,c.onDays,c.offDays);
                if(!interval.HasValue)continue;
                var (start,end)=interval.Value;
                string name=orbital?"Orbital trade":caravan?"Trade caravan":"Major threat";
                lines.Add(name+(start>horizon?" · next cycle beyond this reading":
                    start==0?" · cycle active now, closes "+When(end):" · cycle opens "+When(start)));
            }
            if(trade && comp.GetType()==typeof(StorytellerComp_FactionInteraction) && comp.props is StorytellerCompProperties_FactionInteraction f &&
                f.incident==IncidentDefOf.TraderCaravanArrival && f.baseIncidentsPerYear>0){
                int wait=Math.Max(0,Mathf.RoundToInt(f.minDaysPassed*Day)-elapsed);
                var history=((IIncidentTarget)map).StoryState.lastFireTicks;
                if(history!=null && history.TryGetValue(f.incident,out int last))
                    wait=Math.Max(wait,Mathf.RoundToInt(f.minSpacingDays*Day)-(GenTicks.TicksGame-last));
                lines.Add("Caravan · "+(wait>0?"spacing permits a visit "+When(wait):"spacing permits a visit now")+
                    $" · base rate {f.baseIncidentsPerYear:0.#}/year");
            }
            if(!trade && comp.props is StorytellerCompProperties_RandomMain r && r.mtbDays>0)
                lines.Add($"Random events · base interval {r.mtbDays:0.#} days across all categories. No fixed raid time.");
        }
        return lines;
    }
    internal static string Omen(List<Sign> signs){
        bool good=signs.Any(s=>s.Trade),bad=signs.Any(s=>s.Threat);
        return good && bad?"Weal and woe · trade and danger approach.":good?"Weal · a trader approaches.":
            bad?"Woe · danger approaches.":"Unclear · no threat or trader is scheduled. Danger is still possible.";
    }
}

internal sealed class ProphecyWindow : OracleWindow
{
    readonly string id;
    readonly List<Prophecy.Sign> signs;
    readonly List<string> danger,trade,answers=new();
    readonly Action local;
    readonly HashSet<int> asked=new();
    readonly string[] questions={"Will we face danger?","Will traders come?","What comes next?","Will illness strike?","What else draws near?"};
    Vector2 scroll;
    public override Vector2 InitialSize=>new(735,550);
    public ProphecyWindow(OriginComp owner,string spell,Map map,Action local):base(owner){
        id=spell;this.local=local;
        forcePause=true;doCloseX=true;closeOnClickedOutside=true;absorbInputAroundWindow=true;
        int horizon=Prophecy.Horizon(id);
        signs=Prophecy.Scheduled(map,GenTicks.TicksGame,horizon,Find.Storyteller.incidentQueue);
        danger=Prophecy.Opportunities(map,horizon,false);
        trade=Prophecy.Opportunities(map,horizon,true);
        if(id=="augury"){
            answers.Add(Prophecy.Omen(signs));
            answers.AddRange(danger);
            answers.AddRange(trade);
        }else if(id!="commune"){
            Read(signs,id=="contactPlane");
            answers.AddRange(danger);
            answers.AddRange(trade);
        }
    }
    void Read(IEnumerable<Prophecy.Sign> results,bool details){
        int count=answers.Count;
        foreach(var s in results)
            answers.Add("Scheduled · "+s.Title+" · "+Prophecy.When(s.wait)+(details && s.detail.Length>0?" · "+s.detail:""));
        if(count==answers.Count)answers.Add("No matching event is scheduled for this map.");
    }
    void Ask(int i){
        if(asked.Count>=3 || !asked.Add(i))return;
        answers.Add(questions[i]);
        switch(i){
            case 0:Read(signs.Where(s=>s.Threat),false);answers.AddRange(danger);break;
            case 1:Read(signs.Where(s=>s.Trade),false);answers.AddRange(trade);break;
            case 2:Read(signs.Take(1),false);break;
            case 3:Read(signs.Where(s=>s.def.category?.defName?.StartsWith("Disease")==true),false);break;
            case 4:Read(signs.Where(s=>!s.Threat && !s.Trade),false);break;
        }
        scroll.y=100000;
    }
    protected override void DrawOracle(Rect r){
        var gold=new Color(1f,.82f,.51f);
        Text.Font=GameFont.Medium;GUI.color=gold;
        Widgets.Label(new Rect(6,0,r.width-60,40),DisplayText.Get(id=="augury"?"Augury   ·   The coming day":id=="commune"?
            $"Commune   ·   {3-asked.Count} questions left":id=="contactPlane"?"Contact Other Plane   ·   Seven days":"Divination   ·   Seven days"));
        GUI.color=Color.white;Text.Font=GameFont.Small;
        Widgets.Label(new Rect(6,47,r.width-12,62),DisplayText.Get("Scheduled events can still be cancelled. Cycles show when an event is possible. The storyteller can choose new events at any time."));
        float top=111;
        if(id=="commune"){
            Widgets.Label(new Rect(6,top,r.width-12,28),DisplayText.Get("Ask about the coming seven days."));
            top+=30;
            for(int i=0;i<questions.Length;i++){
                if(asked.Count>=3)break;
                var rect=new Rect(5+i%2*r.width/2,top+i/2*35,r.width/2-10,32);
                if(asked.Contains(i))Widgets.Label(rect,DisplayText.Get("✓ "+questions[i]));
                else if(Widgets.ButtonText(rect,DisplayText.Get(questions[i])))Ask(i);
            }
            if(asked.Count<3)top+=110;
        }
        float width=r.width-24;
        float height=answers.Sum(a=>Text.CalcHeight(DisplayText.Get(a),width)+12);
        Widgets.BeginScrollView(new Rect(4,top,r.width-8,r.height-top-58),ref scroll,new Rect(0,0,width,height));
        try{
            float y=0;
            foreach(string line in answers){
                GUI.color=line.EndsWith("?") || line.StartsWith("Scheduled")?gold:Color.white;
                float h=Text.CalcHeight(DisplayText.Get(line),width);
                Widgets.Label(new Rect(0,y,width,h),DisplayText.Get(line));
                y+=h+12;
            }
        }finally{GUI.color=Color.white;Widgets.EndScrollView();}
        if(Widgets.ButtonText(new Rect(5,r.height-44,r.width*.58f,38),DisplayText.Get(id=="commune"?"Check colony health and morale":id=="contactPlane"?"Rank nearby enemies":"Inspect the chosen area"))){
            Close();local();
        }
        if(Widgets.ButtonText(new Rect(r.width*.65f,r.height-44,r.width*.34f,38),DisplayText.Get("Close")))Close();
    }
}
