using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal float BreathDefense(DamageFamily family)=>Protection().Factor(family);
}

public sealed partial class GameProbe
{
    static void SkyArmorChecks(Action<bool,string> check,Action<string> log){
        var map=Find.CurrentMap;
        var shooter=map.mapPawns.FreeColonistsSpawned.First();
        bool ce=ModsConfig.IsActive("CETeam.CombatExtended");
        bool bestiary=Bestiary.Entries.Length==8;
        check(bestiary,"Core includes the Bestiary armor fixtures");
        if(ce){
            var stats=new Block{Scores=new[]{18,16,10,10,10,10}};
            check(!WeaponBonuses.NativeArmor && WeaponBonuses.Penetration(stats,WeaponFamily.Melee)==0 &&
                WeaponBonuses.Penetration(stats,WeaponFamily.Automatic)==0,"CE keeps native melee and projectile penetration units");
        }
        int samples=ce?12:120;
        log($"CE={ce} Bestiary={bestiary} samples={samples}");
        // Force hit location, then let the loaded damage worker resolve penetration and injuries.
        float Mean(Pawn target,BodyPartRecord part,ThingDef bullet,bool ignore){
            var shot=bullet.projectile;
            int raw=shot.GetDamageAmount(null);
            float ap=ce?(float)shot.GetType().GetField("armorPenetrationSharp").GetValue(shot):shot.GetArmorPenetration(null);
            Rand.PushState(1741);
            try{
                float total=0;
                for(int i=0;i<samples;i++){
                    var hit=new DamageInfo(shot.damageDef,raw,ap,-1,shooter,part,bullet);
                    hit.SetIgnoreArmor(ignore);
                    total+=target.TakeDamage(hit).totalDamageDealt;
                    if(target.Dead || target.Destroyed || target.health.hediffSet.PartIsMissing(part))
                        throw new Exception("Lost target or part "+part.def);
                    foreach(var injury in target.health.hediffSet.hediffs.OfType<Hediff_Injury>().ToList())
                        target.health.RemoveHediff(injury);
                }
                return total/samples;
            }finally{Rand.PopState();}
        }
        var kinds=new[]{"Thrumbo","dragon",SkywyrmComp.Race,SkywyrmComp.Frost,SkywyrmComp.Storm,SkywyrmComp.Venom,
            "celestial","earth","construct","fey","fiend"};
        if(bestiary)kinds=kinds.Concat(new[]{"RimRealms_Hydra","RimRealms_Mimic","RimRealms_GelatinousCube"}).ToArray();
        bool mitigated=true,coverage=true;
        foreach(var id in kinds){
            var cell=CellFinder.RandomClosewalkCellNear(shooter.Position,map,12);
            var p=id switch{
                "dragon" or "celestial" or "construct" or "fiend"=>SummonedPawn.BindSpirit(shooter,id,cell),
                "earth"=>SummonedPawn.CallEarth(shooter,cell),
                "fey"=>SummonedPawn.CallFey(shooter,cell),
                _=>PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(id),null,tile:map.Tile,
                    forceGenerateNewPawn:true,fixedBiologicalAge:id=="Thrumbo"?18:5,canGeneratePawnRelations:false))
            };
            if(!p.Spawned)GenSpawn.Spawn(p,cell,map);
            var body=p.RaceProps.body;
            float sharp=p.GetStatValue(StatDefOf.ArmorRating_Sharp),blunt=p.GetStatValue(StatDefOf.ArmorRating_Blunt);
            if(DragonScales.Adult(p)){
                var armor=ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),ThingDefOf.Steel);
                armor.TryGetComp<CompQuality>().SetQuality(QualityCategory.Masterwork,ArtGenerationContext.Outsider);
                foreach(var stat in new[]{StatDefOf.ArmorRating_Sharp,StatDefOf.ArmorRating_Blunt,StatDefOf.ArmorRating_Heat})
                    check(p.GetStatValue(stat)+.001f>=armor.GetStatValue(stat),"Masterwork steel scale floor "+stat.defName);
            }
            // Vanilla bolt-action AP exceeds the gels' armor, so use a machine pistol for those two.
            var bullet=ThingDef.Named(ce?"Bullet_303British_FMJ":body.defName=="RR_GelBody"?"Bullet_MachinePistol":"Bullet_BoltActionRifle");
            log($"{p.def.defName} {body.defName} sharp={sharp} blunt={blunt} incoming={p.GetStatValue(StatDefOf.IncomingDamageFactor)} {bullet.defName}");
            if(id=="dragon" || SkywyrmComp.IsNative(p)){
                check(body.defName=="RR_SkywyrmBody" && body.AllParts.Count(r=>r.def.defName=="RR_DrakeWing")==2 &&
                    sharp>0 && blunt>0 && (DragonScales.Adult(p) || ce || Math.Abs(sharp-.45f)<.001f && Math.Abs(blunt-.18f)<.001f),"Skywyrm anatomy and ratings");
            }
            foreach(var part in body.AllParts){
                int count=part.groups.Count(g=>g.defName=="CoveredByNaturalArmor");
                bool surface=part.depth==BodyPartDepth.Outside && part.def.defName is not ("Eye" or "Ear" or "Nose");
                if(id!="Thrumbo" && count!=(ce && surface?1:0)){
                    coverage=false;
                    log($"Unexpected coverage for {part.Label}: {count}");
                }
                if(part!=body.corePart && part.def.defName is not ("RR_DrakeWing" or "RR_SeraphWing" or "RR_HydraHead"))continue;
                float normal=Mean(p,part,bullet,false),bypass=Mean(p,part,bullet,true);
                log($"{part.Label} covered={count} normal={normal:F3} bypass={bypass:F3}");
                mitigated &= normal<bypass && bypass>0;
            }
            p.Destroy();
        }
        check(mitigated,"Natural armor reduces projectile damage on torsos, wings and hydra heads, with a thrumbo control");
        check(coverage,"CE covers external surfaces once and leaves internal organs and soft facial features exposed");
        var parts=DefDatabase<BodyDef>.GetNamed("RR_SkywyrmBody").AllParts;
        check(new[]{"HeadAttackTool","Teeth","FrontLeftPaw","FrontRightPaw","RR_DrakeTail"}.All(
            id=>parts.Count(r=>r.groups.Any(g=>g.defName==id))==1),"Skywyrm attack groups preserved");
    }

    void SkyChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Find.CurrentMap;
        var handler=map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake());
        var kinds=new[]{SkywyrmComp.Race,SkywyrmComp.Frost,SkywyrmComp.Storm,SkywyrmComp.Venom};
        var climates=new[]{("Desert",32),("Tundra",-10),("TemperateForest",16),("TropicalSwamp",28)};
        for(int i=0;i<kinds.Length;i++){
            var (biome,temp)=climates[i];
            check(kinds.OrderByDescending(k=>SkywyrmArrival.Weight(k,biome,temp)).First()==kinds[i],"Habitat "+biome);
        }
        check(!DragonBody.InBreath(IntVec3.East,new IntVec3(4,0,2),DamageFamily.Lightning) &&
            DragonBody.InBreath(IntVec3.East,new IntVec3(4,0,2),DamageFamily.Fire),"Line and cone targeting differ");
        var entry=DefDatabase<IncidentDef>.GetNamed("RimRealms_SkywyrmArrival");
        var parms=new IncidentParms{target=map};
        var site=GenRadial.RadialCellsAround(handler.Position,60,true).First(c=>Enumerable.Range(0,55).All(index=>{
            var t=c+new IntVec3(index%11-5,0,index/11);
            return t.InBounds(map) && !t.Roofed(map) && t.Standable(map) && !t.Fogged(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null && !t.GetThingList(map).Any(o=>o.def.plant?.IsTree==true);
        }));
        Pawn dragon;
        if(!reload){
            Current.Game.GetComponent<SetupControls>().bestiaryEncounters=true;
            RimDndMod.Settings.wildDragons=false;
            check(!entry.Worker.TryExecute(parms),"World rule blocks visits");
            RimDndMod.Settings.wildDragons=true;
            check(entry.Worker.TryExecute(parms),"Visitor on home map at "+map.mapTemperature.OutdoorTemp);
            dragon=map.mapPawns.AllPawnsSpawned.Single(p=>SkywyrmComp.IsNative(p));
            check(!entry.Worker.TryExecute(parms) && dragon.mindState.exitMapAfterTick>GenTicks.TicksGame &&
                TameUtility.CanTame(dragon) && Creatures.Of(dragon).CanReward,"Single wild visitor · tamable, migrating, eligible for defeat XP");
            dragon.Position=site;
            dragon.Notify_Teleported();
            var d=dragon.GetComp<SkywyrmComp>();
            InteractionWorker_RecruitAttempt.DoRecruit(handler,dragon);
            check(dragon.Faction==Faction.OfPlayer && dragon.mindState.exitMapAfterTick<=GenTicks.TicksGame &&
                !Creatures.Of(dragon).CanReward && d.FlightBlock!=null && d.BreathBlock!=null,
                "Taming ends migration and changes reward eligibility · "+dragon.mindState.exitMapAfterTick);
            dragon.training.Train(TrainableDefOf.Obedience,handler,true);
            dragon.stances.CancelBusyStanceHard();
            check(d.FlightBlock==null && d.BreathBlock!=null,"Guard unlocks flight · "+d.FlightBlock);
            dragon.training.Train(TrainableDefOf.Release,handler,true);
            check(d.BreathBlock==null && dragon.GetGizmos().OfType<Command_Toggle>().Any(g=>g.defaultLabel=="Auto breath"),
                "Attack unlocks breath · "+d.BreathBlock);
            check(d.Fly(site+IntVec3.East),"Directed flight");
            var flyer=(site+IntVec3.East).GetThingList(map).OfType<PawnFlyer>().First(f=>f.FlyingPawn==dragon);
            for(int tick=0;tick<240 && flyer.Spawned;tick++)flyer.DoTick();
            check(dragon.Spawned && dragon.Position==site+IntVec3.East && d.FlightBlock!=null,"Land with flight cooldown");
            var hostile=BestiaryGuards.Outlaws??Find.FactionManager.AllFactions.First(f=>f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer));
            var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,hostile,map.Tile);
            GenSpawn.Spawn(foe,site+new IntVec3(4,0,0),map);
            check(foe.HostileTo(dragon) && !foe.Downed,"Hostile breath target");
            d.manualOnly=true;
            dragon.mindState.enemyTarget=foe;
            d.CompTickInterval(40);
            check(d.BreathBlock==null && !d.Fire(handler) && d.Fire(foe.Position) && !d.Fire(foe.Position),"Manual direction fires and respects cooldown");
            dragon.mindState.enemyTarget=null;
            if(foe.Spawned)foe.Destroy();
            foreach(float age in new[]{.5f,1.5f}){
                var child=PawnGenerator.GeneratePawn(new PawnGenerationRequest(dragon.kindDef,null,tile:map.Tile,
                    forceGenerateNewPawn:true,fixedBiologicalAge:age,canGeneratePawnRelations:false));
                GenSpawn.Spawn(child,site+new IntVec3(age<1?-4:-2,0,0),map);
                check(child.GetComp<OriginComp>().BreathDefense(SkywyrmComp.ElementOf(child.def.defName))==.5f,"Immature resistance");
                check(child.ageTracker.CurLifeStageIndex==(int)age && child.GetComp<SkywyrmComp>().FlightBlock!=null &&
                    Creatures.Of(child).CombatPower<Creatures.Of(dragon).CombatPower,"Life stage "+age);
                child.Rotation=Rot4.East;
            }
            dragon.Rotation=Rot4.East;
            for(int i=0;i<kinds.Length;i++){
                var k=PawnKindDef.Named(kinds[i]);
                var grown=PawnGenerator.GeneratePawn(new PawnGenerationRequest(k,null,tile:map.Tile,
                    forceGenerateNewPawn:true,fixedBiologicalAge:5f,canGeneratePawnRelations:false));
                var origin=site+new IntVec3(i*3-5,0,3);
                GenSpawn.Spawn(grown,origin,map);
                grown.Rotation=Rot4.East;
                var comp=grown.GetComp<SkywyrmComp>();
                var family=new[]{DamageFamily.Fire,DamageFamily.Cold,DamageFamily.Lightning,DamageFamily.Poison}[i];
                check(comp.Element==family && Creatures.Of(grown).profile?.resistance==family && comp.BreathBlock==null &&
                    grown.kindDef.lifeStages.Count==3 && grown.AllComps.OfType<SkywyrmComp>().Count()==1,"Element and anatomy "+k.label);
                check(grown.GetComp<OriginComp>().BreathDefense(family)==0f &&
                    grown.GetComp<OriginComp>().BreathDefense(DamageFamily.Force)==1f,"Immunity only for matching element "+k.label);
                if(i==0)check(grown.GetStatValue(StatDefOf.Flammability)==0 && !FireUtility.CanEverAttachFire(grown),"Fireproof scales");
                if(i==3)check(grown.GetStatValue(StatDefOf.ToxicResistance)>=1 && grown.GetComp<OriginComp>().VenomFactor==0,"Venom immunity");
                // Test the impact on an unarmored adult without faction xenotype rolls.
                // A random pirate can have elemental defenses or poison immunity.
                var victim=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:26,
                    allowPregnant:false,forcedXenotype:ModsConfig.BiotechActive?XenotypeDefOf.Baseliner:null));
                GenSpawn.Spawn(victim,origin+IntVec3.North,map);
                victim.apparel.DestroyAll();
                check(!victim.Downed && victim.GetComp<OriginComp>().BreathDefense(family)==1f &&
                    (i!=3 || victim.GetStatValue(StatDefOf.ToxicResistance)<1f),"Unprotected breath target "+k.label);
                var injuries=victim.health.hediffSet.hediffs;
                float before=injuries.OfType<Hediff_Injury>().Sum(h=>h.Severity);
                int missing=injuries.OfType<Hediff_MissingPart>().Count();
                DragonBody.Exhale(grown,victim.Position,24,comp.Element);
                check(i==3?victim.health.hediffSet.HasHediff(HediffDefOf.ToxicBuildup):
                    victim.Dead || injuries.OfType<Hediff_Injury>().Sum(h=>h.Severity)>before ||
                    injuries.OfType<Hediff_MissingPart>().Count()>missing,"Impact "+k.label);
                if(i==1 && !victim.Dead){
                    int duration=UnityEngine.Mathf.RoundToInt(120*victim.GetStatValue(StatDefOf.StaggerDurationFactor));
                    check(victim.stances.stagger.StaggerTicksLeft>=duration,"Frost slow · "+victim.stances.stagger.StaggerTicksLeft+" ticks, expected "+duration);
                }
                if(victim.Spawned)victim.Destroy();
            }
            // Keep blood from synthetic targets out of the lineup capture.
            foreach(var cell in GenRadial.RadialCellsAround(site,9,true).Where(c=>c.InBounds(map)))
                foreach(var stain in cell.GetThingList(map).Where(t=>t.def==ThingDefOf.Filth_Blood).ToList())stain.Destroy();
        }else{
            dragon=map.mapPawns.AllPawnsSpawned.Single(p=>SkywyrmComp.IsNative(p) && p.Faction==Faction.OfPlayer);
            var d=dragon.GetComp<SkywyrmComp>();
            log($"Reload flight {d.FlightBlock} breath {d.BreathBlock} stance {dragon.stances.curStance}");
            // Flight displays the saved breath stance before its own longer cooldown.
            for(int i=0;i<54 && dragon.stances.FullBodyBusy;i++)Find.TickManager.DoSingleTick();
            check(d.manualOnly && d.BreathBlock?.StartsWith("Ready")==true && d.FlightBlock?.StartsWith("Ready")==true &&
                dragon.training.HasLearned(TrainableDefOf.Release),"Taming, training, manual breath and cooldowns persist");
            var wing=dragon.RaceProps.body.AllParts.First(part=>part.def.defName=="RR_DrakeWing");
            dragon.health.AddHediff(HediffDefOf.MissingBodyPart,wing);
            check(!d.Wings && d.BreathOrgans && DragonBody.Plumage(dragon,"RR_DrakeWing")=="_leftgone","Injury grounds the dragon without blocking breath");
        }
        subject=dragon;
        Find.Selector.ClearSelection();
        Find.CameraDriver.SetRootPosAndSize(dragon.DrawPos-UnityEngine.Vector3.right*2,7f);
    }
}
