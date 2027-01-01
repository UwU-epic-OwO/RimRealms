using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using static RimDND.Ability;
using static RimDND.PathClass;

namespace RimDND;

// Snapshot names and totals so a dead target or later level gain cannot change the ledger.
internal sealed class SaveRoll : IExposable
{
    internal int tick,actorId,targetId,die,modifier,proficiency,dc;
    internal string actor,target,effect;
    internal Ability ability;
    internal bool retry;
    internal bool Passed=>die+modifier+proficiency>=dc;
    public void ExposeData(){
        Scribe_Values.Look(ref tick,"tick");
        Scribe_Values.Look(ref actorId,"actorId");
        Scribe_Values.Look(ref targetId,"targetId");
        Scribe_Values.Look(ref actor,"actor");
        Scribe_Values.Look(ref target,"target");
        Scribe_Values.Look(ref effect,"effect");
        Scribe_Values.Look(ref ability,"ability");
        Scribe_Values.Look(ref die,"die");
        Scribe_Values.Look(ref modifier,"modifier");
        Scribe_Values.Look(ref proficiency,"proficiency");
        Scribe_Values.Look(ref dc,"dc");
        Scribe_Values.Look(ref retry,"retry");
    }
}

public sealed class SaveHistory : GameComponent
{
    public SaveHistory(Game game){}
    internal static SaveHistory Current=>Verse.Current.Game?.GetComponent<SaveHistory>();
    internal List<SaveRoll> Rows=new();
    internal void Record(SaveRoll roll){
        Rows.Add(roll);
        if(Rows.Count>200)Rows.RemoveRange(0,Rows.Count-200);
    }
    public override void ExposeData(){
        Scribe_Collections.Look(ref Rows,"rrSavingThrows",LookMode.Deep);
        Rows??=new();
    }
}

public sealed partial class OriginComp
{
    int Proficiency=>build?.Level>0?1+Progression.Tier(build.Level):0;
    internal bool SaveTrained(Ability a){
        if(!Active || LostTraining)return false;
        return Build.TrainedSave((int)a) || a==Ability.CON && School("Transmuter");
    }
    int SaveMod(Ability a)=>Effects.Mod(Read()?.Scores[(int)a]??10);

    internal int SaveBonus(Ability a)=>SaveMod(a)+PaladinSaveBonus+(SaveTrained(a)?Proficiency:0);
    internal static int Interval(int con,int wis)=>Math.Max(180,360-15*(Math.Max(0,con)+Math.Max(0,wis)));
    internal int RetryTicks=>Interval(SaveMod(CON),SaveMod(WIS));
    static Ability? SaveAbility(string id)=>id switch{
        "scrying"=>WIS, "magicJar"=>CHA, "rebuke"=>DEX, "magicalSilence"=>CON,
        _ when AnimalSpell(id)=>AnimalSave(id),
        _ when ZoneSpell(id)=>ZoneSave(id),
        _ when StrikeSpell(id)=>StrikeSave(id),
        "truthZone"=>Ability.CHA,
        _ when ControlSpell(id)=>ControlSave(id),
        "pws" or "enfeeble" or "blight" or "inflict" or "sun" or "cloudkill" or "thunderwave" or "shatter"=>CON,
        "poly" or "truePoly" or "hold" or "spirits"=>WIS,
        "grease" or "web" or "tentacles" or "sacred" or "strike" or "flare" or "blade" or "fireball" or "iceStorm" or "lightningBolt"=>DEX,
        _=>null
    };
    // Only for effects whose normal successful save halves damage.
    internal static int SaveDamage(Pawn target,Ability? save,int amount,bool passed){
        if(save==DEX && target?.GetComp<OriginComp>() is OriginComp c && c.CanEvadeSave())return passed?0:amount/2;
        return passed?amount/2:amount;
    }
    bool CanEvadeSave(){
        if(Controlled(Condition.Incapacitated))return false;
        if(Active && !LostTraining && (build.Rank(PathClass.Monk)>=7 || build.Rank(PathClass.Rogue)>=7 ||
            BardFeature("Dance",14)))return true;
        if(!Caster.Spawned || Caster.Faction==null)return false;
        var map=Caster.Map;
        int count=GenRadial.NumCellsInRadius(2f);
        for(int i=0;i<count;i++){
            var cell=Caster.Position+GenRadial.RadialPattern[i];
            if(!cell.InBounds(map))continue;
            foreach(var thing in cell.GetThingList(map))
                if(thing is Pawn p && p!=Caster && p.Faction==Caster.Faction &&
                    p.GetComp<OriginComp>() is {Active:true} bard && !bard.LostTraining &&
                    bard.BardFeature("Dance",14) && !bard.Controlled(Condition.Incapacitated) &&
                    bard.Friendly(Caster) && InSight(p,Caster,2))return true;
        }
        return false;
    }
    int SpellDC(string id){
        int stat=SpellCastingMod(id)+CastingDCBonus+(patronInsightEnd>PowerTick?2:0);
        return 8+Proficiency+stat;
    }
    static string SaveRule(string id)=>id switch{
        "magicalSilence"=>"The spell continues",
        "scrying"=>"Blocks the vision",
        "magicJar"=>"Negates possession",
        _ when AnimalSpell(id)=>AnimalRule(id),
        _ when ZoneSpell(id)=>ZoneRule(id),
        _ when StrikeSpell(id)=>StrikeRule(id),
        _ when ControlSpell(id)=>ControlRule(id),
        "pws"=>"No initial save. Repeat every 6 seconds or sooner with high CON and WIS.",
        "poly" or "truePoly"=>"Hostile creatures negate the transformation on a success",
        "hold" or "enfeeble" or "web" or "grease"=>"Negates the effect",
        "tentacles"=>"Half damage and no slowing",
        "sun"=>"Half damage and no stun",
        "iceStorm"=>"Half damage and no stagger",
        "thunderwave"=>"Half damage and no push",
        "sacred"=>"No damage",
        "cloudkill"=>"Half toxic buildup",
        _=>"Half damage"
    };
    static bool CanRetry(string id)=>ControlSpell(id) && ControlRetry(id) || id is "contagion" or "magicJar" or "hold" or "enfeeble" or "web" or "grease" or "tentacles";
    bool CoronaSpell(string id){
        if(!PathIs(Cleric,17,"Light") || !Ready)return false;
        if(id is "rebuke" or "fireball" or "sacred" or "sun" or "flare" or "strike" or "spirits")return true;
        var family=ZoneSpell(id)?ZoneFamily(id):StrikeSpell(id)?StrikeFamily(id):DamageFamily.Unknown;
        return (family&(DamageFamily.Fire|DamageFamily.Radiant))!=0;
    }
    bool SpellSaved(string id,Pawn victim,bool retry=false,int? dc=null){
        var defender=victim.GetComp<OriginComp>();
        return defender!=null && SaveAbility(id) is Ability a &&
            defender.RollSave(Caster.thingIDNumber,Caster.LabelShort,a,(dc??SpellDC(id))+(retry?0:MartialSpellDC(victim)+PatronDC(victim)),Pages[DivineIndex(id)].name,retry,
                spell:true,corona:CoronaSpell(id) && victim.Spawned && victim.Map==Caster.Map &&
                    victim.Position.InHorDistOf(Caster.Position,8f) && victim.HostileTo(Caster));
    }
    bool RollSave(int actorId,string actor,Ability ability,int dc,string effect,bool retry=false,bool rerolled=false,bool fear=false,bool corona=false,bool showResult=true,bool spell=false){
        if(Active && CanAutomate && !rerolled)AutoBeforeSave(dc,ability);
        var roll=new SaveRoll{
            tick=PowerTick,actorId=actorId,actor=actor,targetId=Caster.thingIDNumber,target=Caster.LabelShort,
            ability=ability,die=Rand.RangeInclusive(1,20),modifier=SaveMod(ability)+PaladinSaveBonus+InstinctSave(ability),
            proficiency=SaveTrained(ability)?Proficiency:0,dc=dc,effect=effect,retry=retry
        };
        if(ability==Ability.CON && Singing && effect.StartsWith("Concentration · ",StringComparison.Ordinal))roll.modifier+=Math.Max(0,SaveMod(Ability.INT));
        roll.modifier+=ConsumeSliver()+BoonSaveBonus+NondetectionBonus(actorId);
        bool stagger=staggerSaveUntil>PowerTick;
        if(stagger)staggerSaveUntil=0;
        bool advantage=EnhancedSave(ability) || LineageAdvantage(ability,effect) || fear && HasHeritage("Halfling") ||
            Active && !LostTraining && (spell && PathIs(PathClass.Wizard,14,"Abjuration") ||
            Build.HasFeat("War Caster") && effect.StartsWith("Concentration") ||
            BarbarianRank>=2 && ability==DEX && Caster.Awake() && !Caster.Downed && Caster.stances?.stunner.Stunned!=true ||
            Raging && ability==STR);
        bool disadvantage=corona || stagger || ability==DEX && Controlled(Condition.Restrained);
        if(disadvantage!=advantage){
            int second=Rand.RangeInclusive(1,20);
            roll.effect+=$" ({roll.die}/{second})";
            roll.die=disadvantage?Math.Min(roll.die,second):Math.Max(roll.die,second);
        }
        if(roll.die==1 && folkLuck && HasHeritage("Halfling")){
            roll.die=Rand.RangeInclusive(1,20);
            roll.effect+=" · Halfling Luck (1 → "+roll.die+")";
        }
        if(Active && !LostTraining && BarbarianRank>=18 && ability==STR){
            int floor=(Read()?.Scores[(int)STR]??10)-roll.modifier-roll.proficiency;
            if(roll.die<floor){roll.modifier+=floor-roll.die;roll.effect+=" · Indomitable Might";}
        }
        if(!roll.Passed && Active && !LostTraining && !AutoPaused && Patron("Fiend",6) && !rerolled &&
            SpendCharge("darkLuck",Math.Max(1,SaveMod(CHA)))){
            roll.modifier+=Rand.RangeInclusive(1,10);
            roll.effect+=" · Dark One's Own Luck";
        }
        if(!LostTraining && tranceEnd>PowerTick && roll.die<10){
            roll.effect+=$" · Trance ({roll.die} → 10)";
            roll.die=10;
        }
        if(!roll.Passed && !rerolled)FeatRescue(roll);
        if(!roll.Passed && !rerolled)StrokeOfLuck(roll);
        if(!roll.Passed && !rerolled && spell && !retry)RescueWithGenius(roll);
        if(!roll.Passed && !rerolled)ArcaneRescue(roll);
        if(RimDndMod.Settings.showSaveHistory)SaveHistory.Current?.Record(roll);
        if(!roll.Passed && !rerolled && !AutoPaused && resourceful && HasHeritage("Human") && SpendCharge("resourceful",1))
            return RollSave(actorId,actor,ability,dc,effect+" · Resourceful",true,true,fear,corona,showResult,spell);
        if(!roll.Passed && !rerolled && Active && !LostTraining && !AutoPaused){
            string source=TryFanaticalFocus()?"Fanatical Focus":TryIndomitable(dc-roll.die-roll.modifier-roll.proficiency)?"Indomitable":
                Wizard>=3 && Build.Subclass(PathClass.Wizard)=="Divination" && SpendCharge("portent",Wizard>=14?3:2)?"Portent":
                Build.HasFeat("Lucky") && SpendCharge("lucky",3)?"Lucky":null;
            if(source!=null)return RollSave(actorId,actor,ability,dc,effect+" · "+source,true,true,fear,corona,showResult,spell);
        }
        if(showResult && RimDndMod.Settings.showSaveText && Caster.Spawned && Caster.Map==Find.CurrentMap && !Caster.Position.Fogged(Caster.Map))
            MartialLabel(ability+(roll.Passed?" saved":" failed"),
                roll.Passed?new Color(.53f,1f,.76f):new Color(1f,.62f,.45f));
        return roll.Passed;
    }

    // Cache by pawn ID for the lifetime of this casting. Never reroll on every damage pulse.
    bool AreaSaved(string id,Pawn p,ref Dictionary<int,int> saves,int dc=0){
        saves??=new();
        bool retry=saves.TryGetValue(p.thingIDNumber,out int due);
        if(retry && (due<=0 || due>PowerTick))return due==-1;
        bool success=SpellSaved(id,p,retry,dc==0?null:dc);
        saves[p.thingIDNumber]=success?-1:CanRetry(id)?PowerTick+(p.GetComp<OriginComp>()?.RetryTicks??360):0;
        return success;
    }
    // Concentration belongs to the caster. A short, renewed stun leaves other stuns intact.
    Pawn held,twinHeld;
    int twinNext;
    int holdEnd,holdNext,holdDC;
    int weakenNext,weakenDC,weakenSource;
    string weakenName;
    void ExposeSaves(){
        ExposeControlSpells();
        ExposeWord();
        if(Scribe.mode==LoadSaveMode.Saving && held==null && weakenNext==0)return;
        Scribe_References.Look(ref twinHeld,"rrTwinHeld");
        Scribe_Values.Look(ref twinNext,"rrTwinNext");
        Scribe_References.Look(ref held,"rrHeld");
        Scribe_Values.Look(ref holdEnd,"rrHoldEnd");
        Scribe_Values.Look(ref holdNext,"rrHoldNext");
        Scribe_Values.Look(ref holdDC,"rrHoldDC");
        Scribe_Values.Look(ref weakenNext,"rrWeakNext");
        Scribe_Values.Look(ref weakenDC,"rrWeakDC");
        Scribe_Values.Look(ref weakenSource,"rrWeakSource");
        Scribe_Values.Look(ref weakenName,"rrWeakName");
    }
    int HoldTicks=>School("Enchanter",14)?2160:1440;
    void StartHold(Pawn p){
        EndConcentration();
        holdEnd=PowerTick+HoldTicks;
        holdDC=SpellDC("hold");
        void Attempt(Pawn target,ref Pawn bound,ref int next){
            if(target==null || SpellSaved("hold",target))return;
            bound=target;
            var c=target.GetComp<OriginComp>();
            next=PowerTick+c.RetryTicks;
            c.CancelCast();
        }
        Attempt(p,ref held,ref holdNext);
        Attempt(releasingTwin??SplitHold(p),ref twinHeld,ref twinNext);
        TickHold();
    }
    void TickHold(){
        if(held==null && twinHeld==null)return;
        if(!Ready || PowerTick>=holdEnd){EndConcentration();return;}
        void Maintain(ref Pawn target,ref int next){
            if(target==null)return;
            if(!target.Spawned || target.Map!=Caster.Map || target.Dead || target.Downed ||
                target.GetComp<OriginComp>() is not OriginComp recipient || !recipient.IsPerson){target=null;return;}
            if(PowerTick>=next){
                if(SpellSaved("hold",target,true,holdDC)){target=null;return;}
                next=PowerTick+recipient.RetryTicks;
            }
            if(target.stances.stunner.StunTicksLeft<=4)
                target.stances.stunner.StunFor(Math.Min(12,holdEnd-PowerTick),Caster,false,false);
            recipient.MarkHold(holdEnd);
        }
        Maintain(ref held,ref holdNext);
        Maintain(ref twinHeld,ref twinNext);
        if(held==null){held=twinHeld;holdNext=twinNext;twinHeld=null;}
    }
    void Weaken(Pawn victim){
        if(SpellSaved("enfeeble",victim))return;
        var c=victim.GetComp<OriginComp>();
        c.enfeebleEnd=PowerTick+720;
        c.weakenNext=PowerTick+c.RetryTicks;
        c.weakenDC=SpellDC("enfeeble");
        c.weakenSource=Caster.thingIDNumber;
        c.weakenName=Caster.LabelShort;
    }
    void TickWeakness(){
        if(wordEnd!=0)TickWord();
        if(weakenNext==0)return;
        if(enfeebleEnd<=PowerTick){weakenNext=0;weakenName=null;return;}
        if(PowerTick<weakenNext)return;
        if(RollSave(weakenSource,weakenName,CON,weakenDC,"Ray of Enfeeblement",true,spell:true)){
            enfeebleEnd=weakenNext=0;weakenName=null;
        }else weakenNext=PowerTick+RetryTicks;
    }
}
