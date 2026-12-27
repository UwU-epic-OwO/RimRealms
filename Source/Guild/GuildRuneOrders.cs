using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

internal static class GuildRuneOrders
{
    static bool Loose(Thing t)=>t?.Spawned==true && !t.IsBurning() && !t.IsForbidden(Faction.OfPlayer);
    static string Text(string id)=>("RR_Gear_"+id).Translate();
    static void Reject(string reason)=>Messages.Message(Text(reason),MessageTypeDefOf.RejectInput,false);

    // Let the player choose the worker rather than automatically interrupting a
    // sleeper, doctor or drafted pawn. Worn equipment is handled by its owner.
    static bool Available(Pawn p,Thing reagent,Thing gear)=>p.IsColonistPlayerControlled && !p.Downed &&
        p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && Loose(reagent) && p.Map==reagent.Map &&
        p.CanReserveAndReach(reagent,PathEndMode.Touch,Danger.Some) &&
        (GuildEnchantment.Equipped(p,gear) || Loose(gear) && gear.Map==p.Map && p.CanReserveAndReach(gear,PathEndMode.Touch,Danger.Some));

    static void Order(Pawn p,Thing reagent,Thing gear,ThingDef output){
        if(!Available(p,reagent,gear)){Reject("Busy");return;}
        if(GuildEnchantment.Block(gear,reagent.def) is string reason){Reject(reason);return;}
        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed(output==null?"RR_GuildEngrave":"RR_GuildExtract"),reagent,gear);
        job.thingDefToCarry=output;
        job.count=1;
        p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
    }

    static void ChooseWorker(Thing reagent,Thing gear,ThingDef output){
        if(!Loose(gear) || !Loose(reagent)){Reject("Unavailable");return;}
        var options=gear.Map.mapPawns.FreeColonistsSpawned.Where(p=>Available(p,reagent,gear))
            .OrderBy(p=>p.Position.DistanceToSquared(reagent.Position))
            .Select(p=>new FloatMenuOption("RR_Gear_PickWorker".Translate(p.LabelShortCap,
                p.CurJob==null?"":p.jobs.curDriver?.GetReport()??""),()=>Order(p,reagent,gear,output))).ToList();
        if(options.Count==0)Reject("Busy");
        else Find.WindowStack.Add(new FloatMenu(options));
    }

    static IEnumerable<FloatMenuOption> Options(Thing gear,Thing reagent,Pawn owner=null){
        var c=gear.TryGetComp<GuildEnchantment>();
        if(GuildEnchantment.Block(gear,reagent.def) is string reason){
            if(owner==null)yield return new FloatMenuOption(reagent.LabelCap+" — "+Text(reason),null);
            yield break;
        }
        bool extract=reagent.def.defName==GuildEnchantment.Scroll;
        bool busy=owner!=null && !Available(owner,reagent,gear);
        foreach(var output in extract?new[]{c.Recover(false),c.Recover(true)}:new ThingDef[]{null}){
            if(extract && output==null)continue;
            string label=extract?"RR_Gear_Recover".Translate(output.LabelCap,gear.LabelCap):
                "RR_Gear_Apply".Translate(reagent.LabelCap,gear.LabelCap);
            void GiveOrder(){
                if(owner==null)ChooseWorker(reagent,gear,output);
                else Order(owner,reagent,gear,output);
            }
            yield return new FloatMenuOption(label+(busy?" — "+Text("Busy"):""),busy?null:GiveOrder){
                tooltip=new TipSignal((output??reagent.def).description)};
        }
    }
    internal static IEnumerable<FloatMenuOption> Worn(Pawn p,Thing reagent){
        var options=new List<FloatMenuOption>();
        if(p.equipment?.Primary is Thing w)options.AddRange(Options(w,reagent,p));
        if(p.apparel!=null)
            foreach(var gear in p.apparel.WornApparel)options.AddRange(Options(gear,reagent,p));
        if(options.Count==0)options.Add(new FloatMenuOption(Text("None"),null));
        return options;
    }
    static void Pick(Thing reagent,Thing gear){
        if(!Loose(reagent)){Reject("Unavailable");return;}
        if(gear is Pawn owner){
            Find.WindowStack.Add(new FloatMenu(Worn(owner,reagent).ToList()));
            return;
        }
        if(!Loose(gear)){Reject("Unavailable");return;}
        if(GuildEnchantment.Block(gear,reagent.def) is string reason){Reject(reason);return;}
        if(reagent.def.defName==GuildEnchantment.Scroll)
            Find.WindowStack.Add(new FloatMenu(Options(gear,reagent).ToList()));
        else ChooseWorker(reagent,gear,null);
    }
    internal static Command_Action Target(Thing reagent){
        bool extract=reagent.def.defName==GuildEnchantment.Scroll;
        var command=new Command_Action{defaultLabel=Text(extract?"Extract":"Enchant"),groupable=false,
            defaultDesc=reagent.def.description+"\n\n"+Text(extract?"ExtractHelp":"Pick"),icon=reagent.def.uiIcon,
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetPawns=true,canTargetItems=true,canTargetBuildings=true,canTargetLocations=false,
                mapObjectTargetsMustBeAutoAttackable=false,validator=t=>t.Map==reagent.Map &&
                    (t.Thing is Pawn p?p.IsColonistPlayerControlled:t.Thing?.def.category==ThingCategory.Item || t.Thing?.def.defName=="PassiveCooler" && t.Thing.Faction==Faction.OfPlayer)
            },t=>Pick(reagent,t.Thing))};
        if(!Loose(reagent))command.Disable(Text("Unavailable"));
        return command;
    }
    // Gizmos are queried on every repaint. Sort duplicate reagents and build
    // the detailed list only on a click, and recheck availability at that time.
    static IEnumerable<Thing> Supplies(Thing gear,bool extract,bool chooseNearest){
        var map=gear.Map;
        if(map==null)yield break;
        foreach(var def in GuildEnchantment.Runes){
            if((def.defName==GuildEnchantment.Scroll)!=extract)continue;
            if(gear is Building && !extract && def.defName!="RR_RuneRime")continue;
            var things=map.listerThings.ThingsOfDef(def);
            if(things.Count==0)continue;
            var reagent=chooseNearest?things.Where(Loose).OrderBy(r=>map.reservationManager.IsReserved(r))
                .ThenBy(r=>r.Position.DistanceToSquared(gear.Position)).FirstOrDefault():things.FirstOrDefault(Loose);
            if(reagent!=null)yield return reagent;
        }
    }
    internal static IEnumerable<Gizmo> Commands(Thing gear){
        if(!gear.Spawned)yield break;
        foreach(bool extract in new[]{false,true}){
            var first=Supplies(gear,extract,false).FirstOrDefault();
            if(first==null || extract && GuildEnchantment.Block(gear,first.def)!=null)continue;
            var command=new Command_Action{defaultLabel=Text(extract?"Extract":"Enchant"),groupable=false,
                defaultDesc=Text(extract?"ExtractHelp":"Choose"),icon=first.def.uiIcon,
                action=()=>{
                    var options=Supplies(gear,extract,true).SelectMany(r=>Options(gear,r)).ToList();
                    if(options.Count!=0)Find.WindowStack.Add(new FloatMenu(options));
                    else Reject("Unavailable");
                }};
            if(!Loose(gear) || gear.Map.reservationManager.IsReserved(gear))command.Disable(Text("Unavailable"));
            yield return command;
        }
    }
}
