using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    // Test-only observer. Count actual CE armor interceptions, not hits inferred
    // from remaining apparel durability or reduced pawn injury severity.
    static HashSet<Pawn> ceGuards,ceStopped;
    static int ceHits,ceBlocks;
    static void ObserveCEImpact(DamageInfo __0,Pawn __1,bool __5){
        if(ceGuards?.Contains(__1)!=true || !__0.Def.isRanged)return;
        ceHits++;
        if(__5){ceBlocks++;ceStopped.Add(__1);}
    }

    internal void CEFirefight(Action<bool,string> check,Action<string> log){
        check(ExtendedArmor.Enabled,"CE armor active for live firefight");
        var map=Caster.Map;
        // Search the whole disposable map for a clear range. Only the exact
        // firing positions must be standable after clearing the vegetation.
        bool Open(IntVec3 t)=>!t.Fogged(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null;
        bool Positions(IntVec3 c){
            for(int i=0;i<8;i++){
                if(!(c+new IntVec3(-6,0,2*i-7)).Standable(map) ||
                   !(c+new IntVec3(6,0,2*i-7)).Standable(map))return false;
                if(i<4 && !(c+new IntVec3(-7,0,4*i-6)).Standable(map))return false;
            }
            return true;
        }
        var center=map.AllCells.First(c=>
            c.DistanceToSquared(Caster.Position)>1600 && c.x>15 && c.x<map.Size.x-15 &&
            c.z>15 && c.z<map.Size.z-15 && Positions(c) && CellRect.CenteredOn(c,15,15).All(Open));
        var guards=new List<Pawn>();
        var enemies=new List<Pawn>();
        var guns=new List<(Pawn pawn,Verb verb,string shell,Func<int> remaining,int loaded)>();
        var armor=AccessTools.DeclaredMethod(AccessTools.TypeByName("CombatExtended.ArmorUtilityCE"),"GetAfterArmorDamage");
        var h=new Harmony("rimrealms.test.cefirefight");
        bool Up(Pawn p)=>p.Spawned && !p.Downed && !p.Dead;
        Pawn Spawn(bool pirate,int x,int z){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(pirate?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                pirate?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            p.apparel.DestroyAll();
            p.equipment.DestroyAllEquipment();
            p.skills.GetSkill(SkillDefOf.Shooting).Level=16;
            var cell=center+new IntVec3(x,0,z);
            check(cell.Standable(map) && cell.GetEdifice(map)==null && cell.GetRegion(map,RegionType.Set_Passable)!=null,
                "Valid CE firing position "+cell);
            GenSpawn.Spawn(p,cell,map);
            if(!pirate)p.drafter.Drafted=true;
            return p;
        }
        void Arm(Pawn p,string shell){
            p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_PumpShotgun")));
            var verb=p.equipment.PrimaryEq.PrimaryVerb;
            var comp=AccessTools.Property(verb.GetType(),"CompAmmo").GetValue(verb);
            if(!(bool)AccessTools.Property(comp.GetType(),"UseAmmo").GetValue(comp))
                throw new InvalidOperationException("Enable CE ammunition for the mixed firefight");
            AccessTools.Method(comp.GetType(),"ResetAmmoCount").Invoke(comp,new object[]{ThingDef.Named("Ammo_12Gauge_"+shell)});
            var magazine=AccessTools.Property(comp.GetType(),"CurMagCount");
            int Left()=>(int)magazine.GetValue(comp);
            if(Left()<2 || ExtendedCombat.Ammunition(verb)!=ThingDef.Named("Bullet_12Gauge_"+shell))
                throw new InvalidOperationException("Incorrect starting magazine "+shell);
            guns.Add((p,verb,shell,Left,Left()));
        }
        ceGuards=new();
        ceStopped=new();
        ceHits=ceBlocks=0;
        h.Patch(armor,postfix:new HarmonyMethod(typeof(OriginComp),nameof(ObserveCEImpact)));
        Rand.PushState(46162);
        try{
            foreach(var cell in CellRect.CenteredOn(center,15,15))
                foreach(var plant in cell.GetThingList(map).OfType<Plant>().ToList())plant.Destroy();
            for(int i=0;i<8;i++){
                int row=2*i-7;
                var guard=Spawn(false,-6,row);
                guards.Add(guard);
                ceGuards.Add(guard);
                var c=guard.GetComp<OriginComp>();
                c.BondClass(PathClass.Wizard,5);
                guard.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("CE_Apparel_BallisticShield"),ThingDefOf.Steel));
                c.armorUntil=PowerTick+2400;
                var pirate=Spawn(true,6,row);
                enemies.Add(pirate);
                Arm(pirate,i%2==0?"Buck":"Slug");
            }
            for(int i=0;i<4;i++)Arm(Spawn(false,-7,4*i-6),i%2==0?"Slug":"Buck");
            check(guards.All(p=>p.GetComp<OriginComp>().PhysicalShield && p.GetComp<OriginComp>().Armored),
                "Eight live defenders have both ballistic shields and Mage Armor");
            int start=PowerTick;
            var tm=Find.TickManager;
            for(int phase=0;phase<24;phase++){
                foreach(var gun in guns){
                    var p=gun.pawn;
                    if(!Up(p) || p.stances.FullBodyBusy || p.equipment.PrimaryEq?.PrimaryVerb!=gun.verb ||
                        !ExtendedCombat.Loaded(gun.verb) || p.CurJobDef==JobDefOf.AttackStatic &&
                        p.CurJob.targetA.Thing is Pawn prior && Up(prior))continue;
                    var targets=p.Faction==Faction.OfPlayer?enemies:guards;
                    var target=targets.Where(Up).OrderBy(q=>p.Position.DistanceToSquared(q.Position)).FirstOrDefault();
                    if(target==null)continue;
                    var job=JobMaker.MakeJob(JobDefOf.AttackStatic,target);
                    job.verbToUse=gun.verb;
                    job.maxNumStaticAttacks=10;
                    p.jobs.StartJob(job,JobCondition.InterruptForced);
                }
                for(int tick=0;tick<60;tick++)tm.DoSingleTick();
                if(phase%6==5)log($"CE {PowerTick-start} ticks, guards {guards.Count(Up)}, pirates {enemies.Count(Up)}, ranged impacts {ceHits}, blocks {ceBlocks}, distinct shields {ceStopped.Count}");
            }
            check(PowerTick-start==1440,"CE firefight ran for 1,440 simulation ticks");
            foreach(var shell in new[]{"Buck","Slug"}){
                var spent=guns.Where(g=>g.shell==shell).Sum(g=>g.loaded-g.remaining());
                check(spent>=2,$"CE fired multiple live {shell} shells, net magazine use {spent}");
            }
            check(guns.Any(g=>g.pawn.Faction==Faction.OfPlayer && g.remaining()<g.loaded) &&
                guns.Any(g=>enemies.Contains(g.pawn) && g.remaining()<g.loaded),"Both sides fired live ammunition");
            check(ceStopped.Count>=2,"Multiple shield users intercepted live rounds");
        }finally{
            Rand.PopState();
            h.Unpatch(armor,HarmonyPatchType.Postfix,h.Id);
            ceGuards=ceStopped=null;
        }
    }
}
