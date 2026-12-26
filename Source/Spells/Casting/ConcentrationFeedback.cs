using System;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

public sealed partial class OriginComp
{
    string FocusName=>ZoneFocused?ZoneFocusName:StrikeFocused?StrikeFocusName:ControlFocused?ControlFocusName:
        BoonFocused?BoonFocusName:formFocus!=null?FormSpellName:held!=null?"Hold Person":
        focusField!=null?Pages[DivineIndex(focusField.id)].name:HasteConcentrationActive?"Haste":MarkActive?"Hunter’s Mark":null;
    string FocusStatus=>"RR_FocusStatus".Translate(DisplayText.Get(FocusName)).ToString();

    void FocusBroken(string name){
        if(!Caster.Spawned || Caster.Faction!=Faction.OfPlayer)return;
        MoteMaker.ThrowText(Caster.DrawPos+Vector3.forward*.9f,Caster.Map,
            "RR_FocusLost".Translate(DisplayText.Get(name)).ToString(),new Color(1f,.68f,.4f));
        Cue(BattleCue.Break);
    }

    // UI acknowledgement only. Never serialize an armed click or pause combat.
    string focusOrder,focusBefore;
    float focusConfirmUntil;
    bool ConfirmFocus(string id){
        string active=FocusName;
        if(active==null)return true;
        float now=Time.realtimeSinceStartup;
        if(focusOrder==id && focusBefore==active && now<focusConfirmUntil){
            focusOrder=null;
            return true;
        }
        focusOrder=id;focusBefore=active;focusConfirmUntil=now+5f;
        Messages.Message("RR_FocusConfirm".Translate(DisplayText.Get(active)),Caster,MessageTypeDefOf.CautionInput,false);
        return false;
    }
    internal void MarkFocusAction(CombatAction action){
        var id=action.Id;
        bool mark=id=="huntersMark";
        bool rage=id==HeroKey(PathClass.Barbarian) && !Raging;
        if(!mark && !rage && (action.Kind!=TrayKind.Spells || !Concentration(id)))return;
        bool warn=!FocusFree && !(mark && MarkActive);
        if(!rage)action.Name="◇ "+DisplayText.Get(action.Name);
        if(!warn || action.Disabled!=null)return;
        action.Name="! "+action.Name;
        action.Description="RR_FocusReplace".Translate(DisplayText.Get(FocusName)).ToString()+"\n"+DisplayText.Get(action.Description);
        Action Guard(Action use)=>use==null?null:()=>{if(ConfirmFocus(id))use();};
        action.Use=Guard(action.Use);
        action.ChooseRank=Guard(action.ChooseRank);
        action.RitualCast=Guard(action.RitualCast);
    }
}
