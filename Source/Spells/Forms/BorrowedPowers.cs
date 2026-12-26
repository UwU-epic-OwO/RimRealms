using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Only the two ninth-rank transformations grant these physical powers.
    // Check again on target selection, as forms can expire under an open gizmo.
    internal bool BorrowedPowers=>form?.source=="truePoly" || ChangingShape;
    bool BorrowedReady=>BorrowedPowers && Caster.Spawned && Caster.Awake() && !Caster.DeadOrDowned &&
        !Caster.InMentalState && !Caster.stances.stunner.Stunned && !Caster.stances.FullBodyBusy &&
        !CastingSpell && !InAntimagic && wyrmReady<=PowerTick;

    static int FlightFor(ThingDef race)=>Forms.IsWyrm(race?.defName)?15:
        Math.Clamp(Creatures.Mapping(race)?.formFlight??0,0,30);
    int FormFlightRange=>BorrowedPowers?FlightFor(FormRace):0;
    static HediffDef HazeFor(ThingDef race){
        if(Creatures.Mapping(race)?.defName!="RR_Profile_DND_FaerieDragon")return null;
        var haze=DefDatabase<HediffDef>.GetNamedSilentFail("DND_EuphoricHaze");
        return haze!=null && haze.modContentPack==race.modContentPack?haze:null;
    }
    internal static string BorrowedLabels(ThingDef race){
        if(race==null)return "";
        var breath=BreathFor(race);
        int flight=FlightFor(race);
        return string.Join(" · ",new[]{
            breath is DamageFamily.Fire or DamageFamily.Cold or DamageFamily.Lightning or DamageFamily.Poison?
                DisplayText.Get(BreathLabel(breath)):null,
            flight>0?"RR_FormFlight".Translate(flight).ToString():null,
            HazeFor(race)?.LabelCap.ToString(),AlphaPowerFor(race),MenageriePowerFor(race)
        }.Where(s=>!string.IsNullOrEmpty(s)));
    }
    Command_Action BorrowedFlight(){
        int range=FormFlightRange;
        var cmd=new Command_Action{defaultLabel=DisplayText.Get("Soar"),groupable=false,
            icon=FeatureArt.Texture(Pages[DivineIndex("flight")].icon,out var uv),iconTexCoords=uv,
            defaultDesc="RR_FormFlightTip".Translate(range),
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
                validator=t=>t.Map==Caster.Map && LeapSite("borrowedFlight",range,t.Cell)
            },t=>Leap("borrowedFlight",range,t.Cell),highlightAction:null,targetValidator:null,
                onUpdateAction:t=>{if(Caster.Spawned && Find.CurrentMap==Caster.Map)GenDraw.DrawRadiusRing(Caster.Position,range);})};
        if(!CanManeuver || leapReady>PowerTick || DragonRiding.Riding(Caster) || Caster.Position.Roofed(Caster.Map))
            cmd.Disable(leapReady>PowerTick?Remaining(leapReady):"RR_FormFlightBlocked".Translate().ToString());
        return cmd;
    }
    bool CanHaze(Pawn target)=>BorrowedReady && HazeFor(FormRace) is HediffDef def &&
        target!=null && target!=Caster && target.Spawned && target.Map==Caster.Map && !target.DeadOrDowned &&
        target.IsFreeNonSlaveColonist && target.Faction==Caster.Faction && !target.InMentalState &&
        target.needs?.mood!=null && !target.health.hediffSet.HasHediff(def) &&
        target.Position.InHorDistOf(Caster.Position,5) && GenSight.LineOfSight(Caster.Position,target.Position,Caster.Map,true);
    void BreatheHaze(Pawn target){
        if(!CanHaze(target))return;
        target.health.AddHediff(HazeFor(FormRace));
        wyrmReady=PowerTick+360;
        Caster.rotationTracker.FaceTarget(target);
        FleckMaker.ThrowDustPuff(target.DrawPos,target.Map,1.4f);
        Cue(BattleCue.Exhale);
    }
    Command_Action HazeCommand(){
        var cmd=new Command_Action{defaultLabel=HazeFor(FormRace).LabelCap,groupable=false,
            defaultDesc="RR_HazeTip".Translate(),icon=DivineArt.BreathIcon(DamageFamily.Poison),
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetPawns=true,canTargetBuildings=false,validator=t=>CanHaze(t.Thing as Pawn)
            },t=>BreatheHaze(t.Pawn),t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,5);})};
        if(!BorrowedReady)cmd.Disable(wyrmReady>PowerTick?Remaining(wyrmReady):DisplayText.Get("Cannot breathe now"));
        return cmd;
    }
}
