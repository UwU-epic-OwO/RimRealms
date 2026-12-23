using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeIllness(Action<bool,string> check){
        var o=RimDndMod.Settings;
        var old=o.Copy();
        var history=SaveHistory.Current;
        var rows=history.Rows;
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
        Rand.PushState(2087);
        try{
            o.mode=WorldMode.Living;
            o.legacySaves=o.showSaveHistory=o.outbreakSaves=o.woundSaves=o.foodSaves=true;
            o.showSaveText=false;
            history.Rows=new();
            GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,5),Caster.Map);
            var set=p.health.hediffSet;
            void Clear(HediffDef type){
                if(set.GetFirstHediffOfDef(type) is Hediff h)p.health.RemoveHediff(h);
            }
            bool Passed(int dc){
                var roll=history.Rows.Last();
                if(roll.ability!=Ability.CON || roll.dc!=dc || roll.targetId!=p.thingIDNumber)
                    throw new Exception("Unexpected illness roll "+roll.effect);
                return roll.Passed;
            }
            var worker=(IncidentWorker_Disease)DefDatabase<IncidentDef>.GetNamed("Disease_Flu").Worker;
            var flu=worker.def.diseaseIncident;
            bool saved=false,failed=false,valid=true;
            for(int i=0;i<40 && !(saved && failed);i++){
                history.Rows.Clear();
                var sick=worker.ApplyToPawns(new[]{p},out string blocked);
                if(history.Rows.Count==0)break;
                bool pass=Passed(16);
                valid&=set.HasHediff(flu)!=pass && sick.Contains(p)!=pass;
                if(pass){
                    saved=true;
                    valid&=blocked.Contains(p.LabelShort) && !blocked.Contains("RR_ResistedOutbreak");
                }else{
                    failed=true;
                    int count=history.Rows.Count;
                    worker.ApplyToPawns(new[]{p},out _);
                    valid&=history.Rows.Count==count;
                }
                Clear(flu);
            }
            check(valid && saved && failed,"Outbreak DC 16, all-saved summary, existing flu and failed save");
            history.Rows.Clear();
            o.outbreakSaves=false;
            worker.ApplyToPawns(new[]{p},out _);
            check(set.HasHediff(flu) && history.Rows.Count==0,"Outbreak opt-out");
            Clear(flu);

            var injury=p.health.AddHediff(HediffDefOf.Cut,p.RaceProps.body.corePart);
            injury.Severity=12;
            var infect=((HediffWithComps)injury).comps.First(h=>h is HediffComp_Infecter ||
                h.GetType().FullName=="CombatExtended.HediffComp_InfecterCE");
            bool ce=infect is not HediffComp_Infecter;
            var countdown=AccessTools.Field(infect.GetType(),ce?"_ticksUntilInfect":"ticksUntilInfect");
            var triggered=ce?AccessTools.Field(infect.GetType(),"_alreadyCausedInfection"):null;
            injury.ageTicks=30000;
            var infection=HediffDefOf.WoundInfection;
            saved=failed=false;valid=true;
            for(int i=0;i<50 && !(saved && failed);i++){
                history.Rows.Clear();
                if(ce){
                    triggered.SetValue(infect,false);
                    AccessTools.Field(infect.GetType(),"_infectionModifier").SetValue(infect,6f);
                }
                countdown.SetValue(infect,1);
                float delta=0;
                infect.CompPostTickInterval(ref delta,1);
                if(history.Rows.Count==0)continue;
                bool pass=Passed(14);
                valid&=set.HasHediff(infection)!=pass && (int)countdown.GetValue(infect)==(ce?-1:pass?-3:-4) &&
                    (!ce || (bool)triggered.GetValue(infect)!=pass);
                int count=history.Rows.Count;
                infect.CompPostTickInterval(ref delta,60000);
                valid&=history.Rows.Count==count;
                saved|=pass;failed|=!pass;
                Clear(infection);
            }
            check(valid && saved && failed,"Delayed wound DC 14, terminal states and no retry "+infect.GetType().Name);
            p.health.RemoveHediff(injury);

            void Eat(){
                var food=ThingMaker.MakeThing(ThingDef.Named("MealSimple"));
                food.TryGetComp<CompFoodPoisonable>().SetPoisoned(FoodPoisonCause.FilthyKitchen);
                food.Ingested(p,.9f);
            }
            var poison=HediffDefOf.FoodPoisoning;
            saved=failed=false;valid=true;
            for(int i=0;i<40 && !(saved && failed);i++){
                history.Rows.Clear();
                Eat();
                if(history.Rows.Count==0)continue;
                bool pass=Passed(12);
                valid&=set.HasHediff(poison)!=pass;
                if(!pass){
                    history.Rows.Clear();
                    Eat();
                    valid&=history.Rows.Count==0;
                }
                saved|=pass;failed|=!pass;
                Clear(poison);
            }
            check(valid && saved && failed,"Contaminated meal DC 12 and existing poisoning");
            history.Rows.Clear();
            var direct=ThingMaker.MakeThing(ThingDef.Named("MealSimple"));
            FoodUtility.AddFoodPoisoningHediff(p,direct,FoodPoisonCause.FilthyKitchen);
            check(set.HasHediff(poison) && history.Rows.Count==0,"Direct scripted food poisoning bypasses meal hook");
        }finally{
            history.Rows=rows;o.Use(old);
            if(!p.Destroyed)p.Destroy();
            Rand.PopState();
        }
    }
}
