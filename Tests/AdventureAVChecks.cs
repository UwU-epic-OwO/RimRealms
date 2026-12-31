using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class SpellBursts
{
    internal bool AdventureFracture=>molts.Any(m=>m.Broken);
    internal int AdventureCount(string id)=>id switch{
        "shapechange" or "return" or "wild" or "break"=>molts.Count,
        "cold" or "lightning"=>exhalations.Count,
        "celestial" or "summonDragon" or "dismiss" or "release"=>passages.Count,
        "wings" or "giant"=>ancestrySigns.Count,
        _=>subclassSigns.Count
    };
}

public sealed partial class OriginComp
{
    internal static string AdventureScene=>new[]{"shapeclip","heroclip","folkclip","summonclip"}
        .FirstOrDefault(id=>GenCommandLine.CommandLineArgPassed("rr"+id));

    internal Action SetupAdventureReview(Action<bool,string> check,Action<string> log,out IntVec3 center,out int finish){
        string scene=AdventureScene;
        var map=Caster.Map;
        var origin=center=PrepareCombatField(map);
        IntVec3 At(int x,int z)=>origin+new IntVec3(x,0,z);
        var fx=map.GetComponent<SpellBursts>();
        for(int x=-13;x<=13;x++)for(int z=-7;z<=7;z++){
            var cell=At(x,z);
            if(Math.Abs(z)<=3 && Math.Abs(x)<=6 || Math.Abs(z)==4 || Math.Abs(x)==7)
                map.terrainGrid.SetTerrain(cell,TerrainDef.Named(Math.Abs(z)==4 || Math.Abs(x)==7?"TileSlate":"TileSandstone"));
            else if((Math.Abs(z)==5 && x%4==0 || Math.Abs(x)==8 && z%3==0) &&
                cell.GetPlant(map)==null && cell.GetTerrain(map).fertility>.7f)
                ((Plant)GenSpawn.Spawn(ThingDef.Named("Plant_TreeOak"),cell,map)).Growth=.75f;
        }
        Pawn Actor(int x,int z,float hue,string race=null,bool enemy=false){
            var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(enemy?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                enemy?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:26,
                forcedXenotype:race==null?null:DefDatabase<XenotypeDef>.GetNamed("RR_"+race)));
            pawn.health.Reset();
            pawn.equipment.DestroyAllEquipment();
            pawn.apparel.DestroyAll();
            foreach(string item in new[]{"Apparel_Pants","Apparel_BasicShirt","Apparel_Duster"}){
                var gear=(Apparel)ThingMaker.MakeThing(ThingDef.Named(item),ThingDefOf.Cloth);
                gear.SetColor(Color.HSVToRGB(hue,.74f,.78f));
                pawn.apparel.Wear(gear);
            }
            GenSpawn.Spawn(pawn,At(x,z),map);
            if(enemy){
                var wait=JobMaker.MakeJob(JobDefOf.Wait);
                wait.expiryInterval=1200;
                pawn.jobs.StartJob(wait,JobCondition.InterruptForced);
                pawn.stances.SetStance(new Stance_Cooldown(1200,LocalTargetInfo.Invalid,null));
            }else{
                pawn.drafter.Drafted=true;
                pawn.drafter.FireAtWill=false;
            }
            pawn.Rotation=enemy?Rot4.West:Rot4.East;
            return pawn;
        }
        OriginComp Hero(int x,int z,C path,float hue,string subclass=null,string race=null,string lineage=null){
            var c=Actor(x,z,hue,race).GetComp<OriginComp>();
            c.build=AdventurerDraft(path,18,true,c.GeneratedScores()?.Scores,subclass);
            c.chosenFamily=race;
            c.chosenPath=lineage;
            c.Invalidate();
            c.PersonalPaused=true;
            return c;
        }
        if(ArcanaScene!=null)return SetupArcanaReview(check,log,origin,Actor,out finish);
        OriginComp a,b,caster=null;
        Pawn one=null,two=null,three=null;
        string[] ids;
        finish=540;
        switch(scene){
            case "shapeclip":
                a=Hero(-2,1,C.Wizard,.69f);
                b=Hero(-2,-2,C.Druid,.35f);
                one=Actor(4,1,.02f,enemy:true);
                two=Actor(4,3,.04f,enemy:true);
                FundTestMagic();
                a.ProbeLoadout("shapechange");
                ids=new[]{"wild","shapechange","cold","return","break"};
                finish=945;
                break;
            case "summonclip":
                a=Hero(-3,1,C.Wizard,.73f);
                b=Hero(-3,-2,C.Cleric,.1f);
                FundTestMagic();
                a.ProbeLoadout("summonDragon");
                b.ProbeLoadout("celestial");
                ids=new[]{"summonDragon","dismiss","celestial","release"};
                finish=805;
                break;
            case "heroclip":
                a=Hero(-3,2,C.Fighter,.83f,"Arcane Archer");
                b=Hero(-3,0,C.Ranger,.54f,"Winter Walker");
                caster=Hero(-3,-2,C.Monk,.13f,"Warrior of the Mystic Arts");
                a.shotMode=1;
                b.wardenOn=true;
                one=Actor(3,2,.03f,enemy:true);
                two=Actor(4,0,.02f,enemy:true);
                three=Actor(3,-2,.04f,enemy:true);
                ids=new[]{"burst","rime","palm"};
                break;
            default:
                a=Hero(-3,2,C.Paladin,.1f,race:"Aasimar",lineage:"Heavenly Wings");
                b=Hero(-3,0,C.Fighter,.45f,race:"Goliath");
                caster=Hero(-3,-2,C.Wizard,.63f,race:"Dragonborn",lineage:"Blue");
                one=Actor(4,-2,.03f,enemy:true);
                ids=new[]{"wings","giant","lightning"};
                break;
        }
        int start=GenTicks.TicksGame,step=0,next=55;
        var sounds=new System.Collections.Generic.List<string>();
        CombatFeedback.trace=sounds.Add;
        OriginComp pending=null;
        bool finished=false;
        return ()=>{
            int t=GenTicks.TicksGame-start;
            if(t<next || finished)return;
            if(step==ids.Length){
                check(ids.All(key=>fx.AdventureCount(key)==0),"All marks retired");
                log("Adventure review complete");
                CombatFeedback.trace=null;
                finished=true;
                return;
            }
            string id=ids[step];
            if(pending==null){
                sounds.Clear();
                bool ok=true;
                switch(id){
                    case "wild":ok=b.TryHero(C.Druid,wild:"Bear_Grizzly");break;
                    case "shapechange":pending=a;ok=a.BeginSpell(id,9,a.Caster,form:SkywyrmComp.Frost);break;
                    case "cold":ok=a.ShapeBreath(one);break;
                    case "return":a.DismissForm();ok=!a.HasForm && b.HasForm;break;
                    case "break":
                        var hit=new DamageInfo(DamageDefOf.Blunt,b.form.vitality);
                        bool absorbed=false;
                        b.FormHit(ref hit,ref absorbed);
                        ok=absorbed && !b.HasForm;
                        break;
                    case "wings":ok=a.RevealAngel();break;
                    case "giant":ok=b.EnlargeGiant();break;
                    case "lightning":ok=caster.UnleashBreath(one.Position);break;
                    case "summonDragon":pending=a;ok=a.BeginGround(id,5,At(2,1));break;
                    case "celestial":pending=b;ok=b.BeginSpell(id,5,b.Caster);break;
                    case "dismiss":a.Spirit("dragon").Dissolve();break;
                    case "release":b.Spirit("celestial").Dissolve();break;
                    // Drive the successful hit callbacks directly to isolate the subclass riders.
                    case "burst":a.ExpansionWeaponHit(one,false);break;
                    case "rime":b.ExpansionWeaponHit(two,false);break;
                    case "palm":ok=caster.DistantPalm(three);break;
                }
                check(ok,$"Adventure {t} begin {id}");
            }
            if(pending?.CastingSpell==true)return;
            pending=null;
            int count=fx.AdventureCount(id);
            log($"Adventure {t} release {id} marks={count}");
            if(id=="break")check(fx.AdventureFracture,"Form exhausted");
            if(id=="return")check(!fx.AdventureFracture,"Voluntary return");
            check(count>0,"Live effect "+id);
            var cue=id switch{
                "wild"=>BattleCue.Fury,"shapechange" or "summonDragon"=>BattleCue.Roar,
                "return" or "dismiss" or "release"=>BattleCue.Release,"break"=>BattleCue.Break,
                "burst"=>BattleCue.Refraction,"rime"=>BattleCue.Frost,"wings"=>BattleCue.Unfold,
                "giant"=>BattleCue.RaiseWall,"lightning"=>BattleCue.Voltage,"celestial"=>BattleCue.Grace,
                "cold" or "palm"=>BattleCue.Gale,_=>throw new Exception(id)
            };
            string sound=CombatFeedback.Style(cue).sound;
            check(sounds.Count(line=>line.Contains(" "+sound+" "))==1,id+" single "+sound+" cue");
            if(id=="shapechange")check(a.FormRace.defName==SkywyrmComp.Frost,"Frost skywyrm body");
            if(id=="summonDragon" || id=="celestial")check((id=="celestial"?b.Spirit(id):a.Spirit("dragon"))?.Spawned==true,"Spirit present");
            step++;
            next=t+143;
        };
    }
}
