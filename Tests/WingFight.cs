using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void WingFight(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var spawned=new List<Pawn>();
        Pawn Place(string kind,IntVec3 cell,Faction faction){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),faction,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                fixedBiologicalAge:3f));
            GenSpawn.Spawn(p,cell,map);
            spawned.Add(p);
            return p;
        }
        bool Clear(IntVec3 c)=>c.InBounds(map) && c.Standable(map) && !c.Fogged(map) &&
            !c.Roofed(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null && c.GetEdifice(map)==null;
        foreach(string id in new[]{"DND_FaerieDragon","AA_DecayDrake"}){
            if(DefDatabase<PawnKindDef>.GetNamedSilentFail(id)==null)continue;
            try{
                var spot=Arrivals(Caster.Position,28,false).First(c=>c.DistanceTo(Caster.Position)>9 &&
                    Clear(c) && Clear(c+IntVec3.East) && Clear(c+IntVec3.West) && Clear(c+IntVec3.North));
                var dragon=Place(id,spot,Faction.OfPlayer);
                var target=Place("Muffalo",spot+IntVec3.East,null);
                var comp=dragon.GetComp<OriginComp>();
                var wings=dragon.RaceProps.body.AllParts.Where(b=>b.def.defName==comp.Creature.profile.wingPart).ToArray();
                var health=dragon.health.hediffSet;
                string Readout()=>comp.CreatureDetails().Single(t=>t.key=="Wing health").value;
                float Moving()=>dragon.health.capacities.GetLevel(PawnCapacityDefOf.Moving);
                string whole=Readout();
                float initial=Moving();
                check(wings.Length==2 && !whole.Contains("Missing") && dragon.GetComp<SkywyrmComp>()==null,
                    id+" has two native wings");
                Pawn master=null,bystander=null;
                ThingComp gas=null;
                void Haze(){
                    var def=HediffDef.Named("DND_EuphoricHaze");
                    // Advance only Menagerie's real periodic effect, leaving the rest of the map paused.
                    for(int i=0;i<2002;i++)gas.CompTick();
                    var haze=master.health.hediffSet.GetFirstHediffOfDef(def);
                    check(haze!=null && !bystander.health.hediffSet.HasHediff(def),"Faerie dragon haze reaches only its master");
                    master.health.RemoveHediff(haze);
                }
                if(id=="DND_FaerieDragon"){
                    master=Place("Colonist",spot+IntVec3.West,Faction.OfPlayer);
                    bystander=Place("Colonist",spot+IntVec3.North,Faction.OfPlayer);
                    dragon.training.Train(TrainableDefOf.Obedience,master,true);
                    dragon.playerSettings.Master=master;
                    gas=dragon.AllComps.Single(c=>c.GetType().Name=="CompHediffEffecterRework");
                    Haze();
                }
                var wing=wings[0];
                var wound=HediffMaker.MakeHediff(HediffDef.Named("Bruise"),dragon,wing);
                wound.Severity=wing.def.GetMaxHealth(dragon)*.55f;
                dragon.health.AddHediff(wound);
                float injured=Moving();
                string damaged=Readout();
                check(damaged!=whole && !damaged.Contains("Missing") && !health.PartIsMissing(wing),id+" shows wing damage before loss");
                dragon.health.AddHediff(HediffDefOf.MissingBodyPart,wing);
                float missing=Moving();
                log($"{id} wing health {whole} → {damaged} → {Readout()} · Moving {initial:P1} → {injured:P1} → {missing:P1}");
                check(Readout().Contains("Missing") && health.PartIsMissing(wing) && !health.PartIsMissing(wings[1]) &&
                    !dragon.Downed && missing<=initial,id+" retains its other wing and provider movement rules");
                if(gas!=null)Haze();
                float Damage()=>target.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(w=>w.Severity);
                float before=Damage();
                for(int i=0;i<24 && !target.Dead && Damage()<=before;i++){
                    dragon.stances.SetStance(new Stance_Mobile());
                    dragon.meleeVerbs.TryMeleeAttack(target);
                }
                check(target.Dead || Damage()>before,id+" lands a native melee hit with one wing missing");
            }finally{
                foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
                spawned.Clear();
            }
        }
    }
}
