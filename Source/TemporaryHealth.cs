using System;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // A grant replaces the entire previous grant. There is no hidden reserve.
    sealed class TempLife : IExposable {
        public string source;
        public float points,maximum;
        public int end;
        public bool rage;
        public void ExposeData(){
            Scribe_Values.Look(ref source,"source");
            Scribe_Values.Look(ref points,"points");
            Scribe_Values.Look(ref maximum,"maximum");
            Scribe_Values.Look(ref end,"end");
            Scribe_Values.Look(ref rage,"rage");
        }
    }
    TempLife temporary;
    int tempFlash;
    float TempHP=>temporary!=null && temporary.end>PowerTick && (!temporary.rage || Raging)?temporary.points:0;
    string TempSummary=>TempHP>0?"RR_TempStatus".Translate(temporary.points.ToString("0.#"),temporary.maximum.ToString("0.#"),
        DisplayText.Get(temporary.source),temporary.rage?DisplayText.Get("Rage"):"RR_TempSeconds".Translate((temporary.end-PowerTick+59)/60).ToString()).ToString():null;
    int SpeechPoints=>Math.Max(1,Build.Level+Math.Max(SaveMod(Ability.CHA),SaveMod(Ability.WIS)));

    bool GrantTemp(float points,string source,int end,bool rage=false,bool visible=true){
        if(points<=TempHP || end<=PowerTick || rage && !Raging)return false;
        temporary=new TempLife{source=source,points=points,maximum=points,end=end,rage=rage};
        if(visible && Caster.Spawned)tempFlash=PowerTick+18;
        return true;
    }

    void SpendTemp(ref DamageInfo hit,ref bool absorbed){
        if(absorbed || TempHP<=0 || hit.Amount<=0 || !hit.Def.harmsHealth || hit.Def.execution || hit.Def.consideredHelpful)return;
        float paid=Math.Min(temporary.points,hit.Amount);
        temporary.points-=paid;
        hit.SetAmount(hit.Amount-paid);
        absorbed=hit.Amount<=0;
        bool broken=temporary.points<=0;
        if(broken)temporary=null;
        if(!VisibleStatus)return;
        tempFlash=PowerTick+15;
        bool audible=broken || PowerTick-lastWardSound>=10;
        Cue(broken?BattleCue.Break:BattleCue.Block,audible);
        if(audible)lastWardSound=PowerTick;
        if(broken)MoteMaker.ThrowText(Caster.DrawPos+UnityEngine.Vector3.forward*.95f,Caster.Map,DisplayText.Get("Temporary HP depleted"));
    }

    void ExposeProtection(){
        Scribe_Deep.Look(ref temporary,"rrTemporaryHP");
        Scribe_Values.Look(ref bastion,"rrBastion");
        Scribe_Values.Look(ref dragonWard,"rrDragonWard");
        if(Scribe.mode==LoadSaveMode.LoadingVars){
            // Defer expiry checks until the game clock and class timers have loaded.
            float life=0,patron=0,tree=0;
            int lifeEnd=0,patronEnd=0,speech=0;
            Scribe_Values.Look(ref life,"rdFalseLifePool");
            Scribe_Values.Look(ref lifeEnd,"rdFalseLifeEnd");
            Scribe_Values.Look(ref patron,"rrPatronWard");
            Scribe_Values.Look(ref patronEnd,"rrPatronWardEnd");
            Scribe_Values.Look(ref speech,"rrSpeechEnd");
            Scribe_Values.Look(ref tree,"rrTreePool");
            if(life>0 || patron>0 || speech>0 || tree>0)
                legacyTemp=()=> {
                    GrantTemp(life,"False Life",lifeEnd,visible:false);
                    GrantTemp(patron,"Patron",patronEnd,visible:false);
                    if(speech>PowerTick && Active)GrantTemp(SpeechPoints,"Inspiring Leader",speech,visible:false);
                    if(tree>0 && treeOn && Tree(3))GrantTemp(tree,"Vitality of the Tree",rageLimit,true,false);
                };
            // Old saves used the wizard field for all three independent wards.
            if(arcaneWard>0 && !PathIs(C.Wizard,3,"Abjuration")){
                if(PathIs(C.Sorcerer,6,"Clockwork")){bastion=arcaneWard;arcaneWard=0;}
                else if(PathIs(C.Sorcerer,18,"Draconic")){dragonWard=arcaneWard;arcaneWard=0;}
            }
        }
        if(Scribe.mode==LoadSaveMode.PostLoadInit){
            legacyTemp?.Invoke();
            legacyTemp=null;
        }
    }
    Action legacyTemp;
}
