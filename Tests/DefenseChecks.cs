using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeDefense(Pawn shooter,Action<bool,string> check){
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
        GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,7),Caster.Map);
        var c=p.GetComp<OriginComp>();
        var old=RimDndMod.Settings.Copy();
        try{
            RimDndMod.Settings.evasion=RimDndMod.Settings.criticals=CombatScope.All;
            p.apparel.DestroyAll();
            c.origin=new Block{Kind="Test",Base=new[]{10,20,16,10,18,10}};
            c.origin.Combine();
            c.build=new Progression{XP=355000};
            c.build.Take(C.Barbarian,Progression.Trainings(C.Barbarian)[0],"");
            var scores=c.Read().Scores;
            scores[1]=20;scores[2]=16;scores[4]=18;
            check(Math.Abs(c.UnarmoredFactor()-.75f)<.001 && c.ShotEvasion==25,"Barbarian CON supplies durability and DEX supplies evasion");
            scores[1]=10;
            check(Math.Abs(c.UnarmoredFactor()-.75f)<.001 && c.ShotEvasion==0,"DEX does not alter physical resistance");
            scores[1]=20;
            check(c.build.Take(C.Monk,"","") && c.UnarmoredFactor()==1 && c.ShotEvasion==37,"Higher Wisdom selects Monk alone");
            c.CastBoon("foresight",p,9);
            check(c.ShotEvasion==60 && c.BoonFactor("IncomingDamageFactor")==1,"Foresight obeys the cap without broad mitigation");
            check(AimCounter(4)==0 && AimCounter(15)==5 && AimCounter(25)==10,"Shooting counters up to ten points");
            var attack=shooter.GetComp<OriginComp>();
            var rifle=ThingDef.Named("Gun_AssaultRifle");
            bool ce=CombatConversions.CEFlight;
            var bullet=ThingMaker.MakeThing(ThingDef.Named(ce?"Bullet_556x45mmNATO_FMJ":"Bullet_AssaultRifle"));
            int id=Enumerable.Range(1,5000).First(i=>attack.RollWeaponCritical(i) && c.AvoidProjectile(i,shooter));
            bullet.thingIDNumber=id;
            check(!CombatConversions.Miss(bullet,p,shooter,rifle),"Critical beats capped evasion");
            var scope=typeof(CombatConversions);
            object[] args={bullet,p,shooter,rifle,null};
            AccessTools.Method(scope,"BeginExtended").Invoke(null,args);
            try{
                float Hit(){
                    var d=new DamageInfo(DamageDefOf.Bullet,10,0,-1,shooter,null,ce?bullet.def:rifle);
                    c.ApplyOpeningStrike(ref d);
                    return d.Amount;
                }
                check(Hit()==20 && Hit()==10,"Primary damage crits once and secondary damage cannot reroll");
            }finally{AccessTools.Method(scope,"EndImpact").Invoke(null,new[]{args[4]});}
            c.build=new Progression{XP=355000};
            c.build.Take(C.Cleric,Progression.Trainings(C.Cleric)[0],"");
            c.CastBoon("faithShield",p,1);
            float Blow(){
                var hit=new DamageInfo(DamageDefOf.Bullet,30,0,-1,shooter,null,rifle);
                bool absorbed=false;
                c.BoonImpact(ref hit,ref absorbed);
                return hit.Amount;
            }
            check(Blow()==12 && Blow()==30,"Shield of Faith scales with Wisdom and recharges");
            c.EndBoonFocus();
            check(!c.HasBoon("faithShield") && Blow()==30,"Concentration ends protection");
        }finally{RimDndMod.Settings.Use(old);if(!p.Destroyed)p.Destroy();}
    }
}
