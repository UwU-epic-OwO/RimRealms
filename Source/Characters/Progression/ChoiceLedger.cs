using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool CanRetrain=>CanAdvance && !CastingSpell && !Caster.Drafted && !HasForm &&
        (lastRageContact<0 || PowerTick-lastRageContact>=3600) &&
        (Caster.LastAttackTargetTick<=0 || PowerTick-Caster.LastAttackTargetTick>=3600);

    internal int ChoiceScore(Progression draft,int i){
        var data=Read();
        // Rebuild from the underlying roll. An old capstone may be clipped at 25,
        // so subtracting a fixed four from the displayed score is not reversible.
        if(data==null || data==Block.Neutral)return 10+draft.Spent(i);
        int score=data.Base[i]+Math.Min(3,data.Child[i]+data.Adult[i])+draft.Spent(i);
        return draft.ChampionAbility(i)?score+Math.Clamp(25-score,0,4):score;
    }

    internal bool ApplyChoices(Progression draft,string snapshot,bool retrain){
        if(!CanAdvance || CastingSpell || HasForm || (retrain && !CanRetrain) || snapshot!=Build.Pack() ||
            draft.Level!=Build.Level+(retrain?0:1) || draft.HasPending)return false;
        for(int i=0;i<6;i++)
            if(draft.Spent(i)>Build.Spent(i) && ChoiceScore(draft,i)>draft.AllocationCap(i))return false;
        string packed=draft.Pack();
        var check=Progression.Unpack(packed);
        if(check.Pack()!=packed)return false;
        var prior=SpellSources;
        for(int i=1;i<=Build.Level;i++){
            if(check.Pick(i)==Build.Pick(i) || Build.ClassAt(i)!=PathClass.Barbarian)continue;
            switch(Build.DecisionAt(i)?.Title){
                case "Rage of the Wilds": rageSpirit=null; break;
                case "Power of the Wilds": deepSpirit=null; break;
            }
        }
        if(!GuildBadge.Check(this,out var badge))return false;
        GuildBadge.Spend(badge);
        build=check;
        EnsurePsylink();
        if(origin!=null)ApplySpent(origin);
        if(!retrain)UnlockPages(prior);
        Invalidate();
        return true;
    }
}

public sealed partial class ClassWindow
{
    Progression choiceDraft;
    bool revising;
    Action choicesSaved;
    string snapshot,selectedKey,grantFilter="",error="";
    Vector2 grantScroll,optionScroll;
    sealed class GrantRow{
        public string id,label,current;
        public bool expertise;
        public string[] options;
        public Action<string> apply;
    }
    internal static void EditChoices(OriginComp owner,Action saved){
        var editor=new ClassWindow(owner){revising=true,choicesSaved=saved};
        editor.BeginDraft();
        Find.WindowStack.Add(editor);
    }
    void BeginDraft(){
        snapshot=Build.Pack();
        choiceDraft=Progression.Unpack(snapshot);
        selectedKey=null;
        optionScroll=grantScroll=Vector2.zero;
        error="";
    }
    internal bool ReviewChoices(){
        if(!Ready)return false;
        BeginDraft();
        if(!choiceDraft.Take(path,training,style,specialty,pick,feat)){
            choiceDraft=null;return false;
        }
        if(feat!="" && ClassCatalog.PointsFor(feat)==1){
            var fixedScores=Progression.Related(feat);
            if(fixedScores.Length==1){
                int a=Array.IndexOf(Progression.Abilities,fixedScores[0]);
                if(comp.ChoiceScore(choiceDraft,a)<choiceDraft.AllocationCap(a))
                    choiceDraft.SetGrant("Score "+feat,fixedScores[0]);
            }
        }
        if(choiceDraft.HasPending)return false;
        return FinishDraft(choiceDraft);
    }
    bool FinishDraft(Progression d){
        if(Planning){
            if(original!=comp.Build || d.HasPending || d.Level!=Next)return false;
            d.XP=0;
            savePlan(d);
            return inlineOwner==null;
        }
        if(!Rebuilding && !revising && comp.HasRecruitRebuild){
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                $"Advancing {pawn.LabelShortCap} to level {d.Level} ends the free rebuild offered on recruitment. To change classes first, cancel and open Class features.\n\nKeep the current classes and level up?",
                ()=>{
                    if(comp.ApplyChoices(d,snapshot,false))Close();
                    else Messages.Message(DisplayText.Get("This level can no longer be applied."),RimWorld.MessageTypeDefOf.RejectInput,false);
                }));
            return false;
        }
        if(!Rebuilding)return comp.ApplyChoices(d,snapshot,revising);
        if(original!=comp.Build || !comp.CanRebuildAdventurer || d.HasPending || d.Level!=Next)return false;
        if(d.Level<original.Level){
            following=d;
            return true;
        }
        string summary=string.Join(" / ",d.Classes.Select(c=>$"{c} {d.Rank(c)}"));
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
            $"Replace {pawn.LabelShortCap}’s classes and choices?\n\n{comp.ClassLabel}  →  {summary}\n\nThis spends the one-time rebuild. Level and earned XP are preserved.",
            ()=>{
                if(comp.Build==original && comp.CommitRecruit(d))Close();
                else Messages.Message(DisplayText.Get("The recruit can no longer apply this draft."),RimWorld.MessageTypeDefOf.RejectInput,false);
            }));
        return false;
    }
    internal Progression PendingBuild=>choiceDraft;

    IEnumerable<GrantRow> GrantRows(){
        var d=choiceDraft;
        foreach(string key in d.GrantKeys()){
            string value=d.Grant(key);
            if(!revising && value!="") {
                if(Build.Grant(key)==value)continue;
            }
            var opts=d.GrantOptions(key);
            if(opts.Length==0 && value=="")continue;
            string label=key switch{
                "Origin"=>"Origin feat","Initiate"=>"Fighting Initiate","Skill Expert"=>"Skill Expert  ·  Training",
                "Expertise"=>"Skill Expert  ·  Expertise",_ when key.StartsWith("Score ")=>key.Substring(6)+"  ·  +1",
                _=>key
            };
            yield return new GrantRow{id=key,label=label,current=value,expertise=key=="Expertise",options=opts,apply=v=>d.SetGrant(key,v)};
        }
        if(!revising)yield break;
        if(d.UnclaimedBoon>0)yield return new GrantRow{id="Boon",label="Unclaimed epic boon",current="",
            options=d.AvailableBoons(),apply=v=>d.ClaimBoon(v)};
        foreach(var c in d.Classes){
            if(d.Training(c)!="")yield return new GrantRow{id="Train "+c,label=c+"  ·  Training",current=d.Training(c),
                options=d.TrainingOptions(c),apply=v=>d.RetrainSkill(c,v)};
        }
        for(int n=1;n<=d.Level;n++){
            int i=n;
            string lead=i+"   "+d.ClassAt(i)+"   ·   ";
            if(d.ClassAt(i)==PathClass.Fighter && !Enumerable.Range(1,i-1).Any(j=>d.ClassAt(j)==PathClass.Fighter))
                yield return new GrantRow{id="Fighter",label=lead+"Style",current=d.Style,
                    options=Progression.Styles.Where(v=>v==d.Style||!d.HasStyle(v)).ToArray(),apply=v=>d.ChangeStyle(i,v)};
            if(d.Pick(i)!="")yield return new GrantRow{id="Pick "+i,label=lead+d.DecisionAt(i).Title,
                current=d.Pick(i),expertise=d.DecisionAt(i).Expertise,options=d.PickOptions(i),apply=v=>d.RetrainPick(i,v)};
            if(d.IsImprovement(i) || d.FeatAt(i)!="")yield return new GrantRow{id="Feat "+i,
                label=lead+(d.IsImprovement(i)?"Feat or improvement":"Epic boon"),
                current=d.FeatAt(i)==""?ClassCatalog.Improvement:d.FeatAt(i),options=d.RetrainFeats(i),
                apply=v=>{if(!d.RetrainFeat(i,v))error="Refund your allocated points before replacing this improvement."; }};
        }
    }
    string ScorePreview(int index,int before,bool resilient){
        var block=comp.Read();
        string save=resilient?"Gain proficiency in "+Progression.Abilities[index]+" saving throws.\n":"";
        if(block==null || block==Block.Neutral)return save+"Attribute effects are disabled.";
        var prior=Enumerable.Range(0,6).Select(i=>comp.ChoiceScore(choiceDraft,i)).ToArray();
        prior[index]=before;
        var after=(int[])prior.Clone();
        after[index]++;
        var changes=new List<string>();
        if(index is 0 or 1){
            var families=index==0?new[]{WeaponFamily.Melee,WeaponFamily.Thrown,WeaponFamily.Finesse}
                :new[]{WeaponFamily.Bow,WeaponFamily.Crossbow,WeaponFamily.Finesse};
            foreach(var family in families){
                int from=WeaponBonuses.Flat(block,family,prior),to=WeaponBonuses.Flat(block,family,after);
                if(from!=to)changes.Add(WeaponBonuses.Label(family)+"   "+WeaponBonuses.Signed(from)+" → "+WeaponBonuses.Signed(to));
            }
        }
        foreach(var pair in Effects.All.OrderByDescending(k=>k.Value.Major)){
            if(changes.Count>=3)break;
            var e=pair.Value;
            if(!e.Uses((Ability)index) || !Registry.Stats.TryGetValue(pair.Key,out var stat))continue;
            var old=e.Format(block.Value(e,prior));
            var next=e.Format(block.Value(e,after));
            if(old==next)continue;
            changes.Add(stat.LabelCap+"   "+old+" → "+next);
        }
        return save+"Modifier   "+Effects.Mod(before).ToString("+0;-0;0")+" → "+Effects.Mod(before+1).ToString("+0;-0;0")+"\n"+string.Join("\n",changes);
    }
    void DrawGrants(Rect rect){
        var d=choiceDraft;
        float w=rect.width-86,h=rect.height-205,split=Math.Min(342,w*.36f);
        var rows=GrantRows().ToArray();
        var pending=rows.FirstOrDefault(x=>x.current=="");
        var row=rows.FirstOrDefault(x=>x.id==selectedKey)??pending??rows.FirstOrDefault();
        if(row==null){choiceDraft=null;return;}
        if(selectedKey!=row.id)grantFilter="";
        selectedKey=row.id;
        Widgets.BeginGroup(new Rect(43,115,w,h));
        try{
            Wash(new Rect(-100,-100,w+200,h+200),new Color(.01f,.023f,.03f,.78f));
            Fill(split,6,1,h-12,new Color(.94f,.73f,.4f,.42f));
            TextAt(12,0,split-20,36,revising?"Retrain character":"Complete your level",Gold,TextAnchor.MiddleLeft,true);
            TextAt(12,38,split-16,24,"RR_ChoicesMade".Translate(rows.Count(x=>x.current!=""),rows.Length),Theme.Muted);
            Widgets.BeginScrollView(new Rect(0,69,split-10,h-70),ref grantScroll,new Rect(0,0,split-29,rows.Length*63));
            try{
                float y=0;
                foreach(var line in rows){
                    var area=new Rect(0,y,split-30,60);
                    bool active=line==row;
                    if(active || Mouse.IsOver(area))Wash(area,active?Theme.Selected:Theme.Row);
                    TextAt(9,y+1,area.width-12,25,line.label,active?Gold:Theme.Muted);
                    TextAt(9,y+25,area.width-12,29,(active?"◆   ":"◇   ")+(line.current==""?"Choose…":DisplayText.Get(Progression.SpellLabel(line.id,line.current))),line.current==""?Gold:Light);
                    TooltipHandler.TipRegion(area,DisplayText.Get(line.label+"\n"+Progression.SpellLabel(line.id,line.current)));
                    if(Widgets.ButtonInvisible(area)){grantFilter="";selectedKey=line.id;optionScroll=Vector2.zero;error="";}
                    y+=63;
                }
            }finally{Widgets.EndScrollView();}
            float rw=w-split-28;
            TextAt(split+20,0,rw,37,row.label,Gold,TextAnchor.MiddleLeft,true);
            bool score=row.id.StartsWith("Score ");
            string hint=score?"Choose where to apply this point. Capped abilities are unavailable.":
                row.id=="Origin"?"One free feat for the character, shared by all classes.":
                row.id=="Expertise"?"Double one existing proficiency.": "Select one option. Changes take effect when you confirm.";
            TextAt(split+20,37,rw,28,hint,Theme.Muted);
            Rule(split+10,66,rw);
            float listTop=74;
            bool spell=Progression.IsSpellChoice(row.id);
            if(row.id is "Origin" or "Boon" || row.id.StartsWith("Feat ")){
                if(Pick(new Rect(split+22,listTop,rw-22,44),"RR_FB_Browse".Translate()+"   ›",true))
                    OpenFeats(row);
                if(row.current!=""){
                    FeatureArt.Draw(FeatureArt.FeatIcon(row.current),split+24,listTop+62,56);
                    TextAt(split+94,listTop+62,rw-88,56,row.current,Gold,TextAnchor.MiddleLeft,true);
                    Paragraph(new Rect(split+24,listTop+125,rw-24,h-listTop-130),FeatDescription(row.current),Light);
                }
                row.options=Array.Empty<string>();
            }
            if(spell && row.options.Length>10){
                row.options=SearchSpells(row.options,new Rect(split+20,listTop,rw-8,30),ref grantFilter,ref optionScroll);
                listTop+=39;
                if(row.options.Length==0)TextAt(split+20,listTop,rw-12,34,"No matching spells",Theme.Muted);
            }
            var entries=new Rect[row.options.Length];
            void List(bool draw){
                float y=0;
                for(int j=0;j<entries.Length;j++){
                    string v=row.options[j],title=v,description;
                    bool skill=Progression.Skills.Contains(v);
                    bool enabled=true;
                    int icon=FeatureArt.FeatIcon(v);
                    if(spell){
                        var page=OriginComp.Pages[SpellLists.Index(v)];
                        title=page.name;description=page.detail;icon=page.icon;
                    }else if(row.id is Progression.LandKey or Progression.VestigeKey){
                        title=Progression.GroupLabel(row.id,v);
                        description=Progression.GroupDetail(row.id,v);
                        icon=FeatureArt.Book;
                    }else if(row.id is Progression.AdeptKey or Progression.EnergyA or Progression.EnergyB){
                        bool adept=row.id==Progression.AdeptKey;
                        icon=FeatureArt.FeatIcon(adept?"Elemental Adept":"Boon of Energy Resistance");
                        description=row.current==Progression.LegacyElements?
                            "Choosing an element replaces your legacy protection or penetration against all five elements.":
                            adept?"Ignore resistance to this damage type. Immunity still applies.":"Take half damage from this element. Choose two different elements.";
                    }else if(row.id.EndsWith(" · List")){
                        icon=FeatureArt.Book;description="Choose two cantrips and one rank 1 spell from this list.";
                    }else if(row.id.EndsWith(" · Ability")){
                        icon=FeatureArt.ASI;description="Use this ability for your Magic Initiate spells.";
                    }else if(score){
                        int a=Array.IndexOf(Progression.Abilities,v);
                        int before=comp.ChoiceScore(d,a)-(row.current==v?1:0);
                        enabled=before<d.AllocationCap(a);
                        title=v+"    "+before+(enabled?"   →   "+(before+1):"   ·   At limit");
                        description=enabled?ScorePreview(a,before,row.id=="Score Resilient"):"Choose another score or return to the feat list.";
                        icon=FeatureArt.ASI;
                    }else if(skill)description=null;
                    else{
                        var f=ClassCatalog.Choice(v);
                        if(Progression.Styles.Contains(v))icon=FeatureArt.Style;
                        description=ClassCatalog.Feats.Contains(v)?FeatDescription(v):Stats(f);
                    }
                    if(!draw)entries[j]=new Rect(0,y,rw-20,0);
                    if(skill?TrainingItem(ref entries[j],d,v,row.expertise,row.current==v,row.current):
                        Item(ref entries[j],icon,title,description,row.current==v,enabled)){
                        ApplyGrant(row,v);
                        break;
                    }
                    y+=entries[j].height+3;
                }
            }
            if(entries.Length>0){
                List(false);
                Widgets.BeginScrollView(new Rect(split+20,listTop,rw,h-listTop-2),ref optionScroll,new Rect(0,0,rw-18,entries.Last().yMax));
                try{List(true);}finally{Widgets.EndScrollView();}
            }
        }finally{Widgets.EndGroup();}
        float fy=rect.height-70;
        Rule(43,fy-8,w);
        if(Pick(new Rect(65,fy,94,40),revising?"Cancel":"‹  Back",false)){
            if(revising)Close();else choiceDraft=null;
            return;
        }
        if(revising && Pick(new Rect(163,fy,135,40),"Refund ASI",false,"Return all freely allocated points to the attribute sheet after confirming.")){
            d.RefundScores();error="Allocated points returned to your draft.";
        }
        bool locked=revising&&!comp.CanRetrain;
        bool cappedChoice=row.id.StartsWith("Score ") && row.current=="" && row.options.All(v=>{
            int a=Array.IndexOf(Progression.Abilities,v);
            return comp.ChoiceScore(d,a)>=d.AllocationCap(a);
        });
        string status=cappedChoice?"At limit. Choose another feat.":locked?"Undraft and leave combat for 60 seconds.":error!=""?error:pending!=null?"Choose "+pending.label:
            "RR_TrainPoints".Translate(d.Points).ToString();
        TextAt(304,fy,rect.width-570,40,status,error!=""?Gold:Theme.Muted,Right);
        TooltipHandler.TipRegion(new Rect(304,fy,rect.width-570,40),DisplayText.Get(status));
        if(Pick(new Rect(rect.width-253,fy,211,40),revising?"Apply changes":TakeLabel,true,"",!locked && pending==null)){
            if(FinishDraft(d)){choicesSaved?.Invoke();Close();}
            else if(!Planning && !Rebuilding && (revising || !comp.HasRecruitRebuild))error="Check ability caps and earlier training prerequisites.";
        }
    }
}
