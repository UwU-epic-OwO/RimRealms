using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    // Keep choices on the caster so a save made during the warmup resumes the same wish.
    int wishChoice,rebukeEnd;
    Pawn rebukeTarget;
    void ExposeHighMagic(){
        ExposeWish();
        Scribe_Values.Look(ref wishChoice,"rrWishChoice");
        Scribe_Values.Look(ref rebukeEnd,"rrRebukeEnd");
        Scribe_References.Look(ref rebukeTarget,"rrRebukeTarget");
    }
    void AimWish(){
        var project=Find.ResearchManager.GetProject(null);
        bool available=project!=null && !project.IsFinished && project.CanStartNow;
        Find.WindowStack.Add(ChoiceMenu.Create(new List<FloatMenuOption>{
            new(DisplayText.Get("An object · choose an item, material and quantity"),()=>Find.WindowStack.Add(new WishCatalogue(this,false))),
            new(DisplayText.Get("An artifact · a hostile owner brings a legendary weapon"),()=>Find.WindowStack.Add(new WishCatalogue(this,true))),
            new(DisplayText.Get("Youth · reverse up to twenty years of biological age"),ChooseYouth),
            new(DisplayText.Get(available?"Knowledge · complete "+project.LabelCap:"Knowledge · requires active research"),available?()=>RequestWish(5,project:project):null),
            new(DisplayText.Get("Restoration · heal fresh injuries and blood loss across the colony"),()=>RequestWish(0)),
            new(DisplayText.Get("Renewal · recover spent shared slots of ranks 1–8"),()=>RequestWish(1)),
            new(DisplayText.Get("Protection · grant allies 100 temporary HP for one day"),()=>RequestWish(2))
        },"Wish"));
    }
    void GrantWish(){
        if(wishChoice>=3){MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Wish granted"));return;}
        if(wishChoice==1){
            for(int i=1;i<9;i++)Ledger.returns[i]?.Clear();
            Invalidate();
        }else foreach(var p in Caster.Map.mapPawns.FreeColonistsSpawned.ToArray()){
            var other=p.GetComp<OriginComp>();
            if(other==null || !p.RaceProps.IsFlesh || p.Dead)continue;
            if(wishChoice==0){
                bool healed=HealWounds(p,1000);
                var loss=p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
                if(loss!=null)p.health.RemoveHediff(loss);
                if(healed || loss!=null)SpellBursts.RestoreAt(p,"wish",audible:false);
            }else {
                other.GrantTemp(100,"Wish",PowerTick+SlotDay);
                CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map,false);
            }
        }
        if(wishChoice==0 && ShowMotion)CombatFeedback.Play(BattleCue.Heal,Caster.DrawPos,Caster.Map,particles:false);
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Wish granted"));
    }
    void RecordRebuke(DamageInfo hit,float amount){
        if(amount<=0 || !AvailablePage(DivineIndex("rebuke")) || hit.Instigator is not Pawn p ||
            p==Caster || !p.Spawned || !Caster.Spawned || p.Map!=Caster.Map || !p.HostileTo(Caster))return;
        rebukeTarget=p;
        rebukeEnd=PowerTick+180;
        if(HostileAdventurer)RaidRebuke(p,amount);
        else if(CanAutomate && !CastingSpell && Auto("rebuke",amount>=20?1:amount>=10?2:3,LastCastUse("rebuke",1)))
            BeginSpell("rebuke",1,p,true);
    }
    bool RebukeReady=>rebukeTarget?.Spawned==true && rebukeTarget.Map==Caster.Map && rebukeEnd>PowerTick &&
        reactionUntil<=PowerTick && !rebukeTarget.Downed && rebukeTarget.HostileTo(Caster) && InSight(Caster,rebukeTarget,18);
    static int RebukePower(int rank)=>22+(rank-1)*8;
    void HighMagic(string id,Pawn p,int rank){
        switch(id){
            case "wish":GrantWish();break;
            case "stopTime":
                Caster.Map.GetComponent<StillTime>().Start(Caster);
                break;
            case "rebuke":
                rebukeTarget=null;
                int harm=RebukePower(rank);
                int dealt=SaveDamage(p,Ability.DEX,harm,SpellSaved(id,p));
                if(dealt>0)PrayerHit(p,id,DamageDefOf.Burn,dealt);
                break;
        }
    }
}
