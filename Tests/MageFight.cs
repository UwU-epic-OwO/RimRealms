using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

// Disposable-map test only. Observe shots, warmups and releases without
// steering the wizard, forcing a hit or turning a particular winner into a test.
public sealed partial class OriginComp
{
    static Dictionary<Verb,int> mageShots;
    static Pawn mageRogue;
    // Track a hit independently at collision, interception, armor and injury.
    // CE can query one projectile more than once, and existing wounds can merge.
    sealed class ShotTrace{
        internal Pawn target;
        internal int impacts,damageCalls,absorbed,armor,stopped,injuries;
        internal float raw,after,damage,drift;
        internal readonly HashSet<int> candidates=new(),misses=new();
        internal string Report()=>$"Candidates {candidates.Count}, evaded {misses.Count}, direct impacts {impacts}, damage calls {damageCalls}, absorbed {absorbed}, armor passes {armor}, deflected {stopped}, damage {raw:F1} in / {after:F1} entering armor / {damage:F1} dealt, positive results {injuries}, peak draw offset {drift:F1}";
    }
    static ShotTrace shotTrace;
    static void TraceAvoid(Thing __0,Pawn __1,bool __result){
        if(shotTrace==null || __1!=shotTrace.target)return;
        shotTrace.candidates.Add(__0.thingIDNumber);
        if(__result)shotTrace.misses.Add(__0.thingIDNumber);
    }
    static void TraceContact(Thing __0){
        if(shotTrace!=null && __0==shotTrace.target)shotTrace.impacts++;
    }
    static void TraceDamage(Thing __instance,DamageInfo __0,DamageWorker.DamageResult __result){
        if(shotTrace==null || __instance!=shotTrace.target || !__0.Def.isRanged)return;
        shotTrace.damageCalls++;shotTrace.raw+=__0.Amount;
        if(__result?.totalDamageDealt>0){
            shotTrace.damage+=__result.totalDamageDealt;shotTrace.injuries++;
        }
    }
    static void TraceGuard(OriginComp __instance,DamageInfo __0,bool __1){
        if(shotTrace==null || __instance.parent!=shotTrace.target || !__0.Def.isRanged)return;
        if(__1)shotTrace.absorbed++;
        else shotTrace.after+=__0.Amount;
    }
    static void TraceArmor(DamageInfo __0,Pawn __1,bool __5){
        if(shotTrace==null || __1!=shotTrace.target || !__0.Def.isRanged)return;
        shotTrace.armor++;
        if(__5)shotTrace.stopped++;
    }
    static int rogueSwings;
    static void ObserveRogueSwing(Verb __instance){
        if(mageRogue!=null && __instance.CasterPawn==mageRogue)rogueSwings++;
    }
    static void ObserveMageShot(Verb __instance,bool __result){
        if(__result && mageShots.TryGetValue(__instance,out int count))mageShots[__instance]=count+1;
    }

    // Set up every firing lane, including the outer ranks. CenteredOn's
    // three-argument overload takes full dimensions, unlike its radius overload.
    IntVec3 PrepareCombatField(Map map){
        static CellRect CombatField(IntVec3 center)=>CellRect.CenteredOn(center,31,15);
        // On disposable combat maps only. Remove original actors
        // so haulers and wandering colony animals cannot become extra targets.
        foreach(var p in map.mapPawns.AllPawnsSpawned.ToList())
            if(p!=Caster && (p.Faction==Faction.OfPlayer || p.HostileTo(Faction.OfPlayer)))p.DeSpawn();
        var center=GenRadial.RadialCellsAround(Caster.Position,72,false).OrderByDescending(c=>c.x).First(c=>
            c.DistanceToSquared(Caster.Position)>2500 && c.x>23 && c.x<map.Size.x-23 && c.z>20 && c.z<map.Size.z-20 &&
            CombatField(c).All(t=>!t.Fogged(map) && !t.Roofed(map) &&
                t.GetFirstPawn(map)==null && t.GetEdifice(map)==null));
        foreach(var cell in CombatField(center)){
            foreach(var t in cell.GetThingList(map).ToList())
                if(t is Plant || t.def.category==ThingCategory.Item)t.Destroy();
            if(!cell.Standable(map))map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
        }
        if(!CombatField(center).All(t=>t.Standable(map)))
            throw new InvalidOperationException("Test range still contains blocked tiles");
        return center;
    }

    // A paused DoSingleTick bypasses Unity's render updates. CE reads
    // Thing.DrawPos when calculating a collision volume. Keep only the
    // visual root current, without touching path, stance or game position.
    static void SyncTestPositions(List<Pawn> actors){
        foreach(var pawn in actors)
            if(pawn.Spawned && !pawn.Dead)pawn.Drawer.tweener.ResetTweenedPosToRoot();
    }
    static void LoadTestMagazine(Verb verb,Action<string> log=null){
        var type=verb.GetType();
        if(ExtendedArmor.Enabled && AccessTools.Property(type,"CompAmmo")?.GetValue(verb) is object ammo){
            var at=ammo.GetType();
            var selected=AccessTools.Property(at,"SelectedAmmo")?.GetValue(ammo)??AccessTools.Property(at,"CurrentAmmo")?.GetValue(ammo);
            if(selected!=null)AccessTools.Method(at,"ResetAmmoCount").Invoke(ammo,new[]{selected});
            var count=AccessTools.Property(at,"CurMagCount");
            if((int)count.GetValue(ammo)==0)count.SetValue(ammo,Math.Max(1,(int?)AccessTools.Property(at,"MagSize")?.GetValue(ammo)??1));
            log?.Invoke($"CE {type.Name} {selected} x{count.GetValue(ammo)}");
            if(!ExtendedCombat.Loaded(verb))throw new InvalidOperationException("Empty CE magazine on "+type.Name);
        }
    }

    internal IEnumerator<bool> MageFight(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        bool fortress=GenCommandLine.CommandLineArgPassed("rrfortress");
        bool live=GenCommandLine.CommandLineArgPassed("rrlive");
        bool sync=!live && !GenCommandLine.CommandLineArgPassed("rrstaletween");
        bool lineOnly=live || GenCommandLine.CommandLineArgPassed("rrline");
        bool stationary=GenCommandLine.CommandLineArgPassed("rrstatic");
        var positions=fortress?new[]{-6,-4,-2,0,2,4,6}:new[]{-4,0,4};
        Caster.drafter.Drafted=true;
        Caster.jobs.StopAll();
        var center=PrepareCombatField(map);
        var h=new Harmony("rimrealms.test.magefight");
        var release=AccessTools.Method(typeof(OriginComp),"ReleaseSpell");
        var observed=new HashSet<MethodInfo>();
        var pawns=new List<Pawn>();
        var buildings=new List<ThingWithComps>();
        var emplacements=new List<ThingWithComps>();
        var turrets=new List<Verb>();
        var rifles=new List<Verb>();
        bool Up(Pawn p)=>p.Spawned && !p.Dead && !p.Downed;
        void Watch(Verb verb){
            var type=verb.GetType();
            LoadTestMagazine(verb,log);
            mageShots[verb]=0;
            var shot=AccessTools.Method(type,"TryCastShot",Type.EmptyTypes);
            if(observed.Add(shot))h.Patch(shot,postfix:new HarmonyMethod(typeof(OriginComp),nameof(ObserveMageShot)));
        }
        ThingWithComps Install(string name,int x,int z){
            var def=ThingDef.Named(name);
            var t=(ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?ThingDefOf.Steel:null);
            t.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(t,center+new IntVec3(x,0,z),map);
            buildings.Add(t);
            t.TryGetComp<CompRefuelable>()?.Refuel(999f);
            return t;
        }
        Pawn Spawn(bool pirate,bool melee,int x,int z){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(pirate?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                pirate?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            pawns.Add(p);
            p.apparel.DestroyAll();
            p.equipment.DestroyAllEquipment();
            p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_FlakVest")));
            p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(melee?"MeleeWeapon_LongSword":fortress && !pirate?"Gun_SniperRifle":"Gun_AssaultRifle"),melee?ThingDefOf.Steel:null));
            foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=14;
            GenSpawn.Spawn(p,center+new IntVec3(x,0,z),map);
            if(!melee){
                var gun=p.equipment.PrimaryEq.PrimaryVerb;
                Watch(gun);
                if(!pirate)rifles.Add(gun);
            }
            var c=p.GetComp<OriginComp>();
            records[c]=new();
            if(pirate){
                if(!c.MakeAdventurer(C.Wizard,20,"Evocation"))throw new Exception("Wizard build failed");
            }else{
                p.drafter.Drafted=true;
                if(fortress && !melee){
                    var block=c.GeneratedScores();
                    c.build=AdventurerDraft(C.Fighter,16,true,block?.Scores,"Champion");
                    if(block!=null)c.ApplySpent(block);
                    c.Invalidate();
                }
                if(melee){
                    var block=c.GeneratedScores();
                    c.build=AdventurerDraft(C.Rogue,20,false,block?.Scores);
                    if(block!=null)c.ApplySpent(block);
                    c.Invalidate();
                    foreach(var a in c.Actions().Where(a=>a.CanAuto).ToList())c.SetMode(a.Id,AutoMode.Eager);
                }
            }
            return p;
        }
        mageShots=new();
        rogueSwings=0;
        records=new();
        h.Patch(release,prefix:new HarmonyMethod(typeof(OriginComp),nameof(RecordStart)),
            postfix:new HarmonyMethod(typeof(OriginComp),nameof(RecordEnd)));
        try{
            void Observe(MethodInfo method,string callback){
                h.Patch(method,postfix:new HarmonyMethod(typeof(OriginComp),callback));
                observed.Add(method);
            }
            Observe(AccessTools.DeclaredMethod(typeof(CombatConversions),"Miss"),nameof(TraceAvoid));
            Observe(AccessTools.DeclaredMethod(typeof(Thing),"TakeDamage"),nameof(TraceDamage));
            Observe(AccessTools.DeclaredMethod(typeof(OriginComp),"PostPreApplyDamage"),nameof(TraceGuard));
            if(ExtendedArmor.Enabled){
                Observe(AccessTools.DeclaredMethod(AccessTools.TypeByName("CombatExtended.BulletCE"),"Impact",new[]{typeof(Thing)}),nameof(TraceContact));
                Observe(AccessTools.DeclaredMethod(AccessTools.TypeByName("CombatExtended.ArmorUtilityCE"),"GetAfterArmorDamage"),nameof(TraceArmor));
            }else Observe(AccessTools.DeclaredMethod(typeof(Bullet),"Impact",new[]{typeof(Thing),typeof(bool)}),nameof(TraceContact));
            var melee=AccessTools.DeclaredMethod(ExtendedArmor.Enabled?AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE"):
                typeof(Verb_MeleeAttack),"TryCastShot");
            h.Patch(melee,prefix:new HarmonyMethod(typeof(OriginComp),nameof(ObserveRogueSwing)));
            observed.Add(melee);
            log($"Mage field {center} CE={ExtendedArmor.Enabled} spell cap={EnemyTuning.SpellCap} activity={EnemyTuning.Activity}");
            foreach(bool baseFight in fortress || stationary || lineOnly?new[]{true}:new[]{false,true}){
                // The game checks its random stack at frame boundaries. Seed setup
                // only for a live trial, then return control to the engine.
                bool seeded=true;
                Rand.PushState(baseFight?6823:6822);
                try{
                    var defenders=new List<Pawn>();
                    if(baseFight){
                        foreach(int z in positions)Install("VanometricPowerCell",-12,z);
                        // Allow a complete power network to form before connecting the consumers.
                        map.powerNetManager.UpdatePowerNetsAndConnections_First();
                        for(int t=0;t<120;t++)Find.TickManager.DoSingleTick();
                        foreach(int z in positions){
                            var turret=Install("Turret_MiniTurret",-11,z);
                            emplacements.Add(turret);
                            var gun=AccessTools.Property(turret.GetType(),"Gun")?.GetValue(turret) as ThingWithComps;
                            var verb=AccessTools.Property(turret.GetType(),"AttackVerb")?.GetValue(turret) as Verb ??
                                gun?.TryGetComp<CompEquippable>()?.PrimaryVerb ?? throw new Exception("No attack verb "+turret.GetType());
                            turrets.Add(verb);
                        }
                        map.powerNetManager.UpdatePowerNetsAndConnections_First();
                        for(int t=0;t<600;t++)Find.TickManager.DoSingleTick();
                        foreach(var b in buildings){
                            var power=b.TryGetComp<CompPowerTrader>();
                            log($"{b.def.defName} {b.Position} net={power?.PowerNet!=null} on={power?.PowerOn} output={power?.PowerOutput}");
                        }
                        check(emplacements.All(b=>b.TryGetComp<CompPowerTrader>()?.PowerOn==true),positions.Length+" powered turrets");
                        check(emplacements.All(b=>map.listerBuildings.allBuildingsColonistCombatTargets.Contains((Building)b)),
                            "Powered turrets registered as colony combat targets");
                        foreach(var verb in turrets)Watch(verb);
                        foreach(int z in fortress?new[]{-5,-3,-1,1,3,5}:new[]{-2,2,6})defenders.Add(Spawn(false,false,-11,z));
                    }else defenders.Add(mageRogue=Spawn(false,true,0,0));
                    // The static control must start inside mini-turret range. A
                    // moving attacker starts outside and has to close the gap.
                    var wizard=Spawn(true,false,baseFight && !stationary?13:1,0);
                    var mage=wizard.GetComp<OriginComp>();
                    var weapon=wizard.equipment.PrimaryEq.PrimaryVerb;
                    if(baseFight)check(emplacements.Concat<Thing>(defenders).All(t=>
                        GenSight.LineOfSight(t.Position,wizard.Position,map,true)),"Defenders start with sight of the target");
                    shotTrace=new ShotTrace{target=wizard};
                    log($"Static={stationary} sync={sync} live={live} evasion={mage.ShotEvasion} DEX modifier={mage.SaveMod(Ability.DEX)}");
                    if(stationary){
                        mage.adventurerLevel=0;
                        var wait=JobMaker.MakeJob(JobDefOf.Wait);
                        wait.expiryInterval=3000;
                        wizard.jobs.StartJob(wait,JobCondition.InterruptForced);
                        wizard.stances.SetStance(new Stance_Cooldown(2400,LocalTargetInfo.Invalid,null));
                    }else LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,new[]{wizard});
                    int firstWound=-1,ticks=0,releases=0;
                    string warmup=null;
                    var trace=new List<string>();
                    float Injuries(Pawn p)=>p.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(i=>i.Severity);
                    float initial=Injuries(wizard);
                    int duration=baseFight?1500:1200;
                    bool stray=false;
                    var tm=Find.TickManager;
                    int start=tm.TicksGame, orderAt=0;
                    if(live){
                        Rand.PopState();
                        seeded=false;
                        Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(),18);
                    }
                    for(;ticks<duration && Up(wizard) && (defenders.Any(Up) || emplacements.Any(b=>b.Spawned));ticks=tm.TicksGame-start){
                        if(ticks%15==0 && map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Any(p=>
                            !defenders.Contains(p) && p.Position.InHorDistOf(wizard.Position,24)))stray=true;
                        if(ticks>=orderAt && !wizard.IsPsychologicallyInvisible()){
                            orderAt=ticks+60;
                            foreach(var p in defenders.Where(Up)){
                                if(p.GetComp<OriginComp>().CastingSpell || p.stances.FullBodyBusy || p.CurJobDef==JobDefOf.AttackMelee ||
                                    p.CurJobDef==JobDefOf.AttackStatic || p.equipment.Primary==null)continue;
                                var job=JobMaker.MakeJob(baseFight?JobDefOf.AttackStatic:JobDefOf.AttackMelee,wizard);
                                if(baseFight)job.verbToUse=p.equipment.PrimaryEq.PrimaryVerb;
                                p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
                            }
                        }
                        if(live){
                            // Let RimWorld run its real update and draw loop. No test-side repositioning.
                            int stalled=0;
                            do{
                                foreach(var w in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())w.Close(false);
                                tm.CurTimeSpeed=TimeSpeed.Normal;
                                yield return true;
                                if(++stalled>900)throw new InvalidOperationException("Live combat clock stalled");
                            }while(tm.TicksGame==start+ticks);
                        }else{
                            // DoSingleTick skips render-frame tweening. CE computes pawn
                            // collision bounds from DrawPos, which can otherwise be dozens
                            // of cells behind a moving pawn. A negative control opts out.
                            if(sync)SyncTestPositions(pawns);
                            tm.DoSingleTick();
                        }
                        if(Up(wizard)){
                            var offset=wizard.DrawPos-wizard.Position.ToVector3Shifted();
                            shotTrace.drift=Math.Max(shotTrace.drift,MathF.Sqrt(offset.x*offset.x+offset.z*offset.z));
                        }
                        if(baseFight && StillTime.MovingInTime(wizard))duration=Math.Min(3000,Math.Max(duration,ticks+301));
                        if(firstWound<0 && Injuries(wizard)>initial)firstWound=ticks;
                        if(warmup!=mage.spells?.cast){
                            warmup=mage.spells?.cast;
                            if(!string.IsNullOrEmpty(warmup))trace.Add(ticks+" aim "+warmup+" "+(mage.spells.objectTarget?.def.defName??mage.spells.target?.def.defName??"cell"));
                        }
                        while(releases<records[mage].Count)trace.Add(ticks+" release "+records[mage][releases++]+" "+(wizard.Position-center));
                    }
                    tm.Pause();
                    int shots=turrets.Sum(v=>mageShots[v]),rounds=rifles.Sum(v=>mageShots[v]);
                    string mode=fortress?"fortress":baseFight?"defenses":"rogue";
                    log($"Mage vs {mode} L{mage.Build.Level} ticks={ticks} first wound={firstWound} standing mage={Up(wizard)} defenders={defenders.Count(Up)} turret shots={shots} rifle shots={rounds} mage shots={mageShots[weapon]} cast trace: "+string.Join(", ",trace));
                    log(shotTrace.Report());
                    log($"Turrets standing {emplacements.Count(b=>b.Spawned)}, Time Stop active {StillTime.MovingInTime(wizard)}, extra colonists in range {stray}");
                    check(mage.Build.Level==20 && ticks>0 && (firstWound>=0 || releases>0 || mageShots[weapon]>0 || !Up(wizard) || defenders.Any(d=>!Up(d))),
                        "Live L20 wizard contact vs "+mode);
                    if(sync)check(shotTrace.drift<=2,"Paused draw root follows pawn movement");
                    if(stationary && ExtendedArmor.Enabled)
                        check(shotTrace.impacts>0 && shotTrace.damageCalls>0 && shotTrace.armor>0,
                            "Stationary control registers native CE impacts and armor checks");
                    if(baseFight)check(shots>0 && rounds>0 || !Up(wizard) && shots+rounds>0,
                        "Defenders fire before the fight ends");
                    else{
                        log("Rogue melee attempts "+rogueSwings);
                        check(rogueSwings>0,"Rogue attempted melee attacks");
                    }
                }finally{
                    foreach(var p in pawns){
                        if(p.Corpse is Corpse corpse)corpse.Destroy();
                        else if(!p.Destroyed)p.Destroy();
                    }
                    foreach(var b in buildings)if(!b.Destroyed)b.Destroy();
                    foreach(var shot in map.listerThings.AllThings.OfType<Projectile>().Where(p=>p.Position.InHorDistOf(center,30)).ToList())shot.Destroy();
                    pawns.Clear();
                    shotTrace=null;
                    mageRogue=null;
                    if(seeded)Rand.PopState();
                }
            }
        }finally{
            foreach(var method in observed)h.Unpatch(method,HarmonyPatchType.All,h.Id);
            h.Unpatch(release,HarmonyPatchType.All,h.Id);
            mageShots=null;
            records=null;
        }
    }
}
