using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed class ArcanePart : ThingWithComps { }

// Offer individual examples only through these explicit merchant inventories.
public sealed class ArcaneStock : StockGenerator
{
    bool settlement;
    public override void ResolveReferences(TraderKindDef trader){
        base.ResolveReferences(trader);
        settlement=trader.defName.StartsWith("Base_",StringComparison.Ordinal);
    }
    public override bool HandlesThingDef(ThingDef def)=>def.GetCompProperties<SampleProperties>()!=null;
    public override Tradeability TradeabilityFor(ThingDef def)=>HandlesThingDef(def)?Tradeability.All:Tradeability.None;
    public override IEnumerable<Thing> GenerateThings(PlanetTile tile,Faction faction=null){
        var orders=Current.Game.GetComponent<SupplyOrder>();
        var example=orders.NextSample(settlement?tile.tileId:-1);
        var parts=ThingMaker.MakeThing(ThingDef.Named(GuildLedger.Part));
        parts.stackCount=Rand.RangeInclusive(1,2)+(example==null?1:0);
        yield return parts;
        if(example!=null)yield return GuildGoods.Create(example.defName);
    }
}

// Independent of quest stages and faction hostility. The quote belongs to the colony.
public sealed class SupplyOrder : GameComponent
{
    public SupplyOrder(Game game){}
    internal ThingDef product;
    internal int due,price,count;
    bool announced;
    Dictionary<int,int> rotations=new();
    internal ThingDef NextSample(int key){
        rotations.TryGetValue(key,out int cursor);
        var samples=Discoveries.Samples;
        for(int i=0;i<samples.Length;i++){
            int index=(cursor+i)%samples.Length;
            var def=samples[index];
            if(def.defName==GuildLedger.Part || Discoveries.Known(def))continue;
            rotations[key]=(index+1)%samples.Length;
            return def;
        }
        return null;
    }
    public override void ExposeData(){
        Scribe_Collections.Look(ref rotations,"rrSupplierRotations",LookMode.Value,LookMode.Value);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)rotations??=new();
        Scribe_Defs.Look(ref product,"rrSupplyProduct");
        Scribe_Values.Look(ref due,"rrSupplyDue");
        Scribe_Values.Look(ref price,"rrSupplyPrice");
        Scribe_Values.Look(ref count,"rrSupplyCount");
        Scribe_Values.Look(ref announced,"rrSupplyLetter");
    }
    public override void GameComponentTick(){
        if(product==null || announced || GuildLedger.Now<due)return;
        announced=true;
        Find.LetterStack.ReceiveLetter("RR_OrderReady".Translate(), "RR_OrderNotice".Translate(Quote()), LetterDefOf.PositiveEvent);
    }
    static int Quantity(ThingDef def)=>def.defName=="RR_ArcaneComponent"?2:1;
    static int Price(ThingDef def)=>(int)Math.Ceiling(1.5*Quantity(def)*def.BaseMarketValue);
    string Quote()=>product==null?"":"RR_OrderQuote".Translate(product.LabelCap,count,price);
    internal bool Place(ThingDef def){
        if(product!=null || def.GetCompProperties<SampleProperties>()==null)return false;
        product=def;
        count=Quantity(def);
        price=Price(def);
        due=GuildLedger.Now+7*60000;
        announced=false;
        return true;
    }
    internal bool Collect(Thing board){
        if(!GuildAccess.Usable(board) || product==null || GuildLedger.Now<due)return false;
        var map=board.Map;
        var stacks=map.listerThings.ThingsOfDef(ThingDefOf.Silver)
            .Where(s=>s.Position.InHorDistOf(board.Position,5) && !s.Position.Fogged(map) && !s.IsForbidden(Faction.OfPlayer) &&
                !map.reservationManager.IsReserved(s) && map.reachability.CanReach(board.Position,s,PathEndMode.Touch,
                TraverseParms.For(TraverseMode.PassDoors,Danger.Deadly)))
            .OrderBy(s=>s.Position.DistanceToSquared(board.Position)).ToList();
        if(stacks.Sum(s=>s.stackCount)<price)return false;
        var item=GuildGoods.Create(product.defName);
        item.stackCount=count;
        if(!GenPlace.TryPlaceThing(item,board.Position,map,ThingPlaceMode.Near))return false;
        int left=price;
        product=null;
        foreach(var stack in stacks){
            int payment=Math.Min(left,stack.stackCount);
            stack.SplitOff(payment).Destroy();
            left-=payment;
            if(left==0)break;
        }
        return true;
    }
    internal Command_Action Command(Thing board){
        int remaining=due-GuildLedger.Now;
        string status=product==null?"RR_OrderSupplies".Translate():remaining>0?remaining.ToStringTicksToPeriod():"RR_OrderReady".Translate();
        return new Command_Action{defaultLabel=status,defaultDesc=Quote()+"\n"+"RR_OrderHelp".Translate(),groupable=false,
            icon=(product??ThingDef.Named("RR_ArcaneComponent")).uiIcon,action=()=>Menu(board)};
    }
    void Menu(Thing board){
        if(!GuildAccess.Usable(board))return;
        var options=new List<FloatMenuOption>();
        if(product==null){
            foreach(var def in Discoveries.Samples){

                string quote="RR_OrderQuote".Translate(def.LabelCap,Quantity(def),Price(def));
                string study=(Discoveries.Known(def)?"RR_Studied":"RR_NotStudied").Translate(Discoveries.Project(def).LabelCap);
                options.Add(new FloatMenuOption(quote+" · "+study,()=>Find.WindowStack.Add(
                    Dialog_MessageBox.CreateConfirmation(quote+"\n\n"+"RR_OrderHelp".Translate(),()=>{
                        if(GuildAccess.Usable(board))Place(def);
                    }))){tooltip=new TipSignal(def.description)});
            }
        }else{
            int deadline=due;
            var chosen=product;
            options.Add(new FloatMenuOption("RR_Collect".Translate(Quote()),GuildLedger.Now<due?null:()=>{
                if(chosen!=product || deadline!=due || !Collect(board))
                    Messages.Message("RR_OrderBlocked".Translate(),board,MessageTypeDefOf.RejectInput);
            }));
            options.Add(new FloatMenuOption("RR_CancelSupply".Translate(),()=>Find.WindowStack.Add(
                Dialog_MessageBox.CreateConfirmation("RR_LoseWait".Translate(),()=>{
                    if(chosen==product && deadline==due)product=null;
                }))));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}
