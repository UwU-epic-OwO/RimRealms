using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbePsychic(Action<bool,string> check){
        var map=Caster.Map;
        var def=HediffDef.Named("RR_PsychicTrauma");
        var cell=GenRadial.RadialCellsAround(Caster.Position,15,false).First(x=>x.InBounds(map) &&
            x.Standable(map) && !x.Fogged(map) && x.GetFirstPawn(map)==null);
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
            allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
        GenSpawn.Spawn(p,cell,map);
        var c=p.GetComp<OriginComp>();
        var set=p.health.hediffSet;
        var brain=set.GetBrain();
        var health=set.GetPartHealth(brain);
        int wounds=set.hediffs.OfType<Hediff_Injury>().Count();
        Hediff Trauma()=>set.GetFirstHediffOfDef(def);
        DamageWorker.DamageResult Hit(string id,float amount){
            using(TypedResistance.Spell(p,Caster,RadiantDamage,id))
                return p.TakeDamage(new DamageInfo(RadiantDamage,amount,.4f,-1,Caster));
        }
        float Scale()=>p.GetStatValue(StatDefOf.IncomingDamageFactor)/(BaseVitality*p.HealthScale);
        bool Near(float a,float b)=>Math.Abs(a-b)<.0001f;
        try{
            check(def.label==(GenCommandLine.CommandLineArgPassed("rrchinese")?"心灵创伤":"psychic trauma"),"Health condition language "+def.label);
            var beforeRoute=new DamageInfo(RadiantDamage,7,.4f,-1,Caster);
            using(TypedResistance.Spell(p,Caster,RadiantDamage,"mindSpike")){
                var family=TypedResistance.Classify(p,beforeRoute);
                TypedResistance.RouteImpact(p,family,ref beforeRoute);
                check(TypedResistance.IsSpellImpact(p,beforeRoute) && !TypedResistance.TaggedImpact(p,beforeRoute)
                    && beforeRoute.Def.Worker is PsychicTrauma && beforeRoute.IgnoreArmor,
                    "Post-hit callbacks retain spell provenance without a second typed impact");
            }
            c.boons=new(){new Benefit{id="mindBlank",end=PowerTick+600}};
            c.GrantTemp(3,"Heroism",PowerTick+600,visible:false);
            check(Hit("mindSliver",6).totalDamageDealt==0 && Trauma()==null && c.TempHP==3,"Mind Blank before temporary HP");
            c.boons[0].id="dispelEvil";
            var scale=Scale();
            var hit=Hit("mindSpike",14);
            check(c.TempHP==0 && hit.LastHitPart==brain && Trauma()?.Part==brain &&
                Near(Trauma().Severity,4*scale),"Resistance then temporary HP then a single vitality adjustment");
            c.boons.Clear();
            foreach(string id in new[]{"psychicBlade","conjureFey","mindLash","pactPsychic","symbol","magicJar"}){
                float before=Trauma().Severity;
                var result=Hit(id,1);
                check(result.LastHitPart==brain && Near(Trauma().Severity-before,scale),id+" adds to the same psychic condition");
            }
            check(c.AssumeInnateForm("Hare",900),"Assume a temporary body");
            float remaining=c.form.vitality,prior=Trauma().Severity;
            Hit("mindWhip",1);
            check(c.HasForm && Near(c.form.vitality,remaining-1) && Near(prior,Trauma().Severity),"Only form vitality spent");
            Hit("mindWhip",remaining+1);
            check(!c.HasForm && Near(Trauma().Severity-prior,2*Scale()),"Only overflow reaches the mind");
            p.health.RemoveHediff(Trauma());
            c.build=AdventurerDraft(PathClass.Wizard,18,false,c.GeneratedScores().Scores);
            c.Invalidate();
            c.SyncBody();
            health=set.GetPartHealth(brain);
            scale=Scale();
            Hit("mindSliver",10);
            check(Near(Trauma().Severity,10*scale) && scale<.02f,"Veteran protection applied once, scale "+scale);
            Hit("psychicScream",.5f/scale);
            check(!p.Downed && p.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness)<=.65f,"Confusion limits consciousness");
            Hit("psychicScream",3f/scale);
            check(p.Downed && !p.Dead && Near(Trauma().Severity,1.25f) && set.GetPartHealth(brain)==health &&
                set.hediffs.OfType<Hediff_Injury>().Count()==wounds && set.hediffs.Count(h=>h.def==def)==1,
                "Overload downs without brain loss or unrelated wounds");
            // Vanilla SeverityModifierBase processes at most one 200-tick
            // interval per call, even for larger deltas.
            for(int i=0;i<20;i++)p.health.HealthTickInterval(200);
            check(Trauma()!=null && Near(Trauma().Severity,1.25f-4000f/15000) && !p.Downed,
                $"Blackout lifts while trauma persists ({Trauma()?.Severity}, downed={p.Downed})");
            for(int i=20;i<95 && Trauma()!=null;i++)p.health.HealthTickInterval(200);
            check(Trauma()==null && !p.Downed && !p.Dead,$"Natural recovery and awakening ({Trauma()?.Severity})");
        }finally{if(!p.Destroyed)p.Destroy();}
    }
}
