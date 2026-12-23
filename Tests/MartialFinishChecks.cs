using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeMartialFinish(Action<bool,string> check){
        var snapshot=(build,usedCharges,relentlessDue,studiedEnd,studiedId,arcaneChargeEnd,shotMode,arcaneShotNext,empoweredOn,heroUntil,openHandArmed,openHandMode);
        Pawn enemy=null;
        void Train(C path,int rank,string sub){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(path,i==1?Progression.Trainings(path)[0]:"",path==C.Fighter && i==1?"Dueling":"",i==3?sub:""))
                    throw new Exception("Martial finish "+sub+i);
            Invalidate();
        }
        bool Has(string id)=>FinishMartialActions().Any(a=>a.Id==id);
        try{
            usedCharges=null;
            relentlessDue=arcaneChargeEnd=studiedEnd=0;
            Train(C.Fighter,6,"Battle Master");
            check(!Has("inspectFoe"),"Know Your Enemy locked below 7");
            Train(C.Fighter,14,"Battle Master");
            SpendCharge("dice",DieMax,DieMax);
            check(Has("inspectFoe") && !RelentlessReady,"No emergency die before Fighter 15");
            Train(C.Fighter,15,"Battle Master");
            SpendCharge("dice",DieMax);
            check(RelentlessReady && Balance("parry")==1 && Balance("quickToss")==0 && PrecisionPower==6 &&
                SpendManeuver() && !SpendManeuver() && relentlessDue==PowerTick+1800,"Relentless spends one emergency d6");
            Train(C.Fighter,14,"Eldritch Knight");
            ArmArcaneCharge();
            check(arcaneChargeEnd==0,"No surge blink at 14");
            Train(C.Fighter,15,"Eldritch Knight");
            ArmArcaneCharge();
            check(Has("chargeBlink") && arcaneChargeEnd==PowerTick+360 && !ArcaneCharge(Caster.Position),"Arcane Charge opens for six seconds and rejects same cell");
            enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
            GenSpawn.Spawn(enemy,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,5),Caster.Map);
            var hit=new DamageInfo(DamageDefOf.Blunt,20);
            StudyMiss(enemy);
            StudiedHit(Caster,ref hit);
            check(hit.Amount==20 && studiedEnd>PowerTick,"Studied Attacks remembers only the missed enemy");
            StudiedHit(enemy,ref hit);
            StudiedHit(enemy,ref hit);
            check(hit.Amount==25 && studiedEnd==0,"Studied Attacks applies once");
            Train(C.Fighter,7,"Psi Warrior");
            check(Has("adeptPush"),"Telekinetic Adept toggle at 7");
            Train(C.Fighter,7,"Arcane Archer");
            shotMode=0;arcaneShotNext=0;
            check(MartialForceHit(false),"Magic Arrow converts a ready shot");
            arcaneShotNext=PowerTick+360;
            check(!MartialForceHit(false),"Magic Arrow respects shot cooldown");
            Train(C.Monk,2,"");
            check(!RefreshFocus() && SpendCharge("focus",2,2) && RefreshFocus() && Charges("focus",2)==2 &&
                SpendCharge("focus",2) && !RefreshFocus(),"Metabolism skips full pool and restores Focus once daily");
            Train(C.Monk,9,"Warrior of the Open Hand");
            check(!HeightenedFocus && Has("openHandMode") && Has("empowerHits"),"Open Hand options at Monk 9");
            heroUntil=new(){[C.Monk]=PowerTick+360};
            openHandArmed=true;openHandMode=1;
            OpenHandStrike(enemy);
            check(!openHandArmed,"Only the first Flurry hit gets Open Hand Technique");
            Train(C.Monk,10,"Warrior of Shadow");
            check(HeightenedFocus && Has("restoreMind") && Has("shadowSmoke") && !Has("openHandMode"),"Shadow Arts and restoration at Monk 10");
            empoweredOn=false;
            check(!MartialForceHit(true),"Empowered Strikes off preserves physical hits");
        }finally{
            if(enemy?.Spawned==true)enemy.Destroy();
            (build,usedCharges,relentlessDue,studiedEnd,studiedId,arcaneChargeEnd,shotMode,arcaneShotNext,empoweredOn,heroUntil,openHandArmed,openHandMode)=snapshot;
            Invalidate();
        }
    }
}
