using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

internal sealed partial class ChoiceMenu
{
    internal FloatMenuOption[] SupplyRows=>items;
}

public sealed partial class OriginComp
{
    internal MagicSupply CastBerries(Action<bool,string> check){
        const string id="goodberry";
        build=AdventurerDraft(PathClass.Druid,3,false,Enumerable.Repeat(12,6).ToArray());
        spells=new SpellState();usedCharges=null;divineReady=null;toLearn=new();policies=new();
        unprepared=new(Pages.Select(page=>page.id));Invalidate();ResetPreparation();
        int index=SpellLists.Index(id);
        check(PlanFor(index).Fit(index,true),"Prepare Goodberry");
        unprepared.Remove(id);
        var cell=Arrivals(Caster.Position,5,false).First(c=>!c.GetThingList(Caster.Map).Any() && GroundTarget(id,c));
        int before=SlotsLeft(1);
        check(BeginGround(id,1,cell) && ReleaseSpell() && SlotsLeft(1)==before-1,"One rank 1 cast");
        return cell.GetThingList(Caster.Map).OfType<MagicSupply>().Single(t=>t.Berry);
    }
}

// Run -rrgoodberry in a disposable autostart colony with two awake colonists.
public sealed class GoodberryChecks : GameComponent
{
    public GoodberryChecks(Game game){}
    int frame;
    Pawn actor;
    MagicSupply berries;
    Hediff wound;
    string Dir=>GenFilePaths.SaveDataFolderPath;
    void Report(string line)=>File.AppendAllText(Path.Combine(Dir,"goodberry.txt"),line+"\n");
    void Check(bool ok,string label){if(!ok)throw new Exception(label);Report("OK "+label);}
    public override void GameComponentUpdate(){
        if(!GenCommandLine.CommandLineArgPassed("rrgoodberry") || Current.ProgramState!=ProgramState.Playing)return;
        Find.TickManager.Pause();
        try{
            if(++frame==12)Setup();
            if(frame==20)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Drafted.png"));
            if(frame==24)((Command_Action)MagicSupply.Carried(actor).Single()).action();
            if(frame==30)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Items.png"));
            if(frame==36)Eat();
            if(frame==44){
                foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error))Report("Engine error "+msg.text);
                Report("PASS");
                Application.Quit();
            }
        }catch(Exception e){Report("FAIL "+e);Application.Quit();}
    }
    void Finish(string job){
        int i=0;
        while(actor.CurJobDef?.defName==job && i++<1200)Find.TickManager.DoSingleTick();
        Check(i>0 && i<=1200,"Run "+job);
    }
    void Setup(){
        bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
        actor=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>!p.Downed && p.Awake() && p.drafter!=null &&
            !p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && !p.WorkTagIsDisabled(WorkTags.Violent));
        actor.drafter.Drafted=true;
        actor.jobs.StopAll();
        actor.stances.SetStance(new Stance_Mobile());
        Check(!MagicSupply.Carried(actor).Any(),"No empty command");
        berries=actor.GetComp<OriginComp>().CastBerries(Check);
        Check(berries.stackCount==10 && berries.IngestibleNow && berries.TryGetComp<CompRottable>()!=null &&
            Math.Abs(berries.GetStatValue(StatDefOf.Nutrition)-.8f)<.001f,"Ten perishable berries, 0.8 nutrition each");
        var rot=berries.TryGetComp<CompRottable>();
        Check(rot.TicksUntilRotAtTemp(21f)==60000 && rot.TicksUntilRotAtTemp(-5f)>60000,"Room temperature and frozen storage");
        Check(berries.def.label==(zh?"神莓":"goodberry") && "RR_CombatItems".Translate().ToString()==(zh?"战斗物品":"Combat items"),"Language");
        Check(DefDatabase<ThingDef>.AllDefs.Where(d=>d.thingClass==typeof(MagicSupply)).All(d=>
            PawnUtility.CanPickUp(actor,d) && PawnUtility.GetMaxAllowedToPickUp(actor,d)>=10),"Home pickup for all supplies");
        var pickup=JobMaker.MakeJob(JobDefOf.TakeInventory,berries);
        pickup.count=10;pickup.checkEncumbrance=true;
        actor.jobs.TryTakeOrderedJob(pickup);
        Finish("TakeInventory");
        Check(berries.InBag(actor),"Packed stack");
        foreach(var id in new[]{"RR_PotionHealing","RR_ScrollLight"}){
            var supply=ThingMaker.MakeThing(ThingDef.Named(id));
            supply.stackCount=2;
            Check(actor.inventory.innerContainer.TryAdd(supply),"Pack "+id);
        }
        wound=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"),actor,actor.RaceProps.body.corePart);
        wound.Severity=6;
        actor.health.AddHediff(wound);
        actor.needs.food.CurLevel=.08f;
        CameraJumper.TryJump(actor);
        Find.Selector.ClearSelection();
        Find.Selector.Select(actor);
    }
    void Eat(){
        var menu=Find.WindowStack.WindowOfType<ChoiceMenu>();
        var rows=menu.SupplyRows;
        Check(rows.Length==5 && rows.Count(r=>r.Label.Contains("×10"))==2 && rows.Count(r=>r.Label.Contains("×2"))==3,
            "One menu with eat, feed, drink, administer and read");
        string eat="RR_EatGoodberry".Translate(berries.def.LabelCap);
        var row=rows.Single(r=>r.Label.StartsWith(eat));
        Check(!row.Disabled && row.action!=null,"Manual eating on an existing save");
        menu.Close(false);
        float before=wound.Severity;
        row.action();
        Finish("RR_UseSupply");
        float heal=OriginComp.BodyMultiplierFor(actor);
        Check(berries.stackCount==9 && Math.Abs(actor.needs.food.CurLevel-.88f)<.02f &&
            Math.Abs(before-wound.Severity-heal)<.05f,"Quick use consumes one, feeds and heals once");
        before=wound.Severity;
        float nutrition=berries.Ingested(actor,2f);
        Check(berries.stackCount==8 && Math.Abs(nutrition-.8f)<.001f &&
            Math.Abs(before-wound.Severity-heal)<.01f,"Ordinary eating consumes and heals once");
        var ally=actor.Map.mapPawns.FreeColonistsSpawned.First(p=>p!=actor && p.Awake() && !p.Downed);
        ally.drafter.Drafted=true;
        ally.needs.food.CurLevel=.08f;
        berries.Order(actor,ally);
        Finish("RR_UseSupply");
        Check(berries.stackCount==7 && Math.Abs(ally.needs.food.CurLevel-.88f)<.03f,"Feed a hungry ally");
        var potion=actor.inventory.innerContainer.OfType<MagicSupply>().Single(t=>t.Id=="RR_PotionHealing");
        potion.Order(actor,actor);
        Finish("RR_UseSupply");
        Check(potion.stackCount==1 && !actor.health.hediffSet.hediffs.Contains(wound),"Potion available after eating");
        actor.needs.food.CurLevel=.08f;
        berries.Order(actor,actor);
        Find.TickManager.DoSingleTick();
        Check(actor.CurJobDef?.defName=="RR_UseSupply","Healthy colonist can eat while hungry");
        actor.jobs.StopAll();
        Check(berries.stackCount==7 && actor.needs.food.CurLevel<.1f,"Interrupting preserves the stack");
        actor.drafter.Drafted=false;
        Check(MagicSupply.Carried(actor).Count()==5,"Undrafted commands retained");
        actor.drafter.Drafted=true;
        berries.SplitOff(6).Destroy();
        berries.Order(actor,actor);
        Finish("RR_UseSupply");
        Check(berries.Destroyed && !berries.InBag(actor) && Math.Abs(actor.needs.food.CurLevel-.88f)<.02f,
            "Last berry removed from inventory");
    }
}
