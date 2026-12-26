using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    Pawn markedPrey;
    Dictionary<int,int> hunterWindows;
    float HunterGuard(Pawn attacker){
        if(!PathIs(C.Ranger,7,"Hunter"))return 1;
        float factor=RangerLevel>=15 && MarkActive && attacker==markedPrey ? .5f : 1f;
        if(!Build.Selected("Multiattack Defense"))return factor;
        int now=PowerTick,id=attacker.thingIDNumber;
        hunterWindows??=new Dictionary<int,int>();
        if(hunterWindows.TryGetValue(id,out int until) && until>now)factor*=.6f;
        hunterWindows[id]=now+180;
        return factor;
    }
    int markUntil,markReady,markHitReady,stunningUntil,stunningReady;
    int RangerLevel=>build?.Rank(C.Ranger)??0;
    int FavoredMax=>RangerLevel switch {>=17=>6,>=13=>5,>=9=>4,>=5=>3,>0=>2,_=>0};
    int FavoredLeft=>Charges("huntersMark",FavoredMax);
    bool MarkActive=>markUntil>PowerTick;
    bool LivePrey=>markedPrey!=null && !markedPrey.Dead && !markedPrey.Downed && markedPrey.Spawned &&
        markedPrey.Map==Caster.Map && markedPrey.HostileTo(Caster);
    int MarkBonus=>RangerLevel>=20?6:4;
    int MarkInterval=>RangerLevel>=17?30:60;
    void ExposeHunt(){
        Scribe_Collections.Look(ref hunterWindows,"rrHunterWindows",LookMode.Value,LookMode.Value);
        Scribe_References.Look(ref markedPrey,"rrMarkedPrey");
        Scribe_Values.Look(ref markUntil,"rrMarkUntil");
        Scribe_Values.Look(ref markReady,"rrMarkReady");
        Scribe_Values.Look(ref ambushNext,"rrDreadAmbush");
        Scribe_Values.Look(ref markHitReady,"rrMarkHitReady");
        Scribe_Values.Look(ref stunningUntil,"rrStunningUntil");
        Scribe_Values.Look(ref stunningReady,"rrStunningReady");
    }
    void EndMark(){
        markedPrey=null;
        markUntil=markHitReady=0;
    }
    void TickHunt(){
        if(hunterWindows!=null && PowerTick%60==0){
            int now=PowerTick;
            foreach(int key in hunterWindows.Where(pair=>pair.Value<=now).Select(pair=>pair.Key).ToArray())
                hunterWindows.Remove(key);
            if(hunterWindows.Count==0)hunterWindows=null;
        }
        if(markUntil==0)return;
        if(!MarkActive || !Ready || RangerLevel==0)EndMark();
        else if(markedPrey!=null && !LivePrey)markedPrey=null;
    }
    void CheckMarkDamage(float damage){
        if(!MarkActive || damage<=0 || RangerLevel>=13)return;
        if(!Ready || !RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,
            FocusDifficulty(damage),"Concentration · Hunter's Mark")){
            FocusBroken("Hunter’s Mark");
            EndMark();
        }
    }
    string MarkProblem(){
        if(!SpellReady || RangerLevel==0 || CastingSpell || Silenced || Caster.WorkTagIsDisabled(WorkTags.Violent))return "Unavailable.";
        if(MarkActive && LivePrey)return "Transfer when your target falls or leaves the map.";
        if(markReady>PowerTick)return "Ready in "+Remaining(markReady);
        return MarkActive || FavoredLeft>0 || SlotsLeft(1)>0?null:"Requires a free use or rank 1 slot.";
    }
    bool PayMark(){
        if(MarkActive)return true;
        if(!SpendCharge("huntersMark",FavoredMax)){
            if(SlotsLeft(1)==0)return false;
            PaySlot(1);
        }
        EndConcentration();
        markUntil=PowerTick+3600;
        return true;
    }
    bool MarkPrey(Pawn prey,bool automatic=false){
        if(MarkProblem()!=null || !MartialEnemy(prey,30))return false;
        if(automatic){
            if(!Auto("huntersMark",1,!MarkActive && (FavoredLeft>0?FavoredLeft:SlotsLeft(1))==1) ||
                (!MarkActive && !FocusFree) || RecentTarget(Caster)!=prey ||
                PowerTick-Caster.LastAttackTargetTick>100*(int)Mode("huntersMark"))return false;
        }
        if(!PayMark())return false;
        markedPrey=prey;
        markReady=PowerTick+360;
        SpellBursts.AccentAt(Signature.Mark,prey);
        prey.GetComp<OriginComp>()?.MartialLabel("Marked");
        return true;
    }
    void SwitchPrey(){
        if(!CanRetrain || !PathIs(C.Ranger,3,"Hunter"))return;
        for(int i=1;i<=Build.Level;i++){
            if(Build.Pick(i) is not ("Colossus Slayer" or "Horde Breaker"))continue;
            Build.RetrainPick(i,Build.Pick(i)=="Horde Breaker"?"Colossus Slayer":"Horde Breaker");
            Invalidate();
            return;
        }
    }
    int ambushNext;
    void MarkHit(Pawn victim,ref DamageInfo hit){
        if(PathIs(C.Ranger,3,"Gloom Stalker")){
            if(ambushNext<=PowerTick && DimCell)hit.SetAmount(hit.Amount+(RangerLevel>=11?20:10));
            ambushNext=PowerTick+3600;
        }
        if(!MarkActive || markedPrey!=victim || markHitReady>PowerTick || !Ready || !LivePrey)return;
        int extra=MarkBonus;
        if(Build.Selected("Horde Breaker")){
            markHitReady=PowerTick+MarkInterval;
            var second=PrayerEnemies(victim,3).FirstOrDefault(p=>p!=victim && p.HostileTo(Caster) &&
                GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true));
            if(second!=null)PrayerHit(second,"mindLash",DamageDefOf.Blunt,RangerLevel>=11?6:3);
        }
        if(Build.Selected("Colossus Slayer") && victim.health.summaryHealth.SummaryHealthPercent<1f)
            extra+=RangerLevel>=11?6:3;
        hit.SetAmount(hit.Amount+extra);
        markHitReady=PowerTick+MarkInterval;
        victim.GetComp<OriginComp>()?.MartialLabel($"Mark +{extra}");
    }

    string StunProblem(){
        if(!ValidMartialUser || Build.Rank(C.Monk)<5 || Caster.WorkTagIsDisabled(WorkTags.Violent))return "Unavailable.";
        if(stunningReady>PowerTick)return "Ready in "+Remaining(stunningReady);
        if(stunningUntil>PowerTick)return "Armed.";
        return Charges("focus",Build.Rank(C.Monk))==0?"Requires 1 Focus.":null;
    }
    void StunningHit(Pawn victim,float amount){
        int rank=Build.Rank(C.Monk);
        if(rank<5 || stunningReady>PowerTick || victim.stances?.stunner==null || victim.stances.stunner.Stunned ||
            Caster.stances.stunner.Stunned || Caster.WorkTagIsDisabled(WorkTags.Violent) ||
            victim.GetComp<OriginComp>() is not OriginComp target)return;
        bool raider=HostileAdventurer;
        if(raider){
            // Allow a recovery window even against a group of monks.
            if(!AdventurerFoe(victim) || amount<8 || target.raidStunSafeUntil>PowerTick)return;
        }else if(stunningUntil<=PowerTick && !Auto("stunningStrike",amount>=18?1:amount>=10?2:3,Charges("focus",rank)==1))return;
        if(!SpendCharge("focus",rank))return;
        if(raider)target.raidStunSafeUntil=PowerTick+360;
        stunningUntil=0;
        stunningReady=PowerTick+360;
        if(!target.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,8+Proficiency+SaveMod(Ability.WIS),"Stunning Strike"))
            target.ApplyControl(Condition.Stunned,120,Caster);
        SpellBursts.AccentAt(victim.stances.stunner.Stunned?Signature.Stun:Signature.Mind,victim);
    }
    void AimMark(bool transfer){
        if(MarkActive!=transfer || MarkProblem()!=null)return;
        // Losing concentration while choosing a free transfer must never
        // turn it into a paid cast, or replace a newly started spell.
        int until=markUntil;
        string priorFocus=FocusName;
        bool StillValid()=>MarkActive==transfer && markUntil==until && MarkProblem()==null && FocusName==priorFocus;
        Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetPawns=true,canTargetBuildings=false,validator=t=>StillValid() && MartialEnemy(t.Thing as Pawn,30)
        },t=>{if(StillValid())MarkPrey(t.Thing as Pawn);});
    }
    IEnumerable<CombatAction> MarkFollowUps(){
        if(!MarkActive || RangerLevel==0)yield break;
        if(!LivePrey)yield return new CombatAction{
            Id="transferMark",Name="Transfer Mark",Kind=TrayKind.Martial,Icon=FeatureArt.Attack,CanAuto=false,
            Count=Remaining(markUntil),Description="RR_TransferMarkAction".Translate(MarkBonus).ToString(),
            Disabled=MarkProblem(),Use=()=>AimMark(true)
        };
        yield return new CombatAction{
            Id="endMark",Name="End Hunter’s Mark",Kind=TrayKind.Martial,Icon=FeatureArt.Attack,CanAuto=false,
            Count=Remaining(markUntil),Description="Release concentration without refunding the use.",Use=EndMark
        };
    }
    IEnumerable<CombatAction> HuntActions(){
        if(RangerLevel>0){
            bool active=MarkActive,live=active && LivePrey;
            string status=live?markedPrey.LabelShort+" · "+Remaining(markUntil):active?"Transfer · "+Remaining(markUntil):"";
            if(live && Build.Subclass(C.Ranger)=="Hunter" && !markedPrey.Position.Fogged(Caster.Map) &&
                GenSight.LineOfSight(Caster.Position,markedPrey.Position,Caster.Map,true)){
                string defense=markedPrey.GetComp<OriginComp>()?.ResistanceSummary;
                status+=$"\nHunter's Lore · {markedPrey.health.summaryHealth.SummaryHealthPercent:P0} health. "+
                    (string.IsNullOrEmpty(defense)?"No known resistances.":defense);
            }
            yield return new CombatAction{
                Id="huntersMark",Name="Hunter’s Mark",Kind=TrayKind.Martial,Icon=FeatureArt.Attack,
                Description=$"Mark a visible hostile within 30 cells for 60s. Your physical weapon and melee hits deal +{MarkBonus} damage once per {MarkInterval/60f:0.#}s. Replaces concentration. Transfer for free after the target falls. 6s cooldown.\nSpend a Favored Enemy use first, then a rank 1 slot. "+ChargeForecast("huntersMark")+"\n"+status,
                Count=active?Remaining(markUntil):$"{FavoredLeft}/{FavoredMax} · R1 {SlotsLeft(1)}",
                Disabled=active && !live?"RR_TransferMarkHint".Translate().ToString():MarkProblem(),CanReserve=true,
                Policy="Mark or transfer to your last hostile target within 1.7 / 3.3 / 5s of attacking. Preserve concentration.",
                Use=()=>AimMark(false)
            };
        }
        int monk=Build.Rank(C.Monk);
        if(monk>=5)yield return new CombatAction{
            Id="stunningStrike",Name="Stunning Strike",Kind=TrayKind.Martial,Icon=30,CanReserve=true,
            Description="Arm for 6s. Spend 1 Focus on the next physical melee hit against a hostile who is not stunned. Stun for 2s unless the target passes a Constitution save. 6s cooldown on impact.\n"+ChargeForecast("focus"),
            Count=stunningUntil>PowerTick?Remaining(stunningUntil):$"{Charges("focus",monk)}/{monk}",
            Policy="Attempt a stun on melee hits for at least 18 / 10 / any damage.",
            Disabled=StunProblem(),Use=()=>{if(StunProblem()==null)stunningUntil=PowerTick+360;}
        };
    }
}
