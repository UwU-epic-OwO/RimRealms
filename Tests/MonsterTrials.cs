using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal IntVec3 BeastArena(Map map)=>PrepareCombatField(map);
    // Smoke only. Each file is a shard of paired fights, one fresh roster per row.
    static Pawn trackedDragon;
    static string terminal;
    static int poseEnd,overlaps,breathEnd,faces,primary,lunges;
    static Rot4 breathFacing;
    static void NoteMotion(int length){
        if(GenTicks.TicksGame<poseEnd)overlaps++;
        poseEnd=GenTicks.TicksGame+length;
    }
    static int fireHits;
    static string lastWound;
    static void TrialWound(RegrowthComp __instance,DamageInfo __0,float __1){
        if(__instance.parent!=trackedDragon || __1<=0)return;
        lastWound=__0.Def.defName;
        if((TypedResistance.Family(__0.Def)&DamageFamily.Fire)!=0)fireHits++;
    }
    static void CheckBreath(Pawn __0){
        if(__0!=trackedDragon)return;
        NoteMotion(__0.def.defName==SkywyrmComp.Race?54:50);
        breathEnd=poseEnd;
        breathFacing=__0.Rotation;
    }
    static void CheckStrike(Pawn __0){
        if(__0==trackedDragon && SkywyrmComp.IsNative(__0))NoteMotion(MonsterCombat.StrikeTicks);
    }
    static void CheckSweep(Pawn __0,bool __3){
        if(__0==trackedDragon)NoteMotion(__3?24:MonsterCombat.StrikeTicks);
    }
    static void CheckLunge(Pawn ___pawn){
        if(___pawn==trackedDragon)lunges++;
    }
    static void CheckPrimary(Verb __instance){
        if(__instance.CasterPawn==trackedDragon)primary++;
    }
    static void BeforeDragonDeath(Pawn __instance,Hediff __1){
        if(__instance!=trackedDragon)return;
        var h=__instance.health;
        terminal=$"{h.ShouldBeDeadFromRequiredCapacity()?.defName??"none"}|{h.InPainShock}|{h.ShouldBeDeadFromLethalDamageThreshold()}|{__1?.Part?.def.defName}|{h.hediffSet.GetPartHealth(__instance.RaceProps.body.corePart)}";
    }
    void MonsterTrials(Map map,Action<string> log){
        foreach(var _ in DragonTrialFrames(map,log,false)){}
    }
    internal IEnumerable<int> DragonTrialFrames(Map map,Action<string> log,bool record){
        int frame=0;
        if(GenCommandLine.CommandLineArgPassed("rrdragon"))
        {
            var h=new HarmonyLib.Harmony("rimrealms.trials");
            void Watch(Type type,string method,string check)=>h.Patch(HarmonyLib.AccessTools.Method(type,method),
                prefix:new HarmonyLib.HarmonyMethod(typeof(OriginComp),check));
            Watch(typeof(RegrowthComp),"PostPostApplyDamage",nameof(TrialWound));
            Watch(typeof(DragonBody),"Exhale",nameof(CheckBreath));
            Watch(typeof(MonsterSigns),"Swing",nameof(CheckStrike));
            Watch(typeof(MonsterSigns),"Sweep",nameof(CheckSweep));
            Watch(typeof(Pawn_DrawTracker),"Notify_MeleeAttackOn",nameof(CheckLunge));
            Watch(typeof(Verb_MeleeAttack),"TryCastShot",nameof(CheckPrimary));
            h.Patch(HarmonyLib.AccessTools.Method(typeof(Pawn),"Kill"),
                prefix:new HarmonyLib.HarmonyMethod(typeof(OriginComp),nameof(BeforeDragonDeath)));
        }
        var dir=GenFilePaths.SaveDataFolderPath;
        var center=PrepareCombatField(map);
        Caster.DeSpawn();
        if(GenCommandLine.CommandLineArgPassed("rrsettle"))
            for(int tick=0;tick<1500;tick++)Find.TickManager.DoSingleTick();
        var field=CellRect.CenteredOn(center,31,15);
        foreach(var cell in field)map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
        var output=Path.Combine(dir,"duels.csv");
        File.WriteAllText(output,"species,seed,level,size,ticks,result,out,deaths,damage,hp,flat,base,scores,firstHit,party,variant,followups,wings,tails,breaths,end,shock,capacity,threshold,core,pain,lost,scale,armor,terminal,flights,pushes\n");
        log($"mode={RimDndMod.Settings.mode} normalized={RimDndMod.Settings.normalizeAnimals}");
        var roles=new[]{C.Fighter,C.Cleric,C.Wizard,C.Warlock};
        var stats=new[]{new[]{16,12,14,10,12,10},new[]{14,10,14,10,16,10},new[]{10,14,14,16,12,8},new[]{10,14,14,10,10,16}};
        if(GenCommandLine.CommandLineArgPassed("rrfighters")){
            for(int i=1;i<4;i++){roles[i]=C.Fighter;stats[i]=stats[0];}
        }
        bool fireTeam=GenCommandLine.CommandLineArgPassed("rrtrollfire");
        bool cantrip=GenCommandLine.CommandLineArgPassed("rrtrollbolt");
        if(fireTeam)for(int i=2;i<4;i++){
            roles[i]=C.Wizard;
            stats[i]=new[]{10,14,14,16,12,8};
        }
        var original=map.mapPawns.AllPawnsSpawned.ToHashSet();
        bool Up(Pawn p)=>!p.Dead && !p.Downed && (p.Spawned && p.Map==map || p.ParentHolder is PawnFlyer && p.MapHeld==map);
        ThingWithComps Item(string id){
            var def=ThingDef.Named(id);
            var item=(ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?ThingDefOf.Steel:null);
            item.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal,ArtGenerationContext.Outsider);
            return item;
        }
        if(GenCommandLine.CommandLineArgPassed("rrdragon")){
            var plate=Item("Apparel_PlateArmor");
            plate.GetComp<CompQuality>().SetQuality(QualityCategory.Masterwork,ArtGenerationContext.Outsider);
            foreach(var stat in new[]{StatDefOf.ArmorRating_Sharp,StatDefOf.ArmorRating_Blunt,StatDefOf.ArmorRating_Heat})
                log($"Steel plate {stat.defName} {plate.GetStatValue(stat):F4}");
        }
        foreach(var row in File.ReadAllLines(Path.Combine(dir,"trial.txt"))){
            var a=row.Trim().Split(' ');
            if(a.Length<4)continue;
            int seed=int.Parse(a[1]),level=int.Parse(a[2]),size=int.Parse(a[3]);
            string variant=a.Length>4?a[4]:"stock";
            if(variant is not ("stock" or "ten" or "cloth" or "elite" or "boss"))throw new Exception(row);
            var team=new List<Pawn>();
            map.weatherManager.TransitionTo(WeatherDefOf.Clear);
            for(int i=0;i<size;i++){
                Rand.PushState(seed*100+i);
                try{
                    var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                        tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                        mustBeCapableOfViolence:true,fixedBiologicalAge:25,allowAddictions:false,
                        forcedXenotype:ModsConfig.BiotechActive?XenotypeDefOf.Baseliner:null));
                    foreach(var trait in p.story.traits.allTraits.ToList())p.story.traits.RemoveTrait(trait);
                    p.apparel.DestroyAll();
                    p.equipment.DestroyAllEquipment();
                    p.inventory.innerContainer.ClearAndDestroyContents();
                    if(variant!="cloth")p.apparel.Wear((Apparel)Item("Apparel_FlakVest"));
                    p.equipment.AddEquipment(Item("MeleeWeapon_LongSword"));
                    foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=10;
                    GenSpawn.Spawn(p,center+new IntVec3(roles[i]==C.Wizard && fireTeam?-9:-6,0,new[]{0,2,-2,4}[i]),map);
                    var c=p.GetComp<OriginComp>();
                    var b=c.GeneratedScores();
                    b.Base=stats[i].ToArray();
                    b.Child=b.Adult=new int[6];
                    c.ApplySpent(b);
                    c.build=AdventurerDraft(roles[i],level,false,b.Scores);
                    c.ApplySpent(b);
                    c.PrepareAdventurer(roles[i]);
                    c.Invalidate();
                    p.drafter.Drafted=true;
                    c.PersonalPaused=true;
                    c.SetDelegate(3);
                    c.SetMovement(GenCommandLine.CommandLineArgPassed("rrpursue")?-1:8);
                    if(!c.Delegated || c.Build.Level!=level || p.equipment.Primary.Stuff!=ThingDefOf.Steel ||
                        !p.equipment.Primary.TryGetQuality(out var q) || q!=QualityCategory.Normal ||
                        p.apparel.WornApparel.Count!=(variant=="cloth"?0:1) || !Up(p))throw new Exception("Roster "+row);
                    if(fireTeam && i>=2){
                        c.SetDelegate(0);
                        foreach(var id in cantrip?new[]{"bolt"}:new[]{"bolt","ray"}){
                            int page=SpellLists.Index(id);
                            if(!c.AvailablePage(page))throw new Exception("Unavailable "+id);
                            c.toLearn?.Remove(id);
                            c.unprepared?.Remove(id);
                            if(!c.Prepared(id))throw new Exception("Not prepared "+id);
                        }
                    }
                    team.Add(p);
                }finally{Rand.PopState();}
            }
            var faction=Faction.OfAncientsHostile;
            var kind=PawnKindDef.Named("RimRealms_"+a[0]);
            Rand.PushState(seed);
            bool scoped=true;
            try{
                var beast=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,forceGenerateNewPawn:true,
                    fixedBiologicalAge:kind.RaceProps.lifeStageAges.Last().minAge+1));
                if(beast is SummonedPawn)throw new Exception("Bound summon requires an owner "+row);
                bool wildlife=record && GenCommandLine.CommandLineArgPassed("rrwildfilm");
                if(!wildlife)beast.SetFactionDirect(faction);
                GenSpawn.Spawn(beast,center+new IntVec3(6,0,0),map);
                var monster=beast.GetComp<MonsterCombat>();
                monster.rank=variant=="boss"?MonsterRank.Boss:variant=="elite"?MonsterRank.Elite:MonsterRank.Ordinary;
                GuildUndead.Provision(beast);
                if(GenCommandLine.CommandLineArgPassed("rrdragon") && seed==801 && a[0]=="WildSkywyrm")
                    log($"Dragon {variant} {beast.GetStatValue(StatDefOf.ArmorRating_Sharp):F4} {beast.GetStatValue(StatDefOf.ArmorRating_Blunt):F4} {beast.GetStatValue(StatDefOf.ArmorRating_Heat):F4}");
                if(wildlife)beast.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,forceWake:true);
                else LordMaker.MakeNewLord(faction,new LordJob_AssaultColony(faction,false,false,false,false,false),map,new[]{beast});
                var c=beast.GetComp<OriginComp>();
                var b=c?.Read();
                if(!Up(beast) || !beast.HostileTo(team[0]))throw new Exception("Bad spawn "+row);
                if(b!=null && b.Kind=="Species"){
                    // Remove individual variation. Preserve each actual species baseline.
                    b.Base=OriginTemplates.Species(beast.def);
                    if(variant=="ten")b.Baseline=Block.Tens;
                    c.ApplySpent(b);
                    c.Invalidate();
                    b=c.Read();
                }
                string Vector(int[] v)=>v==null?"none":string.Join("/",v);
                if(b?.Kind!="Species")throw new Exception("No species profile "+row);
                int flat=WeaponBonuses.Flat(b,WeaponFamily.Melee);
                string profile=flat+","+Vector(b?.Baseline)+","+Vector(b?.Scores);
                string party=string.Join("|",team.Select(p=>Vector(p.GetComp<OriginComp>().Read().Scores)));
                var actors=team.Append(beast).ToList();
                var moves=new int[size];
                var contacts=new int[size];
                bool orders=GenCommandLine.CommandLineArgPassed("rrcharge");
                if(orders)foreach(var fighter in team){
                    fighter.GetComp<OriginComp>().SetDelegate(0);
                    fighter.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,beast),requestQueueing:false);
                }
                bool troll=beast.GetComp<RegrowthComp>()?.Troll==true;
                if(fireTeam && (!troll || size!=4))throw new Exception("Troll fire roster");
                fireHits=0;
                lastWound="none";
                int bolts=0,rays=0,collapsed=-1,rose=-1,nextCast=0;
                trackedDragon=beast;
                poseEnd=overlaps=breathEnd=faces=primary=lunges=0;
                terminal="";
                var camera=center.ToVector3Shifted();
                float zoom=10f;
                void Follow(){
                    var points=actors.Where(x=>x.Spawned && !x.Dead && !x.Downed).Select(p=>p.DrawPos).ToList();
                    if(beast.ParentHolder is PawnFlyer flyer)points.Add(flyer.DrawPos);
                    if(troll && beast.Spawned && beast.Downed)points.Add(beast.DrawPos);
                    if(points.Count<2)return;
                    float x=points.Min(v=>v.x),z=points.Min(v=>v.z),right=points.Max(v=>v.x),top=points.Max(v=>v.z);
                    camera=UnityEngine.Vector3.Lerp(camera,new UnityEngine.Vector3((x+right)/2,0,(z+top)/2),.16f);
                    float extent=Math.Max((right-x)*.41f,(top-z)*.7f);
                    zoom=UnityEngine.Mathf.Lerp(zoom,Math.Max(10f,4f+extent),.15f);
                    Find.CameraDriver.SetRootPosAndSize(camera,zoom);
                }
                // The game clears random scopes between rendered frames.
                // Seed generation only for films, then use the live game stream.
                if(record){
                    Rand.PopState();
                    scoped=false;
                    Find.Selector.ClearSelection();
                    for(int i=0;i<8;i++){Follow();yield return -1;}
                }
                int t=0,first=-1;
                int limit=GenCommandLine.CommandLineArgPassed("rrdragon")?5400:1800;
                int start=GenTicks.TicksGame,shot=-3,orderTick=30;
                bool live=GenCommandLine.CommandLineArgPassed("rrlive");
                while(t<limit && (Up(beast) || troll && beast.Spawned && !beast.Dead) && team.Any(Up)){
                    if(troll){
                        if(beast.Downed && collapsed<0){
                            collapsed=t;
                            log($"Troll down {t}");
                        }
                        if(!beast.Downed && collapsed>=0 && rose<0){
                            rose=t;
                            log($"Troll rose {t}");
                            if(!fireTeam)break;
                        }
                        if(fireTeam && t>=nextCast){
                            nextCast=t+10;
                            foreach(var pawn in team.Skip(2).Where(Up)){
                                var wizard=pawn.GetComp<OriginComp>();
                                if(wizard.CastingSpell)continue;
                                if(!cantrip && wizard.BeginSpell("ray",2,beast)){rays++;log($"Cast ray {t}");}
                                else if(wizard.BeginSpell("bolt",0,beast)){bolts++;log($"Cast bolt {t}");}
                            }
                        }
                    }
                    if(record){
                        Find.TickManager.CurTimeSpeed=live?TimeSpeed.Superfast:TimeSpeed.Normal;
                        Follow();
                        int grab=-1;
                        if(!live && t>=shot+3){
                            shot=t;
                            log($"Frame {frame} {t} {monster.breaths} {monster.wings} {monster.tails} {monster.flights} {team.Count(Up)}");
                            log(map.GetComponent<SpellBursts>().TrialMarks(t));
                            log("Pose "+t+" "+string.Join(" ",actors.Select(p=>!p.Spawned?"off":$"{p.Position.x}/{p.Position.z}/{p.Rotation.AsInt}/{p.CurJobDef?.defName}/{p.stances.curStance.GetType().Name}")));
                            grab=frame++;
                        }
                        yield return grab;
                        t=GenTicks.TicksGame-start;
                    }else{
                        SyncTestPositions(actors);
                        Find.TickManager.DoSingleTick();
                        t++;
                        if(GenCommandLine.CommandLineArgPassed("rrdragon"))
                            foreach(var actor in actors)if(actor.Spawned)actor.ProcessPostTickVisuals(1,field);
                    }
                    if(GenCommandLine.CommandLineArgPassed("rrdecisions") && (t is 15 or 45 or 90 or 120 or 600 or 1185 or 1245) && team[1].Spawned){
                        var probe=team[1].GetComp<OriginComp>();
                        var testCell=team[1].Position+IntVec3.East;
                        log($"Decision {t} temp={map.mapTemperature.OutdoorTemp} danger={testCell.GetDangerFor(team[1],map)} safe={probe.PatrolCell(testCell)} ready={probe.CanAutomate} busy={probe.BusyForStrike} job={team[1].CurJobDef?.defName} threat={probe.delegateThreat!=null} enemy={probe.DelegateEnemy(beast)} next={probe.nextDelegateAction-GenTicks.TicksGame} step={probe.delegateStep} post={probe.delegatePost}");
                    }
                    for(int i=0;i<size;i++){
                        var p=team[i];
                        if(moves[i]==0 && p.pather.Moving)moves[i]=t;
                        if(contacts[i]==0 && p.Spawned && beast.Spawned && p.Position.AdjacentTo8WayOrInside(beast.Position))contacts[i]=t;
                        if(orders && t>=orderTick && Up(p) && beast.Spawned && p.CurJobDef!=JobDefOf.AttackMelee &&
                            !p.stances.FullBodyBusy && p.Drafted)
                            p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,beast),requestQueueing:false);
                    }
                    if(t>=orderTick)orderTick=t+30;
                    if(GenTicks.TicksGame<breathEnd && beast.Spawned && !beast.Downed && beast.Rotation!=breathFacing)faces++;
                    if(first<0 && beast.records.GetValue(RecordDefOf.DamageDealt)>0)first=t;
                }
                string result=Up(beast)?team.Any(Up)?"timeout":"monster":team.Any(Up)?"party":"mutual";
                if(troll){
                    if(rose>=0 && !fireTeam)result="revived";
                    else if(beast.Downed && !beast.Dead)result="incapacitated";
                    log($"Troll end {t} result={result} down={collapsed} rose={rose} rays={rays} bolts={bolts} fireHits={fireHits} last={lastWound} dead={beast.Dead}");
                }
                if(record){
                    Find.TickManager.Pause();
                    if(!live){
                        log($"Frame {frame} {t} {monster.breaths} {monster.wings} {monster.tails} {monster.flights} {team.Count(Up)}");
                        yield return frame++;
                        for(int i=0;i<3;i++)yield return -1;
                    }
                }
                log($"Motion overlap={overlaps} turned={faces} primary={primary} lunge={lunges}");
                log($"Opening {row} move={string.Join("/",moves)} contact={string.Join("/",contacts)}");
                var health=beast.health;
                var set=health.hediffSet;
                var lost=string.Join("|",set.GetMissingPartsCommonAncestors().Select(h=>h.Part.def.defName));
                string diagnostic=FormattableString.Invariant($"{(beast.Dead?"dead":beast.Downed?"down":beast.Spawned?"up":"away")},{health.InPainShock},{health.ShouldBeDeadFromRequiredCapacity()?.defName},{health.ShouldBeDeadFromLethalDamageThreshold()},{set.GetPartHealth(beast.RaceProps.body.corePart)},{set.PainTotal:F3},{lost},{beast.HealthScale:F2},{beast.GetStatValue(StatDefOf.ArmorRating_Sharp):F2}");
                File.AppendAllText(output,FormattableString.Invariant(
                    $"{a[0]},{seed},{level},{size},{t},{result},{team.Count(p=>!Up(p))},{team.Count(p=>p.Dead)},{beast.records.GetValue(RecordDefOf.DamageDealt):F1},{beast.health.summaryHealth.SummaryHealthPercent:F3},{profile},{first},{party},{variant},{monster.swings},{monster.wings},{monster.tails},{monster.breaths},{diagnostic},{terminal},{monster.flights},{monster.pushes}\n"));
                while(beast.ParentHolder is PawnFlyer && t++<limit+360)Find.TickManager.DoSingleTick();
                if(beast.ParentHolder is PawnFlyer)throw new Exception("Stranded dragon");
                foreach(var p in actors.Concat(map.mapPawns.AllPawnsSpawned.Where(p=>!original.Contains(p))).Distinct().ToList()){
                    if(p.Corpse?.Spawned==true)p.Corpse.Destroy();
                    else if(p.Spawned)p.DeSpawn();
                }
                foreach(var cell in field)
                    foreach(var thing in cell.GetThingList(map).ToList())
                        if(thing is Fire or Projectile or Filth || thing.def.category==ThingCategory.Item)thing.Destroy();
            }finally{if(scoped)Rand.PopState();}
        }
        log("Monster matrix complete");
    }
}

public sealed partial class FrontierChecks
{
    IEnumerator<int> film;
    bool RecordFight(){
        if(frame++<10)return true;
        var map=Find.CurrentMap;
        film??=map.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().DragonTrialFrames(map,LogLine,true).GetEnumerator();
        if(!film.MoveNext()){film.Dispose();return false;}
        if(film.Current>=0)UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(Dir,$"shot{film.Current:D5}.png"));
        return true;
    }
    readonly Pawn[] exhibits=new Pawn[6];
    IntVec3 arena;
    void BeastShow(int tick){
        if(tick<5)return;
        var map=Find.CurrentMap;
        if(tick==5){
            var host=map.mapPawns.FreeColonistsSpawned.First();
            arena=host.GetComp<OriginComp>().BeastArena(map);
            host.DeSpawn();
            Find.Selector.ClearSelection();
            for(int i=0;i<6;i++){
                var k=PawnKindDef.Named(i<3?"RimRealms_Hydra":"RimRealms_WildSkywyrm");
                var p=exhibits[i]=PawnGenerator.GeneratePawn(new PawnGenerationRequest(k,forceGenerateNewPawn:true,
                    fixedBiologicalAge:k.RaceProps.lifeStageAges.Last().minAge+1));
                GenSpawn.Spawn(p,arena+new IntVec3(6*(i%3-1),0,i<3?3:-3),map);
                p.Rotation=Rot4.South;
                p.GetComp<MonsterCombat>().rank=(MonsterRank)(i%3);
            }
        }
        Find.CameraDriver.SetRootPosAndSize(arena.ToVector3Shifted(),7f);
        void Shot(string id)=>UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(Dir,id+".png"));
        if(tick==13)Shot("ranks");
        if(tick==15){
            MonsterSigns.Sweep(exhibits[3],true,4,true);
            MonsterSigns.Sweep(exhibits[4],true,4,false);
            MonsterSigns.Sweep(exhibits[5],false,3,false);
            for(int i=0;i<9;i++)Find.TickManager.DoSingleTick();
        }
        if(tick>=16 && tick<41){
            int head=(tick-16)/5;
            if(tick%5==1){
                for(int j=0;j<3;j++){
                    var p=exhibits[j];
                    HydraMotion.Bite(p,head);
                    p.GetComp<MonsterCombat>().headTick-=5;
                }
            }
            if(tick%5==4)Shot("bite"+head);
        }
    }
}

public sealed partial class SpellBursts
{
    internal string TrialMarks(int t)=>"Marks "+t+" "+string.Join(" ",beastMarks.Select(e=>$"{e.Kind}/{GenTicks.TicksGame-e.Start}/{VisibleFolk(e.Pawn)}/{e.Origin}"));
}
