using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// Smoke build only. ISEKAI 1.2.1 is loaded by the game, never linked into Core.
internal static class IsekaiChecks
{
    static Type Provider(string type)=>AccessTools.TypeByName("IsekaiLeveling."+type);
    static int Number(object obj,string field)=>(int)AccessTools.Field(obj.GetType(),field).GetValue(obj);
    static readonly List<(int id,string source,int amount)> events=new();
    [HarmonyPriority(Priority.Last)]
    static void Observe(ThingComp __instance,int amount,string source){
        if(__instance.parent.Faction==Faction.OfPlayer)events.Add((__instance.parent.thingIDNumber,source,amount));
    }

    sealed class Hero
    {
        internal readonly Pawn pawn;
        internal readonly OriginComp core;
        readonly ThingComp comp;
        object Stats=>comp.GetType().GetField("stats").GetValue(comp);
        internal int Level=>Number(comp,"currentLevel");
        internal int XP=>Number(comp,"currentXP");
        internal int Pending=>Number(comp,"pendingXP");
        int LastFlush=>Number(comp,"lastXPFlushTick");
        internal int Bank=>core.Build.XP;
        internal Hero(Pawn p){
            pawn=p;
            core=p.GetComp<OriginComp>();
            comp=p.AllComps.Single(c=>c.GetType().FullName=="IsekaiLeveling.IsekaiComponent");
        }
        internal void Flush()=>comp.GetType().GetMethod("FlushPendingXP").Invoke(comp,null);
        internal void Prepare(string style,int wisdom,Action<bool,string> check,Action<string> report){
            check(!core.Active && core.Advance(PathClass.Fighter,"Athletics",style),"Fresh Fighter with "+style);
            // Supply allocation points even if this save rolled a high starting level.
            comp.GetType().GetMethod("DevAddLevel").Invoke(comp,new object[]{Math.Max(3,32-Level)});
            Flush();
            var set=Stats.GetType().GetMethod("SetStat");
            set.Invoke(Stats,new object[]{Enum.Parse(set.GetParameters()[0].ParameterType,"Wisdom"),wisdom});
            int before=XP;
            comp.GetType().GetMethod("GainXP").Invoke(comp,new object[]{831,"Kill"});
            report($"Wisdom control WIS={wisdom} raw=831 adjusted={Adjusted(831)} paid={XP-before}");
            check(XP-before==Expected(831,"Kill") && Bank==0,"ISEKAI Wisdom applies before XP scaling without paying Core");
            // Start each ledger one point below a level. The control grant above is discarded.
            core.Build.XP=core.Build.Cost-1;
            int threshold=(int)comp.GetType().GetProperty("XPToNextLevel").GetValue(comp);
            comp.GetType().GetField("currentXP").SetValue(comp,threshold-1);
        }
        internal void Spend(Action<bool,string> check){
            var method=Stats.GetType().GetMethod("AllocatePoints");
            foreach(var name in new[]{"Strength","Dexterity","Vitality"}){
                var stat=Enum.Parse(method.GetParameters()[0].ParameterType,name);
                check((int)method.Invoke(Stats,new object[]{stat,1})==1,"ISEKAI point spent on "+name);
            }
        }
        int Adjusted(int raw){
            var method=Stats.GetType().GetMethod("GetStatMultiplier");
            var wisdom=Enum.Parse(method.GetParameters()[0].ParameterType,"Wisdom");
            return UnityEngine.Mathf.RoundToInt(raw*(float)method.Invoke(Stats,new[]{wisdom}));
        }
        internal int Expected(int raw,string source)=>Payment(Adjusted(raw),source);
        int Payment(int adjusted,string source){
            var settings=Provider("IsekaiMod").GetProperty("Settings").GetValue(null);
            float rate=(float)settings.GetType().GetField("XPMultiplier").GetValue(settings);
            float trait=(float)Provider("IsekaiTraitHelper").GetMethod("GetXPMultiplier")
                .Invoke(null,new object[]{pawn,Level,source});
            return Math.Max(1,UnityEngine.Mathf.RoundToInt(UnityEngine.Mathf.RoundToInt(adjusted*rate)*trait));
        }
        internal void CheckFlush(bool queued,Action<bool,string> check,Action<string> report){
            int before=XP,bank=Bank,pending=Pending;
            int expected=queued?Payment(pending,"Combat"):0;
            check(queued?pending>0:pending==0,"Pending balance on reload");
            comp.CompTickRare();
            report($"Flush {pawn.thingIDNumber} queued={pending} XP={before}->{XP} expected gain={expected}");
            check(XP==before+expected && Bank==bank && Pending==0,"ISEKAI rare tick processes only the outstanding award");
            Flush();
            check(XP==before+expected && Bank==bank && Pending==0,"A second flush cannot pay again");
        }
        internal int KillCredit(Pawn enemy,float share){
            var type=Provider("Patches.Patch_KillXP");
            int amount=(int)AccessTools.Method(type,"CalculateKillXP").Invoke(null,new object[]{enemy});
            float rank=(float)AccessTools.Method(type,"CalculateRankDifferenceBonus").Invoke(null,new object[]{comp,enemy});
            return Expected((int)(amount*Math.Max(.2f,share)*rank),"Kill");
        }
        internal string Record()=>string.Join("|",pawn.thingIDNumber,core.ClassRecord,Level,XP,Pending,LastFlush,
            Number(Stats,"strength"),Number(Stats,"dexterity"),Number(Stats,"vitality"),Number(Stats,"wisdom"),Number(Stats,"availableStatPoints"));

        internal void Measure(StatDef stat,Action<bool,string> check,Action<string> report){
            var parts=stat.parts;
            bool Isekai(StatPart part)=>part.GetType().Namespace?.StartsWith("IsekaiLeveling")==true;
            float Value(bool rr,bool provider){
                try{
                    stat.parts=parts.Where(p=>(rr || p is not (AttributePart or ClassPart)) && (provider || !Isekai(p))).ToList();
                    return stat.Worker.GetValue(StatRequest.For(pawn),true);
                }finally{stat.parts=parts;}
            }
            float basic=Value(false,false),coreOnly=Value(true,false),other=Value(false,true),both=Value(true,true);
            report($"{pawn.thingIDNumber} {stat.defName} base={basic:F6} Core={coreOnly:F6} ISEKAI={other:F6} combined={both:F6}");
            report(string.Join(" ",parts.Where(Isekai).Select(p=>p.GetType().Name)));
            check(parts.OfType<AttributePart>().Count()==1 && parts.OfType<ClassPart>().Count()==1 &&
                parts.Where(Isekai).GroupBy(p=>p.GetType()).All(g=>g.Count()==1) &&
                Math.Abs(other-basic)>.0001f && Math.Abs(both-other*coreOnly/basic)<.0001f,
                stat.defName+" modifiers apply once");
        }
    }

    static void LiveStrike(Hero hero,Action<bool,string> check,Action<string> report){
        var p=hero.pawn;
        var cell=GenAdj.CellsAdjacent8Way(p).First(c=>c.InBounds(p.Map) && c.Standable(p.Map) && c.GetFirstPawn(p.Map)==null);
        var foe=PawnGenerator.GeneratePawn(PawnKindDef.Named("Muffalo"),Faction.OfPirates,p.Map.Tile);
        GenSpawn.Spawn(foe,cell,p.Map);
        p.equipment.DestroyAllEquipment();
        p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Mace"),ThingDefOf.Steel));
        p.skills.GetSkill(SkillDefOf.Melee).Level=20;
        int prior=hero.Bank,oldXP=hero.XP;
        float Injury()=>foe.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h=>h.Severity);
        float initial=Injury();
        for(int i=0;i<15 && !foe.Downed && !foe.Dead && !events.Any(e=>e.source=="Combat");i++){
            p.stances.curStance=new Stance_Mobile();
            var attack=p.meleeVerbs.TryGetMeleeVerb(foe);
            if(attack!=null && p.meleeVerbs.TryMeleeAttack(foe,attack,false))report($"Swing {i+1} {attack.GetType().Name}");
        }
        hero.Flush();
        foreach(var entry in events)report($"Melee grant {entry.id} {entry.source} {entry.amount}");
        report($"Native melee wound={Injury()-initial} ISEKAI XP={hero.XP-oldXP} Core XP={hero.Bank-prior}");
        check(Injury()>initial && !foe.Downed && !foe.Dead && hero.Bank==prior && hero.XP>oldXP &&
            events.Any(e=>e.id==p.thingIDNumber && e.source=="Combat"),"Native melee injures a standing opponent without Core defeat XP");
    }

    internal static void Run(bool reload,Action<bool,string> check,Action<string> report){
        check(ModsConfig.IsActive("JellyCreative.IsekaiLeveling"),"ISEKAI loaded");
        report($"CE={ModsConfig.IsActive("CETeam.CombatExtended")} reload={reload} language={LanguageDatabase.activeLanguage.folderName}");
        var map=Find.CurrentMap;
        bool burst=GenCommandLine.CommandLineArgPassed("rrisekaiburst");
        var heroes=map.mapPawns.FreeColonistsSpawned.Where(p=>!p.Downed && p.GetComp<OriginComp>().CanAdvance)
            .OrderBy(p=>p.thingIDNumber).Take(2).Select(p=>new Hero(p)).ToArray();
        check(heroes.Length==2,"Two eligible colonists");
        string witness=Path.Combine(GenFilePaths.SaveDataFolderPath,"isekai.txt");
        if(!reload){
            heroes[0].Prepare("Dueling",5,check,report);
            heroes[1].Prepare("Archery",6,check,report);
        }
        new Harmony("rimrealms.tests.isekai").Patch(AccessTools.Method(Provider("IsekaiComponent"),"GainXP"),
            prefix:new HarmonyMethod(typeof(IsekaiChecks),nameof(Observe)));
        if(!reload){
            var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(enemy,CellFinder.RandomClosewalkCellNear(heroes[0].pawn.Position,map,7),map);
            enemy.health.forceDowned=true;
            enemy.health.overrideDeathOnDownedChance=0f;
            check(!enemy.Downed && enemy.HostileTo(heroes[0].pawn),"Standing pirate");
            var tracker=Provider("Patches.DamageTracker");
            var damage=(Dictionary<int,Dictionary<int,float>>)AccessTools.Field(tracker,"damageRecords").GetValue(null);
            foreach(var hero in heroes){
                int level=hero.Level;
                var hit=new DamageInfo(DamageDefOf.Blunt,8f,5f,instigator:hero.pawn,hitPart:enemy.RaceProps.body.corePart);
                hit.SetIgnoreArmor(true);
                float wound=enemy.TakeDamage(hit).totalDamageDealt;
                float input=damage[enemy.thingIDNumber][hero.pawn.thingIDNumber];
                int gain=hero.Expected((int)(input*.3f),"Combat");
                hero.Flush();
                report($"{hero.pawn.thingIDNumber} hit input={input} wound={wound} ISEKAI level={level}->{hero.Level} XP={hero.XP} Core={hero.Bank}");
                check(wound>0 && !enemy.Downed && hero.Level==level+1 && hero.XP==gain-1 &&
                    hero.Bank==hero.core.Build.Cost-1,"Hit levels ISEKAI only, leaving its excess XP");
                hero.Spend(check);
            }
            var shares=(Dictionary<Pawn,float>)tracker.GetMethod("GetAttackers").Invoke(null,new object[]{enemy});
            int pool=Experience.Defeat(enemy.kindDef.combatPower);
            var before=heroes.Select(h=>h.XP).ToArray();
            HealthUtility.DamageUntilDowned(enemy,false);
            check(enemy.Downed && !enemy.Dead,"Nonlethal downing");
            int[] awards=heroes.Select(h=>h.Bank-(h.core.Build.Cost-1)).ToArray();
            report($"Core pool={pool} shares={awards[0]}/{awards[1]}");
            check(awards.Sum()==pool && Math.Abs(awards[0]-awards[1])<=1 &&
                before.SequenceEqual(heroes.Select(h=>h.XP)),"Downing splits one Core pool and pays no ISEKAI kill XP");
            int[] kills=heroes.Select(h=>h.KillCredit(enemy,shares[h.pawn])).ToArray();
            foreach(var hero in heroes)report($"Before kill XP={hero.XP} pending={hero.Pending}");
            enemy.Kill(new DamageInfo(DamageDefOf.Blunt,100f,5f,instigator:heroes[0].pawn));
            foreach(var entry in events)report($"ISEKAI grant {entry.id} {entry.source} {entry.amount}");
            for(int i=0;i<heroes.Length;i++){
                var hero=heroes[i];
                hero.Flush();
                report($"{hero.pawn.thingIDNumber} kill share={shares[hero.pawn]} ISEKAI XP={hero.XP-before[i]} expected={kills[i]}");
                check(events.Count(e=>e.id==hero.pawn.thingIDNumber && e.source=="Combat")==1 &&
                    events.Count(e=>e.id==hero.pawn.thingIDNumber && e.source=="Kill")==1,"One hit and one kill grant");
                check(enemy.Dead && hero.XP==before[i]+kills[i] && hero.core.Advance(PathClass.Fighter,"","") &&
                    hero.Bank==awards[i]-1,"Kill pays one ISEKAI share, Core level spends the threshold once");
            }
        }else{
            check(File.ReadAllLines(witness).SequenceEqual(heroes.Select(h=>h.Record())),
                "Same pawns, levels, XP, pending awards, batch timer, class choices and ISEKAI allocations on reload");
            heroes[0].CheckFlush(burst,check,report);
            heroes[1].CheckFlush(false,check,report);
        }
        foreach(var hero in heroes){
            report($"{hero.pawn.thingIDNumber} Fighter={hero.core.Fighter} XP={hero.Bank} ISEKAI={hero.Level} XP={hero.XP} pending={hero.Pending} healthScale={hero.pawn.HealthScale}");
            check(hero.core.Fighter==2 && hero.Pending==0,"Both progression records settled");
            hero.Measure(StatDefOf.IncomingDamageFactor,check,report);
        }
        heroes[0].Measure(StatDefOf.MeleeDamageFactor,check,report);
        heroes[1].Measure(StatDefOf.AimingDelayFactor,check,report);
        if(reload){
            LiveStrike(heroes.First(h=>!h.pawn.WorkTagIsDisabled(WorkTags.Violent)),check,report);
            return;
        }
        if(burst){
            // Two small hits during ISEKAI's normal batching window. Settle only the control.
            var foe=PawnGenerator.GeneratePawn(PawnKindDef.Named("Muffalo"),Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(foe,CellFinder.RandomClosewalkCellNear(heroes[0].pawn.Position,map,7),map);
            foreach(var hero in heroes){
                var hit=new DamageInfo(DamageDefOf.Blunt,8f,5f,instigator:hero.pawn,hitPart:foe.RaceProps.body.corePart);
                hit.SetIgnoreArmor(true);
                foe.TakeDamage(hit);
                check(hero.Pending>0,"Small combat award batched by ISEKAI");
            }
            heroes[1].Flush();
            foreach(var h in heroes)report($"At save {h.pawn.thingIDNumber} XP={h.XP} pending={h.Pending}");
        }
        File.WriteAllLines(witness,heroes.Select(h=>h.Record()));
    }
}
