using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed class DummyWindow : Window
{
    Vector2 scroll;
    readonly TrainingDummy dummy;
    readonly DummyDefenses draft;
    public override Vector2 InitialSize=>new(526,610);
    internal DummyWindow(TrainingDummy target){
        dummy=target;
        draft=new DummyDefenses();
        draft.Copy(target.Defenses);
        doCloseX=true;
        closeOnClickedOutside=true;
        forcePause=true;
    }
    public override void DoWindowContents(Rect rect){
        if(!dummy.Spawned || dummy.Map!=Find.CurrentMap || dummy.Faction!=Faction.OfPlayer){Close();return;}
        float w=rect.width;
        bool compact=rect.height<552f;
        if(compact){
            w-=18;
            Widgets.BeginScrollView(new Rect(0,0,rect.width,rect.height-46),ref scroll,new Rect(0,0,w,510));
        }
        Text.Font=GameFont.Medium;
        Widgets.Label(new Rect(0,0,w-32,36),dummy.LabelCap);
        Text.Font=GameFont.Small;
        Widgets.CheckboxLabeled(new Rect(0,42,w,28),"RR_DummyCreature".Translate(),ref draft.creature);
        Widgets.Label(new Rect(0,78,w,68),(draft.creature?"RR_DummyPracticeHelp":"RR_DummyBuildingHelp").Translate());
        void Row(float y,string name,ref int value,bool armor){
            Widgets.Label(new Rect(0,y,137,28),name);
            value=Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(138,y+2,w-213,22),
                value,armor?0:-10,armor?200:30,true,null,null,null,armor?5:1));
            Widgets.Label(new Rect(w-58,y,58,28),armor?value+"%":value.ToString("+0;-0;0"));
        }
        if(draft.creature){
            Widgets.DrawLineHorizontal(0,146,w);
            Row(159,"RR_DummySharp".Translate(),ref draft.sharp,true);
            Row(195,"RR_DummyBlunt".Translate(),ref draft.blunt,true);
            Row(231,"RR_DummyHeat".Translate(),ref draft.heat,true);
            Widgets.DrawLineHorizontal(0,264,w);
            Widgets.Label(new Rect(0,274,w,28),"RR_DummyBonuses".Translate());
            for(int i=0;i<6;i++)Row(306+34*i,draft.Name((Ability)i),ref draft.saves[i],false);
        }
        if(compact)Widgets.EndScrollView();
        if(Widgets.ButtonText(new Rect(0,rect.height-40,136,38),"RR_DummyReset".Translate()))draft.Copy(new DummyDefenses());
        if(Widgets.ButtonText(new Rect(w-162,rect.height-40,162,38),"RR_DummyApply".Translate())){
            dummy.Defenses.Copy(draft);
            dummy.ClearReadings();
            Close();
        }
    }
}
