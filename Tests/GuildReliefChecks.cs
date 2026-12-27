using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

internal static class GuildReliefChecks
{
    // -rimdndclass -rrcontracts with -rrstores, -rrsiege, -rrrescueporters,
    // -rrfold or -rrcrossing. Repeat Halfway with -rimdndreload [-rrloss].
    internal static void Verify(GuildLedger g,Pawn actor,bool reload,Action<bool,string> check){
        var r=g.relief;
        var map=actor.Map;
        bool loss=GenCommandLine.CommandLineArgPassed("rrloss");
        bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
        check(r!=null && g.Title.ToString()!="RR_"+g.job && !r.Progress.Contains("{") &&
            "RR_ReliefLead".Translate().ToString()==(zh?"引领驮骡":"Lead pack mule"),"Localized relief contract "+r?.Progress);
        void Tick(){
            Find.TickManager.DebugSetTicksGame(GuildLedger.Now+1);
            g.Refresh();
            g.Refresh();
        }
        void Move(IntVec3 cell){
            actor.jobs.StopAll();
            actor.Position=cell;
            actor.Notify_Teleported();
            if(cell.Fogged(map))FloodFillerFog.FloodUnfog(cell,map);
            CameraJumper.TryJumpAndSelect(actor);
        }
        void Order(Thing t,string key,bool draft=true){
            actor.drafter.Drafted=draft;
            if(t.Position.Fogged(map))FloodFillerFog.FloodUnfog(t.Position,map);
            var menu=FloatMenuMakerMap.GetOptions(new(){actor},t.DrawPos,out _);
            var label=("RR_Relief"+key).Translate().ToString();
            var opt=menu.FirstOrDefault(o=>!o.Disabled && o.Label.Contains(label));
            check(opt!=null,"Right-click "+label+" among "+string.Join(", ",menu.Select(o=>o.Label)));
            opt.action();
        }
        void Work(int ticks){
            for(int i=0;i<ticks && actor.jobs.curDriver is GuildReliefWork;i++)actor.jobs.curDriver.DriverTick();
        }
        void Sim(int ticks,Func<bool> until){
            for(int i=0;i<ticks && !until();i++)Find.TickManager.DoSingleTick();
        }
        void ClearGuards(){
            foreach(var p in map.mapPawns.AllPawnsSpawned.Where(q=>q.HostileTo(actor)).ToArray())p.Destroy();
        }
        void Break(Thing t)=>t.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
        switch(g.job){
            case GuildJob.Siege:
                if(!reload){
                    check(!r.started && r.sections==6,"Wagon initially safe");
                    Move(map.Center+IntVec3.West*5);
                    Tick();
                    check(r.started && r.nextVolley==GuildLedger.Now+900,"Yard boundary triggers first countdown");
                    Find.TickManager.DebugSetTicksGame(r.nextVolley-2);
                    Tick();
                    check(r.sections==6,"No early volley");
                    Tick();
                    check(r.sections==4,"Two engines hit once each");
                    Break(r.left);
                    Tick();
                    check(r.disabled==1 && r.left==null,"Destruction disarms first engine");
                    Move(r.right.Position+IntVec3.North);
                    Order(r.right,"Cut");
                    Work(100);
                    check(actor.jobs.curDriver is GuildReliefWork && r.disabled==1,"Mid-cut save");
                    return;
                }
                check(r.started && r.disabled==1 && r.sections==4 && r.nextVolley>GuildLedger.Now,"Siege and countdown restored");
                if(loss){
                    actor.jobs.StopAll();
                    for(int i=0;i<4;i++){Find.TickManager.DebugSetTicksGame(r.nextVolley-1);Tick();}
                    check(r.sections==0,"Remaining engine breaks wagon");
                }else{
                    check(actor.jobs.curDriver is GuildReliefWork,"Cut resumes");
                    Work(actor.jobs.curDriver.ticksLeftThisToil-1);
                    Tick();
                    check(r.disabled==1,"One tick left on second bowstring");
                    Work(1);Tick();
                    check(r.disabled==3 && r.sections==4,"Cut succeeds without destroying wagon");
                }
                break;
            case GuildJob.Stores:
                Fire[] Fires()=>map.listerThings.ThingsOfDef(ThingDefOf.Fire).OfType<Fire>().ToArray();
                if(!reload){
                    ClearGuards();
                    Move(r.post.Position+IntVec3.South);
                    Order(r.post,"Open");
                    Work(61);
                    Tick();
                    check(r.started && Fires().Length==2,"Opening storeroom ignites two fires once");
                    return;
                }
                check(r.started && r.post==null && Fires().Length>=2,"Burning room survives reload");
                if(loss){Break(r.left);Break(r.right);Tick();}
                else{
                    foreach(var f in Fires()){
                        if(!f.Spawned)continue;
                        Move(f.Position+IntVec3.South);
                        Order(f,"Beat");
                        check(actor.CurJobDef==JobDefOf.BeatFire,"Vanilla firefighting job started");
                        Sim(500,()=>!f.Spawned);
                        check(!f.Spawned,"Extinguished fire on an away map");
                    }
                    check(Fires().Length==0 && r.clearTicks<300,"Clear interval not charged before extinguishing");
                    // Let the firefighter finish the vanilla beat animation before departure.
                    Sim(300,()=>r.clearTicks==299 || g.stage!=GuildStage.Assault);
                    check(r.clearTicks==299 && g.stage==GuildStage.Assault,"Five full fire-free seconds required");
                    Tick();
                }
                break;
            case GuildJob.RescuePorters:
                ClearGuards();
                check(r.rescued==(reload?1:0) && r.charges.Count==(reload?1:2),"Individual custody counts");
                var porter=r.charges.First();
                check(porter.Downed && !porter.Dead && GuildCompany.Member(porter.Faction),"Porter alive in Guild custody");
                if(loss){porter.Kill(null);Tick();}
                else{
                    Move(porter.Position+IntVec3.South);
                    Order(porter,"Carry");
                    Sim(1800,()=>r.rescued>=(reload?2:1) || g.stage!=GuildStage.Assault);
                    check(r.rescued==(reload?2:1) && porter.Destroyed && actor.carryTracker.CarriedThing==null,
                        "Carried porter reaches stairs alive and leaves without joining");
                    if(!reload)return;
                }
                break;
            case GuildJob.Fold:
                if(!reload){
                    Move(r.left.Position+IntVec3.South);
                    Order(r.left,"GateOrder");Work(61);
                    Tick();
                    check(r.gate==-1 && r.charges.Count==4 && !r.attacked,"West stock gate opens once");
                    Move(r.post.Position+IntVec3.South);
                    Order(r.post,"Call");Work(61);
                    Sim(1000,()=>r.attacked);
                    check(r.attacked && map.mapPawns.AllPawnsSpawned.Count(p=>p.def.defName=="Wolf_Timber")==2,"One pair of wolves at first crossing");
                    return;
                }
                check(r.attacked && r.gate==-1 && r.guide==actor && r.rescued==0,"Gate and caller saved");
                if(loss){r.charges[0].Kill(null);r.charges[1].Kill(null);Tick();}
                else{
                    ClearGuards();
                    Sim(1800,()=>g.stage!=GuildStage.Assault);
                    check(r.rescued>=3 && !map.mapPawns.AllPawnsSpawned.Any(p=>p.def.defName is "Wolf_Timber" or "Sheep"),
                        "Flock reached pen without duplicate ambush, no animals kept");
                }
                break;
            case GuildJob.Crossing:
                ClearGuards();
                var mule=r.charges.Single();
                if(!reload){
                    Move(mule.Position+IntVec3.South);
                    Order(mule,"Lead");Work(61);
                    Tick();
                    check(r.guide==actor && r.started,"Handler appointed");
                    Move(map.Center);
                    Sim(30,()=>false);
                    check(mule.Position.z==map.Center.z+17,"Mule waits when handler too far away");
                    return;
                }
                check(r.guide==actor && !r.attacked,"Guide saved without early ambush");
                if(loss){mule.Kill(null);Tick();}
                else{
                    for(int z=14;z>=-16 && g.stage==GuildStage.Assault;z-=3){
                        int goal=z;
                        Move(map.Center+IntVec3.North*z);
                        Sim(240,()=>!mule.Spawned || mule.Position.z<=map.Center.z+goal+1);
                        if(r.attacked)ClearGuards();
                    }
                    check(r.attacked && r.rescued==1 && mule.Destroyed,"Mule followed guide through ambush to local handoff");
                }
                break;
        }
        check(g.stage==(loss?GuildStage.Failed:GuildStage.Return) && g.relief==null,
            "Cleared objective after "+g.stage);
    }
}
