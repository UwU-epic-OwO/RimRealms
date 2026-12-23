using System;
using System.Linq;
using C=RimDND.PathClass;
namespace RimDND;

public sealed partial class OriginComp
{
    internal Action PreviewSorcerer(){
        var state=(build,spells,usedCharges,toLearn,unprepared,nextMeta,alwaysMeta);
        nextMeta=alwaysMeta=null;
        spells=new SpellState();
        usedCharges=null;
        toLearn=unprepared=null;
        build=new Progression{XP=355000};
        for(int n=1;n<=18;n++){
            var c=C.Sorcerer;
            if(!build.Take(c,n==1?build.AvailableTrainings(c).First():"","",n==3?"Clockwork":"",null,
                n==4?"War Caster":n==8?"Lucky":""))throw new Exception("Showcase rank "+n);
        }
        Invalidate();
        return ()=>{(build,spells,usedCharges,toLearn,unprepared,nextMeta,alwaysMeta)=state;Invalidate();};
    }
    internal void ProbeCasterScaling(Action<bool,string> check){
        var saved=(build,origin,temporary,tempFlash,spells,arcaneWard,innateEnd,overEnd);
        void Train(C path,string school,int level){
            build=new Progression{XP=355000};
            spells=new SpellState();
            for(int i=1;i<=level;i++)
                if(!build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path).First():"","",i==3?school:""))
                    throw new Exception("Caster scaling setup "+path+" "+i);
        }
        try{
            innateEnd=overEnd=0;
            origin=new Block {Kind="Test",Base=new[]{10,10,10,14,10,16}};
            origin.Combine();
            Train(C.Wizard,"Abjuration",3);
            arcaneWard=0;
            TalentRelease("armor",1);
            TalentRelease("armor",1);
            check(arcaneWard==16,"Arcane Ward uses INT +2 at Wizard 3");
            origin.Scores[(int)Ability.INT]=20;
            TalentRelease("armor",1);
            check(arcaneWard==22,"Arcane Ward scales to INT +5");
            Train(C.Wizard,"Abjuration",14);
            var log=SaveHistory.Current;
            var previous=log.Rows;
            var settings=RimDndMod.Settings;
            var flags=(settings.showSaveHistory,settings.showSaveText);
            try{
                log.Rows=new();
                settings.showSaveHistory=true;
                settings.showSaveText=false;
                RollSave(1,"Tester",Ability.CON,1,"Test spell",spell:true);
                RollSave(1,"Tester",Ability.CON,1,"Test hazard");
                check(log.Rows[0].effect.Contains("/") && !log.Rows[1].effect.Contains("/"),"Abjuration advantage only applies to spells");
            }finally{
                log.Rows=previous;
                (settings.showSaveHistory,settings.showSaveText)=flags;
            }
            Train(C.Wizard,"Evocation",10);
            origin.Scores[(int)Ability.INT]=16;
            check(EvocationBonus==3 && SpellDamage(true)==RayDamage+3,"Empowered Evocation uses INT +3 on each ray");
            origin.Scores[(int)Ability.INT]=8;
            check(EvocationBonus==2,"Low Intelligence preserves Potent Cantrip");
            Train(C.Sorcerer,"Draconic",5);
            var fire=DamageFamily.Spell|DamageFamily.Fire;
            check(AffinityDamage(fire)==0,"Elemental Affinity locked below 6");
            Train(C.Sorcerer,"Draconic",6);
            check(AffinityDamage(fire)==3 && AffinityDamage(fire)==3 && AffinityDamage(DamageFamily.Fire)==0 &&
                AffinityDamage(DamageFamily.Spell|DamageFamily.Cold)==0,"Draconic affinity on each matching spell hit only");
            Train(C.Warlock,"Celestial",10);
            check(AffinityDamage(fire)==3 && AffinityDamage(DamageFamily.Spell|DamageFamily.Radiant)==3 &&
                AffinityDamage(fire|DamageFamily.Radiant)==3,"Radiant Soul applies once per fire or radiant pulse");
            temporary=null;
            WarlockRelease("sacred",0);
            check(TempHP==0,"Celestial Resilience excludes cantrips");
            WarlockRelease("cure",1);
            check(TempHP==13,"Celestial Resilience adds CHA +3 to Warlock 10");
            origin.Scores[(int)Ability.CHA]=8;
            WarlockRelease("cure",1);
            check(TempHP==13,"A weaker grant preserves higher temporary HP");
        }finally{
            (build,origin,temporary,tempFlash,spells,arcaneWard,innateEnd,overEnd)=saved;
            Invalidate();
        }
    }
    internal void ProbeTalents(Action<bool,string> check){
        ProbeCasterScaling(check);
        var state=(build,spells,usedCharges,invoke,arcaneWard,innateEnd,tranceEnd,nextMeta,alwaysMeta);
        void Setup(C c,string sub,int max){
            build=new Progression{XP=355000};
            spells=new SpellState();
            usedCharges=null;
            for(int n=1;n<=max;n++)
                if(!build.Take(c,build.NeedsTraining(c)?build.AvailableTrainings(c).First():"","",n==3?sub:""))
                    throw new Exception("Talent setup "+c+" "+n);
        }
        void Use(string id){
            var a=TalentActions().Single(a=>a.Id==id);
            if(a.Disabled!=null)throw new Exception(id+" disabled: "+a.Disabled);
            a.Use();
        }
        try{
            Setup(C.Wizard,"Abjuration",20);
            arcaneWard=0;
            check(GiftCast("armor",1,false)!=null && arcaneWard==0,"Mastery preview is free of side effects");
            PayCast("armor",1);
            check(spells.Used(1)==0 && arcaneWard==12,"Mastery builds an Arcane Ward");
            PayCast("haste",3);
            PayCast("haste",3);
            check(spells.Used(3)==1 && GiftCast("animate",3,false)!=null,"Independent signature uses");
            void Pick(string key,string id){
                check(build.SetGrant(key,id),key+" chooses "+id+" among "+string.Join(",",build.GrantOptions(key)));
            }
            void RoundTrip(){
                string data=build.Pack();
                build=Progression.Unpack(data);
                check(build.Pack()==data && !build.HasPending,"Spell choices survive round trip");
            }
            Setup(C.Wizard,"Abjuration",20);
            Pick("Origin","Magic Initiate");
            Pick("Initiate I · List","Cleric");
            Pick("Initiate I · Ability","WIS");
            Pick("Initiate I · Cantrip A","sacred");
            check(!build.SetGrant("Initiate I · Cantrip B","sacred"),"No duplicate cantrip");
            Pick("Initiate I · Cantrip B","spare");
            Pick("Initiate I · Rank 1","cure");
            Pick(Progression.Master1,"falseLife");
            Pick(Progression.Master2,"ray");
            Pick(Progression.Sig1,"fireball");
            check(!build.SetGrant(Progression.Sig2,"fireball"),"Signature picks must differ");
            Pick(Progression.Sig2,"haste");
            RoundTrip();
            check(AvailablePage(SpellLists.Index("cure")) && Prepared("cure") && GiftCast("cure",1,false)!=null,"Initiate grants a Cleric spell");
            PayCast("cure",1);
            check(GiftCast("cure",1,false)==null && spells.Used(1)==0,"Initiate pays once");
            check(GiftCast("ray",2,false)!=null && GiftCast("ray",3,false)==null && GiftCast("armor",1,false)==null,"Mastery applies only to chosen base rank");
            PayCast("fireball",3);
            check(GiftCast("fireball",3,false)==null && GiftCast("haste",3,false)!=null,"Selected signatures recover separately");
            Setup(C.Warlock,"Fiend",17);
            Pick("Origin","Alert");
            build.FillSpellChoices();
            Pick(Progression.Arcana[0],"fiend");
            RoundTrip();
            check(PactEligible("fiend",6) && !PactEligible("gate",6),"Arcanum only funds the chosen spell");
            Setup(C.Cleric,"Arcana",16);
            check(!build.GrantKeys().Intersect(Progression.DomainMastery).Any() && !AvailablePage(SpellLists.Index("gate")),"Arcane Mastery waits for Cleric 17");
            Setup(C.Cleric,"Arcana",17);
            Pick("Origin","Alert");
            check(!build.SetGrant(Progression.DomainMastery[0],"teleport"),"Arcane Mastery rejects wrong rank");
            var gifts=new[]{"gate","teleport","pws","truePoly"};
            for(int j=0;j<gifts.Length;j++)Pick(Progression.DomainMastery[j],gifts[j]);
            RoundTrip();
            foreach(string id in gifts){
                int page=SpellLists.Index(id);
                check(InBook(page) && AvailablePage(page) && AlwaysReady(page) && Prepared(id) &&
                    SpellSources[page]==(1<<(int)C.Cleric),"Arcane Mastery prepares "+id+" as a Cleric spell");
            }
            Pick(Progression.DomainMastery[0],"fiend");
            RoundTrip();
            check(!InBook(SpellLists.Index("gate")) && AlwaysReady(SpellLists.Index("fiend")),"Arcane Mastery retraining replaces the previous spell");
            Setup(C.Barbarian,"Berserker",4);
            Pick("Origin","Magic Initiate");
            check(build.RetrainFeat(4,"Magic Initiate"),"Repeat Magic Initiate");
            build.FillSpellChoices();
            check(!build.SetGrant("Initiate II · List",build.Grant("Initiate I · List")),"No duplicate list");
            RoundTrip();
            string first=build.Grant("Initiate I · Rank 1");
            check(HasBook && Prepared(first) && CastSlots(first,1)>0,"Initiate works on a noncaster");
            Pick("Initiate I · List","Wizard");
            check(build.Grant("Initiate I · Rank 1")=="" && build.HasPending,"Changing lists clears dependent choices");
            Setup(C.Barbarian,"Berserker",4);
            Pick("Origin","Alert");
            check(build.RetrainFeat(4,"Ritual Caster"),"Ritual Caster needs no spell slots");
            Pick("Score Ritual Caster","INT");
            Pick("Ritual I","alarm");
            check(!build.SetGrant("Ritual II","alarm") && !build.SetGrant("Ritual II","silence"),"Ritual choices must be distinct and rank 1");
            Pick("Ritual II","unseen");
            RoundTrip();
            check(HasBook && AvailablePage(SpellLists.Index("alarm")) && Prepared("alarm") && CastSlots("alarm",1)==1,"Quick Ritual on a noncaster");
            PayCast("alarm",0);
            check(CastSlots("alarm",1)==1,"Slow ritual preserves Quick Ritual");
            PayCast("alarm",1);
            check(CastSlots("unseen",1)==0 && spells.Used(1)==0 && Ritual("unseen",0),"Quick Ritual is shared without disabling rituals");
            check(build.Take(C.Barbarian,"","") && build.HasPending,"Proficiency increase grants another ritual");
            Pick("Ritual III","familiar");
            RoundTrip();
            Setup(C.Barbarian,"Berserker",8);
            Pick("Origin","Alert");
            check(build.RetrainFeat(4,"Fey Touched") && build.RetrainFeat(8,"Shadow Touched"),"Touched feats on a noncaster");
            Pick("Score Fey Touched","CHA");
            Pick("Score Shadow Touched","WIS");
            check(!build.SetGrant(Progression.FeySpell,"falseLife") && !build.SetGrant(Progression.ShadowSpell,"bless"),"Touched schools are enforced");
            Pick(Progression.FeySpell,"bless");
            Pick(Progression.ShadowSpell,"falseLife");
            RoundTrip();
            foreach(string spell in new[]{"misty","bless","invisibility","falseLife"}){
                int rank=Pages[SpellLists.Index(spell)].rank;
                check(HasBook && AvailablePage(SpellLists.Index(spell)) && Prepared(spell) && CastSlots(spell,rank)==1,"Daily cast for "+spell);
                PayCast(spell,rank);
                check(CastSlots(spell,rank)==0 && spells.Used(rank)==0,"Spent daily cast for "+spell);
            }
            Pick(Progression.FeySpell,build.GrantOptions(Progression.FeySpell).First(s=>s!="bless"));
            check(CastSlots(build.Grant(Progression.FeySpell),1)==0 && !AvailablePage(SpellLists.Index("bless")),"Retraining cannot refresh a daily cast");
            RoundTrip();
            Setup(C.Cleric,"War",10);
            Use("intervention");
            check(invoke && GiftCast("cure",1,false)!=null && Charges("intervention",1)==1,"Divine Intervention preview");
            PayCast("cure",1);
            check(!invoke && Charges("intervention",1)==0 && spells.Used(1)==0,"Divine Intervention pays on release");
            Setup(C.Sorcerer,"Clockwork",20);
            PaySlot(3);
            Use("font");
            check(spells.Used(3)==0 && Charges("sorcery",20)==16,"Font recovers a spent slot");
            Use("innate");
            nextMeta=alwaysMeta=null;
            SetMeta("hold",Meta.Quickened,2);
            SetMeta("hold",Meta.Heightened,2);
            PlanMeta("hold",2);
            spells.cast="hold";
            releasingMeta=(Meta)spells.meta;
            check(Charges("sorcery",20)==16 && TalentWarmup("hold",60)==20 && CastingDCBonus==6 && spells.metaPrice==0,"Metamagic, Incarnate and Apotheosis");
            releasingMeta=0;CancelCast();
            ReturnCharges(PowerTick+15000,true);
            check(Charges("sorcery",20)==20 && Charges("innate",2)==1,"Short and long resources recover independently");
        }
        finally{
            (build,spells,usedCharges,invoke,arcaneWard,innateEnd,tranceEnd,nextMeta,alwaysMeta)=state;
        }
    }
}
