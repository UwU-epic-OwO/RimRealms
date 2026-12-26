using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // This is a manual-only adapter. Never add a building to a pawn search or
    // execute living-target riders (healing, spawning, mind control, loot).
    static bool PracticeSpell(string id)=>id is "hold" or "guiding" or "sacred" or "inflict" or
        "chill" or "enfeeble" or "blight" or "drain" ||
        StrikeSpell(id) && !StrikeGroundCast(id) && !WeaponStrike(id) &&
            id is not ("dragonBreath" or "heatMetal" or "flameBlade" or "elementalism") ||
        ControlSpell(id) && !ControlGroundCast(id) && !GroundSpell(id) && id is
            "bane" or "banishment" or "befuddlement" or "bestowCurse" or "blindness" or "compulsion" or
            "enthrall" or "eyebite" or "geas" or "hex" or "dominateMonster" or "dominatePerson" or
            "fleshStone" or "imprisonment" or "mockery" or "mindSliver" or "whispers" or "charmPerson" or
            "laughter" or "phantasmalForce" or "phantasmalKiller" or "charmMonster" or "holdMonster" or
            "psychicScream" or "command" or "suggestion" or "massSuggestion";

    bool PracticeTarget(string id,TrainingDummy dummy)=>dummy.Simulates(Caster) && Caster.Spawned &&
        dummy.Map==Caster.Map && !dummy.Position.Fogged(dummy.Map) && PracticeSpell(id);

    bool ReleasePractice(string id,int rank,TrainingDummy dummy){
        bool valid=!spells.automatic && !spells.adventurerCast && PracticeTarget(id,dummy) &&
            InCastPosition(id,dummy) && CastProblem(id,rank,true)==null;
        if(!CommitPointCast(id,rank,valid,out int effective))return false;
        if(StrikeSpell(id)){
            PracticeStrike(dummy,id,id,effective,SpellDC(id),trace:true);
        }else{
            bool saved=PracticeSave(dummy,id,SpellDC(id));
            var point=new SpellBursts.PrayerPoint(dummy.Map,dummy.DrawPos);
            if(ControlSpell(id)){
                int damage=ControlDamage(id,saved);
                SpellBursts.MindAt(id,dummy,Caster,saved,damage>0);
                if(damage>0)PracticeHit(dummy,id,RadiantDamage,damage);
                CombatFeedback.Play(ControlCue(id,true,saved),point.Position,point.Map,particles:false);
            }else{
                int power=DirectPrayerPower(id,saved);
                bool radiant=id is "sacred" or "guiding";
                bool landed=power>0?PracticeHit(dummy,id,radiant?RadiantDamage:NecroticDamage,
                    power,id is "inflict" or "drain"?0:.3f)>0:!saved;
                point.Play(id,landed);
            }
        }
        return true;
    }

    bool PracticeSave(TrainingDummy dummy,string id,int dc){
        if(SaveAbility(id) is not Ability ability)return false;
        var roll=new SaveRoll{
            tick=PowerTick,actorId=Caster.thingIDNumber,actor=Caster.LabelShort,
            targetId=dummy.thingIDNumber,target=dummy.LabelShort,ability=ability,
            die=Rand.RangeInclusive(1,20),modifier=dummy.Defenses.saves[(int)ability],
            dc=dc,effect=Pages[DivineIndex(id)].name
        };
        dummy.SaveResult(roll);
        return roll.Passed;
    }

    internal void PracticeModifiers(TrainingDummy dummy,ref DamageInfo hit){
        float factor=1f;
        var family=TypedResistance.Classify(dummy,hit);
        FeatTyped(ref hit,family,ref factor);
        TypedResistance.RouteImpact(dummy,family,ref hit);
    }

    float PracticeHit(TrainingDummy dummy,string page,DamageDef damage,int amount,float pen=.3f,string effect=null){
        using(TypedResistance.Spell(dummy,Caster,damage,SpellDamageTag(effect??page)))
            return dummy.Measure(Caster,new DamageInfo(damage,SpellBalance.Damage(page,amount),pen,-1,Caster));
    }

    void PracticeStrike(TrainingDummy dummy,string id,string effect,int rank,int dc,bool trace=false){
        bool saved=PracticeSave(dummy,id,dc);
        if(trace)StrikeTrace(Caster.Position,dummy,StrikeFamily(id),true,id,rank,saved && StrikeNegated(id));
        if(id is "contagion" or "gustWind" or "elementalism" or "poisonSpray" or "sicknessRay")return;
        int amount=StrikeImpactAmount(id,rank,saved,null,false);
        if(amount<=0)return;
        var injury=StrikeInjury(effect=="shatter"?DamageFamily.Thunder:StrikeFamily(effect));
        int hits=StrikeCount(id,rank);
        for(int i=0;i<hits;i++)PracticeHit(dummy,id,injury,amount,StrikePenetration(id),effect);
    }
}
