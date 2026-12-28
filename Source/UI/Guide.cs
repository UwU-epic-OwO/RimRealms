using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed class MainTabWindow_Guide : MainTabWindow
{
    public override Vector2 RequestedTabSize => new(Math.Min(960, UI.screenWidth-24), Math.Min(620, UI.screenHeight-84));

    // IDs are independent of translated titles and of the installed modules.
    internal static readonly string[] Chapters = {
        "Start", "Practice", "Guild", "Contracts", "Repeats", "FieldJobs", "Dungeons", "Finds", "Caverns", "Relations", "Runes", "Tools", "Industry", "Tuning", "Service", "Scores", "Classes", "Plan", "Retrain",
        "Combat", "Defense", "Auto", "Delegate", "Book", "Slots", "Aim", "Focus", "Healing",
        "Colony", "Companions", "Travel", "Raid", "Ancestry", "Beasts", "Rules"
    };

    sealed class Chapter
    {
        internal readonly string title, body;
        internal readonly string[] sections;
        internal Chapter(string id)
        {
            title = T(id);
            body = T(id+"Text");
            sections = body.Split('\n');
        }
        internal bool Matches(string term) =>
            title.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0 ||
            body.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
    }

    static string T(string key) => ("RR_Guide_"+key).Translate();
    readonly List<Chapter> all = new(), results = new();
    Chapter page;
    Vector2 indexScroll, reading;
    string query = "";
    static readonly Color Gold = new(1f,.83f,.53f);
    const float Row = 35f;

    public override void PreOpen()
    {
        base.PreOpen();
        if(all.Count!=0) return;
        bool guild = DefDatabase<ThingDef>.GetNamedSilentFail("RR_NoticeBoard")!=null;
        foreach(string id in Chapters)
        {
            if(!guild && id is "Guild" or "Contracts" or "Relations" or "Repeats" or "FieldJobs" or "Finds") continue;
            if(id=="Dungeons" && (!guild || DefDatabase<ThingDef>.GetNamedSilentFail("RR_StairExit")==null)) continue;
            if(id=="Caverns" && (!guild || DefDatabase<ThingDef>.GetNamedSilentFail("RR_IceSpire")==null)) continue;
            if(id=="Runes" && (!guild || DefDatabase<ThingDef>.GetNamedSilentFail("RR_RuneFlameTongue")==null)) continue;
            if(id=="Tools" && (!guild || DefDatabase<ThingDef>.GetNamedSilentFail("RR_Jug")==null)) continue;
            if(id=="Beasts" && !ModsConfig.IsActive("rimrealms.bestiary")) continue;
            if(id=="Ancestry" && !ModsConfig.IsActive("rimrealms.ancestors")) continue;
            all.Add(new Chapter(id));
        }
        Filter("");
    }

    internal string CurrentTitle => page?.title;

    internal void Filter(string text)
    {
        query = text;
        string term = text.Trim();
        results.Clear();
        results.AddRange(all.Where(c=>c.Matches(term)));
        indexScroll = Vector2.zero;
        Select(results.FirstOrDefault());
    }

    void Select(Chapter chapter)
    {
        page = chapter;
        reading = Vector2.zero;
    }

    public override void DoWindowContents(Rect rect)
    {
        var font = Text.Font;
        var color = GUI.color;
        var anchor = Text.Anchor;
        try
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            float sidebar = Mathf.Clamp(rect.width*.31f,210,275);
            Text.Font = GameFont.Medium;
            GUI.color = Gold;
            Widgets.Label(new Rect(0,0,sidebar,38),def.LabelCap);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            var input = new Rect(0,45,sidebar-37,32);
            var next = Widgets.TextField(input,query);
            if(Widgets.ButtonText(new Rect(sidebar-33,45,33,32),"×")) next = "";
            if(next!=query) Filter(next);
            if(query.Length==0)
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(7,45,input.width-10,32),T("Search"));
                GUI.color = Color.white;
            }
            var pane = new Rect(0,89,sidebar,rect.height-89);
            float width = sidebar-18;
            Widgets.BeginScrollView(pane,ref indexScroll,new Rect(0,0,width,results.Count*Row));
            try
            {
                for(int i=0;i<results.Count;i++)
                {
                    var c = results[i];
                    var row = new Rect(0,i*Row,width,Row-1);
                    if(page==c) Widgets.DrawBoxSolid(row,new Color(.27f,.33f,.37f));
                    Widgets.DrawHighlightIfMouseover(row);
                    GUI.color = Gold;
                    Widgets.Label(new Rect(7,row.y,29,Row),(all.IndexOf(c)+1).ToString("00"));
                    GUI.color = Color.white;
                    Widgets.Label(new Rect(37,row.y,width-39,Row),c.title);
                    if(Widgets.ButtonInvisible(row)) Select(c);
                }
            }
            finally { Widgets.EndScrollView(); }
            Widgets.DrawLineVertical(sidebar+10,0,rect.height);
            float x = sidebar+30, w = rect.width-x-6;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(x,0,w-50,40),CurrentTitle ?? T("Empty"));
            if(page==null) return;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            var view = new Rect(x,52,w,rect.height-100);
            float bodyWidth = w-22;
            float y = 0;
            foreach(string line in page.sections)
                y += Text.CalcHeight(line,bodyWidth)+(line.StartsWith("#")?5:20);
            Widgets.BeginScrollView(view,ref reading,new Rect(0,0,bodyWidth,y));
            try
            {
                y = 0;
                foreach(string line in page.sections)
                {
                    bool heading = line.StartsWith("#");
                    float h = Text.CalcHeight(line,bodyWidth);
                    GUI.color = heading ? Gold : Color.white;
                    Widgets.Label(new Rect(0,y,bodyWidth,h+2),heading ? line.Substring(1) : line);
                    y += h+(heading?5:20);
                }
            }
            finally { Widgets.EndScrollView(); }
            GUI.color = Color.white;
            int p = results.IndexOf(page);
            float bottom = rect.height-35;
            if(p>0 && Widgets.ButtonText(new Rect(x,bottom,110,34),T("Prev"))) Move(p-1,pane.height);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(new Rect(x+110,bottom,w-220,34),$"{p+1} / {results.Count}");
            if(p+1<results.Count && Widgets.ButtonText(new Rect(x+w-110,bottom,110,34),T("Next"))) Move(p+1,pane.height);
        }
        finally { GUI.color = color; Text.Anchor = anchor; Text.Font = font; }
    }

    void Move(int i,float height)
    {
        Select(results[i]);
        indexScroll.y = Mathf.Clamp(indexScroll.y,Math.Max(0,(i+1)*Row-height),i*Row);
    }
}
