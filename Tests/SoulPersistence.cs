using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Save while the body is dead and its caster is directing a different host.
    // Keep the witness list outside the save to detect replaced references.
    internal void SoulPersistence(bool reload,Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var path=Path.Combine(GenFilePaths.SaveDataFolderPath,"soulWitness.txt");
        if(!reload){
            BondClass(PathClass.Wizard,17);
            var cells=GenRadial.RadialCellsAround(Caster.Position,8,false)
                .Where(c=>c.InBounds(map) && !c.Fogged(map) && c.Standable(map) &&
                    !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null &&
                    GenSight.LineOfSight(Caster.Position,c,map,true)).Take(3).ToArray();
            var patient=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,
                Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,allowPregnant:false,
                canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult));
            patient.health.Reset();
            GenSpawn.Spawn(patient,cells[0],map);
            var coat=(Apparel)ThingMaker.MakeThing(ThingDefOf.Apparel_Parka,ThingDefOf.Cloth);
            patient.apparel.Wear(coat);
            var arms=patient.RaceProps.body.AllParts.Where(x=>x.def==BodyPartDefOf.Arm).ToArray();
            patient.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicArm"),arms[0]);
            patient.health.AddHediff(HediffDefOf.MissingBodyPart,arms[1]);
            var subject=patient.GetComp<OriginComp>();
            subject.cloneMap=map.uniqueID;
            subject.cloneBound=true;
            subject.cloneAnchor=cells[2];
            patient.Kill(null);
            check(patient.Dead && patient.Corpse?.Spawned==true && !subject.cloneBound,
                "Death consumes Clone and leaves its corpse pending");

            Pawn host=null;
            for(int n=0;n<10;n++){
                host=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,
                    Faction.OfPirates,tile:map.Tile,forceGenerateNewPawn:true,allowPregnant:false,
                    canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult));
                GenSpawn.Spawn(host,cells[1],map);
                if(SoulTarget("magicJar",host))break;
                host.Destroy();
            }
            check(host?.Spawned==true && SoulTarget("magicJar",host),"Found an eligible hostile host");
            for(int i=0;i<20 && !Directed(host);i++)CastSoul("magicJar",host,6);
            GiveOrder(host,MindOrder.Hold);
            check(Directed(host) && host.Faction==Faction.OfPirates && order==MindOrder.Hold,
                "Magic Jar holds a hostile body without recruiting it");
            File.WriteAllLines(path,new[]{Caster.ThingID,host.ThingID,patient.ThingID,patient.Corpse.ThingID,
                coat.ThingID,coat.HitPoints.ToString(),patient.Corpse.timeOfDeath.ToString(),
                controlEnd.ToString(),entranced.Single().retry.ToString(),cells[2].ToString()});
            return;
        }

        var saved=File.ReadAllLines(path);
        var spawned=map.mapPawns.AllPawnsSpawned;
        var wizard=spawned.Single(x=>x.ThingID==saved[0]).GetComp<OriginComp>();
        var vessel=spawned.Single(x=>x.ThingID==saved[1]);
        check(wizard.controlId=="magicJar" && wizard.Directed(vessel) && wizard.order==MindOrder.Hold &&
            wizard.controlEnd==int.Parse(saved[7]) && wizard.entranced.Single().retry==int.Parse(saved[8]),
            "Magic Jar restores its host, order, concentration and next save roll");
        wizard.TickSoul();
        check(wizard.Directed(vessel) && wizard.Caster.stances.stunner.Stunned,
            "Caster remains in trance with a single live host");
        wizard.EndControlSpell();
        check(!wizard.Directed(vessel) && !vessel.InMentalState && vessel.Faction==Faction.OfPirates &&
            vessel.HostileTo(wizard.Caster),"Ending possession returns control to the hostile faction");

        var queue=map.GetComponent<CloneReturns>();
        var body=map.listerThings.AllThings.OfType<Corpse>().Single(x=>x.ThingID==saved[3]);
        var revived=body.InnerPawn;
        int death=int.Parse(saved[6]);
        queue.ResolveDue(death+59);
        check(revived.ThingID==saved[2] && revived.Dead && body.Spawned && body.timeOfDeath==death,
            "The original body remains dead until its saved Clone deadline");
        queue.ResolveDue(death+60);
        check(!revived.Dead && revived.Spawned && revived.Position.ToString()==saved[9] && !body.Spawned &&
            spawned.Count(p=>p.ThingID==saved[2])==1,"Queued Clone restores a single original pawn at its anchor");
        var original=revived.apparel.WornApparel.Single(x=>x.ThingID==saved[4]);
        check(original.HitPoints==int.Parse(saved[5]) && !original.WornByCorpse &&
            revived.health.hediffSet.hediffs.Count(x=>x.def.defName=="BionicArm")==1 &&
            !revived.health.hediffSet.PartIsMissing(revived.RaceProps.body.AllParts.Last(x=>x.def==BodyPartDefOf.Arm)),
            "Restored body keeps coat and implant and regrows the missing natural arm");
        revived.Kill(null);
        queue.ResolveDue(death+120);
        check(revived.Dead,"A second death cannot reuse the saved Clone bond");
    }
}
