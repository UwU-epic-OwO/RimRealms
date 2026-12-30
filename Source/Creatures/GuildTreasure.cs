using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class GuildStair
{
    static void PlaceChests(Map map,GuildFind manifest){
        if(manifest?.generated==true)return;
        var center=map.Center;
        var west=center+new IntVec3(-19,0,3);
        var east=center+new IntVec3(19,0,3);
        var north=center+new IntVec3(3,0,19);
        var legacy=manifest==null;
        string[] loot;
        if(legacy){
            var pool=new List<string>(GuildGoods.Tools){"RR_Holding","RR_EmberRune"};
            pool.Shuffle();
            loot=new[]{pool[0],pool[1],GuildGoods.Runes.RandomElement()};
        }else loot=new[]{manifest.primary,manifest.east,manifest.north};

        GuildChest Spawn(IntVec3 c,int i){
            var chest=(GuildChest)GenSpawn.Spawn(ThingDef.Named(i==2?"RR_GuildCache":"RR_GuildChest"),c,map);
            chest.loot=loot[i];
            if(!legacy){
                chest.slot=i switch{2=>ChestSlot.North,1=>ChestSlot.East,_=>manifest.target!=null?ChestSlot.Target:ChestSlot.Explore};
                chest.plan=manifest.plan;
                if(i==0){
                    chest.alternative=manifest.alternative;
                    chest.count=manifest.count;
                }
            }
            return chest;
        }
        Spawn(legacy?west:Landmark(map,manifest,west),0);
        bool mimic=SetupControls.BestiaryEncounters && RimDndMod.Settings.monsterSites && Rand.Chance(.35f) &&
            Bestiary.Entries.FirstOrDefault(e=>e.concept=="Mimic")?.Resolve(RimDndMod.Settings) is PawnKindDef kind &&
            BestiaryTrickComp.TryPlaceDisguise(kind,east,map,manifest);
        if(!mimic)Spawn(east,1);
        Spawn(north,2);
        if(!legacy){
            manifest.generated=true;
            Find.LetterStack.ReceiveLetter(manifest.Title,"RR_FindArrival".Translate(manifest.Clue,manifest.Prize),
                LetterDefOf.NeutralEvent,new TargetInfo(center+new IntVec3(0,0,-17),map));
        }
    }

    // Room furnishing has finished. Only use a vacant socket with a clear
    // approach from the stair, treating all traps as walls in either direction.
    static IntVec3 Landmark(Map map,GuildFind manifest,IntVec3 west){
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);
        int wing=At(8,-17).GetEdifice(map) is Building_Door?1:-1;
        var room=manifest.plan switch{
            CryptPlan.Aisles=>west,
            CryptPlan.Split=>At(0,-2),
            CryptPlan.Winding=>At(17*wing,-14),
            CryptPlan.Gatehouse=>At(-17*wing,1),
            CryptPlan.Cloister=>At(-17,17),
            CryptPlan.Foundry=>At(-2,1),
            CryptPlan.Ice=>At(17,17),
            CryptPlan.Toxic=>At(-2,18),
            CryptPlan.Volcanic=>At(-17,17),
            _=>west
        };
        var start=At(0,-17);
        var queue=new Queue<IntVec3>();
        var seen=new HashSet<IntVec3>{start};
        queue.Enqueue(start);
        while(queue.Count>0){
            var c=queue.Dequeue();
            foreach(var d in GenAdj.CardinalDirections){
                var p=c+d;
                if(seen.Contains(p) || !p.InBounds(map) || !p.Roofed(map) ||
                    !(p.Walkable(map) || p.GetEdifice(map) is Building_Door) ||
                    p.GetThingList(map).Any(t=>t is Building_Trap))continue;
                seen.Add(p);
                queue.Enqueue(p);
            }
        }
        var east=At(19,3);
        var north=At(3,19);
        bool Free(IntVec3 p)=>seen.Contains(p) && p!=east && p!=north &&
            !p.GetThingList(map).Any(t=>t is Building or Pawn || t.def.category==ThingCategory.Item);
        foreach(var origin in new[]{room,west}){
            foreach(var c in GenRadial.RadialCellsAround(origin,2.5f,true)){
                if(!Free(c) || !GenAdj.CardinalDirections.Any(d=>Free(c+d)))continue;
                manifest.westFallback=origin!=room;
                return c;
            }
        }
        // West is always reserved in CryptRooms. Remain reachable even if
        // a third-party decoration took an otherwise empty approach tile.
        manifest.westFallback=true;
        return west;
    }
}

internal enum ChestSlot { Legacy, Explore, Target, East, North }

public sealed partial class GuildChest
{
    internal ChestSlot slot;
    internal CryptPlan plan;
    internal int count=1;
    internal string alternative;
    internal string Other=>slot==ChestSlot.East?GuildLoot.Local(plan).a:alternative;

    void ExposeChoices(){
        Scribe_Values.Look(ref slot,"rrChestSlot");
        Scribe_Values.Look(ref plan,"rrChestLayout");
        Scribe_Values.Look(ref count,"rrChestCount",1);
        Scribe_Values.Look(ref alternative,"rrChestAlternative");
    }
    void Remember(string id){
        if(slot is ChestSlot.Legacy or ChestSlot.Target || slot==ChestSlot.East && id==Other)return;
        GuildLedger.CurrentLedger.RecordLoot(id,slot==ChestSlot.North);
    }
    internal ChestOffer Offer=>new(this,slot,plan,loot,Other,count);
    public override string GetInspectString()=> (base.GetInspectString()+"\n"+Offer.Inspect()).Trim();
    bool Release(bool second){
        bool supplies=second && slot==ChestSlot.East;
        if(!supplies && count==1){
            var item=GuildGoods.Create(second?Other:loot);
            item.stackCount=second?1:count;
            return GenPlace.TryPlaceThing(item,Position,Map,ThingPlaceMode.Near);
        }
        // Preflight empty cells for the whole lot, including two components.
        // A partial merge into another stack must never leave a retryable prize.
        var drops=new List<Thing>();
        void Pack(string id,int number){
            var def=ThingDef.Named(id);
            while(number>0){
                var item=ThingMaker.MakeThing(def);
                item.stackCount=Math.Min(number,def.stackLimit);
                drops.Add(item);
                number-=item.stackCount;
            }
        }
        if(supplies){
            var local=GuildLoot.Local(plan);
            Pack(local.a,local.n);
            Pack(local.b,local.m);
        }else Pack(loot,count);
        var spots=GenRadial.RadialCellsAround(Position,3f,false)
            .Where(c=>c.InBounds(Map) && c.Standable(Map) && !c.Fogged(Map) && c.GetThingList(Map).Count==0 &&
                GenSight.LineOfSight(Position,c,Map,true)).Take(drops.Count).ToArray();
        if(spots.Length==drops.Count){
            for(int i=0;i<drops.Count;i++){
                if(!GenPlace.TryPlaceThing(drops[i],spots[i],Map,ThingPlaceMode.Direct))break;
                if(i==drops.Count-1)return true;
            }
        }
        foreach(var item in drops)if(item.Spawned)item.Destroy();
        Messages.Message("RR_FindFull".Translate(),this,MessageTypeDefOf.RejectInput,false);
        return false;
    }
}

// Only the visible offer is shared. A decoy never owns loot or runs the payout code.
internal sealed class ChestOffer
{
    readonly Thing chest;
    readonly ChestSlot slot;
    readonly CryptPlan plan;
    readonly string loot,Other;
    readonly int count;
    internal ChestOffer(Thing chest,ChestSlot slot,CryptPlan plan,string loot,string other,int count=1){
        this.chest=chest;
        this.slot=slot;
        this.plan=plan;
        this.loot=loot;
        Other=other;
        this.count=count;
    }
    internal string Inspect(){
        if(slot==ChestSlot.Legacy || !chest.Spawned || chest.Position.Fogged(chest.Map) || loot==null)return null;
        var choice=Other==null?Prize(false):"RR_FindEither".Translate(Prize(false),Prize(true)).ToString();
        return choice+"\n"+"RR_FindStairs".Translate();
    }
    internal IEnumerable<FloatMenuOption> Options(Pawn pawn){
        bool Ready()=>chest.Spawned && pawn.Map==chest.Map && pawn.IsColonistPlayerControlled &&
            pawn.CanReserveAndReach(chest,PathEndMode.Touch,Danger.Deadly);
        if(!Ready())yield break;
        void Queue(string id){
            if(!Ready())return;
            var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_GuildUse"),chest);
            if(id!=null)job.thingDefToCarry=ThingDef.Named(id);
            pawn.jobs.TryTakeOrderedJob(job);
        }
        if(slot==ChestSlot.Legacy){
            yield return new FloatMenuOption((chest.def.defName=="RR_GuildCache"?"RR_GuildOpenCrate":"RR_OpenChest").Translate(),()=>Queue(null));
            yield break;
        }
        FloatMenuOption Order(bool second)=>new("RR_FindTake".Translate(Prize(second)),()=>Queue(second?Other:loot)){
            tooltip=new TipSignal(Describe(second))};
        yield return Order(false);
        if(Other!=null)yield return Order(true);
    }
    internal string Prize(bool second)=>second && slot==ChestSlot.East?GuildLoot.Materials(plan):
        GuildLoot.Label(second?Other:loot,second?1:count);
    string Describe(bool second){
        var def=ThingDef.Named(second?Other:loot);
        float mass=def.GetStatValueAbstract(StatDefOf.Mass)*(second?1:count);
        string text=def.description;
        if(second && slot==ChestSlot.East){
            var local=GuildLoot.Local(plan);
            var other=ThingDef.Named(local.b);
            mass=mass*local.n+other.GetStatValueAbstract(StatDefOf.Mass)*local.m;
            text=Bills(def)+"\n"+Bills(other);
        }else if(def.GetCompProperties<SampleProperties>()!=null){
            text+="\n"+(Discoveries.Known(def)?"RR_Studied":"RR_NotStudied").Translate(Discoveries.Project(def).LabelCap);
            if(def.defName==GuildLedger.Part)text+="\n"+Bills(def);
        }
        return "RR_FindWeight".Translate(mass.ToString("0.##"))+"\n"+text;
    }
    static string Bills(ThingDef def){
        var bills=DefDatabase<RecipeDef>.AllDefsListForReading.Where(r=>r.defName.StartsWith("RR_Make",StringComparison.Ordinal) &&
            r.ingredients?.Any(i=>i.filter.Allows(def))==true).Select(r=>r.LabelCap.ToString()).ToList();
        return def.LabelCap+" · "+(bills.Count>0?string.Join(", ",bills):def.description);
    }
}
