using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

internal static class GuildArchiveChecks
{
    static void Spores(Map map,Pawn distant,Action<bool,string> check){
        var cap=map.listerThings.AllThings.OfType<GuildSporeCaps>().First(c=>
            map.mapPawns.AllPawnsSpawned.All(p=>!p.Position.InHorDistOf(c.Position,5)));
        var cell=GenAdj.CardinalDirections.Select(d=>cap.Position+d).First(c=>c.Standable(map) && c.GetEdifice(map)==null);
        var nearby=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:26));
        nearby.apparel.DestroyAll();
        GenSpawn.Spawn(nearby,cell,map);
        float Dose(Pawn pawn)=>pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup)?.Severity??0f;
        try{
            check(nearby.RaceProps.IsFlesh && nearby.GetStatValue(StatDefOf.ToxicResistance)==0 &&
                GenSight.LineOfSight(nearby.Position,cap.Position,map,true),"Unprotected flesh target next to spore caps");
            float before=Dose(nearby),far=Dose(distant);
            cap.TakeDamage(new DamageInfo(DamageDefOf.Blunt,1));
            check(cap.Spawned && Dose(nearby)==before,"Nonlethal damage leaves spores contained");
            cap.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999));
            check(cap.Destroyed && Math.Abs(Dose(nearby)-before-.15f)<.0001f && Dose(distant)==far,
                "Burst spores raise nearby toxic buildup by 15% while the distant colonist is unaffected");
        }finally{nearby.Destroy();}
    }

    // -rrcontracts -rrarchive [-rrcaravan], then reload Halfway.
    // Add -rrlostarchive on a separate Halfway reload for the destruction case.
    internal static void Verify(GuildLedger g,Pawn actor,bool reload,Action<bool,string> check){
        var map=actor.Map;
        var book=map.listerThings.AllThings.OfType<GuildArchive>().Single();
        var guards=map.mapPawns.AllPawnsSpawned.Where(p=>p.HostileTo(actor) &&
            p.GetComp<OriginComp>()?.HostileAdventurer==true && p.GetLord()!=null).ToList();
        bool Copying()=>actor.jobs.curDriver is CopyLedgerDriver && actor.CurJob.targetA.Thing==book;
        void Work(int ticks){
            for(int i=0;i<ticks && Copying();i++)actor.jobs.curDriver.DriverTick();
        }
        check(g.stage==GuildStage.Assault && guards.Count==2 && g.leader==null && g.captive==null &&
            book.Position==map.Center+new IntVec3(0,0,17) && !book.def.Minifiable &&
            !book.ClaimableBy(Faction.OfPlayer) && !book.DeconstructibleBy(Faction.OfPlayer),
            "Guarded archive with a fixed ledger in the north room");
        if(!reload){
            GuildCryptChecks.Routes(map,check);
            Spores(map,actor,check);
            check(actor.CanReach(book,PathEndMode.Touch,Danger.Deadly),"Route from entry to the ledger");
            actor.jobs.StopAll();
            actor.Position=book.Position+IntVec3.North;
            actor.Notify_Teleported();
            if(book.Position.Fogged(map))FloodFillerFog.FloodUnfog(book.Position,map);
            CameraJumper.TryJumpAndSelect(actor);
            string label="RR_CopyLedger".Translate();
            bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
            check(label==(chinese?"抄录账簿":"Copy ledger") &&
                book.LabelNoCount==(chinese?"档案室账簿":"archive ledger"),"Localized ledger and order");
            FloatMenuOption Order(bool drafted){
                actor.drafter.Drafted=drafted;
                var options=FloatMenuMakerMap.GetOptions(new(){actor},book.DrawPos,out _);
                var option=options.SingleOrDefault(o=>!o.Disabled && o.Label.Contains(label));
                check(option!=null,"Archive right-click drafted="+drafted+" "+string.Join(", ",options.Select(o=>o.Label)));
                return option;
            }
            var first=Order(false);
            g.party.Remove(actor);
            first.action();
            check(!Copying(),"Stale order from a former party member rejected");
            g.party.Add(actor);
            Order(false).action();
            Work(15);
            check(Copying(),"Undrafted colonist started copying");
            actor.jobs.StopAll();
            g.Refresh();
            check(!Copying() && g.stage==GuildStage.Assault,"Interruption leaves the objective open");
            Order(true).action();
            check(Copying() && actor.drafter.Drafted,"Drafted colonist started copying");
            Work(60);
            g.Refresh();
            check(Copying() && actor.jobs.curDriver.ticksLeftThisToil==120 && g.stage==GuildStage.Assault &&
                g.deadline==GuildLedger.Now+GuildLedger.Duration,
                "Saving after 60 of 180 ticks");
            return;
        }
        // Autostart can advance time before the board is paused on frame 10.
        int elapsed=GuildLedger.Now-(g.deadline-GuildLedger.Duration);
        int remaining=actor.jobs.curDriver?.ticksLeftThisToil??-1;
        check(Copying() && elapsed>=0 && remaining>0 && remaining+elapsed==120,
            $"Restored copy job with 120 ticks accounted for ({actor.CurJob?.def.defName}, {remaining} left, {elapsed} elapsed)");
        Work(remaining-1);
        g.Refresh();
        check(Copying() && actor.jobs.curDriver.ticksLeftThisToil==1 && g.stage==GuildStage.Assault,
            "No credit with one tick left");
        if(GenCommandLine.CommandLineArgPassed("rrlostarchive")){
            book.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
            Work(1);
            g.Refresh();
            check(book.Destroyed && g.stage==GuildStage.Failed && !g.Pay(g.Board(),g.Choices.First()),
                "Destroying the original before completion fails the contract");
            return;
        }
        Work(1);
        g.Refresh();
        check(!Copying() && g.stage==GuildStage.Return && book.Spawned && guards.All(p=>!p.Dead && !p.Downed) &&
            !book.GetFloatMenuOptions(actor).Any(o=>o.Label.Contains("RR_CopyLedger".Translate())),
            "Exactly one copy completed without defeating either guard");
    }
}
