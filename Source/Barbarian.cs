using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int BarbarianRank=>build?.Rank(C.Barbarian)??0;
    string tacticalMastery="Off";
    bool MasteryKnown=>build?.HasFeat("Weapon Master")==true || BarbarianRank>0 || Fighter>0 || build?.Rank(C.Rogue)>0 || build?.Rank(C.Ranger)>0 || build?.Rank(C.Paladin)>0;
    int lastRageContact=-1000;
    int pounceUntil,masteryReady,brutalReady,relentlessDC=10,relentlessReset;
    bool relentlessPending,relentlessOn=true;
    string mastery="Slow",rider="Hamstring",secondRider="Stagger";
    // The target can be unclassed, so its short-lived marks are saved independently.
    int vexUntil,vexSource;
    int staggerSaveUntil,sunderUntil,sunderSource;
    void ExposeBlows(){
        Scribe_Values.Look(ref staggerSaveUntil,"rrStaggerSave");
        Scribe_Values.Look(ref vexUntil,"rrVexUntil");
        Scribe_Values.Look(ref vexSource,"rrVexSource");
        Scribe_Values.Look(ref sunderUntil,"rrSunder");
        Scribe_Values.Look(ref sunderSource,"rrSunderSource");
    }
    void ExposeBarbarian(){
        Scribe_Values.Look(ref lastRageContact,"rrRageContact",-1000);
        Scribe_Values.Look(ref pounceUntil,"rrPounce");
        Scribe_Values.Look(ref tacticalMastery,"rrTacticalMastery","Off");
        Scribe_Values.Look(ref masteryReady,"rrMasteryReady");
        Scribe_Values.Look(ref brutalReady,"rrBrutalReady");
        Scribe_Values.Look(ref mastery,"rrMastery","Slow");
        Scribe_Values.Look(ref rider,"rrRider","Hamstring");
        Scribe_Values.Look(ref secondRider,"rrSecondRider","Stagger");
        Scribe_Values.Look(ref relentlessDC,"rrRelentlessDC",10);
        Scribe_Values.Look(ref relentlessReset,"rrRelentlessReset");
        Scribe_Values.Look(ref relentlessPending,"rrRelentlessPending");
        Scribe_Values.Look(ref relentlessOn,"rrRelentlessOn",true);
    }
    static readonly Dictionary<string,string> Blows=new(){
        ["Off"]="Disable this effect.",
        ["Slow"]="Halve movement for 3 seconds.",
        ["Topple"]="Knock prone for 1.5 seconds on a failed Constitution save. Interrupt aim, stop movement and reduce accuracy by 4.",
        ["Push"]="Drive the target back up to 2 clear cells.",
        ["Vex"]="Your next hit within 6 seconds deals 8 extra damage.",
        ["Hamstring"]="Halve movement for 6 seconds.",
        ["Forceful"]="Drive the target back up to 3 clear cells.",
        ["Stagger"]="The next saving throw within 6 seconds uses the lower of two rolls.",
        ["Sunder"]="The next hit by another attacker within 6 seconds deals 15 extra damage."
    };
    static string BlowText(string key)=>Blows[key]+(ForceSaves && key is ("Push" or "Forceful")?" Strength negates.":"");
    static string BlowName(string key)=>key=="Slow"?"RimRealms_SlowMastery".Translate().ToString():DisplayText.Get(key);
    static FloatMenuOption BlowOption(string key,string selected,Action<string> apply){
        var hint=key switch{
            "Slow"=>"−50% speed · 3s", "Hamstring"=>"−50% speed · 6s",
            "Topple"=>"Prone · 1.5s · CON save", "Push"=>"Push 2 cells", "Forceful"=>"Push 3 cells",
            "Vex"=>"+8 next hit · 6s", "Stagger"=>"Worse save · 6s",
            "Sunder"=>"+15 ally hit · 6s", _=>""
        };
        var name=BlowName(key);
        var label=(key==selected?"✓ ":"")+name+(hint==""?"":"  ·  "+DisplayText.Get(hint));
        return new FloatMenuOption(label,()=>apply(key)){
            tooltip=new TipSignal(name+"\n"+DisplayText.Get(BlowText(key)))
        };
    }
    CombatAction BlowChoice(string id,string title,string selected,IEnumerable<string> options,Action<string> set,string rule,int due){
        return new CombatAction{
            Id=id,Name=title,Kind=TrayKind.Martial,Icon=id=="mastery"?FeatureArt.Style:FeatureArt.Attack,
            CanAuto=false,Count=BlowName(selected)+(selected!="Off" && due>PowerTick?" · "+Remaining(due):""),
            Description=rule+"\n"+BlowName(selected)+" · "+BlowText(selected)+"\nClick to choose an effect.",
            Use=()=>Find.WindowStack.Add(ChoiceMenu.Create(options.Select(k=>
                BlowOption(k,selected,chosen=>{set(chosen);Invalidate();})).ToList(),title))
        };
    }
    IEnumerable<CombatAction> BarbarianActions(){
        if(MasteryKnown)yield return BlowChoice("mastery","Weapon Mastery",mastery,
            new[]{"Slow","Topple","Push","Vex","Off"},k=>{mastery=k;if(k==tacticalMastery)tacticalMastery="Off";},
            "Any melee or ranged weapon can trigger this effect once every 6 seconds.",masteryReady);
        if(Fighter>=9)yield return BlowChoice("tactical","Tactical Master",tacticalMastery,
            new[]{"Slow","Topple","Push","Vex","Off"}.Where(k=>k=="Off" || k!=mastery).ToArray(),k=>tacticalMastery=k,
            "Apply a different second effect when Weapon Mastery triggers.",masteryReady);
        if(BarbarianRank>=9){
            string[] options=BarbarianRank>=13?new[]{"Hamstring","Forceful","Stagger","Sunder","Off"}:new[]{"Hamstring","Forceful","Off"};
            yield return BlowChoice("brutal","Brutal Strike",rider,options,k=>{
                if(k==secondRider)secondRider=rider;
                rider=k;
            },"While Reckless Attack is on, trade 20% melee accuracy on the readied strike for "+
                (BarbarianRank>=17?24:12)+" extra damage once every 6 seconds.",brutalReady);
            if(BarbarianRank>=17)yield return BlowChoice("brutal2","Second effect",secondRider,
                options.Where(k=>k=="Off" || k!=rider),k=>secondRider=k,
                "Apply a second effect with Brutal Strike. Requires the first effect to be enabled.",brutalReady);
        }
        if(BarbarianRank>=11)yield return new CombatAction{
            Id="relentless",Name="Relentless Rage",Kind=TrayKind.Reactions,Icon=FeatureArt.Recovery,
            Toggle=true,CanAuto=false,Count=relentlessOn?"CON "+relentlessDC:"Off",
            Description="When downed in Rage, make a Constitution save to mend up to "+2*BarbarianRank+
                " points of fresh injury. Each attempt raises the DC by 5 until rested after 6 colony hours. Cannot undo instant death or replace missing parts.",
            Use=()=>relentlessOn=!relentlessOn
        };
    }

    bool BrutalArmed=>BarbarianRank>=9 && rider!="Off" && RecklessActive && brutalReady<=PowerTick;
    static bool BlocksDefense(ThingDef item)=>item.apparel?.bodyPartGroups?.Contains(BodyPartGroupDefOf.Torso)==true &&
        item.IsWithinCategory(DefDatabase<ThingCategoryDef>.GetNamed("ApparelArmor"));
    bool TorsoArmor=>Caster.apparel?.WornApparel.Any(a=>BlocksDefense(a.def))==true;
    double BarbarianFactor(string stat){
        if(BarbarianRank==0)return 1;
        if(stat=="MoveSpeed" && pounceUntil>PowerTick && Raging)return 1.75;
        if(stat=="MeleeHitChance" && BrutalArmed)return .8;
        return 1;
    }
    void TickBarbarian(){
        if(BarbarianRank==0)return;
        if(pounceUntil>0 && pounceUntil<=PowerTick){pounceUntil=0;Invalidate();}
        if(brutalReady>0 && brutalReady<=PowerTick){brutalReady=0;Invalidate();}
        if(relentlessReset>0 && PowerTick>=relentlessReset && RecoveryBlock==null){
            relentlessDC=10;relentlessReset=0;
        }
        if(!relentlessPending)return;
        relentlessPending=false;
        if(!Caster.Downed || Caster.Dead || WorstWound(Caster)==null)return;
        bool success=RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,relentlessDC,"Relentless Rage");
        relentlessDC=Math.Min(100,relentlessDC+5);
        relentlessReset=PowerTick+SlotDay/4;
        if(success && HealWounds(Caster,2*BarbarianRank)){
            standPending=rescuePending=false;
            Cue(BattleCue.Fury);
        }
    }

    void StrikeEffects(Pawn target,ref DamageInfo hit,bool melee){
        if(!Ready || target.Downed || target.Dead)return;
        var other=target.GetComp<OriginComp>();
        if(other==null)return;
        if(other.vexUntil>PowerTick && other.vexSource==Caster.thingIDNumber){
            hit.SetAmount(hit.Amount+8);
            other.vexUntil=0;
        }
        if(other.sunderUntil>PowerTick && other.sunderSource!=Caster.thingIDNumber){
            hit.SetAmount(hit.Amount+15);
            other.sunderUntil=0;
        }
        if(MasteryKnown && mastery!="Off" && masteryReady<=PowerTick && hit.Weapon is {IsWeapon:true}){
            masteryReady=PowerTick+360;
            ApplyBlow(other,mastery);
            if(Fighter>=9 && tacticalMastery!="Off" && tacticalMastery!=mastery)ApplyBlow(other,tacticalMastery);
        }
        if(!melee || !BrutalArmed)return;
        brutalReady=PowerTick+360;
        hit.SetAmount(hit.Amount+(BarbarianRank>=17?24:12));
        ApplyBlow(other,rider);
        if(BarbarianRank>=17 && secondRider!=rider)ApplyBlow(other,secondRider);
        Cue(BattleCue.Strike);
        Invalidate();
    }
    void ApplyBlow(OriginComp other,string name){
        var p=other.Caster;
        switch(name){
            case "Slow":case "Hamstring":
                p.stances?.stagger.StaggerFor(name=="Slow"?180:360,.5f);break;
            case "Topple":
                if(!other.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,8+Proficiency+Math.Max(SaveMod(Ability.STR),SaveMod(Ability.DEX)),name))
                    other.ApplyControl(Condition.Prone,90,Caster);
                break;
            case "Push":case "Forceful":
                var diff=p.Position-Caster.Position;
                var step=new IntVec3(Math.Sign(diff.x),0,Math.Sign(diff.z));
                var cell=p.Position;
                for(int n=name=="Push"?2:3;n>0;n--){
                    var next=cell+step;
                    if(!next.InBounds(p.Map) || !next.Standable(p.Map) || next.GetFirstPawn(p.Map)!=null ||
                        next.GetEdifice(p.Map)!=null ||
                        !GenSight.LineOfSight(p.Position,next,p.Map,true))break;
                    cell=next;
                }
                if(cell!=p.Position && !other.ResistsForce(this,name))Transport(p,cell);
                break;
            case "Stagger":other.staggerSaveUntil=PowerTick+360;break;
            case "Vex":
                other.vexSource=Caster.thingIDNumber;
                other.vexUntil=PowerTick+360;break;
            case "Sunder":
                other.sunderSource=Caster.thingIDNumber;
                other.sunderUntil=PowerTick+360;break;
        }
    }
}
