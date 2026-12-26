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
    static int rogueSwings;
    static void ObserveRogueSwing(Verb __instance){
        if(mageRogue!=null && __instance.CasterPawn==mageRogue)rogueSwings++;
    }
    static void ObserveMageShot(Verb __instance,bool __result){
        if(__result && mageShots.TryGetValue(__instance,out int count))mageShots[__instance]=count+1;
    }

    internal void MageFight(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        bool fortress=GenCommandLine.CommandLineArgPassed("rrfortress");
        var positions=fortress?new[]{-6,-4,-2,0,2,4,6}:new[]{-4,0,4};
        // The runner destroys this entire save at exit. Remove original actors
        // so haulers and wandering colony animals cannot become extra targets.
        foreach(var p in map.mapPawns.AllPawnsSpawned.ToList())
            if(p!=Caster && (p.Faction==Faction.OfPlayer || p.HostileTo(Faction.OfPlayer)))p.DeSpawn();
        Caster.drafter.Drafted=true;
        Caster.jobs.StopAll();
        var center=GenRadial.RadialCellsAround(Caster.Position,72,false).OrderByDescending(c=>c.x).First(c=>
            c.DistanceToSquared(Caster.Position)>2500 && c.x>23 && c.x<map.Size.x-23 && c.z>20 && c.z<map.Size.z-20 &&
            CellRect.CenteredOn(c,15,7).All(t=>!t.Fogged(map) && t.Standable(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null));
        foreach(var cell in CellRect.CenteredOn(center,15,7))
            foreach(var t in cell.GetThingList(map).OfType<Plant>().ToList())t.Destroy();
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
            if(ExtendedArmor.Enabled && AccessTools.Property(type,"CompAmmo")?.GetValue(verb) is object ammo){
                var at=ammo.GetType();
                var selected=AccessTools.Property(at,"SelectedAmmo")?.GetValue(ammo)??AccessTools.Property(at,"CurrentAmmo")?.GetValue(ammo);
                if(selected!=null)AccessTools.Method(at,"ResetAmmoCount").Invoke(ammo,new[]{selected});
                var count=AccessTools.Property(at,"CurMagCount");
                if((int)count.GetValue(ammo)==0)count.SetValue(ammo,Math.Max(1,(int?)AccessTools.Property(at,"MagSize")?.GetValue(ammo)??1));
                log($"CE {type.Name} {selected} x{count.GetValue(ammo)}");
                check(ExtendedCombat.Loaded(verb),"Loaded "+type.Name);
            }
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
            var melee=AccessTools.DeclaredMethod(ExtendedArmor.Enabled?AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE"):
                typeof(Verb_MeleeAttack),"TryCastShot");
            h.Patch(melee,prefix:new HarmonyMethod(typeof(OriginComp),nameof(ObserveRogueSwing)));
            observed.Add(melee);
            log($"Mage field {center} CE={ExtendedArmor.Enabled} spell cap={EnemyTuning.SpellCap} activity={EnemyTuning.Activity}");
            foreach(bool baseFight in fortress?new[]{true}:new[]{false,true}){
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
                    var wizard=Spawn(true,false,baseFight?13:1,0);
                    var mage=wizard.GetComp<OriginComp>();
                    var weapon=wizard.equipment.PrimaryEq.PrimaryVerb;
                    LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,new[]{wizard});
                    int firstWound=-1,ticks=0,releases=0;
                    string warmup=null;
                    var trace=new List<string>();
                    int Injuries(Pawn p)=>p.health.hediffSet.hediffs.OfType<Hediff_Injury>().Count();
                    int initial=Injuries(wizard);
                    int duration=baseFight?1500:1200;
                    bool stray=false;
                    for(;ticks<duration && Up(wizard) && (defenders.Any(Up) || emplacements.Any(b=>b.Spawned));ticks++){
                        if(ticks%15==0 && map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Any(p=>
                            !defenders.Contains(p) && p.Position.InHorDistOf(wizard.Position,24)))stray=true;
                        if(ticks%60==0 && !wizard.IsPsychologicallyInvisible()){
                            foreach(var p in defenders.Where(Up)){
                                if(p.GetComp<OriginComp>().CastingSpell || p.stances.FullBodyBusy || p.CurJobDef==JobDefOf.AttackMelee ||
                                    p.CurJobDef==JobDefOf.AttackStatic || p.equipment.Primary==null)continue;
                                var job=JobMaker.MakeJob(baseFight?JobDefOf.AttackStatic:JobDefOf.AttackMelee,wizard);
                                if(baseFight)job.verbToUse=p.equipment.PrimaryEq.PrimaryVerb;
                                p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
                            }
                        }
                        Find.TickManager.DoSingleTick();
                        if(baseFight && StillTime.MovingInTime(wizard))duration=Math.Min(3000,Math.Max(duration,ticks+301));
                        if(firstWound<0 && Injuries(wizard)>initial)firstWound=ticks;
                        if(warmup!=mage.spells?.cast){
                            warmup=mage.spells?.cast;
                            if(!string.IsNullOrEmpty(warmup))trace.Add(ticks+" aim "+warmup+" "+(mage.spells.objectTarget?.def.defName??mage.spells.target?.def.defName??"cell"));
                        }
                        while(releases<records[mage].Count)trace.Add(ticks+" release "+records[mage][releases++]+" "+(wizard.Position-center));
                    }
                    int shots=turrets.Sum(v=>mageShots[v]),rounds=rifles.Sum(v=>mageShots[v]);
                    string mode=fortress?"fortress":baseFight?"defenses":"rogue";
                    log($"Mage vs {mode} L{mage.Build.Level} ticks={ticks} first wound={firstWound} standing mage={Up(wizard)} defenders={defenders.Count(Up)} turret shots={shots} rifle shots={rounds} mage shots={mageShots[weapon]} cast trace: "+string.Join(", ",trace));
                    log($"Turrets standing {emplacements.Count(b=>b.Spawned)}, Time Stop active {StillTime.MovingInTime(wizard)}, extra colonists in range {stray}");
                    check(mage.Build.Level==20 && ticks>0 && (firstWound>=0 || releases>0 || mageShots[weapon]>0 || !Up(wizard) || defenders.Any(d=>!Up(d))),
                        "Live L20 wizard contact vs "+mode);
                    if(baseFight)check(shots>0 && rounds>0 || fortress && !Up(wizard) && shots+rounds>0,"Live defense against wizard");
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
                    mageRogue=null;
                    Rand.PopState();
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
