using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeCasterFinish(Action<bool,string> check){
        var s=(build,usedCharges,reactionUntil,pausedAutomation,peerlessOn,tandemEnd,tomeFirst,tomeSecond,unprepared,toLearn,spells);
        var q=(trickAuthor,trickTarget,trickEnd,thirdEnd,thirdNext,seenIllusions,gazeEnd,gazeTarget,twoMindsNext);
        bool drafted=Caster.Drafted;
        Pawn ally=null;
        void Train(C path,int rank,string sub,params string[] choices){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++){
                var skill=build.NeedsTraining(path)?build.AvailableTrainings(path).First():"";
                var decision=build.NextDecision(path,sub,skill);
                var choice=decision?.Options.FirstOrDefault(o=>choices.Contains(o));
                if(!build.Take(path,skill,"",i==3?sub:"",choice))throw new Exception("Caster finish training "+path+" "+i);
            }
            ResetPreparation();
            Invalidate();
        }
        Rand.PushState(37615);
        try{
            Caster.drafter.Drafted=false;
            spells=new SpellState();unprepared=toLearn=null;usedCharges=null;reactionUntil=0;pausedAutomation=false;peerlessOn=true;
            trickTarget=trickAuthor=gazeTarget=null;thirdEnd=tandemEnd=trickEnd=gazeEnd=0;
            Train(C.Warlock,1,"Fiend","Pact of the Chain");
            int cat=SpellLists.Index("familiar");
            check(AvailablePage(cat) && AlwaysReady(cat) && Prepared("familiar") && PactEligible("familiar",1) && !PactEligible("familiar",0),"Chain familiar is a free ritual");
            Train(C.Warlock,9,"Fiend","Pact of the Tome","Otherworldly Leap","Ancient Secrets");
            int identify=SpellLists.Index("identify"),hut=SpellLists.Index("tinyHut");
            check(!AvailablePage(cat) && !WriteTome(hut,false) && WriteTome(identify,false) && !WriteTome(identify,true) &&
                WriteTome(hut,true) && AlwaysReady(hut) && Prepared("identify") && Prepared("tinyHut") && ClassLeap("otherworldlyLeap"),
                "Tome choices, ranks, preparation and leap");
            (toLearn??=new()).Add("tinyHut");
            (unprepared??=new()).Add("identify");
            ResetPreparation();
            check(AlwaysReady(hut) && Prepared("tinyHut") && Prepared("identify") && toLearn.Contains("tinyHut") &&
                unprepared.Contains("identify"),"Tome preserves underlying Wizard and storage choices");
            Caster.drafter.Drafted=true;
            check(!WriteTome(SpellLists.Index("detectMagic"),false),"Cannot change Tome in combat");
            Caster.drafter.Drafted=false;
            Train(C.Warlock,12,"Fiend","Pact of the Blade","Lifedrinker","Gaze of Two Minds");
            check(BondMaster && CasterFinishActions().Any(a=>a.Id=="lifeDrinker") && !PactPage("identify"),"Blade bond and Lifedrinker require Blade");
            var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(Caster.Map) && c.GetFirstPawn(Caster.Map)==null &&
                !c.Fogged(Caster.Map) && GenSight.LineOfSight(Caster.Position,c,Caster.Map,true));
            ally=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,tile:Caster.Map.Tile,
                forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
            GenSpawn.Spawn(ally,cell,Caster.Map);
            var other=ally.GetComp<OriginComp>();
            check(!LinkAlly(Caster,true) && LinkAlly(ally,true) && gazeTarget==ally && !LinkAlly(ally,true),"Gaze links once to a nearby ally");
            gazeEnd=PowerTick;
            TickCasterVision();
            check(gazeTarget==null,"Expired link clears");
            Train(C.Cleric,3,"Trickery");
            check(LinkAlly(ally,false) && other.CasterFinishFactor("PawnTrapSpringChance")==.8 && LinkAlly(Caster,false) &&
                other.CasterFinishFactor("PawnTrapSpringChance")==1 && CasterFinishFactor("HuntingStealth")==1.2,"Blessing transfers between allies");
            Train(C.Sorcerer,14,"Draconic");
            check(ClassLeap("dragonWings") && !ClassLeap("otherworldlyLeap"),"Dragon Wings and Leap independent sources");
            Train(C.Wizard,10,"Divination");
            check(OpenThirdEye() && ThirdEyeOpen && !OpenThirdEye() && Charges("thirdEye",1)==0,"Third Eye opens for one charge");
            Train(C.Bard,6,"Dance");
            Tandem(other,PowerTick+120);
            check(CasterFinishFactor("AimingDelayFactor")==.88 && other.CasterFinishFactor("AimingDelayFactor")==.88,"Tandem benefits both pawns");
            Train(C.Bard,14,"Lore");
            var roll=new SaveRoll{die=5,modifier=0,dc=6,effect="Test"};
            int before=SongLeft;
            check(!Peerless(roll,13) && SongLeft==before && Peerless(roll,1) && roll.Passed && roll.modifier<=10 &&
                SongLeft==before-1 && reactionUntil==PowerTick+360 && !Peerless(roll,1),"Peerless spends one die and one reaction");
        }finally{
            if(ally!=null && !ally.Destroyed)ally.Destroy();
            Caster.drafter.Drafted=drafted;
            (build,usedCharges,reactionUntil,pausedAutomation,peerlessOn,tandemEnd,tomeFirst,tomeSecond,unprepared,toLearn,spells)=s;
            (trickAuthor,trickTarget,trickEnd,thirdEnd,thirdNext,seenIllusions,gazeEnd,gazeTarget,twoMindsNext)=q;
            spellBuild=null;
            ResetPreparation();
            Invalidate();
            Rand.PopState();
        }
    }
}
