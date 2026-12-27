using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static class GuildGoods
{
    internal static readonly string[] Tools={"RR_Rod","RR_Pigments","RR_Oil","RR_Cleansing","RR_Mending","RR_Jug"};
    internal static readonly string[] Runes=GuildEnchantment.Runes.Select(d=>d.defName).Where(id=>id!="RR_EmberRune" && !WorkshopRunes.IsOrdinary(id)).ToArray();
    internal static Thing Create(string id){
        var item=ThingMaker.MakeThing(ThingDef.Named(id));
        return item is Building?item.MakeMinified():item;
    }
}

// The vanilla bill carries the original garment to the table. Leave it there for
// normal hauling, keeping its identity, quality, hit points, stuff and mod comps.
public sealed class Recipe_Cleanse : RecipeWorker
{
    public override void ConsumeIngredient(Thing ingredient,RecipeDef recipe,Map map){
        if(ingredient is Apparel garment && garment.WornByCorpse){
            garment.WornByCorpse=false;
            garment.Notify_ColorChanged();
        }
    }
}

public sealed class AlchemyJug : Building_WorkTable
{
    internal int ready;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref ready,"rrNextBatch");
    }
    public override void TickRare(){
        base.TickRare();
        Produce();
    }
    internal bool Produce(){
        if(!Spawned || Faction!=Faction.OfPlayer || GuildLedger.Now<ready || this.IsForbidden(Faction.OfPlayer) || this.IsBurning())return false;
        foreach(var entry in BillStack){
            if(entry is not Bill_Production bill || !bill.recipe.defName.StartsWith("RR_Pour") || !bill.ShouldDoNow())continue;
            var product=bill.recipe.products[0];
            var result=ThingMaker.MakeThing(product.thingDef);
            result.stackCount=product.count;
            if(!GenPlace.TryPlaceThing(result,Position,Map,ThingPlaceMode.Near))return false;
            ready=GuildLedger.Now+60000;
            bill.Notify_IterationCompleted(null,new List<Thing>());
            return true;
        }
        return false;
    }
    public override string GetInspectString()=>ready<=GuildLedger.Now?base.GetInspectString():
        (base.GetInspectString()+"\n"+"RR_JugWait".Translate((ready-GuildLedger.Now).ToStringTicksToPeriod())).Trim();
}

public sealed class MendingStone : Building
{
    internal int threshold=100;
    int next;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref threshold,"rrMendLimit",100);
        Scribe_Values.Look(ref next,"rrMending");
    }
    public override void TickRare(){
        base.TickRare();
        if(GuildLedger.Now<next)return;
        next=GuildLedger.Now+2500;
        Mend();
    }
    internal Thing Mend(){
        if(!Spawned || Faction!=Faction.OfPlayer || this.IsForbidden(Faction.OfPlayer))return null;
        Thing best=null;
        foreach(var c in GenRadial.RadialCellsAround(Position,4,true)){
            if(!c.InBounds(Map) || c.GetSlotGroup(Map)==null || !GenSight.LineOfSight(Position,c,Map,true))continue;
            foreach(var t in c.GetThingList(Map)){
                if(t.def.category!=ThingCategory.Item || !(t.def.IsWeapon || t is Apparel) ||
                    !t.def.useHitPoints || t.IsForbidden(Faction.OfPlayer) || t.IsBurning() ||
                    t.HitPoints*100>=threshold*t.MaxHitPoints || Map.reservationManager.IsReserved(t))continue;
                if(best==null || t.HitPoints*best.MaxHitPoints<best.HitPoints*t.MaxHitPoints)best=t;
            }
        }
        if(best!=null)best.HitPoints=System.Math.Min((threshold*best.MaxHitPoints+99)/100,best.HitPoints+3);
        return best;
    }
    public override void DrawExtraSelectionOverlays(){
        base.DrawExtraSelectionOverlays();
        GenDraw.DrawRadiusRing(Position,4);
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var gizmo in base.GetGizmos())yield return gizmo;
        yield return new Command_Action{icon=def.uiIcon,defaultLabel="RR_MendTo".Translate(threshold),
            defaultDesc=def.description,action=()=>Find.WindowStack.Add(new FloatMenu(
                new[]{55,75,90,100}.Select(n=>new FloatMenuOption("RR_MendTo".Translate(n),()=>threshold=n)).ToList()))};
    }
}
