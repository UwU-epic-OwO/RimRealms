using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Verify the provider before matching a race. Never install the animal's
    // native controller, equipment damage verbs or permanent hediffs on a pawn.
    enum BorrowedGift { None,Displace,Rust,Rend,Gaze,Paralyze,Fear,Babble,Acid,Disintegrate }
    static BorrowedGift MenagerieGift(ThingDef race){
        if(Creatures.Mapping(race)?.packageId!="mooloh.dndmenagerie")return BorrowedGift.None;
        return race.defName switch{
            "DND_DisplacerBeast"=>BorrowedGift.Displace,
            "DND_RustMonster"=>BorrowedGift.Rust,
            "DND_Owlbear"=>BorrowedGift.Rend,
            "DND_Basilisk" or "DND_Medusa"=>BorrowedGift.Gaze,
            "DND_Beholder"=>BorrowedGift.Paralyze,
            "DND_Spectator"=>BorrowedGift.Fear,
            "DND_GibberingMouther"=>BorrowedGift.Babble,
            "DND_Flumph"=>BorrowedGift.Acid,
            "DND_Annihilator"=>BorrowedGift.Disintegrate,
            _=>BorrowedGift.None
        };
    }
    internal static string MenageriePowerFor(ThingDef race){
        var gift=MenagerieGift(race);
        return gift==BorrowedGift.None?null:("RR_Gift_"+gift).Translate().ToString();
    }
    internal string MenageriePowerName=>BorrowedPowers?MenageriePowerFor(FormRace):null;
    BorrowedGift CurrentGift=>BorrowedPowers?MenagerieGift(FormRace):BorrowedGift.None;
    internal bool DisplacingForm=>CurrentGift==BorrowedGift.Displace;
    static int GiftRange(BorrowedGift gift)=>gift switch{
        BorrowedGift.Gaze=>9,BorrowedGift.Paralyze or BorrowedGift.Fear=>14,BorrowedGift.Babble=>5,_=>1
    };
    static bool EyeGift(BorrowedGift gift)=>gift is BorrowedGift.Gaze or BorrowedGift.Paralyze or BorrowedGift.Fear;
    static bool GiftSight(Pawn pawn)=>pawn.health.capacities.CapableOf(PawnCapacityDefOf.Sight);
    bool GiftReady(BorrowedGift gift)=>gift is not (BorrowedGift.None or BorrowedGift.Displace) && CurrentGift==gift &&
        BorrowedReady && !Caster.WorkTagIsDisabled(WorkTags.Violent) &&
        (!EyeGift(gift) || GiftSight(Caster)) && (gift!=BorrowedGift.Gaze || !Caster.IsPsychologicallyInvisible());
    bool GiftTarget(BorrowedGift gift,Pawn p){
        var actor=Caster;
        if(p==null || p==actor || !p.Spawned || p.Map!=actor.Map || p.DeadOrDowned || p.IsPrisoner ||
            !p.HostileTo(actor) || p.IsPsychologicallyInvisible() || p.GetComp<OriginComp>() is not OriginComp victim ||
            victim.Controlled(Condition.Veiled) || !GenSight.LineOfSight(actor.Position,p.Position,p.Map,true))return false;
        int range=GiftRange(gift);
        if(range==1?!actor.Position.AdjacentTo8WayOrInside(p.Position):!actor.Position.InHorDistOf(p.Position,range))return false;
        return gift switch{
            BorrowedGift.Gaze=>victim.Creature.LivingBody && p.Awake() && GiftSight(p) && !victim.Controlled(Condition.Restrained),
            BorrowedGift.Paralyze=>victim.Creature.LivingBody && !victim.Controlled(Condition.Stunned),
            BorrowedGift.Babble=>p.Awake() && p.health.capacities.CapableOf(PawnCapacityDefOf.Hearing) &&
                p.GetStatValue(StatDefOf.PsychicSensitivity)>0 && !victim.Controlled(Condition.Stunned),
            BorrowedGift.Rust=>!victim.Controlled(Condition.Stunned) && (p.RaceProps.IsMechanoid || CarriedMetal(p)),
            BorrowedGift.Fear=>victim.CanInfluence(true),
            _=>true
        };
    }

    internal bool UseMenageriePower(Pawn target){
        var gift=CurrentGift;
        if(!GiftReady(gift) || !GiftTarget(gift,target))return false;
        wyrmReady=PowerTick+360;
        var actor=Caster;
        actor.rotationTracker.FaceTarget(target);
        actor.stances.SetStance(new Stance_Cooldown(42,target,null));
        var victim=target.GetComp<OriginComp>();
        string name=MenageriePowerName;
        bool Saved(OriginComp foe,Ability ability)=>foe.RollSave(actor.thingIDNumber,actor.LabelShort,ability,14,name);
        if(EyeGift(gift))CombatFeedback.Trail(actor.DrawPos,target.DrawPos,actor.Map,true);
        Cue(gift switch{
            BorrowedGift.Acid=>BattleCue.Venom,BorrowedGift.Rust=>BattleCue.Forge,
            BorrowedGift.Rend=>BattleCue.Fury,BorrowedGift.Babble=>BattleCue.Curse,_=>BattleCue.Ray
        });
        switch(gift){
            case BorrowedGift.Gaze:victim.BestiarySave(actor,name,true);break;
            case BorrowedGift.Fear:victim.AffectMind(actor,true,180,14,name);break;
            case BorrowedGift.Paralyze:
                if(!Saved(victim,Ability.CON))victim.ApplyControl(Condition.Stunned,120,actor);
                break;
            case BorrowedGift.Rust:
                if(!Saved(victim,Ability.DEX))victim.ApplyControl(Condition.Stunned,180,actor);
                break;
            case BorrowedGift.Babble:
                foreach(var pawn in GenRadial.RadialDistinctThingsAround(actor.Position,actor.Map,GiftRange(gift),true)
                    .OfType<Pawn>().Where(p=>GiftTarget(gift,p)).ToArray()){
                    var listener=pawn.GetComp<OriginComp>();
                    if(!Saved(listener,Ability.WIS))listener.ApplyControl(Condition.Stunned,90,actor);
                }
                break;
            case BorrowedGift.Rend:
                if(!Saved(victim,Ability.STR))victim.ApplyControl(Condition.Prone,120,actor);
                ExtendedCritical.BorrowedStrike(actor,target,new DamageInfo(DamageDefOf.Cut,18,.65f,-1,actor));
                break;
            case BorrowedGift.Acid:
                target.TakeDamage(new DamageInfo(DefDatabase<DamageDef>.GetNamed("AcidBurn"),14,.35f,-1,actor));
                break;
            case BorrowedGift.Disintegrate:
                SpellHit(target,"psiStrike",new DamageInfo(DamageDefOf.Blunt,Saved(victim,Ability.DEX)?14:28,.6f,-1,actor));
                break;
        }
        return true;
    }

    internal Command_Action MenagerieCommand(){
        var gift=CurrentGift;
        if(gift is BorrowedGift.None or BorrowedGift.Displace)return null;
        int range=GiftRange(gift);
        var command=new Command_Action{
            groupable=false,defaultLabel=MenageriePowerName,
            defaultDesc=("RR_GiftDesc_"+gift).Translate()+"\n"+"RR_GiftRecharge".Translate(),
            icon=DivineArt.Icon(gift switch{
                BorrowedGift.Rust=>404,BorrowedGift.Gaze=>335,BorrowedGift.Rend=>59,
                BorrowedGift.Acid=>347,BorrowedGift.Disintegrate=>366,BorrowedGift.Fear=>308,
                BorrowedGift.Paralyze=>313,_=>315
            }),
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetPawns=true,canTargetBuildings=false,
                validator=t=>GiftReady(gift) && GiftTarget(gift,t.Thing as Pawn)
            },t=>{if(CurrentGift==gift)UseMenageriePower(t.Pawn);},
                t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,range==1?1.45f:range);})
        };
        if(!GiftReady(gift))command.Disable(wyrmReady>PowerTick?Remaining(wyrmReady):"RR_GiftUnavailable".Translate().ToString());
        return command;
    }
}
