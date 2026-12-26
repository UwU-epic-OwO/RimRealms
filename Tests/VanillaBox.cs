using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

// Disposable test map. Adapted from the 1.6 layout at
// https://rimworldhub.com/post/how-to-make-killbox-rimworld
public sealed partial class OriginComp
{
    sealed class BoxTrial
    {
        internal Pawn mage;
        internal IntVec3 center;
        internal readonly List<Pawn> line=new();
        internal readonly List<Building_Turret> guns=new();
        internal readonly List<Building> walls=new();
        internal readonly Dictionary<Verb,int> shots=new();
        internal readonly HashSet<MethodInfo> observed=new();
        internal readonly Harmony hooks=new("rimrealms.test.vanillabox");
        internal Verb wizardGun;
        internal int start,seen=-1,nextOrder;
        internal bool inRoom;
        internal Action<string> report;
    }
    static BoxTrial boxTrial;
    static void ObserveBoxShot(Verb __instance,bool __result){
        var s=boxTrial;
        if(__result && s!=null && s.shots.TryGetValue(__instance,out int count))
            s.shots[__instance]=count+1;
    }

    internal Pawn SetupBox(Action<bool,string> check,Action<string> log,out IntVec3 center,
        out List<Pawn> defenders,out List<Thing> structures){
        check(!ExtendedArmor.Enabled,"Standard firing lane without CE");
        var map=Caster.Map;
        var origin=PrepareCombatField(map);
        center=origin;
        var s=new BoxTrial{center=origin,report=log};
        var pieces=new List<Thing>();
        structures=pieces;
        defenders=s.line;
        IntVec3 At(int x,int z)=>origin+new IntVec3(x,0,z);
        Building Build(string id,int x,int z){
            var def=ThingDef.Named(id);
            var stuff=id switch{
                "Wall" or "Door"=>ThingDef.Named("BlocksGranite"),
                "Sandbags"=>ThingDefOf.Cloth,_=>ThingDefOf.Steel
            };
            var b=(Building)ThingMaker.MakeThing(def,def.MadeFromStuff?stuff:null);
            b.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(b,At(x,z),map,Rot4.North);
            b.TryGetComp<CompRefuelable>()?.Refuel(999f);
            pieces.Add(b);
            if(id=="Wall")s.walls.Add(b);
            return b;
        }
        // Interior x=-11..1, z=-6..6. Closed rear colonist door. Only
        // reachable mouth is (+2,0). Leave the entire entrance unoccupied.
        for(int x=-12;x<=2;x++)
            for(int z=-7;z<=7;z++){
                map.terrainGrid.SetTerrain(At(x,z),x>=-6?TerrainDefOf.Concrete:TerrainDefOf.MetalTile);
                if((x==-12 || x==2 || Math.Abs(z)==7) && (x!=2 || z!=0))
                    Build(x==-12 && z==2?"Door":"Wall",x,z);
            }
        // East to west, then north, then west. Fill all diagonal corners
        // as well as the sides so no pawn can walk around either bend.
        bool Tunnel(int x,int z)=>z==0 && x>=2 && x<=6 ||
            x==6 && z>=-4 && z<=0 || z==-4 && x>=6 && x<=12;
        for(int x=3;x<=12;x++)
            for(int z=-5;z<=1;z++){
                if(Tunnel(x,z)){map.terrainGrid.SetTerrain(At(x,z),TerrainDefOf.Concrete);continue;}
                bool adjacent=false;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)adjacent|=Tunnel(x+i,z+j);
                if(adjacent)Build("Wall",x,z);
            }
        for(int z=-4;z<=4;z++)Build("Sandbags",-6,z);
        foreach(int z in new[]{-5,1,5})Build("VanometricPowerCell",-11,z);
        map.powerNetManager.UpdatePowerNetsAndConnections_First();
        for(int i=0;i<120;i++)Find.TickManager.DoSingleTick();
        foreach(int z in new[]{-4,0,4})s.guns.Add((Building_Turret)Build("Turret_MiniTurret",-11,z));
        map.powerNetManager.UpdatePowerNetsAndConnections_First();
        for(int i=0;i<600;i++)Find.TickManager.DoSingleTick();
        check(s.guns.All(g=>g.TryGetComp<CompPowerTrader>()?.PowerOn==true &&
            map.listerBuildings.allBuildingsColonistCombatTargets.Contains(g)),"Three powered mini-turrets registered as combat targets");
        Pawn Spawn(bool hostile,IntVec3 pos){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(hostile?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                hostile?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            p.equipment.DestroyAllEquipment();
            p.apparel.DestroyAll();
            void Wear(string id,ThingDef cloth=null){
                var def=ThingDef.Named(id);
                p.apparel.Wear((Apparel)ThingMaker.MakeThing(def,def.MadeFromStuff?cloth??ThingDefOf.Cloth:null));
            }
            Wear("Apparel_Pants");Wear("Apparel_BasicShirt");Wear("Apparel_FlakVest");
            if(hostile)Wear("Apparel_Duster",ThingDefOf.Leather_Plain);
            else Wear("Apparel_SimpleHelmet",ThingDefOf.Steel);
            p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(hostile?"Gun_AssaultRifle":"Gun_ChainShotgun")));
            p.skills.GetSkill(SkillDefOf.Shooting).Level=14;
            GenSpawn.Spawn(p,pos,map);
            p.Drawer.tweener.ResetTweenedPosToRoot();
            p.Rotation=hostile?Rot4.West:Rot4.East;
            if(!hostile)p.drafter.Drafted=true;
            return p;
        }
        foreach(int z in new[]{-3,-1,1,3})s.line.Add(Spawn(false,At(-7,z)));
        var mage=s.mage=Spawn(true,At(13,-4));
        var comp=mage.GetComp<OriginComp>();
        check(comp.MakeAdventurer(PathClass.Wizard,20,"Evocation"),"Level 20 Evoker");
        comp.raidSiege=false;
        var mouth=At(2,0);
        var firing=s.line.Cast<Thing>().Concat(s.guns).ToList();
        check(firing.All(t=>!GenSight.LineOfSight(t.Position,mage.Position,map,true)),"Both bends conceal all seven defenders at approach");
        check(firing.All(t=>GenSight.LineOfSight(t.Position,mouth,map,true)),"All defenders have clear sight to the bare mouth");
        check(s.line.All(p=>p.Position.InHorDistOf(mouth,p.equipment.PrimaryEq.PrimaryVerb.verbProps.range)),
            "Four chain shotguns are within range of the entrance");
        check(mage.CanReach(s.line[0],PathEndMode.Touch,Danger.Deadly),"Ordinary assault has an open route");
        void Watch(Verb v){
            s.shots.Add(v,0);
            var method=AccessTools.Method(v.GetType(),"TryCastShot",Type.EmptyTypes);
            if(s.observed.Add(method))s.hooks.Patch(method,postfix:new HarmonyMethod(typeof(OriginComp),nameof(ObserveBoxShot)));
        }
        boxTrial=s;
        foreach(var p in s.line)Watch(p.equipment.PrimaryEq.PrimaryVerb);
        foreach(var gun in s.guns)Watch(gun.AttackVerb);
        Watch(s.wizardGun=mage.equipment.PrimaryEq.PrimaryVerb);
        s.start=GenTicks.TicksGame;
        log($"Box field {origin} wizard {mage.Position} mouth {mouth} walls {s.walls.Count}, siege={comp.raidSiege}, cap={EnemyTuning.SpellCap}, activity={EnemyTuning.Activity}");
        LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,new[]{mage});
        return mage;
    }

    internal void BoxFrame(bool final){
        var s=boxTrial;
        if(s==null)return;
        var mage=s.mage;
        int ticks=GenTicks.TicksGame-s.start;
        bool Up(Pawn p)=>p.Spawned && !p.Dead && !p.Downed;
        void Log(string message)=>s.report($"Box +{ticks} {message}");
        if(Up(mage)){
            var pos=mage.Position-s.center;
            if(!s.inRoom && pos.x>=-11 && pos.x<=1 && Math.Abs(pos.z)<=6){
                s.inRoom=true;Log("Wizard entered room at "+pos);
            }
            if(ticks>=s.nextOrder && !mage.IsPsychologicallyInvisible()){
                s.nextOrder=ticks+6;
                foreach(var p in s.line){
                    if(!Up(p) || !GenSight.LineOfSight(p.Position,mage.Position,mage.Map,true))continue;
                    if(s.seen<0){s.seen=ticks;Log($"First pawn LOS at {pos}");}
                    var gun=p.equipment.PrimaryEq?.PrimaryVerb;
                    if(gun==null || !gun.CanHitTarget(mage) || p.stances.FullBodyBusy || p.CurJobDef==JobDefOf.AttackStatic)continue;
                    var job=JobMaker.MakeJob(JobDefOf.AttackStatic,mage);
                    job.verbToUse=gun;
                    p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
                }
            }
        }
        if(!final)return;
        int turret=s.shots.Where(pair=>pair.Key.Caster is Building_Turret).Sum(pair=>pair.Value);
        int rifle=s.shots[s.wizardGun];
        Log($"Wizard at {mage.Position-s.center}, down={mage.Downed}, dead={mage.Dead}, rifle={rifle}, entered={s.inRoom}, first sight={s.seen}");
        Log($"Shotguns fired {s.shots.Values.Sum()-turret-rifle}, turrets fired {turret}, defenders standing {s.line.Count(Up)}/4, turrets standing {s.guns.Count(g=>g.Spawned)}/3");
        Log($"Turret HP {string.Join("/",s.guns.Select(g=>g.Spawned?g.HitPoints:0))}, walls damaged {s.walls.Count(w=>w.Spawned && w.HitPoints<w.MaxHitPoints)}, walls lost {s.walls.Count(w=>!w.Spawned)}");
        foreach(var method in s.observed)s.hooks.Unpatch(method,HarmonyPatchType.Postfix,s.hooks.Id);
        boxTrial=null;
    }
}
