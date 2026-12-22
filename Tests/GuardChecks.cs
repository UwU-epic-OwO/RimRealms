using System;
using Verse;
using System.Linq;
using RimWorld;
using UnityEngine;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    void ProbeBulwark(Action<bool,string> check){
        if(ModsConfig.RoyaltyActive || !Sensitive)return;
        var state=(bulwarkDue,usedCharges);
        bulwarkDue=0;
        usedCharges=null;
        var map=Caster.Map;
        var cell=Caster.Position;
        Thing shield=null;
        try{
            int dice=Charges("psionic",DiceLimit);
            check(!DeployBulwark(IntVec3.Invalid) && Charges("psionic",DiceLimit)==dice,"Invalid bulwark costs nothing");
            check(DeployBulwark(cell) && Charges("psionic",DiceLimit)==dice-1 && !DeployBulwark(cell),"Bulwark spends one die and starts recovery");
            shield=map.listerThings.ThingsInGroup(ThingRequestGroup.ProjectileInterceptor).First(t=>t.def==BulwarkDef);
            var comp=shield.TryGetComp<CompProjectileInterceptor>();
            check(comp.Active && !comp.Props.interceptAirProjectiles && !BulwarkCell(cell),"Bulwark registered with native interceptor and excludes overlap");
            if(!CombatConversions.CEFlight){
                var round=(Projectile)GenSpawn.Spawn(ThingDef.Named("Bullet_AssaultRifle"),cell,map);
                try{
                    round.Launch(Caster,Caster,Caster,ProjectileHitFlags.All);
                    var center=cell.ToVector3Shifted();
                    var inside=center+Vector3.right*4.7f;
                    var outside=center+Vector3.right*5.1f;
                    check(!comp.CheckIntercept(round,inside,outside) && comp.CheckIntercept(round,outside,inside),
                        "Bulwark lets shots out and intercepts incoming fire");
                }finally{if(!round.Destroyed)round.Destroy();}
            }else{
                var round=ThingMaker.MakeThing(ThingDef.Named("Bullet_556x45mmNATO_FMJ"));
                var type=round.GetType();
                var center=cell.ToVector3ShiftedWithAltitude(.5f);
                var inside=center+Vector3.right*4.7f;
                var outside=center+Vector3.right*5.1f;
                HarmonyLib.AccessTools.Field(type,"launcher").SetValue(round,Caster);
                bool Cross(Vector3 start,Vector3 end){
                    HarmonyLib.AccessTools.Field(type,"LastPos").SetValue(round,start);
                    HarmonyLib.AccessTools.Field(type,"exactPosition").SetValue(round,end);
                    return (bool)HarmonyLib.AccessTools.Method(type,"CheckIntercept").Invoke(round,new object[]{shield,comp,false});
                }
                check(!Cross(inside,outside) && Cross(outside,inside),"CE bullet crosses outward and is intercepted inward");
            }
        }finally{
            if(shield?.Spawned==true)shield.Destroy();
            (bulwarkDue,usedCharges)=state;
        }
    }
    internal void ProbeGuard(Action<bool,string> check){
        var state=(build,defenseReady,shiftReady,markedPrey,markUntil,hunterWindows);
        void Train(C path,int rank,string sub){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(path,i==1?Progression.Trainings(path)[0]:"",path==C.Fighter && i==1?"Dueling":"",i==3?sub:""))
                    throw new Exception("Guard training "+sub+i);
            Invalidate();
        }
        try{
            Train(C.Fighter,9,"Battle Master");
            check(DiePower==8,"Battle Master begins with d8");
            Train(C.Fighter,10,"Battle Master");
            check(DiePower==10 && ParryPower==30+2*GuardDex,"Improved Superiority raises Precision Attack and Parry");
            Train(C.Fighter,14,"Psi Warrior");
            check(FieldRange==10,"Protective Field base range");
            Train(C.Fighter,15,"Psi Warrior");
            check(FieldRange==20,"Bulwark of Force doubles field range");
            ProbeBulwark(check);
            defenseReady=0;
            shiftReady=PowerTick+360;
            Train(C.Fighter,16,"Psi Warrior");
            check(TechniqueProtection()==.85f,"Tactical Shift base protection");
            Train(C.Fighter,17,"Psi Warrior");
            check(TechniqueProtection()==.65f,"Unbroken Guard during Tactical Shift");
            shiftReady=PowerTick+180;
            check(TechniqueProtection()==1,"Unbroken Guard ends during recovery");
            Train(C.Ranger,6,"Gloom Stalker");
            check(DevilSight && !SaveTrained(Ability.WIS),"Umbral Sight precedes Iron Mind");
            Train(C.Ranger,7,"Gloom Stalker");
            check(SaveTrained(Ability.WIS),"Iron Mind grants Wisdom saves");
            Train(C.Ranger,18,"Hunter");
            check(!SaveTrained(Ability.WIS) && FeralSense(Caster),"Feral Senses independent of subclass");
            Train(C.Ranger,7,"Hunter");
            hunterWindows=null;
            markedPrey=Caster;
            markUntil=PowerTick+360;
            var other=new Pawn();
            check(HunterGuard(Caster)==1 && HunterGuard(other)==1 && HunterGuard(Caster)==.6f,
                "Multiattack Defense tracks each attacker independently");
            hunterWindows[Caster.thingIDNumber]=PowerTick;
            check(HunterGuard(Caster)==1,"Multiattack Defense expires at three seconds");
            Train(C.Ranger,15,"Hunter");
            check(HunterGuard(Caster)==.3f && HunterGuard(other)==.6f,"Superior defense halves only marked attacks");
            Build.RetrainPick(7,"Escape the Horde");
            Invalidate();
            check(HunterGuard(Caster)==.5f && HunterGuard(other)==1,"Escape the Horde excludes Multiattack Defense");
            markUntil=PowerTick;
            check(HunterGuard(Caster)==1,"Superior defense ends with the mark");
        }
        finally{
            (build,defenseReady,shiftReady,markedPrey,markUntil,hunterWindows)=state;
            Invalidate();
        }
    }
}
