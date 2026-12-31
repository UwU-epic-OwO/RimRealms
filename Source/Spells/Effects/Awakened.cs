using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    bool awakened,animalWork=true;
    int temperament,voiceReady,nextChore;
    static readonly string[] Dispositions={"Watchful","Nurturing","Industrious","Curious"};
    void ExposeAwakening(){
        Scribe_Values.Look(ref awakened,"rrAwakened");
        if(!awakened)return;
        Scribe_Values.Look(ref animalWork,"rrAnimalWork",true);
        Scribe_Values.Look(ref temperament,"rrAnimalTemperament");
        Scribe_Values.Look(ref voiceReady,"rrVoiceReady");
    }
    void Awaken(Pawn trainer){
        if(awakened)return;
        awakened=true;
        temperament=Rand.Range(0,Dispositions.Length);
        AnimalLesson(Caster,trainer);
        if(Caster.Name==null || Caster.Name.Numerical)Caster.Name=PawnBioAndNameGenerator.GeneratePawnName(Caster,NameStyle.Full);
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("I understand you."));
    }
    bool AnimalVoice=>awakened && Caster.Spawned && Caster.RaceProps.Animal && Caster.Faction==Faction.OfPlayer &&
        !Caster.Dead && !Caster.Downed && !Caster.InMentalState && !HasForm;
    bool CanCarryForColony=>Caster.carryTracker!=null && Caster.health.capacities.CapableOf(PawnCapacityDefOf.Moving) &&
        Caster.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && Caster.GetStatValue(StatDefOf.CarryingCapacity)>0;
    // The animal think tree already handled food, sleep, dangers and assigned work.
    // Substitute a useful job only for an idle wander, keeping the original body and mind.
    internal Job Volunteer(){
        if(!AnimalVoice || !animalWork || Caster.Drafted || animalRecipient!=null || nextChore>PowerTick ||
            Caster.CurJob?.playerForced==true || !Caster.Awake() || Caster.carryTracker?.CarriedThing!=null ||
            Caster.needs?.food?.CurLevelPercentage<.35f || Caster.needs?.rest?.CurLevelPercentage<.35f)return null;
        nextChore=PowerTick+(temperament==2?120:300);
        if(!CanCarryForColony)return null;
        if(Caster.BodySize>=.5f){
            var rescue=new JobGiver_RescueNearby();
            AccessTools.Field(typeof(JobGiver_RescueNearby),"radius").SetValue(rescue,temperament==1?36f:22f);
            if(rescue.TryIssueJobPackage(Caster,default).Job is Job job && job.targetA.Pawn?.Faction==Caster.Faction &&
               !job.targetA.Pawn.Position.IsForbidden(Caster))return job;
        }
        return new JobGiver_Haul().TryIssueJobPackage(Caster,default).Job;
    }
    static bool CanAsk(Pawn listener,Pawn animal)=>animal?.Spawned==true && listener.Spawned && animal.Map==listener.Map &&
        !animal.Dead && !animal.Downed && !animal.InMentalState && animal.Awake() && animal.RaceProps.Animal &&
        animal.RaceProps.IsFlesh && (animal.GetComp<OriginComp>()?.awakened==true || Creatures.Of(animal).Is(CreatureType.Beast)) && !animal.HostileTo(listener) && !animal.Position.Fogged(animal.Map) &&
        InSight(listener,animal,12);
    static void AnimalReport(Pawn listener,Pawn animal){
        if(!CanAsk(listener,animal))return;
        var map=animal.Map;
        int nature=animal.GetComp<OriginComp>() is {awakened:true} beast?beast.temperament:-1;
        var options=new List<FloatMenuOption>();
        int range=nature==0?36:24;
        bool Visible(Thing t)=>t.Spawned && t.Map==map && !t.Position.Fogged(map) &&
            animal.Position.InHorDistOf(t.Position,range) && GenSight.LineOfSight(animal.Position,t.Position,map,true);
        void Add(string phrase,Thing t){
            if(t==null)return;
            options.Add(new FloatMenuOption(DisplayText.Get(phrase+" · "+t.LabelShort),()=>{
                if(CanAsk(listener,animal) && Visible(t))CameraJumper.TryJumpAndSelect(t);
            }));
        }
        int Distance(Thing t)=>animal.Position.DistanceToSquared(t.Position);
        Add("I smell danger",map.mapPawns.AllPawnsSpawned.Where(p=>!p.Downed && p.HostileTo(listener) &&
            Visible(p) && !p.IsPsychologicallyInvisible() && p.GetComp<OriginComp>()?.HiddenFromSearch!=true).OrderBy(Distance).FirstOrDefault());
        Add("Someone needs help",map.mapPawns.FreeColonistsSpawned.Where(p=>p.Downed && Visible(p)).OrderBy(Distance).FirstOrDefault());
        Add("There is food nearby",map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSource)
            .Where(t=>t is not Corpse && t.def.IsNutritionGivingIngestible && !t.IsBurning() && !t.IsForbidden(listener) && Visible(t))
            .OrderBy(Distance).FirstOrDefault());
        if(nature==3)Add("Something was left behind",map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver)
            .Where(t=>Visible(t) && t is not Corpse && !StoreUtility.IsInAnyStorage(t) && !t.IsForbidden(listener))
            .OrderByDescending(t=>t.MarketValue*t.stackCount).FirstOrDefault());
        if(options.Count==0)options.Add(new FloatMenuOption(DisplayText.Get("All is quiet here."),()=>{}));
        MoteMaker.ThrowText(animal.DrawPos,map,DisplayText.Get(animal.LabelShort+" speaks"));
        Find.WindowStack.Add(ChoiceMenu.Create(options));
    }
    bool Converse(Pawn p){
        if(!AnimalVoice || !CanAsk(p,Caster) || !p.IsFreeNonSlaveColonist || !p.Awake() || p.Downed || p.InMentalState)return false;
        if(PowerTick>=voiceReady && p.needs?.mood!=null){
            ShareJoy(p);
            voiceReady=PowerTick+(temperament==1?7500:15000);
        }
        AnimalReport(p,Caster);
        return true;
    }
    IEnumerable<Gizmo> AnimalCommands(){
        if(AnimalVoice){
            string trait=Dispositions[temperament];
            string habit=temperament switch{
                0=>"I can spot danger up to 36 cells away.",
                1=>"I search farther for those who need rescue and comfort friends more often.",
                2=>"I look for work more often.",
                _=>"I point out valuable loose goods nearby."
            };
            var talk=new Command_Action{
                defaultLabel=DisplayText.Get("Talk · "+trait),defaultDesc=DisplayText.Get(habit+"\nChoose a colonist within 12 cells. Ask about danger, food or a fallen ally. "+
                    (voiceReady>PowerTick?"Comfort recovers in "+Remaining(voiceReady):"The next listener gains a happy memory.")),
                icon=DivineArt.Icon(69),groupable=false,action=()=>{
                    var options=Caster.Map.mapPawns.FreeColonistsSpawned.Where(p=>p.Awake() && !p.Downed && !p.InMentalState && CanAsk(p,Caster))
                        .Select(p=>new FloatMenuOption(p.LabelShortCap,()=>Converse(p))).ToList();
                    if(options.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(options));
                    else Messages.Message(DisplayText.Get("Bring a conscious colonist within 12 cells and line of sight."),Caster,MessageTypeDefOf.RejectInput,false);
                }};
            if(!Caster.Awake())talk.Disable("Sleeping");
            yield return talk;
            var work=new Command_Toggle{defaultLabel=DisplayText.Get("Volunteer"),defaultDesc=DisplayText.Get("When idle, haul goods to storage."+
                (Caster.BodySize>=.5f?" Rescue downed allies when a bed is available.":" Too small to rescue a pawn.")+
                " This toggle leaves ordinary trained animal behavior intact."),
                icon=DivineArt.Icon(65),groupable=false,isActive=()=>animalWork,toggleAction=()=>animalWork=!animalWork};
            if(!CanCarryForColony)work.Disable("Unable to carry goods with this body.");
            yield return work;
        }
        if(Caster.Faction==Faction.OfPlayer && UtilityActive("animals") && !Caster.Downed)
            yield return new Command_Action{defaultLabel=DisplayText.Get("Ask an animal"),defaultDesc=DisplayText.Get("Ask a friendly or neutral animal what it has seen nearby."),
                icon=DivineArt.Icon(65),groupable=false,action=()=>{
                    bool Allowed(Pawn animal)=>UtilityActive("animals") && CanAsk(Caster,animal);
                    AimWithCaster(AnimalTargets(Allowed),t=>{
                        if(PickAnimal(t.Thing,t.Cell,Allowed) is Pawn animal)AnimalReport(Caster,animal);
                    },onUpdateAction:t=>GenDraw.DrawRadiusRing(Caster.Position,12));
                }};
    }
}

[StaticConstructorOnStartup]
static class AnimalVolunteerHook
{
    static AnimalVolunteerHook(){
        new Harmony("rimrealms.awaken").Patch(AccessTools.Method(typeof(JobGiver_Wander),"TryGiveJob"),
            postfix:new HarmonyMethod(typeof(AnimalVolunteerHook),nameof(AfterWander)));
    }
    static void AfterWander(Pawn pawn,ref Job __result){
        if(__result!=null && (__result.def==JobDefOf.GotoWander || __result.def==JobDefOf.Wait_Wander) &&
            pawn.RaceProps.Animal && pawn.Faction==Faction.OfPlayer && pawn.GetComp<OriginComp>()?.Volunteer() is Job work)
            __result=work;
    }
}
