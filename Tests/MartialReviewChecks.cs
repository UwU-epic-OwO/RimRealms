using System;
using System.Linq;
using Verse;
using RimWorld;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeMartialReview(Action<bool,string> check){
        var state=(build,heroUntil,usedCharges,pausedAutomation,reactionUntil,athleteUntil,heroicUntil,withdrawUntil,
            cunningFirst,cunningSecond,handHealReady,stepReady,critOn,steadyStance,palmArmed,palmEnds,palmReady,palmVictim);
        Pawn foe=null;
        void Train(C c,int rank,string sub){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(c,i==1?Progression.Trainings(c)[0]:"",c==C.Fighter && i==1?"Dueling":"",i==3?sub:""))
                    throw new Exception("Martial review "+sub+i);
            Invalidate();
        }
        try{
            heroUntil=null;usedCharges=null;reactionUntil=handHealReady=stepReady=0;
            Caster.stances.SetStance(new Stance_Mobile());
            var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(Caster.Map) && c.GetFirstPawn(Caster.Map)==null && !c.Fogged(Caster.Map));
            foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
            GenSpawn.Spawn(foe,cell,Caster.Map);
            Train(C.Fighter,3,"Eldritch Knight");
            check(Disciplines().Any(a=>a.Id=="warBond") && !ReturnBond(),"War Bond requires a dropped weapon");
            Train(C.Rogue,3,"Thief");
            check(FastHandsActive && RogueHooks.TimedHandling("Wear") && !RogueHooks.TimedHandling("Goto"),"Fast Hands filters timed item jobs");
            steadyStance=false;
            Disciplines().Single(a=>a.Id=="steadyAim").Use();
            check(steadyStance && ReviewFactor("AimingDelayFactor")== (Caster.Drafted?.7:1),"Steady Aim requires drafting");
            steadyStance=false;
            Train(C.Monk,6,"Warrior of Shadow");
            check(!ShadowCell(Caster.Position) && Disciplines().Any(a=>a.Id=="shadowStep"),"Shadow Step rejects the caster cell");
            Train(C.Monk,6,"Warrior of the Elements");
            check(Disciplines().Any(a=>a.Id=="elementBurst") && !BurstAt(Caster),"Elemental Burst rejects friendly targets");
            Train(C.Monk,17,"Warrior of the Open Hand");
            palmArmed=PowerTick+360;
            DisciplineHit(foe);
            check(palmVictim==foe && palmEnds==PowerTick+180 && Charges("focus",HeroCapacity(C.Monk))==HeroCapacity(C.Monk)-4,"Quivering Palm marks for three seconds and spends four Focus");
            palmVictim=null;palmEnds=palmReady=0;usedCharges=null;
            Train(C.Fighter,3,"Champion");
            check(CritChance==10,"Champion critical threshold");
            Train(C.Fighter,18,"Champion");
            var hit=new DamageInfo(DamageDefOf.Cut,12,.1f,-1,Caster);
            Rand.PushState(255);
            try{for(int i=0;i<300 && hit.Amount==12;i++)ChampionHit(foe,ref hit);}
            finally{Rand.PopState();}
            check(CritChance==15 && hit.Amount==24 && ReviewFactor("MoveSpeed")==1.5 && ReviewFactor("MeleeHitChance")==1.30,"Superior Critical and Champion follow-through");
            athleteUntil=heroicUntil=0;
            Train(C.Rogue,17,"Assassin");
            hit=new DamageInfo(DamageDefOf.Cut,24,.1f,-1,foe);
            pausedAutomation=true;
            DodgeHit(ref hit);
            check(hit.Amount==24 && reactionUntil==0,"Uncanny Dodge respects pause");
            pausedAutomation=false;
            DodgeHit(ref hit);DodgeHit(ref hit);
            check(hit.Amount==12 && reactionUntil==PowerTick+360,"Uncanny Dodge shares reaction cooldown");
            cunningFirst="Withdraw";cunningSecond="Knock Out";
            int extra=12;
            CunningHit(foe,ref extra);
            check(extra==4 && ReviewFactor("MoveSpeed")==1.5 && ReviewActions().Any(a=>a.Id=="deathStrike"),"Two Cunning Strike costs and Withdraw");
            withdrawUntil=0;
            Train(C.Monk,20,"Warrior of Mercy");
            check(Disciplines().Any(a=>a.Id=="ultimateMercy") && Disciplines().Any(a=>a.Id=="mercyHarm") &&
                !UseUltimateMercy(null) && Charges("ultimateMercy",1)==1,"Mercy capstone validates patients before spending");
            int last=lastRageContact,combat=recentCombat;
            try{
                usedCharges=null;
                SpendCharge("focus",20,19);
                lastRageContact=PowerTick-3600;
                MarkCombat();
                check(Charges("focus",20)==4,"Perfect Focus replenishes to four");
                SpendCharge("focus",20);
                MarkCombat();
                check(Charges("focus",20)==3,"Perfect Focus cannot refill continuously");
            }finally{lastRageContact=last;recentCombat=combat;usedCharges=null;}
            Train(C.Monk,1,"");
            float monk=UnarmoredFactor();
            Train(C.Barbarian,1,"");
            float barb=UnarmoredFactor();
            check(build.Take(C.Monk,"","") && UnarmoredFactor()==(UnarmoredPath==C.Barbarian?barb:monk),"Multiclass uses only the better Unarmored Defense");
            Train(C.Monk,11,"Warrior of the Open Hand");
            heroUntil=new(){[C.Monk]=PowerTick+600};
            check(ReviewFactor("MoveSpeed")== (TorsoArmor?1:1.75),"Fleet Step respects torso armor while flurrying");
            stepReady=PowerTick+360;
            check(ReviewFactor("MoveSpeed")==1,"Fleet Step does not stack with Step of the Wind");
            foreach(string path in new[]{"Warrior of the Open Hand","Warrior of Mercy"}){
                Train(C.Monk,6,path);
                handHealReady=0;
                var wound=(Hediff_Injury)HediffMaker.MakeHediff(HediffDef.Named("Cut"),Caster,Caster.RaceProps.body.corePart);
                wound.Severity=3;
                Caster.health.AddHediff(wound);
                try{
                    check(UseHealingHand(Caster) && !UseHealingHand(Caster) && Charges(HandPool,HandCapacity)==HandCapacity-1 &&
                        usedCharges.Any(x=>x.pool==HandPool && x.due==PowerTick+(MercyHand?SlotDay/4:SlotDay)),path+" healing and recovery");
                }finally{if(Caster.health.hediffSet.hediffs.Contains(wound))Caster.health.RemoveHediff(wound);}
            }
        }finally{
            if(foe?.Spawned==true)foe.Destroy();
            (build,heroUntil,usedCharges,pausedAutomation,reactionUntil,athleteUntil,heroicUntil,withdrawUntil,
                cunningFirst,cunningSecond,handHealReady,stepReady,critOn,steadyStance,palmArmed,palmEnds,palmReady,palmVictim)=state;
            Invalidate();
        }
    }
}
