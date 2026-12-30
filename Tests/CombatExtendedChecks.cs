using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CombatExtendedChecks(Action<bool,string> check,Action<string> log){
        check(ModsConfig.IsActive("CETeam.CombatExtended"),"Combat Extended enabled");
        var map=Caster.Map;
        var pos=GenRadial.RadialCellsAround(Caster.Position,50,false).First(c=>
            c.DistanceToSquared(Caster.Position)>100 && Enumerable.Range(0,7).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null;
            }));
        Pawn Spawn(PawnKindDef kind,Faction faction,int offset){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,
                forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:kind==PawnKindDefOf.Colonist,
                developmentalStages:DevelopmentalStage.Adult));
            GenSpawn.Spawn(p,pos+IntVec3.East*offset,map);
            return p;
        }
        var fighter=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,0);
        var foe=Spawn(PawnKindDef.Named("Muffalo"),Faction.OfPirates,5);
        Thing missile=null;
        try{
            fighter.equipment.DestroyAllEquipment();
            fighter.apparel.DestroyAll();
            var gun=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle"));
            fighter.equipment.AddEquipment(gun);
            var verb=fighter.equipment.PrimaryEq.PrimaryVerb;
            log("Rifle verb "+verb.GetType().FullName);
            check(verb is not Verb_LaunchProjectile && ExtendedCombat.FiresProjectile(verb),
                "CE weapon is eligible for Precision Attack");
            var ammo=AccessTools.Property(verb.GetType(),"CompAmmo").GetValue(verb);
            var count=AccessTools.Property(ammo.GetType(),"CurMagCount");
            count.SetValue(ammo,1);
            check(ExtendedCombat.Loaded(verb) && ExtendedCombat.Ammunition(verb)?.projectile!=null,
                "War Priest reads the CE magazine and its actual projectile");
            AccessTools.Method(ammo.GetType(),"Notify_ShotFired").Invoke(ammo,new object[]{1});
            check((int)count.GetValue(ammo)==0 && !ExtendedCombat.Loaded(verb) &&
                fighter.GetComp<OriginComp>().PriestAttack(foe)==null,"CE shot empties magazine and blocks bonus ranged attacks");
            var def=ThingDef.Named("Pilum_Thrown");
            log("Pilum type "+def.thingClass.FullName);
            missile=ExtendedCombat.ThrowPilum(def,fighter,foe);
            check(missile!=null && missile.Spawned && missile is not Projectile,
                "Quick Toss launches a native CE projectile");
            var tick=AccessTools.Method(missile.GetType(),"Tick",Type.EmptyTypes);
            for(int i=0;i<90 && missile.Spawned;i++)tick.Invoke(missile,null);
            check(!missile.Spawned,"CE pilum resolves its ballistic flight");
            log("CE pilum injuries "+foe.health.hediffSet.hediffs.OfType<Hediff_Injury>().Count());
            if(foe.Spawned)foe.Destroy();
            foreach(var shell in new[]{"Buck","Slug"}){
                foe=Spawn(PawnKindDef.Named("Muffalo"),Faction.OfPirates,5);
                fighter.equipment.DestroyAllEquipment();
                fighter.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_PumpShotgun")));
                verb=fighter.equipment.PrimaryEq.PrimaryVerb;
                ammo=AccessTools.Property(verb.GetType(),"CompAmmo").GetValue(verb);
                bool useAmmo=(bool)AccessTools.Property(ammo.GetType(),"UseAmmo").GetValue(ammo);
                if(!useAmmo && shell=="Slug"){log("CE ammo disabled, skipped alternate shell");break;}
                if(useAmmo)AccessTools.Method(ammo.GetType(),"ResetAmmoCount").Invoke(ammo,
                    new object[]{ThingDef.Named("Ammo_12Gauge_"+shell)});
                count.SetValue(ammo,2);
                var projectile=ExtendedCombat.Ammunition(verb);
                check(projectile==ThingDef.Named("Bullet_12Gauge_"+shell),"CE reads selected shell "+shell);
                fighter.stances.CancelBusyStanceHard();
                check(verb.TryStartCastOn(foe),"CE pump shotgun starts "+shell);
                // Complete the initial warmup and optional CE aiming phase on this paused map.
                for(int j=0;j<3 && (int)count.GetValue(ammo)==2;j++)verb.WarmupComplete();
                var shots=map.listerThings.ThingsOfDef(projectile).ToArray();
                log($"CE {shell} projectiles {shots.Length} magazine {count.GetValue(ammo)}");
                check(shots.Length==(shell=="Buck"?9:1) && (int)count.GetValue(ammo)==1,
                    "CE spends exactly one shell per volley "+shell);
                foreach(var shot in shots){
                    var advance=AccessTools.Method(shot.GetType(),"Tick",Type.EmptyTypes);
                    // Missed pellets can cross the map before despawning. Allow ten seconds of flight.
                    for(int i=0;i<600 && shot.Spawned;i++)advance.Invoke(shot,null);
                }
                check(shots.All(s=>!s.Spawned),"CE volley resolves "+shell);
                if(foe.Spawned)foe.Destroy();
            }
            if(foe.Spawned)foe.Destroy();
            foe=Spawn(PawnKindDef.Named("Muffalo"),Faction.OfPirates,1);
            fighter.stances.CancelBusyStanceHard();
            fighter.equipment.DestroyAllEquipment();
            fighter.apparel.DestroyAll();
            var defender=fighter.GetComp<OriginComp>();
            defender.build=new Progression{XP=355000};
            for(int n=1;n<=3;n++)defender.Build.Take(PathClass.Fighter,n==1?"Athletics":"",n==1?"Defense":"",
                n==3?"Battle Master":"",n==3?"Parry":null);
            defender.Invalidate();
            defender.parryUntil=PowerTick+180;
            int dice=defender.DiceLeft;
            var pellet=new DamageInfo(DamageDefOf.Bullet,10,1,-1,foe,weapon:ThingDef.Named("Gun_PumpShotgun"));
            check(!defender.TryParry(ref pellet) && defender.Guarding && defender.DiceLeft==dice,
                "Point blank shotgun damage preserves Parry");
            var cut=new DamageInfo(DamageDefOf.Cut,15,1,-1,foe);
            check(defender.TryParry(ref cut) && cut.Amount==0 && defender.DiceLeft==dice-1,
                "Adjacent melee spends one die after shotgun damage");
            var shield=(Apparel)ThingMaker.MakeThing(ThingDef.Named("CE_Apparel_MeleeShield"),ThingDefOf.Steel);
            fighter.apparel.Wear(shield);
            defender.armorUntil=PowerTick+360;
            var kit=ExtendedArmor.Kit(fighter.apparel.WornApparel,fighter,fighter.RaceProps.body.corePart,
                StatDefOf.ArmorRating_Sharp,false);
            check(kit.Contains(shield) && kit.Contains(ExtendedArmor.Shell),"CE physical shield survives Mage Armor substitution");
            check(defender.PhysicalShield,"Equipped CE melee shield qualifies for shield features");
            fighter.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle")));
            check(!defender.PhysicalShield,"A two-handed CE rifle disables shield features");
            fighter.equipment.DestroyAllEquipment();
            fighter.apparel.DestroyAll();
            check(!defender.PhysicalShield,"Mage Armor alone cannot enable shield features");
            var ballistic=(Apparel)ThingMaker.MakeThing(ThingDef.Named("CE_Apparel_BallisticShield"),ThingDefOf.Steel);
            fighter.apparel.Wear(ballistic);
            var torso=fighter.RaceProps.body.corePart;
            var incoming=new DamageInfo(DamageDefOf.Bullet,8,4,-1,foe,torso,ThingDef.Named("Bullet_12Gauge_Buck"));
            var args=new object[]{incoming,fighter,torso,false,false,false};
            var resolver=AccessTools.DeclaredMethod(AccessTools.TypeByName("CombatExtended.ArmorUtilityCE"),"GetAfterArmorDamage");
            var blocked=(DamageInfo)resolver.Invoke(null,args);
            log($"CE ballistic shield absorbed {args[5]}, remaining {blocked.Amount}");
            check(defender.PhysicalShield && (bool)args[5] && blocked.Amount==0,
                "CE ballistic shield intercepts torso buckshot before Mage Armor");
        }finally{
            if(missile?.Spawned==true)missile.Destroy();
            if(fighter.Spawned)fighter.Destroy();
            if(foe.Spawned)foe.Destroy();
        }
    }
}
