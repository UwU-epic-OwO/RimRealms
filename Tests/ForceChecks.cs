using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ForceChecks(Action<string> log){
        bool Flag(string s)=>GenCommandLine.CommandLineArgPassed("rr"+s);
        var map=Caster.Map;
        Current.Game.GetComponent<SetupControls>().nativeLineages=ModsConfig.BiotechActive;
        var kinds=Enum.GetValues<CompanyKind>();
        if(Flag("matrix")){
            foreach(var points in new[]{250,500,1100,2000,2400,4200})
                foreach(var kind in kinds){
                    for(int n=0;n<64;n++){
                        var plan=EncounterForce.Plan(kind,points,points switch{250=>3,500=>5,1100=>9,2000=>12,2400=>14,_=>18},721+n);
                        if(plan.reserved>plan.budget+.01f || plan.members.Count==0 || plan.budget!=points)throw new Exception("Invalid plan");
                        log($"PLAN {kind} {points} {n} {plan.budget} {plan.reserved:F1} "+string.Join(",",plan.members.Select(m=>m.kind.RaceProps.Animal?-1:m.rank)));
                    }
                }
            return;
        }
        var group=kinds.Single(k=>Flag(k.ToString().ToLowerInvariant()));
        int seed=Flag("second")?706:Flag("third")?707:705;
        int budget=2400;
        var center=PrepareCombatField(map);
        Caster.DeSpawn();
        var heroes=new List<Pawn>();
        var enemies=new List<Pawn>();
        Rand.PushState(731);
        try{
            foreach(var role in new[]{C.Fighter,C.Ranger,C.Cleric,C.Wizard,C.Paladin,C.Rogue,C.Ranger,C.Cleric}){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                    mustBeCapableOfViolence:true,fixedBiologicalAge:25,
                    forcedXenotype:ModsConfig.BiotechActive?XenotypeDefOf.Baseliner:null));
                p.apparel.DestroyAll();
                p.equipment.DestroyAllEquipment();
                bool melee=role is C.Fighter or C.Paladin or C.Rogue;
                p.apparel.Wear((Apparel)TrialItem("Apparel_FlakVest"));
                p.equipment.AddEquipment((ThingWithComps)TrialItem(melee?"MeleeWeapon_LongSword":"Gun_AssaultRifle"));
                foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=12;
                GenSpawn.Spawn(p,center+new IntVec3(melee?-8:-11,0,heroes.Count*2-7),map);
                p.drafter.Drafted=true;
                var c=p.GetComp<OriginComp>();
                var data=c.GeneratedScores();
                c.build=AdventurerDraft(role,10,!melee,data?.Scores);
                if(data!=null)c.ApplySpent(data);
                c.PrepareAdventurer(role);
                c.Invalidate();
                c.PersonalPaused=true;
                c.SetDelegate(3);
                c.SetMovement(8);
                if(!c.Delegated)throw new Exception("Inactive hero");
                heroes.Add(p);
            }
        }finally{Rand.PopState();}
        var force=EncounterForce.Plan(group,budget,14,seed);
        var bill=new EncounterBill();
        var faction=Faction.OfAncientsHostile;
        Rand.PushState(seed);
        try{
            foreach(var slot in force.members){
                int i=enemies.Count;
                var p=force.Spawn(slot,map,center+new IntVec3(8+i/7,0,i%7*2-6),faction);
                if(p==null)throw new Exception("Spawn "+slot.role);
                var c=p.GetComp<OriginComp>();
                var level=c?.Active==true?c.Build.Level:0;
                log($"UNIT {p.kindDef.defName} {p.genes?.Xenotype?.defName} {level} {slot.role} {p.equipment?.Primary?.def.defName} {slot.Power} {c?.IssuedGearPoints}");
                if(level!=slot.rank || p.kindDef!=slot.kind || !p.HostileTo(Faction.OfPlayer))throw new Exception("Changed slot "+i);
                bill.Add(p);
                enemies.Add(p);
            }
            LordMaker.MakeNewLord(faction,new LordJob_AssaultColony(faction,false,false,false,false,false),map,enemies);
            log($"ROSTER {group} {seed} {budget} {force.reserved:F1} {bill.Total:F1} "+string.Join(",",force.members.Select(m=>m.kind.RaceProps.Animal?-1:m.rank)));
            if(bill.Total>force.budget+.01f)throw new Exception("Exceeded budget");
        }finally{Rand.PopState();}
        bool Up(Pawn p)=>!p.Dead && !p.Downed && !p.Destroyed && p.MapHeld==map;
        int t=0;
        Rand.PushState(seed^731);
        try{
            while(t<6000 && heroes.Any(Up) && enemies.Any(Up)){
                SyncTestPositions(heroes);
                SyncTestPositions(enemies);
                Find.TickManager.DoSingleTick();
                t++;
                if(t%1200==0)log($"AT {t} {heroes.Count(Up)} {enemies.Count(Up)}");
            }
            log($"RESULT {group} {seed} {t} {heroes.Count(Up)} {enemies.Count(Up)} {heroes.Count(p=>p.Dead)} {enemies.Count(p=>p.Dead)}");
        }finally{Rand.PopState();}
    }
}
