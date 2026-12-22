using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

// Smoke assembly only. Fight on a disposable map using real jobs, projectiles,
// injuries, warmups and resources. Never award scripted hits or call ReleaseSpell.
public sealed partial class OriginComp
{
    static Dictionary<OriginComp,List<string>> records;
    static void RecordStart(OriginComp __instance,out string __state)=>__state=__instance.spells?.cast;
    static void RecordEnd(OriginComp __instance,string __state,bool __result){
        if(__state!=null && records.TryGetValue(__instance,out var list))list.Add((__result?"":"!")+__state);
    }
    internal void PartyFight(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var h=new Harmony("rimrealms.test.fight");
        h.Patch(AccessTools.Method(typeof(OriginComp),"ReleaseSpell"),
            prefix:new HarmonyMethod(typeof(OriginComp),nameof(RecordStart)),
            postfix:new HarmonyMethod(typeof(OriginComp),nameof(RecordEnd)));
        var center=GenRadial.RadialCellsAround(Caster.Position,72,false).First(c=>
            c.DistanceToSquared(Caster.Position)>2500 && c.x>23 && c.x<map.Size.x-23 && c.z>20 && c.z<map.Size.z-20 &&
            CellRect.CenteredOn(c,15,7).All(t=>!t.Fogged(map) && t.Standable(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null));
        foreach(var cell in CellRect.CenteredOn(center,15,7))
            foreach(var t in cell.GetThingList(map).OfType<Plant>().ToList())t.Destroy();
        log("Sparring field "+center);
        var lineups=new[]{
            new[]{C.Fighter,C.Wizard,C.Cleric,C.Ranger},
            new[]{C.Paladin,C.Warlock,C.Bard,C.Rogue},
            new[]{C.Monk,C.Sorcerer,C.Druid,C.Fighter}
        };
        bool Standing(Pawn p)=>p.Spawned && !p.Dead && !p.Downed;
        bool mixed=GenCommandLine.CommandLineArgPassed("rroutnumbered");
        int[] totals=new int[2];
        for(int round=0;round<(mixed?12:24);round++){
            var paths=lineups[round<12?0:round<18?1:2];
            int level=new[]{5,11,17}[round%3];
            Rand.PushState(mixed?3993+round%6:1741+round);
            var teams=new[]{new List<Pawn>(),new List<Pawn>()};
            records=new();
            bool reverse=round%6>=3;
            string[] branches=round<6 || round>=12 && !reverse?new string[4]:
                round>=18?new[]{"Warrior of the Elements","Aberrant","Stars","Eldritch Knight"}:
                round>=12?new[]{"Oath of Glory","Great Old One","Glamour","Arcane Trickster"}:
                reverse?
                new[]{"Psi Warrior","Illusion","Trickery","Fey Wanderer"}:
                new[]{"Battle Master","Abjuration","War","Gloom Stalker"};
            for(int side=0;side<2;side++)for(int j=0;j<(mixed && side==1?10:4);j++){
                bool enemy=side==1;
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(enemy?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                    enemy?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                    allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                p.apparel.DestroyAll();
                p.equipment.DestroyAllEquipment();
                p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_FlakVest")));
                bool melee=j==0 || j==4 || j==5 || j==6;
                string weapon=melee?"MeleeWeapon_LongSword":"Gun_AssaultRifle";
                p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(weapon),melee?ThingDefOf.Steel:null));
                foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=12;
                var spot=center+new IntVec3((enemy!=reverse?1:-1)*(melee?7:10),0,new[]{0,-3,3,0,-5,5,2,-6,6,-1}[j]);
                GenSpawn.Spawn(p,spot,map);
                var c=p.GetComp<OriginComp>();
                var path=paths[j%4];
                if(enemy){
                    if(!mixed && !c.MakeAdventurer(path,level,branches[j]))throw new Exception("Raid build "+path);
                }else{
                    var block=c.GeneratedScores();
                    c.build=AdventurerDraft(path,level,j!=0,block?.Scores);
                    if(block!=null)c.ApplySpent(block);
                    c.Invalidate();
                    p.drafter.Drafted=true;
                    foreach(var a in c.Actions().Where(a=>a.CanAuto).ToList())
                        c.SetMode(a.Id,AutoMode.Eager);
                }
                teams[side].Add(p);
                records.Add(c,new());
            }
            if(mixed && round>=6){
                foreach(var member in AdventurerParty.Plan(teams[1],2,new RaidLevels(new[]{level}),5000)){
                    var branch=RaidSubclass(member.path,Rand.Range(0,RaidBranchCount(member.path)));
                    if(!member.pawn.GetComp<OriginComp>().MakeAdventurer(member.path,level,branch))
                        throw new Exception("Mixed party build "+branch);
                }
            }
            LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,teams[1]);
            int start=GenTicks.TicksGame,first=-1;
            string State()=>string.Join("/",teams.Select(team=>team.Count(Standing)));
            string trace="";
            for(int t=0;t<2400;t++){
                if(teams.Any(team=>!team.Any(Standing)))break;
                if(first<0 && teams.Any(team=>team.Any(p=>!Standing(p))))first=t;
                if(t%60==0){
                    if(t%600==0)trace+=" "+State();
                    foreach(var p in teams[0].Where(Standing)){
                        var comp=p.GetComp<OriginComp>();
                        if(comp.CastingSpell || p.stances.FullBodyBusy || p.CurJobDef==JobDefOf.AttackMelee ||
                            p.CurJobDef==JobDefOf.AttackStatic && p.CurJob.targetA.Thing is Pawn old && Standing(old))continue;
                        var target=teams[1].Where(Standing).OrderBy(q=>p.Position.DistanceToSquared(q.Position)).First();
                        bool ranged=p.equipment?.Primary?.def.IsRangedWeapon==true;
                        var job=JobMaker.MakeJob(ranged?JobDefOf.AttackStatic:JobDefOf.AttackMelee,target);
                        if(ranged)job.verbToUse=p.equipment.PrimaryEq.PrimaryVerb;
                        p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
                    }
                }
                Find.TickManager.DoSingleTick();
            }
            log($"Fight {round+1} L{level} · ticks {GenTicks.TicksGame-start} · first {first} · standing C/R{trace} => {State()}");
            foreach(var team in teams){
                string Spells(Pawn p)=>string.Join(",",records[p.GetComp<OriginComp>()]);
                log((team==teams[0]?"Colony ":"Raid ")+string.Join(" | ",team.Select(p=>{
                    var c=p.GetComp<OriginComp>();
                    return (c.Active?c.Build.Subclass(c.Build.ClassAt(1)):"Regular")+" "+(p.Dead?"dead":p.Downed?"down":p.CurJobDef?.defName)+" "+Spells(p);
                })));
            }
            for(int side=0;side<2;side++)totals[side]+=teams[side].Sum(p=>records[p.GetComp<OriginComp>()].Count(v=>!v.StartsWith("!")));
            foreach(var p in teams.SelectMany(x=>x)){
                if(p.Corpse is Corpse corpse)corpse.Destroy();
                else if(!p.Destroyed)p.Destroy();
            }
            foreach(var shot in map.listerThings.AllThings.OfType<Projectile>().Where(p=>p.Position.InHorDistOf(center,30)).ToList())shot.Destroy();
            Rand.PopState();
        }
        check(totals.All(n=>n>0),"Live combat resolved "+totals[0]+" colony spells and "+totals[1]+" raider spells");
    }
}
