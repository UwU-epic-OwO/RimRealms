using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

internal static class GuildEncounterChecks
{
    internal static void Verify(GuildLedger g,Map map,Action<bool,string> check){
        check(g.stage==GuildStage.Assault && g.captive==null,"Encounter has no rescue objective");
        if(g.job==GuildJob.Sabotage){
            GuildCryptChecks.Routes(map,check);
            var depots=map.listerThings.AllThings.OfType<GuildStore>().ToArray();
            check(g.leader==null && g.storesBroken==0 && depots.Length==2 && g.storeA!=g.storeB &&
                depots.Contains(g.storeA) && depots.Contains(g.storeB) && g.storeA.Position.x<g.storeB.Position.x,
                "Two separate depots in the west and east wings");
            foreach(var depot in depots){
                check(depot.HostileTo(Faction.OfPlayer) && !depot.def.noRightClickDraftAttack && !depot.def.Minifiable &&
                    !depot.ClaimableBy(Faction.OfPlayer) && !depot.DeconstructibleBy(Faction.OfPlayer) &&
                    depot.def.IsNonDeconstructibleAttackableBuilding,"Attackable and fixed hostile depot");
                check(map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.AdjacentTo8WayOrInside(depot.Position) &&
                    p.Faction==depot.Faction && p.GetLord()!=null && p.GetComp<OriginComp>()?.HostileAdventurer==true),
                    "Each depot has a classed defender");
                int before=depot.HitPoints;
                depot.TakeDamage(new DamageInfo(DamageDefOf.Blunt,5));
                g.Refresh();
                check(depot.Spawned && depot.HitPoints<before && g.storesBroken==0 && g.stage==GuildStage.Assault,
                    "Nonlethal damage does not advance sabotage");
            }
            return;
        }
        var leader=g.leader;
        var pack=map.mapPawns.AllPawnsSpawned.Where(p=>p.kindDef.defName=="Warg" &&
            p.MentalStateDef==MentalStateDefOf.ManhunterPermanent).ToArray();
        check(g.job==GuildJob.Warg && pack.Length==3 && pack.Contains(leader) &&
            leader.Name?.ToStringShort=="RR_WargName".Translate().ToString() &&
            pack.All(p=>p.HostileTo(Faction.OfPlayer) && p.DevelopmentalStage==DevelopmentalStage.Adult),
            "One named adult pack leader and two hostile adult wargs");
        CheckHowl(leader,map,check);
    }

    static void CheckHowl(Pawn boss,Map map,Action<bool,string> check){
        // Use a separate unarmored target and ledger to preserve the expedition
        // party, its injuries and any live telegraph for the settlement checks.
        var cells=GenRadial.RadialCellsAround(boss.Position,12,false).Where(c=>c.InBounds(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null && GenSight.LineOfSight(boss.Position,c,map,true) &&
            !map.mapPawns.FreeColonistsSpawned.Any(p=>p.Position.InHorDistOf(c,2))).ToList();
        var center=cells.First(c=>cells.Any(x=>!x.InHorDistOf(c,2)));
        var escape=cells.First(c=>!c.InHorDistOf(center,2));
        var target=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:26));
        target.apparel.DestroyAll();
        GenSpawn.Spawn(target,center,map);
        var test=new GuildLedger(Current.Game){job=GuildJob.Warg,leader=boss,party={target}};
        int saved=GuildLedger.Now;
        int start=(saved+29)/30*30;
        void Step(int tick){
            Find.TickManager.DebugSetTicksGame(tick);
            GuildEncounter.Strike(test,map);
        }
        float Wounds()=>target.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(w=>w.Severity);
        try{
            float before=Wounds();
            Step(start);
            check(test.mark==center && test.strike==start+180,"Howl marks the original cell for three seconds");
            target.Position=escape;
            target.Notify_Teleported();
            Step(test.strike);
            check(!test.mark.IsValid && Wounds()==before && test.next==start+900,"Leaving the ring evades the howl");
            Step(test.next-30);
            check(!test.mark.IsValid,"Howl respects twelve-second recovery");
            Step(test.next);
            check(test.mark==escape,"Howl reacquires after recovery");
            boss.stances.stunner.StunFor(90,target);
            Step(GuildLedger.Now);
            check(!test.mark.IsValid && Wounds()==before,"Stunning the pack leader interrupts the howl");
            boss.stances.stunner.StopStun();
            Step(test.next);
            check(test.mark==escape,"Howl can start again after stun recovery");
            Step(test.strike-1);
            check(Wounds()==before,"No early howl damage");
            int duration=UnityEngine.Mathf.RoundToInt(120*target.GetStatValue(StatDefOf.StaggerDurationFactor));
            // Fix the body-part roll to avoid a lethal hit on a small vital part.
            Rand.PushState(8271);
            try{Step(test.strike);}
            finally{Rand.PopState();}
            check(Wounds()>before && target.stances.stagger.StaggerTicksLeft>=duration,
                "A damaging howl staggers its target for two seconds before modifiers");
        }finally{
            if(boss.stances.stunner.Stunned)boss.stances.stunner.StopStun();
            Find.TickManager.DebugSetTicksGame(saved);
            if(target.Spawned)target.Destroy();
            else if(target.Corpse?.Spawned==true)target.Corpse.Destroy();
        }
    }
}
