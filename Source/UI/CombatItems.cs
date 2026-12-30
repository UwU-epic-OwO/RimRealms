using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class MagicSupply
{
    static IEnumerable<(Command_Action command,int count)> SupplyCommands(Pawn pawn){
        foreach(var group in pawn.inventory.innerContainer.OfType<MagicSupply>().GroupBy(s=>s.def)){
            var item=group.OrderByDescending(s=>s.TryGetComp<CompRottable>()?.RotProgress).First();
            int count=group.Sum(s=>s.stackCount);
            yield return (item.UseCommand(pawn,false),count);
            if(item.Medical)yield return (item.UseCommand(pawn,true),count);
        }
    }

    static Command_Action CombatItems(Pawn pawn)=>new(){
        groupable=false,icon=ThingDef.Named("RR_Holding").uiIcon,
        defaultLabel="RR_CombatItems".Translate(),
        defaultDesc="RR_CombatItemsDesc".Translate(pawn.LabelShortCap),
        action=()=>{
            if(!pawn.Drafted || !pawn.Spawned || pawn.inventory==null)return;
            var options=new List<FloatMenuOption>();
            foreach(var (cmd,count) in SupplyCommands(pawn)){
                options.Add(new FloatMenuOption(cmd.defaultLabel+"  ×"+count,cmd.Disabled?null:cmd.action){
                    tooltip=new TipSignal(cmd.Disabled?cmd.disabledReason.ToString():cmd.defaultDesc)
                });
            }
            if(options.Count==0)Reject();
            else Find.WindowStack.Add(ChoiceMenu.Create(options,"RR_CombatItems".Translate()+" · "+pawn.LabelShortCap));
        }
    };
}
