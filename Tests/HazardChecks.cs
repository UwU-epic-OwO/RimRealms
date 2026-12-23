using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static Pawn hazardSubject;
    static readonly List<float> impacts=new();
    static void CaptureImpact(OriginComp __instance,DamageInfo dinfo,ref bool absorbed){
        if(hazardSubject==null || __instance.Caster!=hazardSubject)return;
        impacts.Add(dinfo.Amount);
        absorbed=true;
    }
    internal void ProbeHazards(Action<bool,string> check){
        var o=RimDndMod.Settings;
        var old=o.Copy();
        var history=SaveHistory.Current;
        var rows=history.Rows;
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,tile:Caster.Map.Tile,
            forceGenerateNewPawn:true,canGeneratePawnRelations:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
        var h=new Harmony("rimrealms.tests.hazard");
        var method=AccessTools.DeclaredMethod(typeof(OriginComp),nameof(PostPreApplyDamage));
        try{
            GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,7),Caster.Map);
            var c=p.GetComp<OriginComp>();
            o.legacySaves=o.lanceSaves=o.trapSaves=o.blastSaves=o.showSaveHistory=true;
            o.showSaveText=false;
            history.Rows=new();
            c.ProbeLuck(check);
            c.ProbeVengeance(check);
            if(p.GetStatValue(StatDefOf.PsychicSensitivity)>0)c.ProbeLances(check);
            else ProbeLances(check);
            check(history.Rows.Any(r=>r.effect=="Shock lance") && history.Rows.Any(r=>r.effect=="Insanity lance"),"Both lances recorded");
            history.Rows.Clear();
            c.ProbeRogueFinish(check);
            c.ProbeMartialFinish(check);
            c.ProbeCasterFinish(check);
            history.Rows.Clear();
            o.forceSaves=false;
            check(!c.ResistsForce(this,"Push") && history.Rows.Count==0,"Push opt-out");
            o.forceSaves=true;
            bool stopped=c.ResistsForce(this,"Forceful");
            check(history.Rows.Count==1 && history.Rows[0].ability==Ability.STR && history.Rows[0].Passed==stopped,"Strength save resists displacement");
            hazardSubject=p;
            h.Patch(method,postfix:new HarmonyMethod(typeof(OriginComp),nameof(CaptureImpact)));
            var blastDef=DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d=>d.thingClass?.FullName=="CombatExtended.ExplosionCE");
            var blast=(Explosion)ThingMaker.MakeThing(blastDef??ThingDef.Named("Explosion"));
            check(!ModsConfig.IsActive("CETeam.CombatExtended") || blastDef!=null,"Native blast object "+blast.GetType().FullName);
            blast.damType=DamageDefOf.Bomb;blast.damAmount=8;blast.radius=4;blast.instigator=Caster;
            blast.Position=p.Position;
            var damaged=new List<Thing>();
            void Hit(List<Thing> skip=null)=>AccessTools.DeclaredMethod(typeof(DamageWorker),"ExplosionDamageThing")
                .Invoke(blast.damType.Worker,new object[]{blast,p,damaged,skip,p.Position});
            history.Rows.Clear();impacts.Clear();
            Hit(new(){p});damaged.Clear();Hit();Hit();
            check(history.Rows.Count==1 && history.Rows[0].effect=="Explosion" && impacts.Count==1,"One blast roll after exclusions");
            damaged.Clear();o.blastSaves=false;Hit();
            check(history.Rows.Count==1 && impacts.Count==2 && Math.Abs(impacts[0]-impacts[1]*(history.Rows[0].Passed?.5f:1f))<.01f,"Blast scaling and opt-out");
            var trap=(Building_TrapDamager)ThingMaker.MakeThing(ThingDef.Named("TrapSpike"),ThingDefOf.WoodLog);
            history.Rows.Clear();impacts.Clear();
            AccessTools.DeclaredMethod(typeof(Building_TrapDamager),"SpringSub").Invoke(trap,new object[]{p});
            check(history.Rows.Count==1 && history.Rows[0].effect=="Spike trap" && impacts.Count==5 &&
                impacts.All(v=>v==impacts[0]),"Five spike impacts share one roll");
            p.TakeDamage(new DamageInfo(DamageDefOf.Stab,1,0,-1,trap));
            check(history.Rows.Count==1 && impacts.Count==6,"Trap scope ended");
            o.blastSaves=true;
            c.ProbeCEHazardEdges(check);
        }finally{
            hazardSubject=null;
            h.Unpatch(method,HarmonyPatchType.Postfix,h.Id);
            history.Rows=rows;o.Use(old);
            if(!p.Destroyed)p.Destroy();
        }
    }
}
