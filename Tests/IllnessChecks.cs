using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Caller saves after the first pass, then selects the same pawn on reload.
    internal void ProbeWoundReload(bool reload,Action<bool,string> check){
        var o=RimDndMod.Settings;
        var old=o.Copy();
        var history=SaveHistory.Current;
        var rows=history.Rows;
        Rand.PushState(4813);
        try{
            o.mode=WorldMode.Living;
            o.showSaveHistory=o.legacySaves=o.woundSaves=true;
            o.showSaveText=false;
            history.Rows=new();
            var part=Caster.RaceProps.body.corePart;
            var health=Caster.health;
            var injury=reload?health.hediffSet.hediffs.First(h=>h.def==HediffDefOf.Cut && h.Part==part &&
                h.TryGetComp<HediffComp_TendDuration>()?.IsTended==true):health.AddHediff(HediffDefOf.Cut,part);
            var infect=((HediffWithComps)injury).comps.First(h=>h is HediffComp_Infecter ||
                h.GetType().FullName=="CombatExtended.HediffComp_InfecterCE");
            bool ce=infect is not HediffComp_Infecter;
            var countdown=AccessTools.Field(infect.GetType(),ce?"_ticksUntilInfect":"ticksUntilInfect");
            var triggered=ce?AccessTools.Field(infect.GetType(),"_alreadyCausedInfection"):null;
            float delta=0;
            if(!reload){
                injury.Severity=9;
                injury.ageTicks=30000;
                injury.Tended(.5f,1f);
                for(int i=0;i<150;i++){
                    history.Rows.Clear();
                    if(ce){
                        triggered.SetValue(infect,false);
                        AccessTools.Field(infect.GetType(),"_infectionModifier").SetValue(infect,10f);
                    }
                    countdown.SetValue(infect,1);
                    infect.CompPostTickInterval(ref delta,1);
                    if(history.Rows.Any(r=>r.dc==14 && r.Passed))break;
                    if(health.hediffSet.GetFirstHediffOfDef(HediffDefOf.WoundInfection) is Hediff h)
                        health.RemoveHediff(h);
                }
                check(history.Rows.Any(r=>r.dc==14 && r.Passed),"Tended wound resisted before save");
            }
            bool Terminal()=>(int)countdown.GetValue(infect)==(ce?-1:-3) &&
                (!ce || !(bool)triggered.GetValue(infect)) && !health.hediffSet.HasHediff(HediffDefOf.WoundInfection);
            check(Terminal() && injury.TryGetComp<HediffComp_TendDuration>().IsTended,
                "Tended wound terminal state reload="+reload);
            if(reload){
                infect.CompPostTickInterval(ref delta,60000);
                check(Terminal() && history.Rows.Count==0,"No infection retry after reload");
                health.RemoveHediff(injury);
            }
        }finally{
            history.Rows=rows;o.Use(old);Rand.PopState();
        }
    }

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
            o.outbreakSaves=true;
            var traveler=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
            var caravan=CaravanMaker.MakeCaravan(new[]{traveler},Faction.OfPlayer,Caster.Map.Tile,true);
            try{
                var immunity=traveler.health.immunity;
                immunity.TryAddImmunityRecord(flu,HediffDefOf.Cut);
                var record=immunity.ImmunityListForReading.First(r=>r.hediffDef==flu);
                record.immunity=.12f;
                bool mixed=false;
                for(int i=0;i<100 && !mixed;i++){
                    history.Rows.Clear();
                    var sick=worker.ApplyToPawns(new[]{p,traveler},out string report);
                    mixed=!traveler.Spawned && history.Rows.Any(r=>r.targetId==traveler.thingIDNumber && r.Passed) &&
                        sick.Count==1 && sick[0]==p && set.HasHediff(flu) && !traveler.health.hediffSet.HasHediff(flu) &&
                        report.Contains(traveler.LabelShort) && !report.Contains("\n\n");
                    Clear(flu);
                    if(traveler.health.hediffSet.GetFirstHediffOfDef(flu) is Hediff h)traveler.health.RemoveHediff(h);
                }
                check(mixed,"Mixed outbreak letter data, caravan save and no duplicate partial immunity credit");
                record.immunity=.7f;
                history.Rows.Clear();
                var immune=worker.ApplyToPawns(new[]{traveler},out string blocked);
                check(immune.Count==0 && history.Rows.Count==0 && blocked.Contains(traveler.LabelShort),
                    "Caravan immunity report without save");
            }finally{
                TravelArrival.Move(caravan,Caster.Map.Tile);
                if(!traveler.Destroyed)traveler.Destroy();
            }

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
            if(infect is HediffComp_Infecter vanilla){
                history.Rows.Clear();
                vanilla.fromScaria=true;
                for(int i=0;i<30 && !set.HasHediff(HediffDefOf.ScariaInfection);i++){
                    countdown.SetValue(infect,1);
                    float delta=0;
                    infect.CompPostTickInterval(ref delta,1);
                }
                check(history.Rows.Count==0 && set.HasHediff(HediffDefOf.ScariaInfection),
                    "Scaria infection bypasses wound save");
                Clear(HediffDefOf.ScariaInfection);
            }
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
            // Force both successful exposure callbacks inside one meal scope.
            var begin=AccessTools.Method(typeof(IllnessSaves),"BeginMeal");
            var end=AccessTools.Method(typeof(IllnessSaves),"EndMeal");
            saved=failed=false;valid=true;
            for(int i=0;i<40 && !(saved && failed);i++){
                history.Rows.Clear();
                object[] args={direct,p,null};
                begin.Invoke(null,args);
                try{
                    FoodUtility.AddFoodPoisoningHediff(p,direct,FoodPoisonCause.DangerousFoodType);
                    FoodUtility.AddFoodPoisoningHediff(p,direct,FoodPoisonCause.FilthyKitchen);
                    bool pass=Passed(12);
                    valid&=history.Rows.Count==1 && set.HasHediff(poison)!=pass;
                    saved|=pass;failed|=!pass;
                    Clear(poison);
                }finally{end.Invoke(null,new[]{args[2]});}
            }
            check(valid && saved && failed,"Dual meal callbacks share one save");
            history.Rows.Clear();
            FoodUtility.AddFoodPoisoningHediff(p,direct,FoodPoisonCause.FilthyKitchen);
            check(set.HasHediff(poison) && history.Rows.Count==0,"Direct scripted food poisoning bypasses meal hook");
        }finally{
            history.Rows=rows;o.Use(old);
            if(!p.Destroyed)p.Destroy();
            Rand.PopState();
        }
    }
}
