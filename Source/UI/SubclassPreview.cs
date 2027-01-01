using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    internal static string PreviewLabel=>"RR_SubView".Translate();
    internal static void Browse(OriginComp owner,PathClass c,string sub=null,Action<string> choose=null)
        =>Find.WindowStack.Add(new SubclassPreview(owner,c,sub,choose));

    // No draft or progression object is needed to explore a path.
    internal sealed partial class SubclassPreview : Window
    {
        internal sealed class Page
        {
            internal readonly PathClass path;
            internal readonly string id,name;
            internal readonly List<(int level,int icon,string title,string body)> entries=new();
            internal bool Available=>ClassCatalog.Allows(path,id,false);
            internal Page(PathClass c,string sub){
                path=c;id=sub;name=DisplayText.Specialization(c,sub);
                void Add(int n,int icon,string title,string body)=>
                    entries.Add((n,icon,DisplayText.Get(title),DisplayText.Get(Body(title,body))));
                foreach(var f in ClassCatalog.For(c,sub))
                    if(f.Subclass==sub)Add(f.Rank,PassiveIcon(f,c),f.Name,Stats(f));
                string variant=OriginComp.HeroVariant(c,sub);
                if(variant!="")Add(Math.Max(3,OriginComp.HeroUnlock(c)),ClassIcon(c),OriginComp.HeroName(c),variant);
                int extra=ClassCatalog.ExtraAt(c,sub);
                if(extra<=20 && extra!=ClassCatalog.ExtraAt(c,"") && !entries.Any(e=>e.title==DisplayText.Get("Extra Attack")))
                    Add(extra,FeatureArt.Attack,"Extra Attack","RR_SubExtra".Translate());
                for(int n=3;n<=20;n++){
                    var decision=ClassCatalog.PickAt(c,n,sub);
                    if(decision?.Subclass==sub){
                        foreach(string option in decision.Options){
                            var f=ClassCatalog.Choice(option);
                            Add(n,PassiveIcon(f,c),"RR_SubOption".Translate(DisplayText.Get(decision.Title),DisplayText.Get(option)),Stats(f));
                        }
                    }
                    string reaction=OriginComp.ReactionText(c,sub,n);
                    if(!string.IsNullOrEmpty(reaction) && reaction!=OriginComp.ReactionText(c,"",n))
                        Add(n,BranchIcon(c,sub),c==PathClass.Rogue?"Assassinate":"Primal Companion",reaction);
                }
                // Include additional and earlier spells, plus changes in preparation cost.
                var groups=new SortedDictionary<int,List<string>>();
                for(int i=0;i<OriginComp.Pages.Length;i++){
                    var spell=OriginComp.Pages[i];
                    int gift=SpellLists.GiftLevel(c,sub,spell.id);
                    int rank=gift>0?gift:SpellLists.Required(c,sub,i);
                    if(rank<=0 || c==PathClass.Warlock && spell.rank>5)continue;
                    bool free=gift>0;
                    int normal=SpellLists.Required(c,"",i);
                    if(normal==rank && (!free || SpellLists.Always(c,"",rank,spell.id)))continue;
                    int key=rank*2+(free?0:1);
                    if(!groups.TryGetValue(key,out var names))groups[key]=names=new();
                    names.Add(DisplayText.Get(spell.name));
                }
                string choiceKey=c==PathClass.Druid && sub=="Land"?Progression.LandKey:
                    c==PathClass.Warlock && sub=="Vestige"?Progression.VestigeKey:null;
                if(choiceKey!=null)foreach(string value in new Progression().GrantOptions(choiceKey))
                    Add(3,FeatureArt.Book,Progression.GroupLabel(choiceKey,value),Progression.GroupDetail(choiceKey,value));
                foreach(var group in groups)
                    Add(group.Key/2,FeatureArt.Book,group.Key%2==0?"Always ready":"Spellbook",string.Join(" · ",group.Value));
            }
        }

        readonly OriginComp owner;
        readonly Action<string> choose;
        Page current,pinned;
        string[] options;
        Vector2 list,scroll;
        SheetStyle Style=>owner.PawnStyle;
        protected override float Margin=>0;
        public override Vector2 InitialSize=>new(Math.Min(1160,UI.screenWidth-24),Math.Min(750,UI.screenHeight-24));
        internal SubclassPreview(OriginComp owner,PathClass c,string sub,Action<string> choose){
            this.owner=owner;this.choose=choose;
            absorbInputAroundWindow=forcePause=doCloseX=true;
            closeOnAccept=false;
            Show(c,sub);
        }
        internal void Show(PathClass c,string sub){
            options=ClassCatalog.PreviewOptions(c);
            if(!options.Contains(sub))sub=options[0];
            if(pinned?.path==c && pinned.id==sub)return;
            int index=Array.IndexOf(options,sub);
            float visible=InitialSize.y-182;
            if(current==null || current.path!=c || index*62<list.y || (index+1)*62>list.y+visible)
                list.y=Math.Max(0,(index+1)*62-visible);
            current=new Page(c,sub);
            scroll=Vector2.zero;
        }
        internal void Pin(){
            if(pinned!=null){pinned=null;scroll=Vector2.zero;return;}
            pinned=current;
            Show(current.path,options.First(s=>s!=current.id));
        }
        internal void Use(){
            if(choose==null || !current.Available)return;
            choose(current.id);
            Close();
        }

        bool Button(Rect r,string label,bool active=false){
            Wash(r,active || Mouse.IsOver(r)?Style.Selected:Style.Row);
            TextAt(r.x+4,r.y,r.width-8,r.height,label,active?Gold:Light,Mid);
            if(active)Rule(r.x+4,r.yMax-2,r.width-8);
            return Widgets.ButtonInvisible(r);
        }
        void BrowseList(float left,float top,float height){
            float width=left-18;
            Widgets.BeginScrollView(new(30,top,left,height),ref list,new(0,0,width,options.Length*62));
            try{
                for(int i=0;i<options.Length;i++){
                    string sub=options[i];
                    var row=new Rect(0,i*62,width,59);
                    bool selected=current.id==sub,locked=!ClassCatalog.Allows(current.path,sub,false);
                    bool fixedSide=pinned?.id==sub && pinned.path==current.path;
                    Wash(row,selected || Mouse.IsOver(row)?Style.Selected:Style.Row);
                    FeatureArt.Draw(BranchIcon(current.path,sub),6,row.y+10,38,locked?.5f:1f);
                    string name=DisplayText.Specialization(current.path,sub);
                    string note=locked?"RR_SubGate".Translate().ToString():fixedSide?"RR_SubPinned".Translate().ToString():"";
                    Text.WordWrap=true;Text.Font=GameFont.Small;Text.Anchor=TextAnchor.MiddleLeft;
                    GUI.color=selected?Gold:Light;
                    Widgets.Label(new(49,row.y,width-51,note==""?58:31),name);
                    GUI.color=Color.white;Text.WordWrap=false;
                    if(note!="")TextAt(49,row.y+27,width-51,26,note,Gold);
                    if(selected)Rule(3,row.yMax-2,width-6);
                    if(Mouse.IsOver(row)){
                        var f=ClassCatalog.For(current.path,sub).FirstOrDefault(f=>f.Subclass==sub);
                        TooltipHandler.TipRegion(row,name+"\n"+(f==null?note:DisplayText.Get(f.Name)+"\n"+DisplayText.Get(Stats(f))));
                    }
                    if(Widgets.ButtonInvisible(row) && !fixedSide && !selected)Show(current.path,sub);
                }
            }finally{Widgets.EndScrollView();}
        }
        void Heading(Page page,float x,float y,float width){
            FeatureArt.Draw(BranchIcon(page.path,page.id),x,y,48);
            string label=DisplayText.Get(page.path.ToString())+"  ·  "+(page==pinned?"RR_SubPinned":"RR_SubTitle").Translate();
            TextAt(x+54,y,width-55,22,label,Style.Muted);
            TextAt(x+54,y+20,width-55,31,page.name,Gold,TextAnchor.MiddleLeft,true);
            TooltipHandler.TipRegion(new Rect(x,y,width,52),page.name);
        }
        float Block(Page page,int level,float x,float y,float width,bool draw){
            float top=y;
            foreach(var e in page.entries){
                if(e.level!=level)continue;
                Text.Font=GameFont.Small;Text.WordWrap=true;Text.Anchor=TextAnchor.UpperLeft;
                float h=Text.CalcHeight(e.title,width-41)+4;
                float body=Text.CalcHeight(e.body,width-41)+4;
                if(draw){
                    FeatureArt.Draw(e.icon,x,y,32);
                    var other=page==current?pinned:current;
                    bool shared=other!=null && other.entries.Exists(f=>f.level==level && f.title==e.title && f.body==e.body);
                    GUI.color=shared?Style.Muted:Gold;
                    Widgets.Label(new(x+38,y,width-41,h),e.title);
                    GUI.color=Light;Widgets.Label(new(x+38,y+h,width-41,body),e.body);
                    GUI.color=Color.white;
                }
                y+=h+body+12;
            }
            Text.WordWrap=false;

            return y-top;
        }
        float Layout(float width,bool draw){
            float y=0;
            bool pair=pinned!=null;
            float col=pair?(width-24)/2:width;
            for(int n=1;n<=20;n++){
                float first=pair?Block(pinned,n,0,y+35,col,draw):0;
                float second=Block(current,n,width-col,y+35,col,draw);
                float height=Math.Max(first,second);
                if(height<=0)continue;
                if(draw){
                    if(pair && first==0)TextAt(38,y+35,col-41,28,"—",Style.Muted);
                    if(second==0)TextAt(width-col+38,y+35,col-41,28,"—",Style.Muted);
                    TextAt(3,y,136,30,"RR_SubLevel".Translate(n),Gold);
                    Rule(130,y+15,width-133);
                    if(pair)Widgets.DrawBoxSolid(new(width/2,y+33,1,height-6),new Color(.7f,.7f,.7f,.25f));
                }
                y+=height+42;
            }
            return y;
        }
        public override void DoWindowContents(Rect area){
            var old=(Text.Font,Text.Anchor,Text.WordWrap,GUI.color);
            using var palette=Style.Enter();
            try{
                Text.WordWrap=false;GUI.color=Color.white;
                Style.Paint(area.size);
                float w=area.width,h=area.height,left=Math.Clamp(w*.245f,192,270),x=left+44;
                Widgets.DrawBoxSolid(new(27,20,w-54,68),new Color(.018f,.031f,.052f,.84f));
                Widgets.DrawBoxSolid(new(27,88,w-54,h-165),new Color(.015f,.027f,.044f,.44f));
                string title=DisplayText.Get(current.path.ToString());
                ClassArt.Draw((int)current.path,34,29,49,1);
                if(choose==null){
                    if(Button(new(87,34,left-59,39),title+"   ▾",true)){
                        var menu=playable.Select(c=>new FloatMenuOption(DisplayText.Get(c.ToString()),()=>{
                            pinned=null;Show(c,null);
                        })).ToList();
                        Find.WindowStack.Add(ChoiceMenu.Create(menu,PreviewLabel));
                    }
                }else TextAt(90,34,left-63,40,title,Gold,Mid,true);
                float width=w-x-52;
                if(pinned!=null)Heading(pinned,x,26,(width-24)/2);
                Heading(current,pinned==null?x:x+(width+24)/2,26,pinned==null?width:(width-24)/2);
                Rule(28,88,w-56);
                BrowseList(left,99,h-182);
                float total=Layout(width,false);
                Widgets.BeginScrollView(new(x,99,width+18,h-182),ref scroll,new(0,0,width,total));
                try{Layout(width,true);}finally{Widgets.EndScrollView();}
                Rule(28,h-77,w-56);
                if(Button(new(32,h-65,left-10,36),(pinned==null?"RR_SubPin":"RR_SubUnpin").Translate(),pinned!=null))Pin();
                float end=w-156;
                if(Button(new(end,h-65,122,36),"RR_SubBack".Translate()))Close();
                if(choose!=null && current.Available){
                    end-=183;
                    if(Button(new(end,h-65,176,36),"RR_SubUse".Translate(),true))Use();
                }
                TextAt(x,h-65,end-x-6,36,(!current.Available?"RR_SubGate":pinned!=null?"RR_SubDiff":"RR_SubRead").Translate(),current.Available?Style.Muted:Gold);
            }finally{(Text.Font,Text.Anchor,Text.WordWrap,GUI.color)=old;}
        }
    }
}
