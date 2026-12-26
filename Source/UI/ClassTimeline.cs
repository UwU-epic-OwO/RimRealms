using System;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    int selectedGift;
    Vector2 detailScroll;
    string lastDetail;
    static Color Accent(int icon,Color fallback)=>icon switch {
        >=238 and <=243 or >=57 and <=62 or FeatureArt.Boon=>new Color(1f,.76f,.33f),
        >=200 and <=237 or >=40 and <=55 or FeatureArt.Feat or FeatureArt.ASI=>new Color(.52f,1f,.69f),
        FeatureArt.Attack=>new Color(1f,.72f,.45f),
        FeatureArt.Slot=>new Color(.54f,.84f,1f),
        _=>fallback
    };
    void DrawTimeline(float w,float h)
    {
        TextAt(5,4,w-174,34,"Character progression",Gold,TextAnchor.MiddleLeft,true);
        TextAt(w-180,6,174,32,AtCap?"History":hasClass?$"Next    {path} {Rank}":$"Preview    {path}",Theme.Muted,Right);
        bool following=QueuedThrough>entered;
        if(following && Pick(new Rect(w-164,34,162,31),(comp.FollowPlan?"RR_PlanOn":"RR_PlanOff").Translate(),comp.FollowPlan,"RR_PlanAutoHelp".Translate(),CanQueue))
            comp.FollowPlan=!comp.FollowPlan;
        TextAt(6,38,w-(following?176:9),25,inlineOwner!=null?"RR_PlanTo".Translate(inlineOwner.destination):Planning||Rebuilding?"RR_PlanDraft".Translate():"RR_PlanForecast".Translate(),Theme.Muted);
        float left=84, middle=w<585 ? 118:145;
        int columns=Math.Max(1,(int)((w-left-middle-18)/144));
        float width=(w-left-middle-18)/columns;
        float unit=w/20;
        for(int i=1;i<=20;i++)
        {
            var r=new Rect((i-1)*unit,68,unit,32);
            bool current=i==entered;
            if(current||i==Next||Mouse.IsOver(r)) Wash(r,current?Gold:Theme.Selected);
            TextAt(r.x,r.y,r.width,r.height,i.ToString(),current?Dark:i==Next?Gold:i<Next?Green:Theme.Muted,Mid);
            if(Widgets.ButtonInvisible(r)) jump=i;
        }
        Rule(2,104,w-4);
        TextAt(4,107,left,24,"LEVEL",Theme.Muted);
        TextAt(left,107,middle,24,"CLASS",Theme.Muted);
        TextAt(left+middle,107,w-left-middle,24,"FEATURES",Theme.Muted);
        float viewport=Math.Max(65,h-274);
        float line=viewport/Math.Max(1,(int)(viewport/52));
        float total=0;
        for(int i=1;i<=20;i++)
        {
            var items=catalog[(int)order[i]].cells[rank[i]];
            if(i==jump) timeline.y=total;
            total+=Math.Max(line,(int)Math.Ceiling(items.Count/(float)columns)*44+8);
        }
        jump=0;
        timeline.y=Math.Clamp(timeline.y,0,Math.Max(0,total-viewport));
        Widgets.BeginScrollView(new Rect(0,134,w,viewport),ref timeline,new Rect(0,0,w-18,total));
        try
        {
            float y=0;
            for(int i=1;i<=20;i++)
            {
                var items=catalog[(int)order[i]].cells[rank[i]];
                float rh=Math.Max(line,(int)Math.Ceiling(items.Count/(float)columns)*44+8);
                if(y+rh<timeline.y || y>timeline.y+viewport){ y+=rh;continue; }
                bool now=i==entered, next=i==Next && !AtCap;
                Color tint=now?Green:next?Gold:i<Next?Green:new Color(.72f,.75f,.78f);
                if(next) Wash(new Rect(-26,y-3,w+32,rh+6),Theme.Selected);
                if(now){
                    FeatureArt.Draw(FeatureArt.Level,10,y+rh/2-26,53);
                    TextAt(10,y+rh/2-13,53,26,i.ToString(),Light,Mid);
                }
                else TextAt(0,y,72,rh,next?"NEXT  "+i:i.ToString(),tint,Mid);
                var cell=new Rect(left,y,middle-6,rh);
                bool editable=i>Math.Max(entered,QueuedThrough) && !AtCap && inlineOwner==null;
                if(editable && Mouse.IsOver(cell)) Wash(cell,Theme.Selected);
                TextAt(left,y+rh/2-23,middle-4,24,$"{order[i]} {rank[i]}"+(editable?"  ›":""),now?Light:tint);
                TextAt(left,y+rh/2,middle-4,22,(Planning && i>original.Level && i<=entered || i>entered && i<=QueuedThrough)?"RR_PlanFuture".Translate().ToString():now?"CURRENT":i<Next?"Earned":next?hasClass?"Pending":"Preview":"Forecast",tint);
                if(editable)
                {
                    TooltipHandler.TipRegion(cell,DisplayText.Get(next?"Choose a class":"Change this prediction only. The new class continues until the next planned change."));
                    if(Widgets.ButtonInvisible(cell)){
                        if(next) SetStep(Step.Class);
                        else {
                            if(step!=Step.Future) resume=step;
                            editing=i; SetStep(Step.Future);
                        }
                    }
                }
                if(items.Count==0) TextAt(left+middle,y,width,rh,"Undecided",Dim);
                for(int j=0;j<items.Count;j++)
                {
                    var item=items[j];
                    var r=new Rect(left+middle+(j%columns)*width,y+(rh-44*(int)Math.Ceiling(items.Count/(float)columns))/2+44*(j/columns),width-3,44);
                    bool selected=inspection==i && selectedGift==j;
                    if(selected||Mouse.IsOver(r)) Wash(r,Theme.Row);
                    if(selected) Rule(r.x,r.yMax-1,r.width);
                    FeatureArt.Draw(item.icon,r.x+2,r.y+5,33,item.reserved?.46f:i>Next && !selected ? .74f : 1f);
                    Paragraph(new Rect(r.x+40,r.y,r.width-40,r.height),item.title,item.reserved?Dim:Accent(item.icon,selected?Gold:i>Next?new Color(.77f,.8f,.82f):Light));
                    TooltipHandler.TipRegion(r,DisplayText.Get(item.title+"\n"+Body(item.title,item.description)));
                    if(Widgets.ButtonInvisible(r)) OpenFeature(i,j);
                }
                y+=rh;
            }
        }
        finally { Widgets.EndScrollView(); }
        int level=inspection==0?Math.Min(Next,20):inspection;
        var list=catalog[(int)order[level]].cells[rank[level]];
        if(list.Count==0) return;
        var detail=list[Math.Min(selectedGift,list.Count-1)];
        float bottom=h-132;
        Rule(0,bottom,w);
        FeatureArt.Draw(detail.icon,6,bottom+24,61);
        bool queue=CanQueue && level>entered;
        TextAt(78,bottom+9,w-(queue?268:82),31,detail.title,Gold,TextAnchor.MiddleLeft,true);
        if(queue && Pick(new Rect(w-184,bottom+5,183,35),
            (level<=QueuedThrough?"RR_EditPlanAt":"RR_QueueTo").Translate(level),true,"RR_QueueTip".Translate(level)))QueueTo(level);
        TextAt(78,bottom+41,w-82,24,$"{order[level]} {rank[level]}    /    {detail.state}",Theme.Muted);
        string body=Body(detail.title,detail.description);
        if(lastDetail!=body){detailScroll=Vector2.zero;lastDetail=body;}
        float bodyWidth=w-102;
        float bodyHeight=FeatureParagraphs(body,bodyWidth);
        Widgets.BeginScrollView(new Rect(78,bottom+66,w-84,64),ref detailScroll,new Rect(0,0,bodyWidth,bodyHeight));
        try { FeatureParagraphs(body,bodyWidth,true,0,0,detail.reserved); }
        finally { Widgets.EndScrollView(); }
    }
}
