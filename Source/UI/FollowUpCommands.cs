using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // These commands belong to one particular effect on one pawn. Never group
    // them across the selection or include them in cached tray kinds/policies.
    sealed class FollowUpCommand : Command_Action
    {
        internal string id;
    }

    IEnumerable<CombatAction> FollowUps(){
        if(spellOrder!=null && CanOrderSpells(spellOrder))
            yield return new CombatAction{
                Id="clearSpellTarget",Name="RR_StopSpellTarget".Translate(),Kind=TrayKind.Spells,CanAuto=false,
                Icon=FeatureArt.Book,Count=spellOrder.LabelShortCap,Description="RR_SpellTargetHelp".Translate(),
                Use=()=>OrderSpells(null)
            };
        if(CastingSpell || !FocusFree || Primed || HasBoon("ethereal"))
            foreach(var action in SpellFollowUps())yield return action;
        if(!Active)yield break;
        if(MarkActive)foreach(var action in MarkFollowUps())yield return action;
        if(Raging)yield return EndRageAction();
        if(Recallable && BondMaster)yield return RecallAction();
        if(DoubleActive && Ordained>=6)yield return SwapDoubleAction();
        if(smiteEnd>PowerTick && KnightRank>=2)
            yield return Disarm("cancelSmite","Cancel Smite","Paladin's Smite",127,smiteEnd,()=>smiteEnd=0);
        if(palmArmed>PowerTick && PathIs(PathClass.Monk,17,"Warrior of the Open Hand"))
            yield return Disarm("cancelPalm","RR_CancelPalmAction".Translate().ToString(),"Quivering Palm",FeatureArt.Attack,palmArmed,
                ()=>palmArmed=0,!ValidMartialUser || CastingSpell?"Unavailable":null);
        if(ArmedPrecision && Unlocked("precision"))
            yield return Disarm("cancelPrecision","RR_CancelPrecisionAction".Translate().ToString(),"Precision Attack",FeatureArt.Style,preciseUntil,
                ()=>Immediate("precision"),Blocked("precision"));
        if(Guarding && Unlocked("parry"))
            yield return Disarm("cancelParry","RR_CancelParryAction".Translate().ToString(),"Parry",FeatureArt.Attack,parryUntil,
                ()=>Immediate("parry"),Blocked("parry"));
    }
    static CombatAction Disarm(string id,string name,string power,int icon,int until,System.Action cancel,string blocked=null)=>new(){
        Id=id,Name=name,Kind=TrayKind.Martial,CanAuto=false,Icon=icon,Count=Remaining(until),
        Description="RR_CancelArmedAction".Translate(DisplayText.Get(power)).ToString(),Disabled=blocked,Use=cancel
    };

    // An input event can outlive a spell, including another cast of the same
    // spell. Compare its original deadline as well as the command identity.
    int FollowUpStamp(string id)=>id switch {
        "cancelCast"=>spells.release,
        "clearSpellTarget"=>spellOrder.thingIDNumber,
        "phaseStep"=>BenefitFor("ethereal")?.end??0,
        "moveDaggers" or "traverseGate" or "endField"=>focusField.end,
        "viewScout" or "endBoon"=>boonDeadline,
        "dismissZone"=>zoneEnd,
        "endStrikeMagic"=>strikeEnd,
        "endControlMagic"=>controlEnd,
        "endFormFocus"=>formDeadline,
        "endHold"=>holdEnd,
        "endHaste"=>spells.hasteUntil,
        "endWeaponSpell"=>primeUntil,
        "transferMark" or "endMark"=>markUntil,
        "endRage"=>heroUntil[PathClass.Barbarian],
        "recallWeapon"=>bondedBlade.thingIDNumber,
        "swapDouble"=>doubleEnd,
        "cancelSmite"=>smiteEnd,
        "cancelPalm"=>palmArmed,
        "cancelPrecision"=>preciseUntil,
        "cancelParry"=>parryUntil,
        _=>0
    };
    FollowUpCommand FollowUpButton(CombatAction item){
        string id=item.Id,name=item.Name;
        int stamp=FollowUpStamp(id);
        bool release=id is "endField" or "endBoon" or "dismissZone" or "endStrikeMagic" or "endControlMagic"
            or "endFormFocus" or "endHold" or "endHaste" or "endMark";
        string title=release?FocusStatus:DisplayText.Get(name);
        var uv=new UnityEngine.Rect(0,0,1,1);
        var button=new FollowUpCommand{
            id=id,groupable=false,alsoClickIfOtherInGroupClicked=false,
            defaultLabel=release?"RR_EndFocusAction".Translate().ToString():id switch {
                "endWeaponSpell"=>"RR_EndWeaponAction".Translate().ToString(),
                "swapDouble"=>"RR_SwapDoubleAction".Translate().ToString(),
                _=>title
            },
            defaultDesc=Caster.LabelShortCap+" · "+title+
                (string.IsNullOrEmpty(item.Count)?"":"\n"+DisplayText.Get(item.Count))+"\n"+DisplayText.Get(item.Description),
            icon=release || id=="cancelCast"?DivineArt.StopIcon(id=="cancelCast"):FeatureArt.Texture(item.Icon,out uv),iconTexCoords=uv,
            action=()=>{
                if(!CanCommandHero || LostTraining || !Caster.Spawned || Caster.Map!=Find.CurrentMap)return;
                var live=FollowUps().FirstOrDefault(a=>a.Id==id && a.Name==name);
                if(live!=null && live.Disabled==null && FollowUpStamp(id)==stamp)live.Use?.Invoke();
            }
        };
        if(item.Disabled!=null)button.Disable(DisplayText.Get(item.Disabled));
        return button;
    }
}
