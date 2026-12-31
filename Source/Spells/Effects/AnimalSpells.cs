using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;
public sealed partial class OriginComp
{
    internal static (string id,string name,int rank,int icon,string school,string detail)[] AnimalPages=>new (string,string,int,int,string,string)[]{
        ("friendship","Animal Friendship",1,690,"Enchantment","Offer friendship to a calm, tamable wild Beast. On a failed Wisdom save it joins the colony as an ordinary tame Beast, with the usual feeding and training needs."),
        ("messenger","Animal Messenger",2,691,"Enchantment","Choose a tame Beast, then a reachable colonist. The animal runs to their location with an encouraging message. On arrival the recipient gains 6 mood for 30 seconds. The message expires after one colony hour."),
        ("animalShapes","Animal Shapes",8,692,"Transmutation","Choose a drafted humanlike colonist. That colonist and other eligible drafted allies within 5 cells assume the beast form you choose for one colony hour. They retain their minds and can return to their own bodies early."),
        ("awaken","Awaken",5,693,"Transmutation","Give a tame Beast a lasting voice and personality. It learns eligible lessons and can volunteer to haul or rescue when its body permits. Select the animal to talk or change its duties.")
    };
    internal static string AnimalClasses(string id)=>id switch{
        "friendship" or "messenger"=>"Bard Druid Ranger",
        "animalShapes"=>"Druid","awaken"=>"Bard Druid",_=>""
    };
    internal static bool AnimalSpell(string id)=>AnimalClasses(id).Length>0;
    static string AnimalDuration(string id)=>id switch{
        "awaken"=>"Permanent","messenger"=>"Until delivery or 1 colony hour","animalShapes"=>"1 colony hour",_=>"Instantaneous"
    };
    static Ability? AnimalSave(string id)=>id=="friendship"?Ability.WIS:null;
    static string AnimalRule(string id)=>"The animal remains wild";
    string animalForm="Bear_Grizzly";
    Pawn animalRecipient,deliveryTarget;
    // Wildlife can be filtered out of object picking. Accept its cell too, but
    // re-evaluate the same spell predicate and pass the animal to the cast.
    Pawn PickAnimal(Thing thing,IntVec3 cell,Func<Pawn,bool> allowed){
        if(thing is Pawn p)return allowed(p)?p:null;
        if(!Caster.Spawned || !cell.InBounds(Caster.Map))return null;
        foreach(var item in cell.GetThingList(Caster.Map))
            if(item is Pawn animal && allowed(animal))return animal;
        return null;
    }
    TargetingParameters AnimalTargets(Func<Pawn,bool> allowed)=>new(){
        canTargetPawns=true,canTargetAnimals=true,canTargetHumans=false,canTargetBuildings=false,
        canTargetLocations=true,mapObjectTargetsMustBeAutoAttackable=false,
        validator=t=>PickAnimal(t.Thing,t.Cell,allowed)!=null
    };
    void AimMessenger(int rank){
        TargetSpell("messenger",new TargetingParameters{
            canTargetPawns=true,canTargetBuildings=false,validator=t=>ManualTarget("messenger",t.Thing)
        },t=>{
            var beast=t.Pawn?.GetComp<OriginComp>();
            if(beast==null || !ManualTarget("messenger",t.Pawn)){RejectSpell();return;}
            var menu=beast.MessengerDestinations().Select(q=>new FloatMenuOption(q.LabelShortCap,()=>{
                if(!OrderCast("messenger",rank,t.Pawn))return;
                deliveryTarget=q;
            })).ToList();
            if(menu.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(menu));
            else RejectSpell();
        });
    }
    int animalDeadline;
    void ExposeAnimals(){
        ExposeAwakening();
        Scribe_Values.Look(ref animalForm,"rrAnimalForm","Bear_Grizzly");
        Scribe_References.Look(ref deliveryTarget,"rrMessengerRecipient");
        Scribe_References.Look(ref animalRecipient,"rrAnimalRecipient");
        Scribe_Values.Look(ref animalDeadline,"rrAnimalDeadline");
    }
    static bool AnimalStudent(Pawn p)=>p?.training!=null && DefDatabase<TrainableDef>.AllDefsListForReading.Any(td=>
        !p.training.HasLearned(td) && p.training.CanAssignToTrain(td).Accepted);
    static bool AnimalLesson(Pawn animal,Pawn trainer){
        var tracker=animal.training;
        if(tracker==null)return false;
        bool progress=false;
        var defs=DefDatabase<TrainableDef>.AllDefsListForReading;
        // Recheck eligibility after prerequisites. Never force training unavailable to this species.
        for(int pass=0;pass<defs.Count;pass++){
            bool learned=false;
            foreach(var lesson in defs){
                if(tracker.HasLearned(lesson) || !tracker.CanAssignToTrain(lesson).Accepted)continue;
                tracker.SetWantedRecursive(lesson,true);
                tracker.Train(lesson,trainer,true);
                if(tracker.HasLearned(lesson))progress=learned=true;
            }
            if(!learned)break;
        }
        return progress;
    }
    bool ShapeAlly(Pawn p)=>VisiblePawn(p) && p.Faction==Caster.Faction && p.IsFreeNonSlaveColonist &&
        p.Drafted && p.RaceProps.Humanlike && p.Awake() && !p.InMentalState && !p.HostileTo(Caster) &&
        p.GetComp<OriginComp>() is OriginComp subject && !subject.HasForm && Forms.Legal("animalShapes",animalForm) && subject.CanTakeForm("innate",animalForm);
    bool AnimalTarget(string id,Pawn p){
        if(Caster.Faction!=Faction.OfPlayer || !VisiblePawn(p) || p.Downed || !p.Awake() || p.InMentalState)return false;
        if(id=="animalShapes")return ShapeAlly(p);
        if(!p.RaceProps.Animal || !p.RaceProps.IsFlesh || p is SummonedPawn || p.GetComp<OriginComp>() is not OriginComp beast || beast.HasForm || !beast.IsBeast)return false;
        if(id=="friendship")return p.Faction==null && TameUtility.CanTame(p) && !p.HostileTo(Caster) &&
            p.GetStatValue(StatDefOf.PsychicSensitivity)>0;
        if(p.Faction!=Caster.Faction || p.HostileTo(Caster))return false;
        if(id=="awaken")return !beast.awakened;
        return id=="messenger" && beast.animalRecipient==null && beast.MessengerDestinations().Any();
    }
    IEnumerable<Pawn> MessengerDestinations()=>Caster.Map.mapPawns.FreeColonistsSpawned.Where(p=>
        p.Faction==Caster.Faction && p.needs?.mood!=null && p.Awake() && !p.Downed && !p.InMentalState &&
        !p.HostileTo(Caster) && !p.Position.IsForbidden(Caster) && Caster.CanReach(p,PathEndMode.Touch,Danger.Some));
    bool DispatchAnimal(Pawn recipient){
        if(!Caster.Spawned || Caster.Dead || Caster.Downed || !Caster.Awake() || Caster.InMentalState ||
            Caster.Faction!=Faction.OfPlayer || animalRecipient!=null || !MessengerDestinations().Contains(recipient))return false;
        var where=GenAdj.CellsAdjacent8Way(recipient).Where(c=>c.InBounds(Caster.Map) && c.Standable(Caster.Map) &&
            !c.IsForbidden(Caster) && !c.ContainsStaticFire(Caster.Map) && Caster.CanReach(c,PathEndMode.OnCell,Danger.Some))
            .OrderBy(c=>c.DistanceToSquared(Caster.Position)).FirstOrDefault(IntVec3.Invalid);
        if(!where.IsValid)return false;
        var job=JobMaker.MakeJob(JobDefOf.Goto,where);
        job.expiryInterval=2500;
        if(!Caster.jobs.TryTakeOrderedJob(job,requestQueueing:false))return false;
        animalRecipient=recipient;
        animalDeadline=PowerTick+2500;
        TickAnimalMessenger();
        return true;
    }
    void TickAnimalMessenger(){
        var p=animalRecipient;
        if(p==null)return;
        if(!Caster.Spawned || !p.Spawned || Caster.Map!=p.Map || p.Dead || Caster.Dead || Caster.Downed ||
            Caster.InMentalState || p.Faction!=Caster.Faction || Caster.Faction!=Faction.OfPlayer || animalDeadline<=PowerTick){
            animalRecipient=null;return;
        }
        if(!InSight(Caster,p,2f))return;
        animalRecipient=null;
        p.needs?.mood?.thoughts?.memories?.TryGainMemory(DefDatabase<ThoughtDef>.GetNamed("RimRealms_SharedJoy"));
        MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get("Message delivered"));
        CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map,false);
    }
    void CastAnimal(string id,Pawn p,int rank){
        if(!AnimalTarget(id,p))return;
        switch(id){
            case "friendship":
                if(SpellSaved(id,p))return;
                InteractionWorker_RecruitAttempt.DoRecruit(Caster,p,true);
                break;
            case "awaken":
                p.GetComp<OriginComp>().Awaken(Caster);
                break;
            case "messenger":
                CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map);
                return;
            case "animalShapes":
                var party=Caster.Map.mapPawns.FreeColonistsSpawned.Where(q=>ShapeAlly(q) && InSight(p,q,5)).ToArray();
                foreach(var ally in party)ally.GetComp<OriginComp>().StartForm("innate",animalForm,Caster,2500);
                return;
        }
        CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map);
    }
}
