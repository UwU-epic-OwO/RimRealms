using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

internal static class GuildSignalChecks
{
    // Advance the real objective through Refresh while the colony is paused.
    // Save on the far side of the second wave, with no one inside the ring.
    internal static void Verify(GuildLedger g,Pawn actor,bool reload,Action<bool,string> check){
        var map=actor.Map;
        var beacon=g.signal;
        check(beacon?.Map==map && beacon.Position==map.Center && !beacon.def.destroyable &&
            !beacon.DeconstructibleBy(Faction.OfPlayer) && !beacon.ClaimableBy(Faction.OfPlayer) &&
            beacon.GetComp<CompGlower>()!=null,"One fixed, lit beacon at the center");
        var inside=map.Center+IntVec3.West*4;
        var outside=map.Center+IntVec3.West*5;
        check(inside.Standable(map) && outside.Standable(map),"Accessible hold boundary");
        void Move(IntVec3 cell){
            actor.Position=cell;
            actor.Notify_Teleported();
        }
        void Hold(int ticks){
            for(int i=0;i<ticks;i++){
                Find.TickManager.DebugSetTicksGame(GuildLedger.Now+1);
                g.Refresh();
                g.Refresh();
            }
        }
        Pawn[] Raiders()=>map.mapPawns.AllPawnsSpawned.Where(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true).ToArray();
        bool Wave(params PathClass[] roles){
            var pawns=Raiders();
            return pawns.Length==roles.Length && roles.All(role=>pawns.Count(p=>p.GetComp<OriginComp>().Build.Rank(role)==g.level)==1)
                && pawns.All(p=>p.GetLord()?.LordJob is LordJob_AssaultColony &&
                    p.CanReach(beacon,PathEndMode.Touch,Danger.Deadly));
        }
        if(!reload){
            GuildCryptChecks.Routes(map,check);
            bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
            check(beacon.LabelNoCount==(chinese?"公会信标":"guild signal beacon") &&
                g.SignalProgress.ToString().Contains(chinese?"传输暂停":"Signal paused"),"Localized beacon and hold status");
            Move(outside);
            Hold(60);
            check(g.signalTicks==0 && Raiders().Length==0,"Five cells away does not start the signal");
            Move(inside);
            Hold(1);
            check(g.signalTicks==1 && Wave(PathClass.Fighter,PathClass.Ranger),"Exactly one flank attack at four cells");
            var second=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:28));
            GenSpawn.Spawn(second,map.Center+IntVec3.South,map);
            Hold(59);
            check(g.party.Contains(second) && g.signalTicks==60,"Two holders still earn just one second");
            Move(outside);
            Hold(60);
            check(g.signalTicks==120,"Another free party member can take over the hold");
            second.jobs.posture=PawnPosture.LayingOnGroundNormal;
            Hold(60);
            check(g.signalTicks==120,"A prone party member alone cannot hold the signal");
            g.party.Remove(second);
            second.Destroy();
            Move(inside);
            Hold(180);
            Move(outside);
            Hold(120);
            check(g.signalTicks==300 && g.SignalProgress.ToString().Contains("5/20") &&
                beacon.GetInspectString().Contains(g.SignalProgress.ToString()),"Stepping outside pauses saved progress");
            Move(inside);
            Hold(299);
            check(g.signalTicks==599 && Raiders().Length==2,"No early reinforcements or duplicate tick credit");
            Hold(1);
            Move(outside);
            if(beacon.Position.Fogged(map))FloodFillerFog.FloodUnfog(beacon.Position,map);
            var vent=map.listerThings.AllThings.OfType<GuildSmokeVent>()
                .OrderBy(v=>v.Position.DistanceToSquared(map.Center)).First();
            if(vent.Position.Fogged(map))FloodFillerFog.FloodUnfog(vent.Position,map);
            vent.TickRare();
            check(map.gasGrid.DensityAt(vent.Position,GasType.BlindSmoke)>0 &&
                GenAdj.CardinalDirections.Any(d=>map.gasGrid.DensityAt(vent.Position+d,GasType.BlindSmoke)>0),
                "Revealed vent releases blinding smoke into an adjacent cell");
            CameraJumper.TryJumpAndSelect(beacon);
        }
        check(g.signalTicks==600 && g.stage==GuildStage.Assault && Wave(PathClass.Fighter,PathClass.Ranger,
            PathClass.Rogue,PathClass.Wizard),"Both assault waves at ten seconds, with saved progress");
        if(!reload)return;
        if(GenCommandLine.CommandLineArgPassed("rrlostsignal")){
            beacon.DeSpawn();
            g.Refresh();
            check(g.stage==GuildStage.Failed && g.signal==null && !g.Pay(g.Board(),g.Choices.First()),
                "A missing beacon fails the contract and blocks payment");
            return;
        }
        Hold(60);
        check(g.signalTicks==600 && Raiders().Length==4,"No catch-up or repeat wave on reload");
        Move(inside);
        Hold(599);
        check(g.signalTicks==1199 && g.stage==GuildStage.Assault && Raiders().Length==4,
            "One more tick required, even with both waves spawned");
        Hold(1);
        check(g.stage==GuildStage.Return && g.signal==null && g.signalTicks==0 && Raiders().Length==4,
            "A twenty-second hold succeeds with surviving attackers and clears the beacon reference");
    }
}
