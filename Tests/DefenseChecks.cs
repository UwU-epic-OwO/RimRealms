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
            void Train(C path,int levels,string sub,string final=null){
                c.build=new Progression{XP=355000};
                for(int i=1;i<=levels;i++)
                    if(!c.build.Take(path,c.build.NeedsTraining(path)?c.build.AvailableTrainings(path).First():"",
                        "",i==3?sub:"",i==levels?final:null))throw new Exception("Defense training "+path+i);
                c.Invalidate();
            }
            Train(C.Rogue,18,"Thief");
            check(c.Elusive,"Elusive prevents weapon criticals");
            if(ExtendedCritical.Enabled){
                var chance=AccessTools.DeclaredMethod(AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE"),"GetComparativeChanceAgainst");
                check((float)chance.Invoke(null,new object[]{shooter,p,DefDatabase<StatDef>.GetNamed("MeleeCritChance"),.1f,1f})==0,"CE respects Elusive");
            }
            Train(C.Warlock,15,"Fiend","Eldritch Armor");
            check(c.PlateProtection && !c.Armored,"Eldritch Armor uses the plate pass without starting a timer");
            Train(C.Cleric,1,"","Protector");
            if(!c.build.Take(C.Druid,c.build.NeedsTraining(C.Druid)?c.build.AvailableTrainings(C.Druid).First():"","","","Warden"))
                throw new Exception("Warden setup");
            c.Invalidate();
            float OrderHit(){
                var d=new DamageInfo(DamageDefOf.Bullet,10,0,-1,shooter,null,rifle);
                c.FeatDefense(ref d);
                return d.Amount;
            }
            check(!c.PlateProtection && OrderHit()==10,"Divine and Primal Orders require armor");
            p.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),ThingDefOf.Steel));
            check(OrderHit()==8,"Two orders block proficiency only once");
            Train(C.Bard,14,"Dance");
            check(SaveDamage(p,Ability.DEX,20,true)==0 && SaveDamage(p,Ability.DEX,20,false)==10,"Dancer evades");
            var previous=build;
            try{
                build=null;
                var spot=GenAdj.CellsAdjacent8Way(Caster).First(cell=>cell.InBounds(Caster.Map) && cell.Standable(Caster.Map) && cell.GetFirstPawn(Caster.Map)==null);
                p.Position=spot;
                check(SaveDamage(Caster,Ability.DEX,20,true)==0 && SaveDamage(Caster,Ability.DEX,20,false)==10 &&
                    SaveDamage(Caster,Ability.CON,20,true)==10,"Dancer shares Dexterity Evasion with nearby unclassed allies");
                p.Position=GenRadial.RadialCellsAround(Caster.Position,7,true).First(cell=>cell.InBounds(Caster.Map) &&
                    !cell.InHorDistOf(Caster.Position,3) && cell.Standable(Caster.Map) && cell.GetFirstPawn(Caster.Map)==null);
                check(SaveDamage(Caster,Ability.DEX,20,true)==10,"Leaving the dancer ends Evasion");
            }finally{build=previous;Invalidate();}
        }finally{RimDndMod.Settings.Use(old);if(!p.Destroyed)p.Destroy();}
    }
}
