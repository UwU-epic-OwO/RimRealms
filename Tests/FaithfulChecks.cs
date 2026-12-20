using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void FaithfulChecks(Action<bool,string> check,Action<string> log){
        check(DragonRiding.Available && Caster.Spawned && !Caster.Downed && Caster.Awake() &&
            Caster.IsFreeColonist && !Caster.InMentalState,"An awake colony paladin can call a Giddy-Up steed");
        var old=(build,spells,toLearn,unprepared,spellBuild,spellLevel,sources);
        try{
            build=new Progression{XP=355000};
            spells=new SpellState();
            toLearn=unprepared=null;
            for(int level=1;level<=5;level++){
                const PathClass c=PathClass.Paladin;
                string training=build.NeedsTraining(c)?build.AvailableTrainings(c).First():"";
                if(!build.Take(c,training,"",level==3?"Oath of Vengeance":""))
                    throw new InvalidOperationException("Paladin training "+level);
            }
            Invalidate();
            var action=MartialMagicActions().Single(a=>a.Id=="faithfulSteed");
            check(action.Disabled==null,"Faithful Steed ready · "+(action.Disabled??"free call"));
            var freeCell=GenRadial.RadialCellsAround(Caster.Position,9,false).First(c=>
                !Caster.Position.InHorDistOf(c,3) && CallAim("findSteed",c));
            var stats=(PowerFactor("MoveSpeed"),PowerFactor("CarryingCapacity"),SlotsLeft(2));
            action.Use();
            var horse=Spirit("steed");
            check(horse?.Spawned==true && horse.Faction==Faction.OfPlayer && horse.CallLifetime>SlotDay &&
                horse.training?.HasLearned(TrainableDefOf.Tameness)==true,"Faithful Steed creates one trained spirit horse");
            check(stats==(PowerFactor("MoveSpeed"),PowerFactor("CarryingCapacity"),SlotsLeft(2)) &&
                steedCallDue==PowerTick+SlotDay,"Free daily call grants no additional rider modifiers");
            // Even when the free daily call recovers, the active horse owns this bond.
            int due=steedCallDue;
            steedCallDue=0;
            action.Use();
            check(Spirit("steed")==horse && spiritsBound.Count(p=>p.SpiritId=="steed")==1 &&
                SteedProblem(out _)!=null && !CallAim("findSteed",freeCell),"Faithful Steed and Find Steed share one bond");
            steedCallDue=due;
            log("Bound horse "+horse.LabelShort+" · "+horse.ContractSummary);
        }finally{
            (build,spells,toLearn,unprepared,spellBuild,spellLevel,sources)=old;
            Invalidate();
        }
    }
}
