using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Only attached in disposable -rrforces games. Match the actual recipient
    // and attacker so reactions during a hit do not inherit its attribution.
    static class ForceTrace {
        static Action<string> write;
        static readonly Dictionary<Pawn,string> names=new();
        static int start;
        static (Pawn target,Thing source,string effect) hit;
        static string Name(Thing p)=>p is Pawn a && names.TryGetValue(a,out var n)?n:"other";
        static void Enter(Pawn target,string id,DamageInfo hit,string sourcePage,out (Pawn,Thing,string) __state){
            __state=ForceTrace.hit;
            ForceTrace.hit=(target,hit.Instigator,sourcePage??id);
        }
        static void Leave((Pawn,Thing,string) __state)=>hit=__state;
        static void Damage(Thing __instance,DamageInfo __0,DamageWorker.DamageResult __result){
            if(__instance is not Pawn p || !names.ContainsKey(p) || !(__result?.totalDamageDealt>0))return;
            string effect=hit.target==p && hit.source==__0.Instigator?hit.effect:"-"+__0.Def.defName;
            write($"HIT {Find.TickManager.TicksGame-start} {Name(__0.Instigator)} {Name(p)} {effect} {__result.totalDamageDealt:F2}");
        }
        static void Quiet(OriginComp __instance){
            string interrupted=__instance.CastingSpell && __instance.SilenceBlocks(__instance.spells.cast)?__instance.spells.cast:"-";
            write($"QUIET {Find.TickManager.TicksGame-start} {Name(__instance.Caster)} {interrupted}");
        }
        static void Begin(OriginComp __instance,out string __state)=>__state=__instance.spells.cast;
        static void End(OriginComp __instance,string __state,bool __result){
            if(__result)write($"CAST {Find.TickManager.TicksGame-start} {Name(__instance.Caster)} {__state}");
        }
        // Simulate a single senior wizard without editing the live table.
        // Re-price and re-fill from the normal budget, including any extra guards.
        static void FewerMages(CompanyKind group,ref (string[] peoples,C[] roles,TechLevel tech) __result){
            if(group!=CompanyKind.Cult)return;
            var original=__result.roles;
            var roles=Enumerable.Range(0,48).Select(i=>original[i%original.Length]).ToArray();
            for(int i=3;i<roles.Length;i++)if(roles[i]==C.Wizard)roles[i]=C.Fighter;
            __result.roles=roles;
        }
        internal static void LimitMages(){
            new Harmony("rimrealms.tests.roster").Patch(AccessTools.Method(typeof(EncounterForce),"Pattern"),
                postfix:new HarmonyMethod(typeof(ForceTrace),nameof(FewerMages)));
        }
        internal static void Install(List<Pawn> heroes,List<Pawn> enemies,Action<string> log){
            write=log;
            start=Find.TickManager.TicksGame;
            for(int i=0;i<heroes.Count;i++)names.Add(heroes[i],"H"+i);
            for(int i=0;i<enemies.Count;i++)names.Add(enemies[i],"E"+i);
            var h=new Harmony("rimrealms.tests.force");
            HarmonyMethod Hook(string method)=>new(typeof(ForceTrace),method);
            h.Patch(AccessTools.Method(typeof(OriginComp),"ApplySpellDamage"),Hook(nameof(Enter)),Hook(nameof(Leave)));
            h.Patch(AccessTools.Method(typeof(OriginComp),"InterruptSpeech"),prefix:Hook(nameof(Quiet)));
            h.Patch(AccessTools.Method(typeof(OriginComp),"ResolveSpell"),Hook(nameof(Begin)),Hook(nameof(End)));
            h.Patch(AccessTools.Method(typeof(Thing),"TakeDamage"),postfix:Hook(nameof(Damage)));
        }
    }
    internal void ForceChecks(Action<string> log){
        bool Flag(string s)=>GenCommandLine.CommandLineArgPassed("rr"+s);
        var map=Caster.Map;
        Current.Game.GetComponent<SetupControls>().nativeLineages=ModsConfig.BiotechActive;
        if(Flag("monsters")){MonsterTrials(map,log);return;}
        // Single quarry contracts have no point-scaled company.
        var kinds=Enum.GetValues<CompanyKind>().Where(k=>k!=CompanyKind.Quarry);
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
        string config=Path.Combine(GenFilePaths.SaveDataFolderPath,"trial.txt");
        var args=File.Exists(config)?File.ReadAllText(config).Trim().Split(' '):Array.Empty<string>();
        if(args.Length>0)seed=int.Parse(args[0]);
        bool trace=Flag("trace"),council=Flag("council"),guard=Flag("guard");
        int budget=council?4200:2400;
        if(Flag("onewizard"))ForceTrace.LimitMages();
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
                var c=p.GetComp<OriginComp>();
                var data=c.GeneratedScores();
                c.build=AdventurerDraft(role,10,!melee,data?.Scores);
                if(data!=null)c.ApplySpent(data);
                c.PrepareAdventurer(role);
                c.Invalidate();
                if(role==C.Cleric && Flag("silence")){
                    int page=SpellLists.Index("silence");
                    if(!c.Prepared("silence") && !c.ChangePage(page) &&
                       !priestKit.Reverse().Any(id=>c.SwapPrepared(page,SpellLists.Index(id))))
                        throw new Exception("Cannot prepare Silence");
                    if(!c.Prepared("silence") || c.SlotsLeft(2)<1)throw new Exception("Silence unavailable");
                }
                p.drafter.Drafted=true;
                c.PersonalPaused=true;
                c.SetDelegate(3);
                c.SetMovement(8);
                if(!c.Delegated)throw new Exception("Inactive hero");
                heroes.Add(p);
            }
        }finally{Rand.PopState();}
        var force=EncounterForce.Plan(group,budget,council?18:14,seed,council?GuildJob.WarCouncil:null);
        if(Flag("onewizard") && force.members.Count(m=>m.rank>0 && m.role==C.Wizard)!=1)throw new Exception("Wizard count");
        var bill=new EncounterBill();
        var faction=Faction.OfAncientsHostile;
        Rand.PushState(seed);
        try{
            foreach(var slot in force.members){
                int i=enemies.Count;
                var p=force.Spawn(slot,map,center+new IntVec3((Flag("far")?16:8)+i/7,0,i%7*2-6),faction);
                if(p==null)throw new Exception("Spawn "+slot.role);
                var c=p.GetComp<OriginComp>();
                var level=c?.Active==true?c.Build.Level:0;
                log($"UNIT {p.kindDef.defName} {p.genes?.Xenotype?.defName} {level} {slot.role} {p.equipment?.Primary?.def.defName} {slot.Power} {c?.IssuedGearPoints}");
                if(level!=slot.rank || p.kindDef!=slot.kind || !p.HostileTo(Faction.OfPlayer))throw new Exception("Changed slot "+i);
                bill.Add(p);
                enemies.Add(p);
            }
            if(Flag("cover"))for(int z=-7;z<=7;z++)
                GenSpawn.Spawn(ThingMaker.MakeThing(ThingDef.Named("Barricade"),ThingDefOf.Steel),
                    center+new IntVec3(Flag("far")?15:7,0,z),map);
            if(guard)foreach(var p in enemies)
                LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(p.Position,3f,9f),map,new[]{p});
            else LordMaker.MakeNewLord(faction,new LordJob_AssaultColony(faction,false,false,false,false,false),map,enemies);
            log($"ROSTER {group} {seed} {budget} {force.reserved:F1} {bill.Total:F1} "+string.Join(",",force.members.Select(m=>m.kind.RaceProps.Animal?-1:m.rank)));
            if(bill.Total>force.budget+.01f)throw new Exception("Exceeded budget");
        }finally{Rand.PopState();}
        bool Up(Pawn p)=>!p.Dead && !p.Downed && !p.Destroyed && p.MapHeld==map;
        var records=new List<string>();
        var standing=new HashSet<Pawn>(heroes);
        if(trace){
            ForceTrace.Install(heroes,enemies,records.Add);
            foreach(var id in args.Skip(1)){
                if(SpellLists.Index(id)<0)throw new Exception("Unknown spell "+id);
                RimDndMod.Settings.bannedSpells.Add(id);
            }
            log("TRIAL "+string.Join(" ",args));
        }
        int t=0,mark=-1;
        Rand.PushState(seed^731);
        try{
            // Player orders on the opening pause. Use normal ground targeting,
            // range, spell slots, warmup, enemy reactions and release.
            if(Flag("silence") && Flag("opening")){
                foreach(int i in Flag("both")?new[]{2,7}:new[]{2}){
                    var cleric=heroes[i].GetComp<OriginComp>();
                    var aim=center+new IntVec3(6,0,i==2?-3:4);
                    if(!cleric.BeginGround("silence",2,aim))
                        throw new Exception("Silence order rejected "+cleric.CastProblem("silence",2));
                    records.Add($"ORDER 0 H{i} silence");
                }
            }
            while(t<6000 && heroes.Any(Up) && enemies.Any(Up)){
                SyncTestPositions(heroes);
                SyncTestPositions(enemies);
                Find.TickManager.DoSingleTick();
                t++;
                if(mark<0 && (enemies[0].Dead || enemies[0].Downed || enemies[0].IsPrisoner || enemies[0].Faction==Faction.OfPlayer))mark=t;
                if(trace)for(int i=0;i<heroes.Count;i++){
                    var p=heroes[i];
                    if(!Up(p) && standing.Remove(p))records.Add($"DOWN {t} H{i}");
                    else if(Up(p) && standing.Add(p))records.Add($"UP {t} H{i}");
                }
                if(t%1200==0)log($"AT {t} {heroes.Count(Up)} {enemies.Count(Up)}");
            }
            if(trace)log("MARK "+(mark<0?"miss":(mark/60f).ToString("F2")));
            if(records.Count>0)log(string.Join("\n",records));
            log($"RESULT {group} {seed} {t} {heroes.Count(Up)} {enemies.Count(Up)} {heroes.Count(p=>p.Dead)} {enemies.Count(p=>p.Dead)}");
        }finally{Rand.PopState();}
    }
}
