using UnityEngine;
using Verse;
using static RimDND.ClassWindow;

namespace RimDND;

internal sealed partial class CharacterSheet
{
    bool allSaves;
    Vector2 saveScroll;

    void DrawSaves(Rect area){
        float x=area.x,y=area.y,w=area.width;
        Label(new(x,y,w/2,34),"Saving throws",Gold,true);
        Label(new(x+w/2,y,w/2,34),$"Retry interval   {comp.RetryTicks/60f:0.##} s",Style.Muted,false,TextAnchor.MiddleRight);
        TooltipHandler.TipRegion(new Rect(x+w/2,y,w/2,34),DisplayText.Get("Only effects that allow repeat saves use this interval. Each positive Constitution or Wisdom modifier point reduces 6 seconds by 0.25 seconds, to a minimum of 3 seconds."));
        float stride=(w+6)/6;
        for(int i=0;i<6;i++){
            var ability=(Ability)i;
            bool trained=comp.SaveTrained(ability);
            var card=new Rect(x+i*stride,y+39,stride-6,76);
            OverviewWash(card,trained?Style.Selected:Style.Row);
            float cx=card.center.x;
            AbilityMarks.Draw(i,cx-42,card.y+10,27,trained?Gold:Paper);
            Label(new(cx-12,card.y+5,54,36),comp.SaveBonus(ability).ToString("+0;-0;+0"),Paper,true,Mid);
            Label(new(card.x,card.y+42,card.width,26),trained?$"{ability}  ·  Trained":ability.ToString(),trained?Gold:Style.Muted,false,Mid);
            if(trained)OverviewRule(card.x+6,card.yMax-1,card.width-12);
            TooltipHandler.TipRegion(card,DisplayText.Get(AttributeTab.Names[i]+" saving throw\n"+
                (trained?"Includes the proficiency bonus.":"Includes ability and any feat bonuses.")));
        }

        y+=124;
        Label(new(x,y,w-230,34),"Recent rolls",Gold,true);
        if(!RimDndMod.Settings.showSaveHistory){
            Label(new(x,y+44,w,32),"Save history is disabled in RimRealms settings.",Style.Muted);
            return;
        }
        bool previous=allSaves;
        if(Tab(new(area.xMax-195,y,125,32),"This pawn",!allSaves))allSaves=false;
        if(Tab(new(area.xMax-70,y,70,32),"All",allSaves))allSaves=true;
        if(previous!=allSaves)saveScroll=Vector2.zero;
        var rows=SaveHistory.Current?.Rows;
        int id=pawn.thingIDNumber;
        bool Include(SaveRoll roll)=>allSaves || roll.actorId==id || roll.targetId==id;
        int count=0;
        if(rows!=null)foreach(var roll in rows)if(Include(roll))count++;
        if(count==0){
            Label(new(x,y+44,w,32),allSaves?"No saving throws recorded yet.":"No rolls involving this pawn yet.",Style.Muted);
            return;
        }
        var view=new Rect(x,y+41,w,area.yMax-y-41);
        const float step=55;
        float width=w-18;
        Widgets.BeginScrollView(view,ref saveScroll,new Rect(0,0,width,count*step));
        try{
            float top=0;
            for(int i=rows.Count-1;i>=0 && top<saveScroll.y+view.height;i--){
                var roll=rows[i];
                if(!Include(roll))continue;
                if(top+step>saveScroll.y)DrawSaveRoll(roll,top,width);
                top+=step;
            }
        }finally{Widgets.EndScrollView();}
    }

    void DrawSaveRoll(SaveRoll roll,float y,float w){
        var row=new Rect(0,y,w,51);
        OverviewWash(row,Mouse.IsOver(row)?Style.Selected:Style.Row);
        float split=w*.48f;
        Label(new(12,y+2,split-20,24),roll.effect,Paper);
        Label(new(12,y+25,split-20,24),roll.actorId==roll.targetId?roll.target:$"{roll.actor} → {roll.target}",Style.Muted);
        int total=roll.die+roll.modifier+roll.proficiency;
        Label(new(split,y+2,w-split-90,24),$"{roll.ability}    {total} vs DC {roll.dc}"+(roll.retry?"    Retry":""),Gold);
        string training=roll.proficiency==0?"":$"  + {roll.proficiency} trained";
        Label(new(split,y+25,w-split-90,24),$"d20 ({roll.die})  {roll.modifier:+0;-0;+0}{training}",Style.Muted);
        Label(new(w-90,y+2,90,24),roll.Passed?"Passed":"Failed",
            roll.Passed?new Color(.58f,.94f,.68f):new Color(1f,.64f,.55f),false,Mid);
        int seconds=Mathf.Max(0,Find.TickManager.TicksGame-roll.tick)/60;
        Label(new(w-90,y+25,90,24),seconds<60?$"{seconds}s ago":$"{seconds/60}m ago",Style.Muted,false,Mid);
    }
}
