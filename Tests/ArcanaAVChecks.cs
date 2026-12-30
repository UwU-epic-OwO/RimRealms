using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class SpellBursts
{
    internal int ArcanaCount(string id)=>id switch{
        "dancingLights" or "majorImage" or "tinyHut"=>seals.Count(e=>e.Id==id && e.Stage==SealStage.Set),
        "passwall" or "door" or "misty"=>passages.Count,
        "clone"=>soulSigns.Count(x=>x.Beat==SoulBeat.Bind),
        "recall"=>soulSigns.Count(x=>x.Beat==SoulBeat.Recall),
        "magicJar"=>soulSigns.Count(x=>x.Beat is SoulBeat.Enter or SoulBeat.Repel),
        _=>mindSigns.Count(e=>e.Id==id)
    };
}

public sealed partial class OriginComp
{
    internal static string ArcanaScene=>new[]{"mindfilm","sealfilm","riftfilm","soulfilm"}
        .FirstOrDefault(id=>GenCommandLine.CommandLineArgPassed("rr"+id));

    // Share the daylit court and waiting opponents with the subclass fixtures.
    Action SetupArcanaReview(Action<bool,string> check,Action<string> log,IntVec3 origin,
        Func<int,int,float,string,bool,Pawn> actor,out int finish){
        var scene=ArcanaScene;
        var map=Caster.Map;
        var fx=map.GetComponent<SpellBursts>();
        IntVec3 At(int x,int z)=>origin+new IntVec3(x,0,z);
        var hero=actor(scene=="sealfilm"?0:-3,0,.68f,null,false);
        var c=hero.GetComp<OriginComp>();
        c.build=AdventurerDraft(PathClass.Wizard,18,true,c.GeneratedScores()?.Scores);
        c.Invalidate();
        c.PersonalPaused=true;
        FundTestMagic();
        Pawn Enemy(int x,int z){
            // Pirate backgrounds and genes can generate psychically deaf opponents.
            for(int i=0;i<8;i++){
                var p=actor(x,z,.035f,null,true);
                if(c.DivineTarget(scene=="mindfilm"?"psychicScream":"magicJar",p,false))return p;
                p.Destroy();
            }
            throw new Exception("No eligible living target");
        }
        Pawn first=null,second=null,last=null;
        string[] ids;
        finish=860;
        switch(scene){
            case "mindfilm":
                first=Enemy(2,2);second=Enemy(4,0);last=Enemy(2,-2);
                Enemy(5,2);Enemy(5,-2);
                ids=new[]{"mindSliver","maze","psychicScream"};
                break;
            case "sealfilm":
                ids=new[]{"dancingLights","majorImage","tinyHut"};
                break;
            case "riftfilm":
                for(int z=-3;z<=3;z++){
                    var wall=ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel);
                    wall.SetFaction(Faction.OfPlayer);
                    GenSpawn.Spawn(wall,At(0,z),map);
                }
                ids=new[]{"passwall","door","misty"};
                break;
            default:
                first=actor(-2,-1,.47f,null,false);
                second=Enemy(4,1);
                ids=new[]{"clone","recall","magicJar"};
                finish=1440;
                break;
        }
        c.ProbeLoadout(ids.Where(id=>id!="recall").ToArray());
        var sounds=new List<string>();
        CombatFeedback.trace=sounds.Add;
        int started=GenTicks.TicksGame,next=45,step=0,launched=-1;
        bool done=false;
        return ()=>{
            int t=GenTicks.TicksGame-started;
            if(done || t<next)return;
            if(step==ids.Length){
                check(ids.All(id=>fx.ArcanaCount(id)==0),"All transient releases expired");
                CombatFeedback.trace=null;
                log("Arcana review complete");
                done=true;
                return;
            }
            var id=ids[step];
            if(launched<0){
                int rank=id=="recall"?0:Pages[DivineIndex(id)].rank;
                var problem=id=="recall"?null:c.CastProblem(id,rank);
                if(problem!=null && t-next<120)return;
                sounds.Clear();
                launched=t;
                if(id=="recall"){
                    check(first.GetComp<OriginComp>().vessel?.Spawned==true,"Installed clone vessel");
                    first.Kill(null);
                    check(first.Dead,"Trigger death after successful binding");
                }
                bool ok=id switch{
                    "recall"=>true,
                    "dancingLights"=>c.BeginGround(id,rank,At(-4,0)),
                    "majorImage"=>c.BeginGround(id,rank,At(4,1)),
                    "tinyHut"=>c.BeginGround(id,rank,At(0,-1)),
                    "passwall"=>c.BeginGround(id,rank,At(3,0)),
                    "door"=>c.BeginGround(id,rank,At(-4,2)),
                    "misty"=>c.BeginGround(id,rank,At(-2,-2)),
                    "magicJar" or "maze"=>c.BeginSpell(id,rank,second),
                    "psychicScream"=>c.BeginSpell(id,rank,last),
                    _=>c.BeginSpell(id,rank,first)
                };
                check(ok,$"Arcana {t} begin {id} {problem}");
            }
            if(c.CastingSpell || id=="recall" && first.Dead && t-launched<=80)return;
            int count=fx.ArcanaCount(id);
            log($"Arcana {t} release {id} marks={count}");
            check(id switch{
                "dancingLights"=>count==4,
                "passwall"=>count==3 && hero.Position==At(3,0) && origin.GetEdifice(map)?.def==ThingDefOf.Wall,
                "door"=>count==2 && hero.Position==At(-4,2),
                "misty"=>count==2 && hero.Position==At(-2,-2),
                "recall"=>count==1 && first.Spawned && !first.Dead && first.GetComp<OriginComp>().vessel==null,
                "psychicScream"=>count>=3 && SpellBalance.Damage(id,c.ControlDamage(id,false))==90 && SpellBalance.Damage(id,c.ControlDamage(id,true))==45,
                _=>count==1
            },"Resolved "+id);
            var cue=id switch{
                "dancingLights"=>BattleCue.Unfold,"tinyHut"=>BattleCue.Raise,
                "passwall"=>BattleCue.RaiseWall,"clone"=>BattleCue.IceDouble,
                "recall"=>BattleCue.Rebirth,"magicJar"=>BattleCue.Undertone,
                "mindSliver"=>BattleCue.Sever,"psychicScream"=>BattleCue.Discord,_=>BattleCue.Refraction
            };
            bool CanResist()=>id is "magicJar" or "mindSliver" or "psychicScream";
            int matches=sounds.Count(line=>line.Contains(" "+CombatFeedback.Style(cue).sound+" ") ||
                CanResist() && line.Contains(" "+CombatFeedback.Style(BattleCue.Block).sound+" "));
            check(matches==1,$"{id} main sound x{matches} [{string.Join(",",sounds)}]");
            launched=-1;
            step++;
            next=t+139;
        };
    }
}
