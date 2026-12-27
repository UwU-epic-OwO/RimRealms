using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;
using UnityEngine;

namespace RimDND;

public sealed partial class OriginComp
{
    // Persist names, so removing an optional item mod during the warmup simply cancels the wish.
    string wishItem,wishStuff,wishProject;
    int wishCount=1;
    QualityCategory wishQuality;
    Pawn wishPatient;
    void ExposeWish(){
        Scribe_Values.Look(ref wishItem,"rrWishItem");
        Scribe_Values.Look(ref wishStuff,"rrWishStuff");
        Scribe_Values.Look(ref wishCount,"rrWishCount",1);
        Scribe_Values.Look(ref wishQuality,"rrWishQuality");
        Scribe_Values.Look(ref wishProject,"rrWishProject");
        Scribe_References.Look(ref wishPatient,"rrWishPatient");
    }
    internal static bool Wishable(ThingDef d,bool relic){
        if(d==null || d.category!=ThingCategory.Item || !d.EverHaulable || d.destroyOnDrop ||
            d.thingClass==null || d.thingClass.IsAbstract || d.IsCorpse || d.stackLimit<1 ||
            d.tradeability==Tradeability.None || d.HasModExtension<GuildReward>() || d.thingClass==typeof(MagicSupply) || d.thingClass==typeof(ArcanePart) || WorkshopRunes.IsOrdinary(d.defName))return false;
        // Avoid quest containers, books with required content, genepacks and other stateful subclasses.
        if(d.thingClass!=typeof(Thing) && d.thingClass!=typeof(ThingWithComps) &&
           d.thingClass!=typeof(Apparel) && d.thingClass!=typeof(Medicine))return false;
        if(d.MadeFromStuff && !GenStuff.AllowedStuffsFor(d).Any())return false;
        if(relic)return d.IsWeapon && d.equipmentType==EquipmentType.Primary && d.HasComp(typeof(CompQuality)) &&
            d.HasComp(typeof(CompEquippable)) && d.thingClass==typeof(ThingWithComps);
        return true;
    }
    static long YouthFloor(Pawn p)=>Math.Max(25*3600000L,p.ageTracker.AdultMinAgeTicks);
    bool YouthCandidate(Pawn p)=>Friendly(p) && p.IsFreeNonSlaveColonist && p.ageTracker.AgeBiologicalYears>25 && p.ageTracker.AgeBiologicalTicks>YouthFloor(p) &&
        p.RaceProps.Humanlike && p.GetComp<OriginComp>()?.HasForm!=true;
    void ChooseYouth(){
        var choices=Caster.Map.mapPawns.FreeColonistsSpawned.Where(YouthCandidate).Select(p=>
            new FloatMenuOption(DisplayText.Get($"{p.LabelShort} · {p.ageTracker.AgeBiologicalYears} → {Math.Max(YouthFloor(p)/3600000,p.ageTracker.AgeBiologicalYears-20)} years"),
                ()=>RequestWish(6,patient:p))).ToList();
        if(choices.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(choices));
        else Messages.Message(DisplayText.Get("No eligible adult over 25 on this map."),MessageTypeDefOf.RejectInput,false);
    }
    internal bool RequestWish(int choice,ThingDef item=null,ThingDef stuff=null,int count=1,
        QualityCategory quality=QualityCategory.Normal,Pawn patient=null,ResearchProjectDef project=null){
        if(CastingSpell || !Caster.Spawned || !SpellReady)return false;
        wishChoice=choice;wishItem=item?.defName;wishStuff=stuff?.defName;
        wishCount=count;wishQuality=quality;wishPatient=patient;wishProject=project?.defName;
        if(BeginSpell("wish",9,Caster))return true;
        wishPatient=null;
        return false;
    }
    bool TrySpecialWish(){
        if(wishChoice==5){
            var current=Find.ResearchManager.GetProject(null);
            if(current==null || current.defName!=wishProject || current.IsFinished || !current.CanStartNow)return false;
            Find.ResearchManager.FinishProject(current,false,Caster,true);
            return true;
        }
        if(wishChoice==6){
            var p=wishPatient;
            wishPatient=null;
            if(!YouthCandidate(p))return false;
            const long year=3600000L;
            p.ageTracker.AgeBiologicalTicks=Math.Max(YouthFloor(p),p.ageTracker.AgeBiologicalTicks-20*year);
            CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map);
            return true;
        }
        if(wishChoice is not (3 or 4) || wishItem==null)return false;
        var def=DefDatabase<ThingDef>.GetNamedSilentFail(wishItem);
        var stuff=wishStuff==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(wishStuff);
        return ManifestWish(def,stuff,wishCount,wishQuality,wishChoice==4);
    }
    bool ManifestWish(ThingDef def,ThingDef stuff,int count,QualityCategory quality,bool relic){
        if(!Caster.Spawned || !Wishable(def,relic) || count<1 || count>def.stackLimit || count>1 && def.tradeNeverGenerateStacked ||
            def.MadeFromStuff!=(stuff!=null) || stuff!=null && !GenStuff.AllowedStuffsFor(def).Contains(stuff) ||
            (relic?quality!=QualityCategory.Legendary || count!=1:quality<QualityCategory.Awful || quality>QualityCategory.Masterwork))return false;
        var map=Caster.Map;
        var landing=Arrivals(Caster.Position,relic?8:3,false)
            .Where(c=>!relic || c.DistanceToSquared(Caster.Position)>=16 && c.Walkable(map) &&
                Caster.CanReach(c,Verse.AI.PathEndMode.OnCell,Danger.Deadly))
            .DefaultIfEmpty(IntVec3.Invalid).First();
        if(!landing.IsValid || relic && Faction.OfAncientsHostile==null)return false;
        Thing gift=null;
        Pawn bearer=null;
        try{
            gift=ThingMaker.MakeThing(def,stuff);
            gift.stackCount=count;
            gift.TryGetComp<CompQuality>()?.SetQuality(quality,ArtGenerationContext.Outsider);
            if(!relic){
                if(!GenPlace.TryPlaceThing(gift,landing,map,ThingPlaceMode.Near))return false;
            }else{
                var faction=Faction.OfAncientsHostile;
                bearer=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.AncientSoldier,faction,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                    mustBeCapableOfViolence:true,allowPregnant:false,forceNoGear:true,forbidAnyTitle:true));
                if(bearer?.equipment==null || bearer.Downed || bearer.equipment.Primary!=null ||
                    !EquipmentUtility.CanEquip(gift,bearer,out _))return false;
                foreach(string apparel in new[]{"Apparel_Pants","Apparel_Duster"})
                    bearer.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named(apparel),ThingDefOf.Cloth));
                bearer.equipment.AddEquipment((ThingWithComps)gift);
                GenSpawn.Spawn(bearer,landing,map);
                LordMaker.MakeNewLord(faction,new LordJob_AssaultColony(faction,canKidnap:false,canSteal:false),map,new[]{bearer});
                Messages.Message(DisplayText.Get($"{bearer.LabelShort} has come to defend {gift.Label}."),bearer,MessageTypeDefOf.ThreatBig,false);
            }
            gift=null;
            bearer=null;
            return true;
        }catch(Exception ex){
            Log.Warning($"RimRealms could not grant {def.defName} · {ex.Message}");
            return false;
        }finally{
            if(bearer!=null && !bearer.Destroyed)bearer.Destroy();
            if(gift!=null && !gift.Destroyed && !gift.Spawned && gift.ParentHolder==null)gift.Destroy();
        }
    }
}

internal abstract class OracleWindow : Window
{
    readonly OriginComp reader;
    protected override float Margin=>0;
    protected OracleWindow(OriginComp reader){this.reader=reader;}
    public sealed override void DoWindowContents(Rect r){
        var font=Text.Font;var anchor=Text.Anchor;var color=GUI.color;bool wrap=Text.WordWrap;
        try{
            Text.Anchor=TextAnchor.UpperLeft;Text.WordWrap=true;GUI.color=Color.white;
            using var palette=reader.PawnStyle.Enter();
            reader.PawnStyle.Paint(r.size);
            ClassWindow.OverviewWash(new Rect(-40,0,r.width+80,r.height),new Color(.01f,.02f,.04f,.76f));
            Widgets.DrawBoxSolid(new Rect(23,23,r.width-46,118),new Color(.015f,.02f,.035f,.60f));
            Widgets.BeginGroup(r.ContractedBy(26));
            try{DrawOracle(new Rect(0,0,r.width-52,r.height-52));}
            finally{Widgets.EndGroup();}
        }finally{Text.Font=font;Text.Anchor=anchor;GUI.color=color;Text.WordWrap=wrap;}
    }
    protected abstract void DrawOracle(Rect r);
}

internal sealed class WishCatalogue : OracleWindow
{
    readonly OriginComp owner;
    readonly bool relic;
    readonly ThingDef[] all;
    ThingDef[] shown;
    ThingDef chosen,stuff;
    int quantity=1;
    QualityCategory quality=QualityCategory.Masterwork;
    string query="";
    Vector2 scroll;
    public override Vector2 InitialSize=>new(790,590);
    public WishCatalogue(OriginComp owner,bool relic):base(owner){
        this.owner=owner;this.relic=relic;
        forcePause=true;doCloseX=true;closeOnClickedOutside=true;absorbInputAroundWindow=true;
        shown=all=DefDatabase<ThingDef>.AllDefsListForReading.Where(d=>OriginComp.Wishable(d,relic)).OrderBy(d=>d.label).ToArray();
    }
    internal void SelectItem(ThingDef d){
        chosen=d;
        stuff=d.MadeFromStuff?GenStuff.AllowedStuffsFor(d).OrderByDescending(s=>s==ThingDefOf.Steel).FirstOrDefault():null;
        quantity=1;
    }
    protected override void DrawOracle(Rect r){
        float right=r.width*.54f,w=r.width-right;
        var gold=new Color(1f,.82f,.51f);
        Text.Font=GameFont.Medium;
        GUI.color=gold;
        Widgets.Label(new Rect(6,0,r.width-40,38),DisplayText.Get(relic?"Wish   ·   An artifact and its owner":"Wish   ·   An object of your choosing"));
        Text.Font=GameFont.Small;GUI.color=Color.white;
        var search=Widgets.TextField(new Rect(4,49,right-24,32),query,72);
        if(query!=search){
            query=search;scroll=Vector2.zero;
            shown=all.Where(d=>(d.label+" "+d.defName+" "+d.modContentPack?.Name).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            if(!shown.Contains(chosen))chosen=null;
        }
        Widgets.Label(new Rect(4,85,right,26),shown.Length+" "+DisplayText.Get("matches   ·   Search by item or mod"));
        float h=r.height-116;
        Widgets.BeginScrollView(new Rect(4,114,right-24,h),ref scroll,new Rect(0,0,right-45,shown.Length*42));
        try{
            for(int n=Math.Max(0,(int)(scroll.y/42)-1);n<shown.Length && n*42<scroll.y+h+42;n++){
                var d=shown[n];var row=new Rect(0,42*n,right-46,41);
                if(d==chosen)Widgets.DrawHighlightSelected(row);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.ThingIcon(new Rect(3,row.y+3,34,34),d);
                Widgets.Label(new Rect(46,row.y+8,row.width-49,26),d.LabelCap.ToString().Truncate(row.width-51));
                TooltipHandler.TipRegion(row,DisplayText.Get(d.LabelCap+" · "+d.modContentPack?.Name));
                if(Widgets.ButtonInvisible(row)){
                    SelectItem(d);
                }
            }
        }finally{Widgets.EndScrollView();}
        Widgets.DrawLineVertical(right-10,46,r.height-50);
        if(chosen==null){
            Widgets.Label(new Rect(right+10,70,w-20,180),DisplayText.Get(relic?
                "Choose a legendary weapon. A hostile ancient soldier arrives wielding it, 4–8 cells from you. Defeat the owner to claim the weapon.":
                "Choose a tradeable item to appear near you. You may ask for one stack. Special objects with quest or owner data are excluded."));
            return;
        }
        Widgets.ThingIcon(new Rect(right+8,52,62,62),chosen,stuff);
        GUI.color=gold;
        Widgets.Label(new Rect(right+78,55,w-85,60),chosen.LabelCap);
        GUI.color=Color.white;
        Widgets.Label(new Rect(right+8,125,w-12,48),DisplayText.Get(chosen.modContentPack?.Name??""));
        if(chosen.MadeFromStuff && Widgets.ButtonText(new Rect(right+8,180,w-16,36),DisplayText.Get("Material ·")+" "+(stuff?.LabelCap.ToString()??DisplayText.Get("Choose"))))
            Find.WindowStack.Add(ChoiceMenu.Create(GenStuff.AllowedStuffsFor(chosen).Select(s=>new FloatMenuOption(s.LabelCap,()=>stuff=s)).ToList()));
        if(!relic && chosen.HasComp(typeof(CompQuality)) && Widgets.ButtonText(new Rect(right+8,225,w-16,36),DisplayText.Get("Quality ·")+" "+quality.GetLabel()))
            Find.WindowStack.Add(ChoiceMenu.Create(Enum.GetValues(typeof(QualityCategory)).Cast<QualityCategory>().Where(q=>q<=QualityCategory.Masterwork)
                .Select(q=>new FloatMenuOption(q.GetLabel(),()=>quality=q)).ToList()));
        if(!relic && chosen.stackLimit>1 && !chosen.tradeNeverGenerateStacked)
            quantity=(int)Widgets.HorizontalSlider(new Rect(right+8,286,w-16,32),quantity,1,chosen.stackLimit,false,DisplayText.Get("Quantity ·")+" "+quantity,null,null,1);
        GUI.color=relic?new Color(1f,.64f,.42f):gold;
        Widgets.Label(new Rect(right+8,345,w-15,115),DisplayText.Get(relic?
            "Legendary · A hostile owner arrives armed with this weapon, 4–8 cells away. The ancient will attack your colony.":
            "The item appears near your caster. It contributes to colony wealth."));
        GUI.color=Color.white;
        if(Widgets.ButtonText(new Rect(right+8,r.height-54,w-16,44),DisplayText.Get(relic?"Summon armed owner · Rank 9":"Grant wish · Rank 9"))){
            if(owner.RequestWish(relic?4:3,chosen,stuff,quantity,relic?QualityCategory.Legendary:quality))Close();
            else Messages.Message(DisplayText.Get("The caster is no longer ready."),MessageTypeDefOf.RejectInput,false);
        }
    }
}
