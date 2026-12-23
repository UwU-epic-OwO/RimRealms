using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeFeatTriggers(Action<bool,string> check){
        var state=(build,hewReady,deadeyeReady,skirmishReady,skirmishUntil,hewTick,hewVictim);
        var extra=(featTimes,featDisabled,pausedAutomation,spells,seenIllusions,nextTruesight,form);
        var flags=(hewEnabled,deadeyeEnabled,skirmishEnabled);
        try{
            build=new Progression{XP=355000};
            const PathClass path=PathClass.Wizard;
            for(int n=1;n<=12;n++){
                string feat=n switch{4=>"Great Weapon Master",8=>"Sharpshooter",12=>"Speedy",_=>""};
                if(!build.Take(path,n==1?Progression.Trainings(path)[0]:"","",n==3?"Evocation":"",null,feat))
                    throw new Exception("Feat trigger training level "+n);
            }
            hewReady=deadeyeReady=skirmishReady=skirmishUntil=0;
            hewEnabled=deadeyeEnabled=skirmishEnabled=true;
            check(FeatActions().Count()==3 && FeatActions().All(x=>x.Toggle && !x.CanAuto),"All classes get toggled feat triggers");
            DamageInfo Sword()=>new(DamageDefOf.Cut,10,weapon:ThingDef.Named("MeleeWeapon_LongSword"));
            var slash=Sword();
            int target=Caster.thingIDNumber;
            ResolveFeatStrike(target,ref slash,true,1);
            check(slash.Amount==18 && FeatFactor("MoveSpeed")==1.5,"Hew scales by character level and Speedy grants a burst");
            slash=Sword();
            ResolveFeatStrike(target,ref slash,true,1);
            check(slash.Amount==10 && hewReady==PowerTick+360,"Hew recovery");
            FeatDefeat(Caster);
            check(hewReady==0 && skirmishReady>PowerTick,"Hew refreshes separately on defeat");
            FeatActions().Single(x=>x.Id=="featHew").Use();
            ResolveFeatStrike(target,ref slash,true,1);
            check(slash.Amount==10,"Hew toggle");
            skirmishUntil=PowerTick;
            TickFeatTriggers();
            check(FeatFactor("MoveSpeed")==1 && skirmishReady>PowerTick,"Speedy burst expires before recovery");
            DamageInfo Shot()=>new(DamageDefOf.Bullet,20,weapon:ThingDef.Named("Gun_AssaultRifle"));
            var shot=Shot();
            ResolveFeatStrike(target,ref shot,false,121);
            check(shot.Amount==20 && !shot.IgnoreArmor,"Close shot preserves Sharpshooter");
            ResolveFeatStrike(target,ref shot,false,144);
            check(shot.Amount==27 && shot.IgnoreArmor,"Sharpshooter at exactly twelve cells");
            shot=Shot();
            ResolveFeatStrike(target,ref shot,false,400);
            check(shot.Amount==20 && !shot.IgnoreArmor,"One empowered round per burst");
            featTimes=null;featDisabled=null;pausedAutomation=false;
            void Train(string feat,string boon){
                build=new Progression{XP=355000};
                for(int n=1;n<=19;n++)
                    if(!build.Take(path,n==1?"Scholarship":"","",n==3?"Evocation":"",null,
                        n==4?feat:n==19?boon:""))throw new Exception("Feat validation "+feat+" / "+boon);
            }
            Train("Piercer","Boon of Combat Prowess");
            shot=Shot();
            ExtraFeatHit(Caster,ref shot,false);
            check(shot.IgnoreArmor && shot.Amount==50,"Piercer and Combat Prowess on a qualifying hit");
            shot=Shot();
            ExtraFeatHit(Caster,ref shot,false);
            check(!shot.IgnoreArmor && shot.Amount==20,"Piercer and Combat Prowess respect cooldowns");
            Train("Elemental Adept","Boon of Fate");
            check(build.SetGrant(Progression.AdeptKey,"Fire"),"Choose one penetrated element");
            float factor=.5f;
            FeatTyped(ref shot,DamageFamily.Cold,ref factor);
            check(factor==.5f,"Elemental Adept leaves other resistance intact");
            FeatTyped(ref shot,DamageFamily.Fire,ref factor);
            check(factor==1,"Elemental Adept overcomes resistance");
            factor=0;
            FeatTyped(ref shot,DamageFamily.Fire,ref factor);
            check(factor==0,"Elemental Adept preserves immunity");
            var roll=new SaveRoll{die=7,dc=18};
            FeatRescue(roll);
            check(!roll.Passed && CanTriggerFeat("Boon of Fate"),"Fate ignores impossible saves");
            roll.dc=17;
            FeatRescue(roll);
            check(roll.Passed && FeatDue("Boon of Fate")==PowerTick+3600,"Fate saves a close failure once per minute");
            Train("Ritual Caster","Boon of Spell Recall");
            spells=new SpellState();
            spells.Spend(1,PowerTick+SlotDay);
            spells.Spend(4,PowerTick+SlotDay);
            spells.Spend(5,PowerTick+SlotDay);
            UseFeat("Boon of Spell Recall");
            check(spells.Used(4)==0 && spells.Used(5)==1 && spells.Used(1)==1,"Spell Recall respects its rank cap");
            check(!ExtraFeatCommands().Any(a=>a.Name=="Ritual Caster"),"Ritual Caster now uses the spell tray");
            Train("Skulker","Boon of Truesight");
            var watch=ExtraFeatCommands().Single(a=>a.Id=="truesightWatch");
            watch.Use();
            check(!FeatOn("Boon of Truesight") && ExtraFeatCommands().Count()==2,"Truesight watch toggles independently of manual scans");
            watch.Use();
            form=new BodyForm{id="Hare",source="wild",race=ThingDef.Named("Hare")};
            RevealHidden(false);
            check(seenIllusions.Contains(Caster.thingIDNumber),"Truesight reveals a transformed pawn without ending the form");
        }finally{
            (featTimes,featDisabled,pausedAutomation,spells,seenIllusions,nextTruesight,form)=extra;
            (build,hewReady,deadeyeReady,skirmishReady,skirmishUntil,hewTick,hewVictim)=state;
            (hewEnabled,deadeyeEnabled,skirmishEnabled)=flags;
            Invalidate();
        }
    }
}
