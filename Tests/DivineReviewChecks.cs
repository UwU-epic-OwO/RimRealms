using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeProjectionIndex(Action<bool,string> check){
        var map=Caster.Map;
        var owners=map.GetComponent<PaladinAuras>().Projections;
        int prior=owners.Count;
        var clerics=new System.Collections.Generic.List<Pawn>();
        OriginComp Project(int rank,IntVec3 cell){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            clerics.Add(p);
            GenSpawn.Spawn(p,cell,map);
            p.health.Reset();
            var c=p.GetComp<OriginComp>();
            c.build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!c.build.Take(C.Cleric,c.build.NeedsTraining(C.Cleric)?c.build.AvailableTrainings(C.Cleric).First():"","",i==3?"Trickery":""))
                    throw new Exception("Projection training "+i);
            c.Invalidate();
            c.StartDouble();
            c.doubleCell=cell;
            return c;
        }
        try{
            var weak=Project(3,Caster.Position+IntVec3.North);
            check(DoubleAura()==1.2,"Trickery projection reaches nearby allies immediately");
            var strong=Project(17,Caster.Position+IntVec3.East);
            strong.TrackDouble();
            check(owners.Count==prior+2 && DoubleAura()==1.4,"Only the strongest projection applies, once");
            strong.doubleCell=Caster.Position+IntVec3.East*5;
            check(DoubleAura()==1.2,"Projection movement changes the aura without waiting a tick");
            strong.doubleCell=Caster.Position+IntVec3.East;
            strong.Caster.DeSpawn();
            check(owners.Count==prior+1 && DoubleAura()==1.2,"Despawn removes the source");
            GenSpawn.Spawn(strong.Caster,strong.doubleCell,map);
            check(owners.Count==prior+2 && DoubleAura()==1.4,"Spawn rebuilds the source from saved fields");
            strong.doubleEnd=PowerTick;
            check(DoubleAura()==1.2,"Expired projection cannot grant a stale bonus");
            strong.TickDivineFinish();
            check(!owners.Contains(strong) && owners.Contains(weak),"Expiry removes only the correct owner");
        }finally{
            foreach(var p in clerics)if(!p.Destroyed)p.Destroy();
        }
        check(owners.Count==prior,"Projection index returns to its original size");
    }
    void ProbeHealingFeatures(Action<bool,string> check){
        var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(x=>x.InBounds(Caster.Map) && x.Standable(Caster.Map) &&
            x.GetFirstPawn(Caster.Map)==null && GenSight.LineOfSight(Caster.Position,x,Caster.Map,true));
        GenSpawn.Spawn(pawn,cell,Caster.Map);
        var c=pawn.GetComp<OriginComp>();
        void Train(C path,string sub,int level){
            c.build=new Progression{XP=355000};
            for(int i=1;i<=level;i++)
                if(!c.build.Take(path,c.build.NeedsTraining(path)?c.build.AvailableTrainings(path).First():"","",i==3?sub:""))
                    throw new Exception("Healing setup "+i);
            c.Invalidate();
        }
        try{
            pawn.health.Reset();
            Train(C.Ranger,"Hunter",17);
            check(!c.SeesDisguise(Caster),"Concealment works before Ranger 18");
            Train(C.Ranger,"Hunter",18);
            check(c.SeesDisguise(Caster),"Feral Senses detects adjacent concealed pawns");
            Train(C.Cleric,"Life",5);
            int first=c.MendAmount("cure"),sixth=c.MendAmount("heal");
            var wound=(Hediff_Injury)pawn.health.AddHediff(HediffDefOf.Cut,pawn.RaceProps.body.corePart);
            wound.Severity=10;
            c.BlessedHealer("cure",true);
            check(wound.Severity==10,"Blessed Healer locked below rank 6");
            Train(C.Cleric,"Life",6);
            c.BlessedHealer("cure",false);
            check(wound.Severity==10,"Self heals cannot trigger Blessed Healer");
            c.BlessedHealer("cure",true);
            check(Math.Abs(wound.Severity-7)<.01,"Blessed Healer heals three points without a separate body-health mode");
            Train(C.Cleric,"Life",17);
            check(c.MendAmount("cure")==first+2 && c.MendAmount("heal")==sixth+12,"Supreme Healing scales by base rank");
            pawn.health.Reset();
            Train(C.Paladin,DevotionOath,14);
            c.blindEnd=PowerTick+180;
            c.RenewDeafness(PowerTick+360);
            check(c.UseHeroPower(C.Paladin,pawn,restoring:true) && c.blindEnd==0 && c.Deafened &&
                c.Charges("hands",70)==65 && !c.UseHeroPower(C.Paladin,pawn,restoring:true),
                "Restoring Touch removes one effect and shares Lay on Hands recovery");
            Train(C.Monk,"Warrior of Mercy",5);
            check(!c.HandPatient(pawn),"No condition-only Hand of Healing below Mercy 6");
            Train(C.Monk,"Warrior of Mercy",6);
            int before=c.Charges(c.HandPool,c.HandCapacity);
            check(c.UseHealingHand(pawn) && !c.Deafened && c.Charges(c.HandPool,c.HandCapacity)==before-1,
                "Physician's Touch clears temporary deafness without an injury");
            c.handHealReady=0;
            var cold=pawn.health.AddHediff(HediffDefOf.Hypothermia);
            check(!c.UseHealingHand(pawn) && pawn.health.hediffSet.hediffs.Contains(cold) &&
                c.Charges(c.HandPool,c.HandCapacity)==before-1,"Unrelated illness is preserved without spending Focus");
        }finally{if(!pawn.Destroyed)pawn.Destroy();}
    }
    internal void ProbeDivineReview(Action<bool,string> check){
        ProbeHealingFeatures(check);
        using(TypedResistance.Spell(Caster,Caster,RadiantDamage,"blessedStrike"))
            check(TypedResistance.Classify(Caster,new DamageInfo(RadiantDamage,8,instigator:Caster))==DamageFamily.Radiant,"Blessed Strikes use radiant class damage");
        var savedOrigin=origin;
        void Scores(int wis,int cha){
            origin=new Block {Kind="Test",Base=new[]{10,10,10,10,wis,cha}};
            origin.Combine();
            Invalidate();
        }
        var old=(build,usedCharges,devotionLock,cloakEnd,circleEnd,circlePulse,pledgeEnd,vowedFoe,blessedOn);
        var backup=(doubleEnd,doublePulse,doubleCell,doubleMap,flareReadyEnd,flareAlly,sacredWeapon,constellation);
        void Train(C c,string sub,int rank){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(c,build.NeedsTraining(c)?build.AvailableTrainings(c).First():"","",i==3?sub:""))
                    throw new Exception("Divine review training "+c+i);
            usedCharges=null;
            devotionLock=cloakEnd=circleEnd=circlePulse=pledgeEnd=0;
            Invalidate();
        }
        try{
            Caster.stances.SetStance(new Stance_Mobile());
            Train(C.Cleric,"Light",18);
            check(ReviewKnown("divineSpark") && ReviewKnown("turnDead") && ReviewKnown("dawnBurst") &&
                ReviewPool("dawnBurst")==("channel",4),"Channel Divinity shared pool");
            check(!ReviewUse("divineSpark") && Charges("channel",4)==4,"Invalid Spark preserves Channel Divinity");
            blessedOn=true;
            DivineReviewActions().Single(a=>a.Id=="blessedStrike").Use();
            check(!blessedOn,"Blessed Strikes switch");
            flareAlly=Caster;
            flareReadyEnd=PowerTick+360;
            check(FlareFor(Caster,20) && Charges("wardingFlare",FlareMax)==FlareMax-1 &&
                flareAlly==null && ChargeDelay("wardingFlare")==SlotDay,"Manual flare spends only on trigger");
            Train(C.Cleric,"Life",3);
            check(ReviewKnown("preserveLife") && ReviewPool("preserveLife")==("channel",ChannelMax) &&
                LifeTriage().All(p=>p.health.summaryHealth.SummaryHealthPercent<.5f && WorstWound(p)!=null),"Life triage eligibility");
            Train(C.Cleric,"Trickery",17);
            check(ReviewUse("duplicity") && DoubleActive && Charges("channel",ChannelMax)==ChannelMax-1 &&
                FollowUps().Any(a=>a.Id=="swapDouble") && !DivineReviewActions().Any(a=>a.Id=="swapDouble"),
                "Perfected Duplicity creates a temporary projection with a direct transposition command");
            doubleEnd=PowerTick;
            TickDivineReview();
            check(!DoubleActive,"Duplicity expires");
            Train(C.Paladin,DevotionOath,3);
            sacredWeapon=null;
            pledgeEnd=PowerTick+1800;
            TickDivineReview();
            check(pledgeEnd==0 && DivineReviewFactor("MeleeHitChance")==1,"Sacred Weapon requires the bound weapon");
            Train(C.Paladin,GloryOath,15);
            check(DivineReviewActions().Any(a=>a.Id=="gloryGuard") && DivineReviewActions().Any(a=>a.Id=="handsPoison"),
                "Glory reaction and Lay on Hands poison command");
            Train(C.Druid,"Sea",14);
            check(ReviewUse("seaWrath") && circleEnd==PowerTick+1800 && ShapeLeft==2 && !ReviewUse("seaWrath"),"Sea spends one Wild Shape");
            Train(C.Druid,"Stars",14);
            check(ReviewUse("starsArcher") && !ReviewKnown("seaWrath") && ShapeLeft==2,"Stars spends one Wild Shape");
            check(!ReviewUse("starsChalice") && !ReviewUse("starsDragon"),"Constellations are exclusive");
            Train(C.Druid,"Stars",14);
            check(ReviewUse("starsDragon") && FocusDifficulty(40)==10,"Dragon steadies concentration");
            Train(C.Druid,"Stars",3);
            check(ReviewUse("starsChalice") && !StarDragon,"Chalice uses a separate activation");
            Train(C.Sorcerer,"Draconic",3);
            check(OptionsFor("hold")== (Meta.Quickened|Meta.Heightened),"Early metamagic selection");
            build.RetrainPick(2,"Heightened + Twinned");
            check(OptionsFor("hold")== (Meta.Heightened|Meta.Twinned),"Metamagic retraining");
            Train(C.Sorcerer,"Draconic",10);
            check(OptionsFor("hold")== (Meta.Quickened|Meta.Heightened|Meta.Twinned),"Third metamagic at ten");
            Train(C.Ranger,"Hunter",14);
            check(DivineReviewActions().Any(a=>a.Id=="hunterPrey") && build.Selected("Colossus Slayer"),"Hunter tactic control");
            check(ReviewUse("natureVeil") && DivineReviewFactor("HuntingStealth")==1.6 && !ReviewUse("natureVeil"),"Nature's Veil cooldown");
            Train(C.Paladin,GloryOath,11);
            check(ReviewUse("peerless") && DivineReviewFactor("CarryingCapacity")==2 &&
                Charges("paladinChannel",3)==2 && Charges("channel",2)==2 && ChargeDelay("paladinChannel")==SlotDay/4,"Paladin channel independent of Cleric");
            pledgeEnd=PowerTick;
            TickDivineReview();
            check(DivineReviewFactor("MoveSpeed")==1,"Oath power expires");
            if(RimDndMod.Settings.mode!=WorldMode.Neutral && !HasForm){
                Train(C.Druid,"Stars",3);
                Scores(16,16);
                check(ArcherDamage==8 && ChaliceHealing==4 && SeaDamage==12 && FlareProtection==12 &&
                    SacredAccuracy==30 && SacredDamage==6 && GloryProtection==50,"Divine powers retain their +3 baseline");
                Scores(20,12);
                check(ArcherDamage==10 && ChaliceHealing==6 && SeaDamage==20 && FlareProtection==14 &&
                    SacredAccuracy==10 && SacredDamage==2 && GloryProtection==40,"Wisdom and Charisma scale independently");
                Train(C.Druid,"Stars",10);
                check(ArcherDamage==18 && ChaliceHealing==10,"Twinkling Constellations retain Wisdom");
                Train(C.Druid,"Stars",3);
                Scores(4,4);
                check(ArcherDamage==2 && ChaliceHealing==1 && SeaDamage==4 && GloryProtection==40 &&
                    SacredAccuracy==10 && SacredDamage==2,"Divine powers retain positive minimums");
            }
        }finally{
            origin=savedOrigin;
            (doubleEnd,doublePulse,doubleCell,doubleMap,flareReadyEnd,flareAlly,sacredWeapon,constellation)=backup;
            (build,usedCharges,devotionLock,cloakEnd,circleEnd,circlePulse,pledgeEnd,vowedFoe,blessedOn)=old;
            Invalidate();
        }
    }
}
