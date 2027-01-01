using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed partial class RulesPanel
{
    static void RaidControls(Options o,float w,ref float y){
        float row=y;
        int Slider(string key,int value,int max,string tip,int min=0){
            float x=w*.38f;
            Widgets.Label(new Rect(10,row+4,x-14,30),T(key));
            value=Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(x,row+6,w-x-88,24),value,min,max));
            string label=key switch{
                "RaidSize"=>T(value<0?"SmallerRaid":value>0?"LargerRaid":"NormalMode"),
                "SpellLimit"=>value.ToString(),
                _=>value+"%"
            };
            Widgets.Label(new Rect(w-72,row+4,68,30),label);
            TooltipHandler.TipRegion(new Rect(10,row,x-14,30),tip.Translate());
            row+=36;
            return value;
        }
        Widgets.CheckboxLabeled(new Rect(10,row,w-24,32),T("OnlyRimRealmsRaids"),ref o.onlyRimRealmsRaids);
        row+=36;
        o.raidShare=Slider("RaidLimit",o.raidShare,100,"RRHelp_raidShare");
        o.RaidSize=Slider("RaidSize",o.RaidSize,100,"RR_RaidSizeTip",-100);
        o.enemySpellCap=Slider("SpellLimit",o.enemySpellCap,9,"RRHelp_enemySpellCap");
        int Percent(int level)=>(int)Math.Round(o.raidShare*RaidDistribution.Growth(level),MidpointRounding.AwayFromZero);
        string example="RR_RisingExample".Translate(Percent(1),Percent(10),Percent(20));
        string hint=example+"  "+T("RaidHint");
        float h=Text.CalcHeight(hint,w-24)+6;
        Widgets.Label(new Rect(10,row,w-24,h),hint);
        row+=h;
        if(Widgets.ButtonText(new Rect(10,row,w-24,32),"RR_AdvancedRaid".Translate(o.bannedSpells.Count)))
            Find.WindowStack.Add(new RaidSettings(o));
        y=row+40;
    }
}

internal sealed class RaidSettings : Window
{
    readonly Options rules;
    readonly string[] schools;
    Vector2 scroll;
    string query="";
    int tab,school,rank=-1;
    bool bannedOnly;
    public override Vector2 InitialSize=>new(Math.Min(UI.screenWidth-40,740),Math.Min(UI.screenHeight-40,680));
    public RaidSettings(Options rules){
        this.rules=rules;
        schools=OriginComp.Pages.Where(p=>OriginComp.InRaidKit(p.id)).Select(p=>p.school).Distinct().ToArray();
        doCloseX=true;
        doCloseButton=true;
        absorbInputAroundWindow=true;
        layer=WindowLayer.Super;
    }
    static string T(string id)=>("RR_"+id).Translate();
    public override void DoWindowContents(Rect rect){
        float w=rect.width-20;
        var tabs=new[]{"RaidTeam","BanSpells","SkipFactions"};
        int count=Heritage.NativeEnabled?3:2;
        for(int i=0;i<count;i++){
            float width=(w-28)/count;
            if(Widgets.ButtonText(new Rect(i*width,0,width-4,34),(tab==i?"• ":"")+T(tabs[i]))){
                tab=i;scroll=Vector2.zero;query="";
            }
        }
        if(tab==0){
            Widgets.Label(new Rect(0,50,w,34),T("FixedRaid")+"   "+(rules.fixedRaidLevel==0?T("ScaledRaid"):rules.fixedRaidLevel.ToString()));
            rules.fixedRaidLevel=Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(0,84,w,26),rules.fixedRaidLevel,0,20));
            if(Widgets.ButtonText(new Rect(0,120,w/2-4,32),T("MixedPool")))rules.raidWeights.Clear();
            if(Widgets.ButtonText(new Rect(w/2,120,w/2,32),T("MagicPool")))
                foreach(var p in AdventurerParty.Paths)rules.raidWeights[p.ToString()]=AdventurerParty.Role(p) is 1 or 2?1:0;
            Widgets.CheckboxLabeled(new Rect(0,162,w,30),T("Camps"),ref rules.outlawCamps);
            Widgets.Label(new Rect(0,198,w,58),T("PoolHint"));
        }else{
            Widgets.Label(new Rect(0,51,104,32),T("RaidSearch"));
            query=Widgets.TextField(new Rect(108,48,w-108,32),query);
            if(tab==1){
                if(Widgets.ButtonText(new Rect(0,90,w/2-4,32),school==0?T("AnySchool"):DisplayText.School(schools[school-1])))
                    school=(school+1)%(schools.Length+1);
                if(Widgets.ButtonText(new Rect(w/2,90,w/2,32),rank<0?T("AnyRank"):T("SpellLimit")+"  "+rank))
                    rank=rank==9?-1:rank+1;
                Widgets.CheckboxLabeled(new Rect(0,134,w/2-4,32),T("OnlyBans"),ref bannedOnly);
                if(Widgets.ButtonText(new Rect(w/2,134,w/2,32),T("ClearBan")+"  ("+rules.bannedSpells.Count+")"))
                    rules.bannedSpells=new();
            }else Widgets.Label(new Rect(0,90,w,72),T("SkipHint"));
        }
        float top=tab==0?258:176;
        var view=new Rect(0,top,rect.width,rect.height-top-54);
        bool Matches(string value)=>value.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
        var rows=tab==0?AdventurerParty.Paths.Select(p=>(key:p.ToString(),label:DisplayText.Get(p.ToString()))).ToList():
            tab==1?OriginComp.Pages.Where(p=>OriginComp.InRaidKit(p.id) && (rank<0 || rank==p.rank) &&
                (school==0 || schools[school-1]==p.school) && (!bannedOnly || rules.bannedSpells.Contains(p.id)))
                .Select(p=>(key:p.id,label:p.rank+"    "+DisplayText.Get(p.name)+"   ·   "+DisplayText.School(p.school)))
                .Where(p=>Matches(p.label)||Matches(p.key)).OrderBy(p=>p.label).ToList():
            DefDatabase<FactionDef>.AllDefsListForReading.Where(f=>f.humanlikeFaction && !f.isPlayer &&
                f.GetModExtension<FolkCommunity>()==null && (Matches(f.LabelCap.ToString())||Matches(f.defName)))
                .Select(f=>(key:f.defName,label:f.LabelCap.ToString()+"    ·    "+f.defName)).OrderBy(p=>p.label).ToList();
        scroll.y=Mathf.Clamp(scroll.y,0,Math.Max(0,rows.Count*36-view.height));
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,w,rows.Count*36));
        for(int i=0;i<rows.Count;i++){
            var (key,label)=rows[i];
            float y=i*36;
            if(tab==0){
                int value=rules.Weight(AdventurerParty.Paths[i]);
                Widgets.Label(new Rect(0,y+4,w*.4f,32),label+"   ×"+value);
                int next=Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(w*.4f,y+6,w*.59f,24),value,0,5));
                if(next!=value && (next>0 || AdventurerParty.Paths.Count(p=>rules.Weight(p)>0)>1))rules.raidWeights[key]=next;
            }else{
                var set=tab==1?rules.bannedSpells:rules.excludedFactions;
                bool selected=set.Contains(key);
                Widgets.CheckboxLabeled(new Rect(0,y,w-4,32),label,ref selected);
                if(selected!=set.Contains(key)){
                    if(tab==1)set=rules.bannedSpells=new(set);
                    if(selected)set.Add(key);else set.Remove(key);
                }
            }
        }
        Widgets.EndScrollView();
    }
}
