using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

// Disposable normal-speed scene. Set up two parties and issue ordinary player
// orders. The game controls movement, hit rolls, cast times, releases and AI.
public sealed partial class OriginComp
{
    internal Action SetupCrowd(Action<bool,string> check,Action<string> log,out IntVec3 center,out List<Pawn> actors){
        var map=Caster.Map;
        var field=PrepareCombatField(map);
        center=field;
        var all=new List<Pawn>();
        actors=all;
        var home=new List<Pawn>();
        var raid=new List<Pawn>();
        var labels=new Dictionary<OriginComp,string>();
        var counts=new Dictionary<OriginComp,int>();
        var casting=new Dictionary<OriginComp,string>();
        var shields=new Dictionary<OriginComp,int>();
        bool legacy=GenCommandLine.CommandLineArgPassed("rrlegacycrowd");
        bool free=GenCommandLine.CommandLineArgPassed("rrfreecrowd");
        var teams=new[]{home,raid};
        var classes=new[]{C.Fighter,C.Monk,C.Paladin,C.Wizard,C.Cleric,C.Sorcerer,C.Ranger,C.Druid};
        var branches=new[]{"Psi Warrior","Warrior of the Elements","Oath of Vengeance","Evocation","Life","Draconic","Hunter","Land"};
        int[] xs={5,6,5,10,8,10,9,9}, zs={0,4,-4,2,-1,-3,5,-5};
        bool Up(Pawn p)=>p.Spawned && !p.Downed && !p.Dead;
        const int level=13;
        records=new();
        Rand.PushState(39141);
        try{
            for(int team=0;team<2;team++){
                bool enemy=team==1;
                int sign=enemy?1:-1;
                for(int i=0;i<classes.Length;i++){
                    var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(enemy?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                        enemy?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                        allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                    p.apparel.DestroyAll();
                    p.equipment.DestroyAllEquipment();
                    var vest=ThingDef.Named("Apparel_FlakVest");
                    p.apparel.Wear((Apparel)ThingMaker.MakeThing(vest,vest.MadeFromStuff?GenStuff.DefaultStuffFor(vest):null));
                    bool melee=i<3;
                    var coat=(Apparel)ThingMaker.MakeThing(ThingDef.Named(melee?"Apparel_Jacket":"Apparel_Duster"),ThingDefOf.Cloth);
                    coat.SetColor(enemy?new Color(.70f,.18f+.025f*i,.09f):new Color(.10f,.37f+.028f*i,.67f));
                    p.apparel.Wear(coat);
                    if(classes[i]!=C.Monk){
                        var weapon=ThingDef.Named(melee?"MeleeWeapon_LongSword":"Gun_AssaultRifle");
                        p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(weapon,weapon.MadeFromStuff?ThingDefOf.Steel:null));
                    }
                    foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=12;
                    GenSpawn.Spawn(p,field+new IntVec3(sign*xs[i],0,-sign*zs[i]),map);
                    p.Rotation=enemy?Rot4.West:Rot4.East;
                    if(!melee)LoadTestMagazine(p.equipment.PrimaryEq.PrimaryVerb);
                    var c=p.GetComp<OriginComp>();
                    string label=(enemy?"raid/":"home/")+classes[i];
                    if(enemy){
                        check(c.MakeAdventurer(classes[i],level,branches[i]),"Adventurer "+label);
                    }else{
                        var block=c.GeneratedScores();
                        c.build=AdventurerDraft(classes[i],level,!melee,block?.Scores,branches[i]);
                        check(c.build!=null,"Build "+label);
                        if(block!=null)c.ApplySpent(block);
                        c.Invalidate();
                        p.drafter.Drafted=true;
                        if(legacy){
                            if(i==3)c.ProbeLoadout("haste");
                            if(i==4)c.ProbeLoadout("bless");
                            if(i==5)c.ProbeLoadout("magicMissile");
                        }else{
                            // Mirror only the preparation plan. Keep the player's real
                            // spellbook, slot costs, materials, reactions and AI policies.
                            c.PrepareAdventurer(classes[i]);
                            if(c.PreparedForArrival(classes[i]) && !c.PlateProtection){
                                int slots=c.SlotsLeft(1);
                                check(c.BeginSpell("armor",1,p) && c.ReleaseSpell() && c.Armored &&
                                    c.SlotsLeft(1)==slots-1,"Approach Mage Armor paid once "+label);
                            }
                        }
                        foreach(var a in c.Actions().Where(a=>a.CanAuto).ToList())c.SetMode(a.Id,AutoMode.Eager);
                    }
                    var ready=RaidKit(classes[i]).Where(s=>c.AvailablePage(SpellLists.Index(s)) && c.Prepared(s));
                    string auto=enemy?"raid":string.Join(",",c.Actions().Where(a=>c.Mode(a.Id)!=AutoMode.Off).Select(a=>a.Id));
                    log($"Crowd kit {label} prepared={string.Join(",",ready)} auto={auto} armor={c.Armored} R1={c.SlotsLeft(1)}/{c.Capacity(1)}");
                    shields.Add(c,0);
                    p.Drawer.renderer.SetAllGraphicsDirty();
                    teams[team].Add(p);
                    all.Add(p);
                    records.Add(c,new());
                    labels.Add(c,label);
                    counts.Add(c,0);
                    casting.Add(c,null);
                }
            }
        }finally{Rand.PopState();}
        check(all.Count==16 && all.All(Up),"Both eight-person parties standing");
        CheckSuppressionPart(home[2],level,check,log);
        CheckSuppressionPart(raid[2],level,check,log);
        // The original caster stays over 50 cells from the range. Stock the
        // colony there, leaving the lanes clear for fire and area checks.
        FundTestMagic();
        check(home[4].GetComp<OriginComp>().MaterialProblem("bless")==null,"Cleric can reach the stored holy focus");
        var h=new Harmony("rimrealms.test.crowd");
        h.Patch(AccessTools.Method(typeof(OriginComp),"ReleaseSpell"),
            prefix:new HarmonyMethod(typeof(OriginComp),nameof(RecordStart)),
            postfix:new HarmonyMethod(typeof(OriginComp),nameof(RecordEnd)));
        LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,raid);
        int start=GenTicks.TicksGame,nextOrder=0,nextReport=0;
        log($"Crowd center={field} CE={ExtendedArmor.Enabled} L{level} start={start} spell cap={EnemyTuning.SpellCap} activity={EnemyTuning.Activity} legacy={legacy} free={free}");
        void Order(int i,string id,int rank,Pawn target){
            var c=home[i].GetComp<OriginComp>();
            bool began=c.BeginSpell(id,rank,target);
            log($"Crowd order {labels[c]} {id} started={began} "+(began?"":c.CastProblem(id,rank)));
            check(began,"Opening order "+id);
        }
        if(!free){
            Order(3,"haste",3,home[0]);
            Order(4,"bless",1,home[4]);
            Order(5,"magicMissile",1,raid[0]);
        }
        return ()=>{
            int time=GenTicks.TicksGame-start;
            foreach(var pair in labels){
                var c=pair.Key;
                string id=c.spells?.cast;
                if(id!=casting[c]){
                    if(!string.IsNullOrEmpty(id)){
                        string target=c.spells.target?.GetComp<OriginComp>() is OriginComp t && labels.TryGetValue(t,out var name)
                            ?name:"area";
                        log($"Crowd {time} {pair.Value} aim {id} target={target} auto={c.spells.automatic} raid={c.spells.adventurerCast}");
                    }
                    casting[c]=id;
                }
                if(c.spells?.shieldReady>shields[c]){
                    shields[c]=c.spells.shieldReady;
                    log($"Crowd {time} {pair.Value} Shield active={c.Shielded} R1={c.SlotsLeft(1)}/{c.Capacity(1)}");
                }
                var list=records[c];
                int index=counts[c];
                while(index<list.Count)log($"Crowd {time} {pair.Value} resolve {list[index++]}");
                counts[c]=index;
            }
            if(time>=nextReport){
                log($"Crowd {time} standing={home.Count(Up)}/{raid.Count(Up)} releases={records.Values.Sum(r=>r.Count(s=>!s.StartsWith("!")))} interrupted={records.Values.Sum(r=>r.Count(s=>s.StartsWith("!")))}");
                nextReport=time+120;
            }
            if(time<nextOrder)return;
            nextOrder=time+60;
            foreach(var p in home){
                if(!Up(p) || p.InMentalState || p.GetComp<OriginComp>().CastingSpell || p.stances.FullBodyBusy ||
                   p.CurJobDef==JobDefOf.AttackMelee || p.CurJobDef==JobDefOf.AttackStatic &&
                   p.CurJob.targetA.Thing is Pawn old && Up(old))continue;
                var target=raid.Where(q=>Up(q) && !q.IsPsychologicallyInvisible())
                    .OrderBy(q=>p.Position.DistanceToSquared(q.Position)).FirstOrDefault();
                if(target==null)continue;
                bool ranged=p.equipment.Primary?.def.IsRangedWeapon==true;
                var job=JobMaker.MakeJob(ranged?JobDefOf.AttackStatic:JobDefOf.AttackMelee,target);
                if(ranged)job.verbToUse=p.equipment.PrimaryEq.PrimaryVerb;
                p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
            }
        };
    }
}
