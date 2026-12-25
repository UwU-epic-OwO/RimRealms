using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Exercise the actual CE verb, ammo component, per-shell loading and projectile ticks.
    // Pause while counting volleys, then let CE finish recovery between attacks.
    internal void CEFollowChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var pos=GenRadial.RadialCellsAround(Caster.Position,50,false).First(c=>
            c.DistanceToSquared(Caster.Position)>100 && Enumerable.Range(0,8).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null;
            }));
        Pawn Spawn(bool friendly,int distance){
            var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                friendly?PawnKindDefOf.Colonist:PawnKindDef.Named("Muffalo"),friendly?Faction.OfPlayer:Faction.OfPirates,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                mustBeCapableOfViolence:friendly,developmentalStages:DevelopmentalStage.Adult));
            GenSpawn.Spawn(pawn,pos+IntVec3.East*distance,map);
            return pawn;
        }
        Rand.PushState(14408);
        var shooter=Spawn(true,0);
        Pawn target=null;
        try{
            shooter.equipment.DestroyAllEquipment();
            shooter.apparel.DestroyAll();
            shooter.skills.GetSkill(SkillDefOf.Shooting).Level=20;
            shooter.drafter.Drafted=true;
            var c=shooter.GetComp<OriginComp>();
            c.build=new Progression{XP=50000};
            for(int i=1;i<=3;i++)
                if(!c.Build.Take(C.Fighter,i==1?"Athletics":"",i==1?"Defense":"",i==3?"Battle Master":"",i==3?"Parry":null))
                    throw new Exception("Fighter draft");
            for(int i=1;i<=3;i++)
                if(!c.Build.Take(C.Cleric,i==3?"Medicine":"","",i==3?"War":""))throw new Exception("Cleric draft");
            c.Invalidate();
            shooter.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_PumpShotgun")));
            var gun=shooter.equipment.PrimaryEq.PrimaryVerb;
            var ammo=AccessTools.Property(gun.GetType(),"CompAmmo").GetValue(gun);
            var type=ammo.GetType();
            var count=AccessTools.Property(type,"CurMagCount");
            int Left()=>(int)count.GetValue(ammo);
            check((bool)AccessTools.Property(type,"UseAmmo").GetValue(ammo),"CE ammunition enabled");
            var slug=ThingDef.Named("Ammo_12Gauge_Slug");
            var buck=ThingDef.Named("Ammo_12Gauge_Buck");
            AccessTools.Method(type,"ResetAmmoCount").Invoke(ammo,new object[]{buck});
            count.SetValue(ammo,1);
            var stack=ThingMaker.MakeThing(slug);
            stack.stackCount=4;
            check(shooter.inventory.innerContainer.TryAdd(stack,false),"Shooter carries four spare slugs before firing");
            AccessTools.Property(type,"SelectedAmmo").SetValue(ammo,slug);
            check(ExtendedCombat.Ammunition(gun)==ThingDef.Named("Bullet_12Gauge_Buck"),
                "Selecting slugs leaves the loaded buckshot active");
            float damage=0;
            float Wounds()=>target.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h=>h.Severity);
            void Fire(string shell,int expected){
                target=Spawn(false,4);
                var before=Wounds();
                shooter.stances.SetStance(new Stance_Cooldown(120,target,gun));
                int uses=c.Balance("warpriest"),loaded=Left();
                log($"CE {shell} before follow-up, magazine {loaded}, charges {uses}, blocked {c.Blocked("warpriest")}");
                log($"CE {shell} equipped={shooter.equipment.PrimaryEq?.PrimaryVerb==gun} loaded={ExtendedCombat.Loaded(gun)} hostile={c.MartialEnemy(target,10)} verb={c.PriestAttack(target)?.GetType().Name}");
                bool fired=c.ExtraSwing("warpriest",target);
                log($"CE {shell} started={fired} remaining={c.Balance("warpriest")} ready={c.priestReady-PowerTick}");
                check(fired && c.Balance("warpriest")==uses-1 &&
                    c.priestReady==PowerTick+360 && !c.ExtraSwing("warpriest",target),
                    "War Priest starts exactly one bonus attack during recovery with "+shell);
                for(int i=0;i<3 && Left()==loaded;i++)gun.WarmupComplete();
                var shots=map.listerThings.ThingsOfDef(ThingDef.Named("Bullet_12Gauge_"+shell)).ToArray();
                check(Left()==loaded-1 && shots.Length==expected && c.Balance("warpriest")==uses-1,
                    $"CE spent one shell and one charge for {shots.Length} {shell} projectiles");
                foreach(var shot in shots){
                    var tick=AccessTools.Method(shot.GetType(),"Tick",Type.EmptyTypes);
                    for(int j=0;j<90 && shot.Spawned;j++)tick.Invoke(shot,null);
                }
                damage+=Math.Max(0,Wounds()-before);
                log($"CE {shell} new injury severity {Wounds()-before}");
                check(shots.All(s=>!s.Spawned),"CE resolves the entire "+shell+" volley");
                if(target.Spawned)target.Destroy();
                shooter.stances.CancelBusyStanceHard();
            }
            Fire("Buck",9);
            // Isolate the empty-magazine check from cooldown and remaining charges.
            int ready=c.priestReady;
            c.priestReady=0;
            c.RestoreCharge("warpriest",1);
            target=Spawn(false,4);
            int available=c.Balance("warpriest");
            check(available>0 && c.Blocked("warpriest")==null && !ExtendedCombat.Loaded(gun) &&
                !c.ExtraSwing("warpriest",target) && c.Balance("warpriest")==available &&
                c.priestReady==0 && Left()==0,"Empty magazine refuses bonus shot without spending a charge or cooldown");
            target.Destroy();
            c.priestReady=ready;
            shooter.jobs.StopAll();
            AccessTools.Method(type,"LoadAmmo").Invoke(ammo,new object[]{stack,true});
            check(Left()>0 && Left()+(stack.Destroyed?0:stack.stackCount)==4 &&
                ExtendedCombat.Ammunition(gun)==ThingDef.Named("Bullet_12Gauge_Slug"),
                "CE reload transfers actual slugs from inventory without duplication");
            shooter.jobs.StopAll();
            for(int tick=0;tick<361;tick++)Find.TickManager.DoSingleTick();
            check(PowerTick>ready && shooter.equipment.PrimaryEq?.PrimaryVerb==gun &&
                ExtendedCombat.Loaded(gun),"CE retains the reloaded shotgun through the War Priest cooldown");
            Fire("Slug",1);
            check(damage>0,"CE follow-up fire deals real injury damage");
            shooter.equipment.DestroyAllEquipment();
            target=Spawn(false,1);
            var melee=c.LegalSwing(target);
            check(melee!=null,"CE melee verb available before Action Surge");
            var stance=new Stance_Cooldown(120,target,melee);
            shooter.stances.SetStance(stance);
            check(c.Immediate("surge") && c.Surging && c.Balance("surge")==0 && c.surgeReady==PowerTick+360 &&
                c.ExtraSwing("surge",target)==false && shooter.stances.curStance==stance && stance.ticksLeft==120,
                "CE Action Surge grants self haste, spends one use and preserves recovery");
        }finally{
            if(target?.Spawned==true)target.Destroy();
            if(shooter.Spawned)shooter.Destroy();
            Rand.PopState();
        }
    }
}
