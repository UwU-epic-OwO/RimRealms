using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    [Flags] enum Role { Combat=1, Defense=2, Magic=4, Utility=8 }
    static Role Roles(string name)=>name switch{
        "Alert" or "Great Weapon Master" or "Sharpshooter" or "Savage Attacker" or "Tavern Brawler" or
        "Charger" or "Crossbow Expert" or "Crusher" or "Dual Wielder" or "Grappler" or "Martial Weapon Training" or
        "Piercer" or "Polearm Master" or "Slasher" or "Weapon Master" or "Boon of Combat Prowess" or
        "Boon of Irresistible Offense"=>Role.Combat,
        "Defensive Duelist" or "Fighting Initiate" or "Mage Slayer" or "Mounted Combatant" or "Sentinel" or
        "Shield Master" or "Boon of the Night Spirit"=>Role.Combat|Role.Defense,
        "Heavily Armored" or "Heavy Armor Master" or "Lightly Armored" or "Medium Armor Master" or
        "Moderately Armored" or "Resilient" or "Tough" or "Lucky" or "Boon of Fortitude" or "Boon of Fate" or
        "Boon of Energy Resistance"=>Role.Defense,
        "Observant" or "Durable" or "Dungeon Delver" or "Healer" or "Inspiring Leader" or "Boon of Recovery"=>Role.Defense|Role.Utility,
        "Elemental Adept" or "Spell Sniper" or "War Caster"=>Role.Magic|Role.Combat,
        "Magic Initiate" or "Fey Touched" or "Shadow Touched" or "Ritual Caster" or "Telekinetic" or "Telepathic" or
        "Boon of Truesight" or "Boon of Dimensional Travel"=>Role.Magic|Role.Utility,
        "Boon of Spell Recall"=>Role.Magic,
        "Speedy" or "Skulker" or "Athlete" or "Poisoner" or "Boon of Speed"=>Role.Utility|Role.Combat,
        _=>Role.Utility
    };
    sealed class FeatEntry
    {
        internal string id,title,body,reason,bonus;
        internal string[] scores;
        internal bool Available=>reason=="";
        internal string Tooltip=>title+"\n"+body+(Available?"":"\n"+reason);
        internal bool Matches(string query,Role role,string score,bool available)=>
            (!available || Available) && (role==0 || (Roles(id)&role)!=0) && (score=="" || scores.Contains(score)) &&
            (query=="" || new[]{id,title,body,bonus}.Any(s=>s.Contains(query,StringComparison.OrdinalIgnoreCase)));
    }
    sealed class FeatPage
    {
        internal GrantRow row;
        internal FeatEntry[] entries;
        internal FeatEntry focus,improvement;
        internal bool available=true,boon,origin;
        internal Role role;
        internal string query="",score="";
        internal Vector2 scroll,detail;
        internal void Preview(FeatEntry entry){focus=entry;detail=Vector2.zero;}
        internal FeatEntry[] Results(){
            string term=query.Trim();
            return entries.Where(e=>e.Matches(term,role,score,available)).ToArray();
        }
    }
    FeatPage browser;
    static string FB(string key)=>("RR_FB_"+key).Translate().ToString();
    void OpenFeats(GrantRow row){
        var d=row==null?Build:choiceDraft;
        var choices=row?.options??Build.FeatOptions(path);
        var page=new FeatPage{row=row,origin=row?.id=="Origin",
            boon=row==null?Rank==19:row.id=="Boon" || row.current.StartsWith("Boon of ")};
        var pool=page.origin?ClassCatalog.Origins:(page.boon?ClassCatalog.Boons:ClassCatalog.Feats).ToArray();
        string current=row?.current??feat;
        FeatEntry Entry(string id){
            var scores=ClassCatalog.PointsFor(id)==1?d.GrantOptions("Score "+id):Array.Empty<string>();
            string reason="";
            if(!choices.Contains(id))reason=FB(d.HasFeat(id)?"Owned":id switch{
                "Boon of Spell Recall"=>"Slots","Skilled"=>"Three","Skill Expert"=>"One","Resilient"=>"Saves",_=>"Locked"});
            else if(row!=null && current==ClassCatalog.Improvement && id!=current && d.Points<2)reason=FB("Refund");
            else if(ClassCatalog.PointsFor(id)==1 && (row==null?!FeatFits(id):!scores.Any(s=>{
                int i=Array.IndexOf(Progression.Abilities,s);
                int returned=current!="" && d.Grant("Score "+current)==s?1:0;
                return comp.ChoiceScore(d,i)-returned<d.AllocationCap(i);
            })))reason=FB("Cap");
            string bonus=scores.Length==0?"":scores.Length==6?FB("Any"):"+1 "+string.Join("/",scores.Select(DisplayText.Get));
            return new FeatEntry{id=id,title=id==ClassCatalog.Improvement?FB("ASI"):DisplayText.Get(id),body=DisplayText.Get(FeatDescription(id,bonus==""?null:bonus)),
                reason=reason,scores=scores,bonus=bonus};
        }
        page.entries=pool.Where(id=>id!=ClassCatalog.Improvement).Select(Entry).OrderBy(e=>e.title).ToArray();
        if(pool.Contains(ClassCatalog.Improvement))page.improvement=Entry(ClassCatalog.Improvement);
        if(!page.entries.Any(e=>e.Available))page.available=false;
        page.Preview(current==ClassCatalog.Improvement?page.improvement:page.entries.FirstOrDefault(e=>e.id==current)??page.Results().FirstOrDefault());
        browser=page;
    }
    void ConfirmFeat(){
        var p=browser;
        if(p?.focus?.Available!=true)return;
        if(p.row==null)PickFeat(p.focus.id);
        else ApplyGrant(p.row,p.focus.id);
        browser=null;
    }
    void ApplyGrant(GrantRow row,string value){
        error="";
        row.apply(value);
        trainingRows.Clear();
        if(error!="")return;
        var next=GrantRows().FirstOrDefault(x=>x.current=="");
        if(next!=null){grantFilter="";selectedKey=next.id;optionScroll=Vector2.zero;}
    }
    void DrawFeatPage(Rect rect){
        var p=browser;
        float w=rect.width-86,h=rect.height-72;
        float split=Mathf.Floor(w*.68f),right=split+19,rw=w-right;
        Widgets.BeginGroup(new Rect(43,36,w,h));
        try{
            Wash(new Rect(-120,-120,w+240,h+240),new Color(.01f,.023f,.03f,.86f));
            string title=FB(p.origin?"Origin":p.boon?"Boon":"Title");
            TextAt(5,0,split-240,35,title,Gold,TextAnchor.MiddleLeft,true);
            TextAt(6,35,split-240,25,pawn.LabelShortCap+"   /   "+DisplayText.Get(p.row?.label??Summary),Theme.Muted);
            if(p.improvement!=null){
                Fill(split-238,8,224,43,new Color(.06f,.12f,.14f,.78f));
                FeatureArt.Draw(FeatureArt.ASI,split-231,12,34);
                if(Pick(new Rect(split-196,8,182,43),FB("Improve"),p.focus==p.improvement,FB("ImproveTip")) ||
                    Widgets.ButtonInvisible(new Rect(split-238,8,42,43)))
                    p.Preview(p.improvement);
            }
            bool changed=false;
            bool only=p.available;
            Text.Anchor=TextAnchor.MiddleLeft;
            Widgets.CheckboxLabeled(new Rect(131,h-39,Math.Min(205,split-305),31),FB("Only"),ref only);
            if(only!=p.available){p.available=only;changed=true;}
            Rule(0,66,w);
            Fill(split,77,1,h-140,new Color(.94f,.73f,.4f,.42f));
            TextAt(right,14,58,32,"Find",Theme.Muted);
            Text.Anchor=TextAnchor.MiddleLeft;
            string query=Widgets.TextField(new Rect(right+51,14,rw-86,32),p.query);
            if(Pick(new Rect(w-34,14,34,32),"×",false,"Clear search"))query="";
            if(query!=p.query){p.query=query;changed=true;}
            float width=(split-16)/5;
            for(int i=0;i<5;i++){
                var role=(Role)(i==0?0:1<<(i-1));
                if(Pick(new Rect(i*width,74,width-2,34),FB(i==0?"All":role.ToString()),role==p.role)){
                    p.role=role;changed=true;
                }
            }
            if(!p.origin){
                float sw=(split-16)/7;
                for(int i=0;i<=6;i++){
                    string score=i==0?"":Progression.Abilities[i-1];
                    if(Pick(new Rect(i*sw,111,sw-2,32),i==0?FB("Scores"):"+1 "+DisplayText.Get(score),score==p.score)){
                        p.score=score;changed=true;
                    }
                }
            }
            var results=p.Results();
            if(changed){p.scroll=Vector2.zero;if(!results.Contains(p.focus))p.Preview(results.FirstOrDefault());}
            float top=p.origin?116:151;
            float visible=h-top-62;
            int cols=split>=555?3:2;
            float cw=Mathf.Floor((split-31)/cols);
            float rh=Mathf.Clamp(Mathf.Floor(visible/6),49,68);
            if(results.Length==0)TextAt(8,top,split-35,48,"No matching feats",Theme.Muted);
            Widgets.BeginScrollView(new Rect(0,top,split-10,visible),ref p.scroll,
                new Rect(0,0,cw*cols,((results.Length+cols-1)/cols)*rh));
            try{
                for(int i=0;i<results.Length;i++){
                    float x=i%cols*cw,y=i/cols*rh;
                    if(y+rh<p.scroll.y || y>p.scroll.y+visible)continue;
                    var e=results[i];
                    var r=new Rect(x+2,y+1,cw-5,rh-4);
                    bool active=p.focus==e;
                    Fill(r.x,r.y,r.width,r.height,active?Theme.Selected:Mouse.IsOver(r)?Theme.Row:new Color(.36f,.51f,.56f,.13f));
                    if(active)Fill(r.x,r.y,3,r.height,Gold);
                    FeatureArt.Draw(FeatureArt.FeatIcon(e.id),x+7,y+(rh-37)/2,34,e.Available?1f:.38f);
                    string sub=e.Available?e.bonus:FB("Locked");
                    Color color=!e.Available?Dim:active?Gold:Light;
                    float tw=cw-52;
                    if(Text.CalcSize(e.title).x>tw)
                        Paragraph(new Rect(x+46,y,tw,rh-3),e.title,color);
                    else{
                        TextAt(x+46,y,tw,sub==""?rh-4:rh/2,e.title,color);
                        if(sub!="")TextAt(x+46,y+rh/2-3,tw,rh/2,sub,e.Available?Green:Dim);
                    }
                    if(Mouse.IsOver(r))TooltipHandler.TipRegion(r,e.Tooltip);
                    if(Widgets.ButtonInvisible(r))p.Preview(e);
                }
            }finally{Widgets.EndScrollView();}
            var f=p.focus;
            if(f!=null){
                FeatureArt.Draw(FeatureArt.FeatIcon(f.id),right+(rw-90)/2,91,90);
                Text.Font=GameFont.Medium;Text.Anchor=Mid;Text.WordWrap=true;
                float th=Math.Max(36,Text.CalcHeight(f.title,rw-8)+6);
                GUI.color=Gold;Widgets.Label(new Rect(right+4,186,rw-8,th),f.title);GUI.color=Color.white;
                Text.WordWrap=false;
                float y=192+th;
                TextAt(right,y,rw,30,f.Available?FB("Ready"):FB("Locked"),f.Available?Green:Dim,Mid);
                Rule(right,y+40,rw);
                y+=56;
                Text.WordWrap=true;
                float bh=Text.CalcHeight(f.body,rw-23)+10;
                float note=f.Available?0:Text.CalcHeight(f.reason,rw-23)+14;
                Widgets.BeginScrollView(new Rect(right,y,rw,h-y-65),ref p.detail,new Rect(0,0,rw-19,note+bh));
                try{
                    if(note>0)Paragraph(new Rect(2,0,rw-23,note),f.reason,Gold);
                    Paragraph(new Rect(2,note,rw-23,bh),f.body,Light);
                }finally{Widgets.EndScrollView();}
                Text.WordWrap=false;
            }
            Rule(0,h-51,w);
            if(Pick(new Rect(6,h-43,100,40),"‹  Back",false))browser=null;
            TextAt(split-181,h-43,166,40,"RR_FB_Count".Translate(results.Length,p.entries.Length),Theme.Muted,Right);
            bool ok=f?.Available==true;
            if(Pick(new Rect(right+8,h-45,rw-16,42),FB(f==p.improvement && f!=null?"UsePoints":p.boon?"SelectBoon":"Select"),ok,"",ok))ConfirmFeat();
        }finally{Widgets.EndGroup();}
    }
}
