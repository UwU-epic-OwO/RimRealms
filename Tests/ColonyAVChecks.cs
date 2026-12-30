using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class SpellBursts
{
    internal int ColonyReviewCount(string id)=>id switch{
        "growth" or "wallStone" or "mending"=>workSigns.Count(x=>x.Id==id),
        "massHeal"=>restorations.Count(x=>x.Kind==Rite.Greater),
        "revivify"=>restorations.Count(x=>x.Kind==Rite.Return),
        "globe"=>supportMarks.Count(x=>x.Id==id),
        _=>visions.Count(x=>x.Id==id)
    };
}

// Use -rrreview with -rrworkfilm, -rrmercyfilm or -rromensfilm. All casts
// run on the game clock. Keep patients and objects in frame for the full effect.
public sealed partial class OriginComp
{
    internal Action SetupColonyReview(Action<bool,string> check,Action<string> log,out IntVec3 center,out int finish){
        bool work=GenCommandLine.CommandLineArgPassed("rrworkfilm");
        bool mercy=GenCommandLine.CommandLineArgPassed("rrmercyfilm");
        var map=Caster.Map;
        var origin=center=PrepareCombatField(map);
        IntVec3 At(int x,int z)=>origin+new IntVec3(x,0,z);
        var fx=map.GetComponent<SpellBursts>();
        var patients=new List<Pawn>();
        var plants=new List<Plant>();
        var casterColor=work?new Color(.24f,.53f,.31f):mercy?new Color(.89f,.75f,.41f):new Color(.45f,.32f,.82f);
        Pawn Actor(int x,int z,Color color){
            var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:26));
            pawn.health.Reset();
            pawn.equipment.DestroyAllEquipment();
            pawn.apparel.DestroyAll();
            foreach(var id in new[]{"Apparel_Pants","Apparel_BasicShirt","Apparel_Duster"}){
                var gear=(Apparel)ThingMaker.MakeThing(ThingDef.Named(id),ThingDefOf.Cloth);
                gear.SetColor(color);
                pawn.apparel.Wear(gear);
            }
            GenSpawn.Spawn(pawn,At(x,z),map);
            pawn.drafter.Drafted=true;
            pawn.Rotation=Rot4.South;
            return pawn;
        }
        for(int x=-14;x<=14;x++)for(int z=-7;z<=7;z++){
            var spot=At(x,z);
            bool path=x==-5 || z==-4 || !work && Math.Abs(x)<=5 && z>=-3 && z<=3;
            if(path)map.terrainGrid.SetTerrain(spot,TerrainDef.Named("TileSandstone"));
            else if(work && Math.Abs(x)<=4 && Math.Abs(z)<=2)map.terrainGrid.SetTerrain(spot,TerrainDefOf.Soil);
            if(!path && (Math.Abs(x)==10 || Math.Abs(x)==8) && z%3==0 && spot.GetPlant(map)==null && spot.GetTerrain(map).fertility>=.7f){
                var tree=(Plant)GenSpawn.Spawn(ThingDef.Named("Plant_TreeOak"),spot,map);
                tree.Growth=.71f;
            }
        }
        var caster=Actor(work?-5:-3,0,casterColor);
        caster.Rotation=Rot4.East;
        var c=caster.GetComp<OriginComp>();
        var pathClass=work?PathClass.Druid:mercy?PathClass.Cleric:PathClass.Wizard;
        c.build=AdventurerDraft(pathClass,18,true,c.GeneratedScores()?.Scores);
        c.Invalidate();
        c.PersonalPaused=true;
        Pawn ally=null;
        Building bench=null;
        string[] ids;
        if(work){
            ids=new[]{"growth","wallStone","mending"};
            for(int x=-2;x<=3;x++)for(int z=-2;z<=2;z++){
                if(z==0)continue;
                var crop=(Plant)GenSpawn.Spawn(ThingDef.Named("Plant_Corn"),At(x,z),map);
                crop.Growth=.51f;
                plants.Add(crop);
            }
            bench=(Building)ThingMaker.MakeThing(ThingDef.Named("Table1x2c"),ThingDefOf.Steel);
            bench.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(bench,At(-4,-2),map);
            bench.HitPoints=bench.MaxHitPoints-30;
        }else{
            ids=mercy?new[]{"massHeal","revivify"}:new[]{"globe","detectMagic","arcaneEye"};
            if(mercy)FundTestMagic();
            for(int j=0;j<4;j++){
                var patient=Actor(1+j%2*3,j<2?-2:1,Color.HSVToRGB(.04f+.15f*j,.57f,.85f));
                patients.Add(patient);
                if(!mercy)continue;
                var wound=HediffMaker.MakeHediff(HediffDef.Named("Cut"),patient,patient.RaceProps.body.corePart);
                wound.Severity=6;
                patient.health.AddHediff(wound);
            }
            if(mercy){
                ally=Actor(-2,0,new Color(.26f,.51f,.85f));
                ally.Kill(null);
            }
        }
        c.ProbeLoadout(ids);
        int first=GenTicks.TicksGame,step=0,ready=45;
        finish=work?815:mercy?525:691;
        int repairBefore=0;
        var sounds=new List<string>();
        CombatFeedback.trace=sounds.Add;
        bool casting=false,retired=false;
        return ()=>{
            int t=GenTicks.TicksGame-first;
            if(casting){
                if(c.CastingSpell)return;
                string done=ids[step++];
                int count=fx.ColonyReviewCount(done);
                log($"Colony {t} release {done} marks={count}");
                check(count>0,"Live effect for "+done);
                string cue=done switch{
                    "growth"=>"Sprout","wallStone"=>"RaiseWall","mending"=>"Temper","globe"=>"Aegis",
                    "massHeal"=>"Mend","revivify"=>"Rebirth",_=>"Oracle"
                };
                int voices=sounds.Count(line=>line.Contains(" RimRealms_"+cue+" "));
                check(voices==1,$"{done} requested one {cue} cue, observed {voices}");
                switch(done){
                    case "growth":check(count==plants.Count && plants.All(p=>p.Growth>.8f),"Every changed crop is marked");break;
                    case "mending":check(bench.HitPoints==repairBefore+20 && count==1,$"Mending repaired table {repairBefore} to {bench.HitPoints}/{bench.MaxHitPoints}");break;
                    case "arcaneEye":
                        var results=Find.WindowStack.WindowOfType<ChoiceMenu>();
                        check(results!=null,"Sensor returned a report");
                        results.Close(false);
                        break;
                    case "wallStone":check(count==5,"Five wall segments");break;
                    case "massHeal":check(count==4 && patients.All(p=>!p.health.hediffSet.hediffs.OfType<Hediff_Injury>().Any()),"All four patients healed");break;
                    case "revivify":check(count==1 && ally.Spawned && !ally.Dead,"Living return at corpse");break;
                    case "globe":check(count>=3 && patients.Count(p=>p.GetComp<OriginComp>().HasBoon(done))==count,"Visible recipients match protection");break;
                    case "detectMagic":check(count>=4,"Detection includes enchanted allies");break;
                }
                casting=false;
                ready=t+136;
            }
            if(t<ready || retired)return;
            if(step==ids.Length){
                check(ids.All(id=>fx.ColonyReviewCount(id)==0),"Completed marks retired");
                CombatFeedback.trace=null;
                retired=true;
                log("Colony review complete");
                return;
            }
            string id=ids[step];
            int rank=Pages[DivineIndex(id)].rank;
            var problem=c.CastProblem(id,rank);
            if(problem!=null && t-ready<160)return;
            if(id=="mending")repairBefore=bench.HitPoints;
            sounds.Clear();
            bool ok=id switch{
                "growth"=>c.BeginGround(id,rank,origin),
                "wallStone"=>c.BeginGround(id,rank,At(-5,4)),
                "mending"=>c.BeginGround(id,rank,bench.Position),
                "revivify"=>c.BeginReturn(id,rank,ally.Corpse),
                "arcaneEye"=>c.BeginGround(id,rank,At(0,0)),
                "detectMagic"=>c.BeginSpell(id,rank,caster),
                _=>c.BeginSpell(id,rank,patients[2])
            };
            check(ok,$"Colony {t} begin {id} {problem}");
            casting=true;
        };
    }
}
