using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    // Build the comparison from the class catalog without changing the pawn's progression.
    internal sealed class PathRow
    {
        internal string name;
        internal int earned;
        internal readonly List<Unlock>[] cells=Enumerable.Range(0,21).Select(_=>new List<Unlock>()).ToArray();
        internal PathRow(string title,int ranks){ name=title; earned=ranks; }
        internal void Add(int n,int icon,string title,string description,string state,Color color)
            => cells[n].Add(new Unlock{icon=icon,title=title,description=description,state=state,color=color});
        internal string Tooltip(int level,Unlock item)=>DisplayText.Get(name+" "+level+"   /   "+item.title+"\n"+item.state+"\n"+item.description);
        internal float Height=>Math.Max(46,6+cells.Max(c=>c.Count)*38);
    }
    internal sealed class Unlock
    {
        internal int icon;
        internal string title,description,state;
        internal Color color;
        internal bool reserved;
    }
    PathRow[] paths;
    Vector2 pathScroll,descriptionScroll;
    int firstRank=1,selectedRow,selectedRank,selectedIndex;
    internal bool Comparing=>paths!=null;
    internal void ViewPaths(PathRow[] rows=null,int requestedRank=0)
    {
        paths=rows??Enum.GetValues(typeof(PathClass)).Cast<PathClass>().Select(CreateRow).ToArray();
        pathScroll=Vector2.zero;
        firstRank=1;
        Highlight((int)path,Math.Min(20,Rank),0);
        if(requestedRank>0)
        {
            var cells=paths[selectedRow].cells;
            int nearest=Enumerable.Range(1,20).Where(n=>cells[n].Count>0)
                .OrderBy(n=>Math.Abs(n-requestedRank)).First();
            Highlight(selectedRow,nearest,0);
        }
    }
    internal void Highlight(int row,int n,int index)
    {
        selectedRow=row;selectedRank=n;selectedIndex=index;
        descriptionScroll=Vector2.zero;
        revealSelection=true;
    }
    bool revealSelection;
    internal void ReturnToBuild()=>paths=null;
    internal void ScrollPaths(float offset)=>pathScroll.y=offset;
    internal float PathOffset=>pathScroll.y;
    internal static string Stats(ClassCatalog.Feature f)
    {
        if(f.Reserved)return "Reserved for spellcasting. "+f.Description;
        string text=f.Description;
        if(f.MeleeFlat!=0)text+="\n"+"RR_ClassDamage".Translate()+" +"+f.MeleeFlat;
        if(f.Changes.Count==0)return text;
        return text+"\n"+string.Join("   ·   ",f.Changes.Select(p=>
            (Registry.Affected.FirstOrDefault(s=>s.defName==p.Key)?.LabelCap.ToString()??p.Key)+" "+p.Value.ToString("+0;-0;0")+"%"));
    }
    static int ClassIcon(PathClass c)=>16+(int)c;
    // Rows follow saved class IDs. Columns cover the first four subclass options in catalog order.
    static readonly int[,] branchArt={
        {2,0,14,1},{4,14,6,11},{10,20,8,30},{13,9,14,10},
        {28,6,25,0},{8,5,11,9},{28,25,12,22},{4,2,21,10},
        {24,9,25,0},{8,10,14,1},{27,5,12,1},{9,28,12,14},{8,0,25,10}
    };
    static int BranchIcon(PathClass c,string sub)
    {
        int index=Array.IndexOf(ClassCatalog.Options(c),sub);
        return index<0?ClassIcon(c):index<branchArt.GetLength(1)?branchArt[(int)c,index]:ExpansionIcon(sub);
    }
    static int ExpansionIcon(string sub)=>sub switch{
        "Conjurer" or "College of the Moon" or "Vestige"=>FeatureArt.Slot,
        "Enchanter" or "Knowledge" or "Warrior of the Mystic Arts"=>FeatureArt.Book,
        "Necromancer" or "Undead" or "Grave" or "Phantom"=>30,
        "Transmuter" or "Hollow Warden" or "Banneret"=>FeatureArt.Armor,
        "Bladesinger" or "Scion of the Three" or "Winter Walker"=>FeatureArt.Haste,
        "Spellfire" or "Arcane Archer"=>FeatureArt.Ray,
        "College of Spirits" or "Shadow"=>49,
        _=>FeatureArt.Boon
    };
    static int PassiveIcon(ClassCatalog.Feature f,PathClass c)
    {
        int emblem=f.Name switch {
            "Ritual Adept"=>139,"Arcane Ward" or "Bastion of Law" or "Projected Ward"=>FeatureArt.Armor,
            "Clockwork Cavalcade" or "Natural Recovery" or "Wild Resurgence"=>FeatureArt.Recovery,
            "Metamagic" or "Trance of Order"=>56,"Innate Sorcery" or "Overchannel"=>FeatureArt.Bolt,
            "Quickened Mastery" or "War Magic" or "Battle Magic"=>FeatureArt.Haste,
            "Heightened Mastery" or "Expert Divination" or "Portent"=>49,
            "Arcane Apotheosis" or "Divine Intervention" or "Greater Divine Intervention"=>FeatureArt.Boon,
            "Mystic Arcanum VI" or "Mystic Arcanum VII" or "Mystic Arcanum VIII" or "Mystic Arcanum IX"=>FeatureArt.Slot,
            "Stunning Strike" or "Eldritch Strike"=>45,"Magical Ambush"=>51,
            "Spellcasting" or "Memorize Spell" or "Magical Secrets" or "Signature Spells"=>FeatureArt.Book,
            _=>-1
        };
        if(emblem>=0)return emblem;
        if(f.Reserved)return FeatureArt.Book;
        if(c==PathClass.Cleric && f.Rank==3)
            foreach(var p in OriginComp.Pages)if(p.name==f.Name)return p.icon;
        if(f.MeleeFlat!=0)return FeatureArt.Attack;
        var stat=f.Changes.Keys.FirstOrDefault();
        return stat switch {
            "IncomingDamageFactor"=>FeatureArt.Armor,
            "InjuryHealingFactor" or "MedicalTendQuality"=>28,"MoveSpeed"=>FeatureArt.Haste,
            "MeleeCooldownFactor" or "RangedCooldownFactor"=>FeatureArt.Surge,
            "ResearchSpeed" or "ReadingSpeed" or "GlobalLearningFactor"=>FeatureArt.Book,
            "PainShockThreshold" or "StaggerDurationFactor"=>30,
            "AimingDelayFactor" or "ShootingAccuracyPawn"=>24,
            "RestFallRateFactor" or "RestRateMultiplier"=>FeatureArt.Recovery,
            _=>ClassIcon(c)
        };
    }
    internal PathRow CreateRow(PathClass c)
    {
        var row=new PathRow(c.ToString(),Build.Rank(c));
        string sub=Branch(c);
        var groups=ClassCatalog.For(c,sub).ToLookup(f=>f.Rank);
        var levels=new int[21];
        for(int k=1;k<=20;k++)if(order[k]==c)levels[rank[k]]=k;
        for(int n=1;n<=20;n++)
        {
            int i=levels[n];
            bool earned=i>0 && i<=Build.Level;
            string state=i==0?"Class feature":(earned?"Earned":i==Next && hasClass?"Next":"Forecast")+" at level "+i;
            Color tint=earned?Green:i==Next&&hasClass?Gold:Dim;
            void Add(int icon,string name,string detail,bool reserved=false)
            {
                row.Add(n,icon,name,detail,reserved?"Reserved   /   Inactive":state,reserved?Dim:tint);
                row.cells[n].Last().reserved=reserved;
            }
            void Choice(Gift g)
            {
                var d=cards[(int)g];
                string selected=i==0?"":Selection(i,g);
                Add(d.icon,selected==""?d.name:selected,i==0?d.text:Description(i,g));
            }
            if(n==3)
            {
                var variant=OriginComp.HeroVariant(c,sub);
                if(sub!="" && string.IsNullOrEmpty(variant))
                    variant=string.Join(" · ",groups[n].Where(f=>f.Subclass==sub).Select(f=>DisplayText.Get(f.Name)));
                Add(BranchIcon(c,sub),sub==""?"Subclass":DisplayText.Specialization(c,sub),sub==""?"Choose a subclass at rank 3.":$"{c} specialization. "+variant);
            }
            if(c==PathClass.Fighter && n==1)Choice(Gift.Style);
            if(i==1 && earned){
                if(Build.Origin!="")Add(FeatureArt.FeatIcon(Build.Origin),"Origin  ·  "+Build.Origin,Stats(ClassCatalog.Choice(Build.Origin)));
                else Add(FeatureArt.Feat,"Origin feat","Choose your free origin feat in Class features.");
            }
            int grant=c==order[1]?1:3;
            if(n==grant)
            {
                if(Build.Training(c)=="" && (Build.Rank(c)>=grant || Build.AvailableTrainings(c).Length==0))
                    Add(FeatureArt.Training,"Training complete","All proficiencies offered by this class were already learned. No duplicate bonus.");
                else Choice(Gift.Training);
            }
            if(i is 5 or 9 or 13 or 17)
                Add(FeatureArt.Training,"Proficiency ×"+Build.TrainingTier(i),
                    DisplayText.Get($"At character level {i}, your proficiency bonus increases for every skill you have trained or learn later.\nExpertise doubles this bonus."));
            var decision=ClassCatalog.PickAt(c,n,sub);
            if(decision!=null){
                string selection=earned?Build.Pick(i):i>0 && i<=QueuedThrough?queued.route.Pick(i):i==Next && path==c?pick:"";
                if(decision.Expertise)
                {
                    bool none=earned || (i==Next && hasClass && Decision==null && !Build.NeedsTraining(c));
                    if(selection!="")Add(29,"Expertise",selection+"   ·   "+ExpertiseText(selection,i));
                    else Add(29,decision.Title,none?"You already have expertise in every eligible proficiency.":"Double one trained proficiency, including its future tier increases. Each proficiency can gain expertise once.");
                }
                else if(selection=="")Add(29,decision.Title,"Choose one of "+string.Join(", ",decision.Options)+".");
                else Add(29,selection,Stats(ClassCatalog.Choice(selection)));
            }
            if(Progression.ASI(c,n)||n==19){
                string selected=earned?Build.FeatAt(i):i>0 && i<=QueuedThrough?queued.route.FeatAt(i):i==Next&&c==path?feat:"";
                if(selected!=""){
                    string detail=Stats(ClassCatalog.Choice(selected));
                    if(earned){
                        string picks=selected switch{
                            "Elemental Adept"=>Build.Grant(Progression.AdeptKey),
                            "Boon of Energy Resistance"=>string.Join(" · ",new[]{Build.Grant(Progression.EnergyA),Build.Grant(Progression.EnergyB)}.Distinct()),
                            "Ritual Caster"=>string.Join(" · ",Progression.RitualKeys.Where(k=>Build.Grant(k)!="").Select(k=>Progression.SpellLabel(k,Build.Grant(k)))),
                            "Fey Touched"=>Progression.SpellLabel(Progression.FeySpell,Build.Grant(Progression.FeySpell)),
                            "Shadow Touched"=>Progression.SpellLabel(Progression.ShadowSpell,Build.Grant(Progression.ShadowSpell)),
                            _=>""
                        };
                        if(picks!="")detail=picks+"\n"+detail;
                    }
                    Add(FeatureArt.FeatIcon(selected),selected,detail);
                }
                else if(n==19)Add(FeatureArt.Boon,earned?"Unclaimed boon":"Epic boon",earned?"Choose your boon at the top of Class features.":"Choose an epic boon and gain one ability point.");
                else Add(FeatureArt.ASI,earned?"ASI +2":"ASI or feat",earned?"You gained two ability points.":"Choose two ability points or a unique feat. Spend points on the Abilities page.");
            }

            if(n==ClassCatalog.ExtraAt(c,sub) || c==PathClass.Fighter && (n==11 || n==20))
            {
                int speed=n==20?4:n==11?3:2;
                string name=speed switch{2=>"Extra Attack",3=>"Extra Attack ×3",4=>"Extra Attack ×4",_=>"Extra Attack ×"+speed};
                Add(FeatureArt.Attack,name,$"Melee recovery is {speed}× as fast. Ranged recovery gets the same time reduction scaled by weapon type.\nIf more than one class grants Extra Attack, use the highest bonus.");
            }
            if(n==OriginComp.HeroUnlock(c) && OriginComp.HeroAvailable(c,sub))
                Add(ClassIcon(c),OriginComp.HeroName(c),OriginComp.HeroDescription(c,Math.Max(n,Build.Rank(c)))+" "+OriginComp.HeroVariant(c,sub));
            string reaction=OriginComp.ReactionText(c,sub,n);
            if(!string.IsNullOrEmpty(reaction))Add(29,c switch {
                PathClass.Monk=>"Deflect Attacks", PathClass.Barbarian=>"Rage of the Gods",
                PathClass.Rogue=>"Assassinate", PathClass.Ranger=>"Primal Companion",
                _=>"Aura of Protection"},reaction);
            if(c==PathClass.Fighter && n==2)Choice(Gift.Surge);
            int tier=SpellTier(c,sub,n);
            var grants=Build.Subclass(c)==sub?Build:null;
            var spells=OriginComp.Pages.Where((page,index)=>(c!=PathClass.Warlock || page.rank<=5) &&
                (SpellLists.GiftLevel(c,sub,page.id,grants)==n || SpellLists.Required(c,sub,index,grants)==n)).ToArray();
            foreach(var group in spells.GroupBy(p=>SpellLists.Always(c,sub,n,p.id,grants)))
                Add(group.First().icon,group.Key?"Always ready":"Spellbook",string.Join(", ",group.Select(p=>DisplayText.Get(p.name)))+
                    "\n"+DisplayText.Get(group.Key?"No preparation cost.":"Choose your prepared spells in the spellbook."));
            if(c==PathClass.Wizard && n==2)Choice(Gift.Recovery);
            foreach(var f in groups[n].OrderBy(f=>f.Reserved))
                Add(PassiveIcon(f,c),f.Name,Stats(f),f.Reserved);
            if(tier>0)Add(FeatureArt.Slot,"Rank "+tier+" slots",c==PathClass.Warlock?"Pact slots return six hours after use.":
                "Your combined caster levels determine how many spell slots you have. Each class unlocks its own spells as you advance.");
            if(row.cells[n].Count==0)
                Add(FeatureArt.Armor,"Resistance",i>0?ResistancePreview(i,c):"This rank improves base damage resistance. The amount depends on your previous levels.");
        }
        return row;
    }
    static int SpellTier(PathClass c,string sub,int n)
    {
        if(c is PathClass.Ranger or PathClass.Paladin or PathClass.Artificer)return (n-1)%4==0?1+(n-1)/4:0;
        if(c is PathClass.Fighter or PathClass.Rogue)
            return sub is "Arcane Trickster" or "Eldritch Knight" ? n switch {3=>1,7=>2,13=>3,19=>4,_=>0}:0;
        if(c is PathClass.Monk or PathClass.Barbarian)return 0;
        return n%2==1 && n<=(c==PathClass.Warlock?9:17)?(n+1)/2:0;
    }

    void DrawPaths(float w,float h)
    {
        Wash(new Rect(-105,-140,w+210,h+280),Dark);
        const float left=122, top=121;
        float width=w-left-24;
        int count=Math.Clamp((int)(width/162),1,5);
        if(revealSelection && (selectedRank<firstRank || selectedRank>=firstRank+count))
            firstRank=1+(selectedRank-1)/count*count;
        revealSelection=false;
        firstRank=Math.Clamp(firstRank,1,21-count);
        float step=width/count;
        TextAt(14,5,175,36,"Class paths",Gold,TextAnchor.MiddleLeft,true);
        TextAt(178,6,w-390,34,"Each row follows one class, independent of total level.",Theme.Muted);
        TextAt(w-220,6,105,34,$"{firstRank}–{firstRank+count-1} of 20",Gold,Right);
        if(count<20)
        {
            if(Pick(new Rect(w-102,7,42,30),"<",false,"Earlier ranks",firstRank>1)) firstRank=Math.Max(1,firstRank-count);
            if(Pick(new Rect(w-53,7,42,30),">",false,"Later ranks",firstRank+count<=20)) firstRank=Math.Min(21-count,firstRank+count);
        }
        TextAt(16,44,left-18,33,"Jump to rank",Theme.Muted);
        for(int n=1;n<=20;n++)
        {
            var jump=new Rect(left+(n-1)*width/20,44,width/20-2,31);
            bool onPage=n>=firstRank && n<firstRank+count;
            if(onPage) Wash(jump,Theme.Selected);
            if(onPage) Fill(jump.x,jump.yMax-2,jump.width,2,Gold);
            Widgets.DrawHighlightIfMouseover(jump);
            TextAt(jump.x,jump.y,jump.width,30,n.ToString(),onPage?Gold:Light,Mid);
            if(Widgets.ButtonInvisible(jump)) firstRank=Math.Min(21-count,1+(n-1)/count*count);
        }
        Rule(10,85,w-20);
        TextAt(19,86,left-22,33,"Class rank",Gold);
        for(int n=firstRank;n<firstRank+count;n++)
            TextAt(left+(n-firstRank)*step,86,step-2,33,"Level "+n,n==selectedRank?Gold:Light,Mid);
        var current=paths[selectedRow];
        var info=current.cells[selectedRank][selectedIndex];
        string description=DisplayText.Get(info.description);
        Text.Font=GameFont.Small;Text.WordWrap=true;
        float bodyWidth=w-114;
        float needed=Text.CalcHeight(description,bodyWidth)+4;
        float bodyHeight=Math.Clamp(needed,58,Math.Max(58,h-top-85-110));
        Text.WordWrap=false;
        float viewport=Math.Max(46,h-top-85-bodyHeight);
        float surplus=Math.Max(0,viewport-paths.Sum(p=>p.Height))/paths.Length;
        float total=paths.Sum(p=>p.Height)+surplus*paths.Length;
        pathScroll.y=Math.Clamp(pathScroll.y,0,Math.Max(0,total-viewport));
        Widgets.BeginScrollView(new Rect(0,top,w,viewport),ref pathScroll,new Rect(0,0,w-18,total));
        try
        {
            float y=0;
            for(int r=0;r<paths.Length;r++)
            {
                var row=paths[r];
                float rh=row.Height+surplus;
                if(y+rh>=pathScroll.y && y<=pathScroll.y+viewport)
                {
                    Rule(10,y+rh-4,w-29);
                    if(r==selectedRow) Wash(new Rect(5,y,left-7,rh-3),Theme.Selected);
                    TextAt(16,y+rh/2-24,left-20,24,row.name,r==selectedRow?Gold:Light,Mid);
                    TextAt(16,y+rh/2,left-20,21,"Level "+row.earned,Green,Mid);
                    TooltipHandler.TipRegion(new Rect(10,y,left-13,rh-3),DisplayText.Get(row.name+"   /   "+row.earned+" ranks earned"));
                    for(int n=firstRank;n<firstRank+count;n++)
                    {
                        float x=left+(n-firstRank)*step;
                        Fill(x,y+9,1,rh-20,new Color(.9f,.72f,.42f,.22f));
                        var items=row.cells[n];
                        if(items.Count==0) TextAt(x,y,step-2,rh-3,"·",Dim,Mid);
                        for(int k=0;k<items.Count;k++)
                        {
                            var item=items[k];
                            float spacing=Math.Min(52,(rh-4)/items.Count);
                            var b=new Rect(x+2,y+(rh-items.Count*spacing)/2+spacing*k,step-6,spacing-3);
                            bool selected=r==selectedRow && n==selectedRank && k==selectedIndex;
                            Color accent=Accent(item.icon,Color.clear);
                            bool major=accent.a>0;
                            if(major)
                            {
                                Wash(b,new Color(accent.r,accent.g,accent.b,.24f));

                            }
                            if(selected) Rule(b.x,b.yMax-2,b.width);
                            Widgets.DrawHighlightIfMouseover(b);
                            bool future=n>row.earned && item.color!=Gold;
                            float size=Math.Min(b.height,major?39:33);
                            FeatureArt.Draw(item.icon,b.x+5,b.y+(b.height-size)/2,size,item.reserved?.5f:selected||major||!future ? 1f:.78f);
                            Text.WordWrap=true;Text.Font=GameFont.Small;Text.Anchor=TextAnchor.MiddleLeft;
                            GUI.color=item.reserved?Dim:major?accent:selected?Gold:future?new Color(.78f,.81f,.84f):item.color;
                            Widgets.Label(new Rect(b.x+47,b.y,b.width-48,b.height),DisplayText.Get(item.title));
                            Text.WordWrap=false;GUI.color=Color.white;
                            TooltipHandler.TipRegion(b,row.Tooltip(n,item));
                            if(Widgets.ButtonInvisible(b)) Highlight(r,n,k);
                        }
                    }
                }
                y+=rh;
            }
        }
        finally { Widgets.EndScrollView(); }
        float bottom=h-83-bodyHeight;
        void Key(float x,int icon,string label)
        {
            FeatureArt.Draw(icon,x,bottom+3,24);
            TextAt(x+30,bottom,116,30,label,Light);
        }
        Key(16,FeatureArt.ASI,"ASI or feat");
        Key(151,FeatureArt.Attack,"Extra Attack");
        Key(298,FeatureArt.Slot,"Spell slots");
        TextAt(436,bottom,w-458,30,"Select a feature to inspect it.",Theme.Muted,Right);
        Rule(10,bottom+33,w-20);
        FeatureArt.Draw(info.icon,21,bottom+57,54);
        TextAt(88,bottom+39,w-398,34,current.name+" "+selectedRank+"    /    "+info.title,Gold,TextAnchor.MiddleLeft,true);
        TextAt(w-304,bottom+40,278,32,info.state,Light,Right);
        Text.WordWrap=true;Text.Anchor=TextAnchor.UpperLeft;Text.Font=GameFont.Small;
        var panel=new Rect(88,bottom+76,bodyWidth,bodyHeight);
        if(needed<=bodyHeight)Widgets.Label(panel,description);
        else{
            float inner=bodyWidth-18;
            var content=new Rect(0,0,inner,Text.CalcHeight(description,inner)+4);
            Widgets.BeginScrollView(panel,ref descriptionScroll,content);
            try{ Widgets.Label(content,description); }
            finally{ Widgets.EndScrollView(); }
        }
        Text.WordWrap=false;
    }
}
