using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool peerlessOn=true,drinkerOn=true;
    int tandemEnd,thirdEnd,thirdNext,gazeEnd,twoMindsNext,drainNext,trickEnd;
    Pawn gazeTarget,trickTarget,trickAuthor;
    string tomeFirst="detectMagic",tomeSecond="tinyHut";

    void ExposeCasterFinish(){
        Scribe_Values.Look(ref peerlessOn,"rrPeerlessOn",true);
        Scribe_Values.Look(ref drinkerOn,"rrDrinkerOn",true);
        Scribe_Values.Look(ref tandemEnd,"rrTandemEnd");
        Scribe_Values.Look(ref thirdEnd,"rrThirdEyeEnd");
        Scribe_Values.Look(ref thirdNext,"rrThirdEyeNext");
        Scribe_Values.Look(ref gazeEnd,"rrTwoMindsEnd");
        Scribe_Values.Look(ref twoMindsNext,"rrTwoMindsNext");
        Scribe_Values.Look(ref drainNext,"rrLifedrinkerNext");
        Scribe_References.Look(ref gazeTarget,"rrTwoMindsTarget");
        if(Scribe.mode!=LoadSaveMode.Saving || trickTarget?.GetComp<OriginComp>() is OriginComp b &&
           b.trickAuthor==Caster && b.trickEnd>PowerTick)
            Scribe_References.Look(ref trickTarget,"rrTrickTarget");
        Scribe_Values.Look(ref tomeFirst,"rrTomeFirst","detectMagic");
        Scribe_Values.Look(ref tomeSecond,"rrTomeSecond","tinyHut");
    }

    bool Peerless(SaveRoll roll,int gap){
        if(!peerlessOn || !PathIs(C.Bard,14,"Lore") || !ArcaneReaction || gap<1 || gap>BardDie || !SpendSong())return false;
        int extra=Rand.RangeInclusive(1,BardDie);
        roll.modifier+=extra;
        roll.effect+=" · Peerless Skill +"+extra;
        reactionUntil=PowerTick+360;
        SpellBursts.AccentAt(Signature.Luck,Caster);
        return true;
    }
    void Tandem(OriginComp ally,int end){
        tandemEnd=Math.Max(tandemEnd,end);
        ally.tandemEnd=Math.Max(ally.tandemEnd,end);
        Invalidate();
        ally.Invalidate();
    }
    double CasterFinishFactor(string stat){
        if(stat=="AimingDelayFactor" && tandemEnd>PowerTick)return .88;
        if(trickEnd>PowerTick && stat is "HuntingStealth" or "PawnTrapSpringChance" &&
           trickAuthor is {Dead:false,Destroyed:false} &&
           trickAuthor.GetComp<OriginComp>() is OriginComp source && source.trickTarget==Caster &&
           source.PathIs(C.Cleric,3,"Trickery"))
            return stat=="HuntingStealth"?1.2:.8;
        return 1;
    }

    bool Invocation(string name)=>build?.Rank(C.Warlock)>0 && build.Selected(name);
    bool PactBlade=>Invocation("Pact of the Blade");
    bool BondMaster=>PathIs(C.Fighter,3,"Eldritch Knight") || PactBlade;
    bool DrainWithBlade(Pawn victim){
        if(!drinkerOn || drainNext>PowerTick || bondedBlade==null || Caster.equipment?.Primary!=bondedBlade ||
           !PactBlade || !Invocation("Lifedrinker") || !Ready || !bondedBlade.def.IsMeleeWeapon)return false;
        drainNext=PowerTick+360;
        PrayerHit(victim,"drain",NecroticDamage,6);
        HealWounds(Caster,Math.Max(1,SaveMod(Ability.CHA)));
        Cue(BattleCue.Strike);
        return victim.Dead || victim.Downed || !victim.Spawned;
    }

    string TomePrimary=>build?.Grant(Progression.TomeOne) is {Length:>0} chosen?chosen:tomeFirst;
    bool PactPage(string id)=>id=="familiar" && Invocation("Pact of the Chain") ||
        (id==TomePrimary || id==tomeSecond && Invocation("Ancient Secrets")) &&
        Invocation("Pact of the Tome") && OptionalRitual(id);
    bool TomeCandidate(int i,bool second){
        if((uint)i>=Pages.Length)return false;
        var p=Pages[i];
        return p.rank>0 && p.rank<=(second?3:1) && OptionalRitual(p.id) &&
            p.id!=build.Grant(Progression.TomeTwo) && (second?p.id!=TomePrimary:!Invocation("Ancient Secrets") || p.id!=tomeSecond);
    }
    bool WriteTome(int i,bool second){
        if(!CanAdvance || PreparationLock!=null || !Invocation("Pact of the Tome") ||
           second && !Invocation("Ancient Secrets") || !TomeCandidate(i,second))return false;
        if(second)tomeSecond=Pages[i].id;
        else{
            if(build.Grant(Progression.TomeOne)!="" && !build.SetGrant(Progression.TomeOne,Pages[i].id))return false;
            tomeFirst=Pages[i].id;
        }
        spellBuild=null;
        ResetPreparation();
        Invalidate();
        return true;
    }
    bool ChangeTerrain(string value){
        if(!CanAdvance || PreparationLock!=null || !PathIs(C.Druid,3,"Land") ||
            build.Grant(Progression.LandKey)==value || Charges("landChange",1)<1 ||
            !build.SetGrant(Progression.LandKey,value))return false;
        SpendCharge("landChange",1);
        spellBuild=null;
        ResetPreparation();
        Invalidate();
        return true;
    }
    CombatAction TerrainAction()=>new CombatAction{
        Id="landChange",Name=Progression.LandKey,Kind=TrayKind.Martial,Icon=FeatureArt.Book,
        Count=DisplayText.Get(build.Grant(Progression.LandKey)),CanAuto=false,
        Disabled=PreparationLock??(Charges("landChange",1)<1?ChargeForecast("landChange"):null),
        Description="Change your Land spells while undrafted, once every 24 hours. This does not refresh Natural Recovery.",
        Use=()=>Find.WindowStack.Add(ChoiceMenu.Create(build.GrantOptions(Progression.LandKey)
            .Select(value=>new FloatMenuOption(DisplayText.Get(value),value==build.Grant(Progression.LandKey) || Charges("landChange",1)<1?
                null:()=>ChangeTerrain(value)){tooltip=new TipSignal(Progression.GroupDetail(Progression.LandKey,value))}).ToList(),
            DisplayText.Get(Progression.LandKey)))
    };
    CombatAction TomeAction(bool second){
        string title=second?"Ancient Secrets":"Pact of the Tome";
        int current=SpellLists.Index(second?tomeSecond:TomePrimary);
        return new CombatAction{
            Id=second?"tomeSecond":"tomeFirst",Name=title,Kind=TrayKind.Martial,Icon=FeatureArt.Book,
            Count=current<0?"Choose":Pages[current].name,Disabled=PreparationLock,CanAuto=false,
            Description=ClassCatalog.Choice(title).Description,
            Use=()=>Find.WindowStack.Add(ChoiceMenu.Create(Enumerable.Range(0,Pages.Length)
                .Where(i=>TomeCandidate(i,second)).OrderBy(i=>Pages[i].rank).ThenBy(i=>Pages[i].name)
                .Select(i=>new FloatMenuOption((i==current?"✓ ":"")+Pages[i].rank+" · "+DisplayText.Get(Pages[i].name),
                    ()=>WriteTome(i,second)){tooltip=new TipSignal(DisplayText.Get(Pages[i].detail))}).ToList(),DisplayText.Get(title)))
        };
    }
    bool ClassLeap(string id)=>id switch{
        "dragonWings"=>Ready && PathIs(C.Sorcerer,14,"Draconic") && !DragonRiding.Riding(Caster),
        "otherworldlyLeap"=>Ready && Invocation("Otherworldly Leap") && !DragonRiding.Riding(Caster),
        _=>false
    };
    bool ThirdEyeOpen=>thirdEnd>PowerTick && PathIs(C.Wizard,10,"Divination") && !LostTraining;
    bool OpenThirdEye(){
        if(!Ready || InAntimagic || CastingSpell || ThirdEyeOpen || !PathIs(C.Wizard,10,"Divination") || !SpendCharge("thirdEye",1))return false;
        thirdEnd=PowerTick+3600;
        thirdNext=PowerTick+360;
        RevealHidden(true);
        return true;
    }
    bool LinkCandidate(Pawn ally,bool gaze)=>Ready && !InAntimagic && !CastingSpell &&
        ally is {Spawned:true,Dead:false,Downed:false} && ally.Map==Caster.Map && ally.Faction==Caster.Faction &&
        !ally.HostileTo(Caster) && !ally.IsPrisoner && ally.GetComp<OriginComp>()!=null && InSight(Caster,ally,10) &&
        (gaze?ally!=Caster && gazeEnd<=PowerTick && Invocation("Gaze of Two Minds"):PathIs(C.Cleric,3,"Trickery"));
    bool LinkAlly(Pawn p,bool gaze){
        if(!LinkCandidate(p,gaze))return false;
        if(gaze){
            gazeTarget=p;
            gazeEnd=PowerTick+1800;
            twoMindsNext=PowerTick+360;
            RevealHidden(true,observer:p);
        }else{
            if(trickTarget?.GetComp<OriginComp>() is OriginComp old && old.trickAuthor==Caster){
                old.trickAuthor=null;
                old.trickEnd=0;
                old.Invalidate();
            }
            var recipient=p.GetComp<OriginComp>();
            trickTarget=p;
            recipient.trickAuthor=Caster;
            recipient.trickEnd=PowerTick+2500;
            recipient.Invalidate();
            Cue(BattleCue.Grace);
        }
        return true;
    }
    void TickCasterVision(){
        if(tandemEnd>0 && tandemEnd<=PowerTick){tandemEnd=0;Invalidate();}
        if(thirdEnd>PowerTick && thirdNext<=PowerTick && ThirdEyeOpen && Ready && !InAntimagic){
            thirdNext=PowerTick+360;
            RevealHidden(false);
        }
        if(gazeTarget==null)return;
        if(gazeEnd<=PowerTick || gazeTarget.Dead || !gazeTarget.Spawned || gazeTarget.Map!=Caster.Map ||
           gazeTarget.Faction!=Caster.Faction || gazeTarget.Downed || !Invocation("Gaze of Two Minds")){
            gazeTarget=null;
            gazeEnd=0;
        }else if(twoMindsNext<=PowerTick && Ready && !InAntimagic){
            twoMindsNext=PowerTick+360;
            RevealHidden(false,observer:gazeTarget);
        }
    }

    IEnumerable<CombatAction> CasterFinishActions(){
        string Detail(C c,string name)=>ClassCatalog.For(c,build.Subclass(c)).First(f=>f.Name==name).Description;
        string busy=!Ready || CastingSpell || InAntimagic?"Unavailable":null;
        CombatAction Action(string id,string name,string description,int icon,string count,string disabled,Action use,
            bool toggle=false,bool reaction=false)=>new CombatAction{
            Id=id,Name=name,Description=description,Icon=icon,Count=count,Disabled=disabled,
            Use=use,Kind=reaction?TrayKind.Reactions:TrayKind.Martial,Toggle=toggle,CanAuto=false
        };
        CombatAction Jump(string id,string label,string desc,int range)=>Action(id,label,desc,FeatureArt.Haste,
            leapReady>PowerTick?Remaining(leapReady):range+"",busy??(DragonRiding.Riding(Caster)?"Dismount before taking flight.":
            !Caster.Drafted?"Draft first":!CanManeuver || leapReady>PowerTick?"Cannot move now":null),
            ()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetLocations=true,canTargetPawns=false,
                canTargetBuildings=false,validator=t=>t.Map==Caster.Map && LeapSite(id,range,t.Cell)},
                t=>Leap(id,range,t.Cell),highlightAction:null,targetValidator:null,onUpdateAction:t=>{
                    if(Caster.Spawned && Find.CurrentMap==Caster.Map)GenDraw.DrawRadiusRing(Caster.Position,range);
                }));
        void Aim(bool gaze)=>Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetPawns=true,canTargetSelf=!gaze,canTargetBuildings=false,
            validator=t=>LinkCandidate(t.Thing as Pawn,gaze)},t=>LinkAlly(t.Pawn,gaze),
            highlightAction:null,targetValidator:null,onUpdateAction:t=>{
                if(Caster.Spawned && Find.CurrentMap==Caster.Map)GenDraw.DrawRadiusRing(Caster.Position,10);
            });
        if(PathIs(C.Bard,14,"Lore"))
            yield return Action("peerlessSkill","Peerless Skill",Detail(C.Bard,"Peerless Skill"),FeatureArt.Recovery,
                peerlessOn?SongLeft+"/"+HeroCapacity(C.Bard):"Off",null,()=>peerlessOn=!peerlessOn,true,true);
        if(PathIs(C.Wizard,10,"Divination")){
            int charges=Charges("thirdEye",1);
            yield return Action("thirdEye","Third Eye",Detail(C.Wizard,"Third Eye"),FeatureArt.Boon,
                ThirdEyeOpen?Remaining(thirdEnd):charges+"/1",busy??(charges==0?ChargeForecast("thirdEye"):null),()=>OpenThirdEye());
        }
        if(PathIs(C.Cleric,3,"Trickery"))
            yield return Action("blessTrick","Blessing of the Trickster",Detail(C.Cleric,"Blessing of the Trickster"),FeatureArt.Style,
                trickTarget?.GetComp<OriginComp>() is OriginComp b && b.trickAuthor==Caster && b.trickEnd>PowerTick?trickTarget.LabelShort:"Ready",busy,()=>Aim(false));
        if(PathIs(C.Sorcerer,14,"Draconic"))
            yield return Jump("dragonWings","Dragon Wings",Detail(C.Sorcerer,"Dragon Wings"),18);
        if(PathIs(C.Druid,3,"Land"))yield return TerrainAction();
        if(build.Rank(C.Warlock)==0)yield break;
        if(Invocation("Pact of the Tome")){
            yield return TomeAction(false);
            if(Invocation("Ancient Secrets"))yield return TomeAction(true);
        }
        if(Invocation("Otherworldly Leap"))
            yield return Jump("otherworldlyLeap","Otherworldly Leap",ClassCatalog.Choice("Otherworldly Leap").Description,8);
        if(Invocation("Gaze of Two Minds"))
            yield return Action("twoMinds","Gaze of Two Minds",ClassCatalog.Choice("Gaze of Two Minds").Description,FeatureArt.Boon,
                gazeEnd>PowerTick?Remaining(gazeEnd):"Ready",busy??(gazeEnd>PowerTick?"Already active":null),()=>Aim(true));
        if(Invocation("Lifedrinker"))
            yield return Action("lifeDrinker","Lifedrinker",ClassCatalog.Choice("Lifedrinker").Description,FeatureArt.Attack,
                !drinkerOn?"Off":drainNext>PowerTick?Remaining(drainNext):bondedBlade==null?"Bind":"On",null,()=>drinkerOn=!drinkerOn,true);
    }
}
