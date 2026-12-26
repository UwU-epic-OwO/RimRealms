using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int taleReady, sentinelReady;
    void ExposeExpansionDivine(){
        Scribe_Values.Look(ref taleReady,"rrTaleReady");
        Scribe_Values.Look(ref sentinelReady,"rrSentinelReady");
    }
    void TickExpansionDivine(){
        if(taleReady!=0 && taleReady<=PowerTick)taleReady=0;
        if(sentinelReady!=0 && sentinelReady<=PowerTick)sentinelReady=0;
    }

    void GraveSentinel(ref DamageInfo hit){
        if(hit.Amount<16 || sentinelReady>PowerTick || !PathIs(C.Cleric,6,"Grave") || !Ready || !DirectImpact(hit))return;
        sentinelReady=PowerTick+720;
        hit.SetAmount(hit.Amount*.5f);
        Cue(BattleCue.Block);
    }

    const string MoonCollege="College of the Moon", SpiritsCollege="College of Spirits";
    static bool SongPower(string id)=>id is "xdMoon" or "xdHealer" or "xdAvenger";
    bool DivineLearned(string id)=>id switch{
        "xdMoon"=>BardFeature(MoonCollege,3),
        "xdHealer" or "xdAvenger"=>BardFeature(SpiritsCollege,3),
        "xdKnowledge"=>PathIs(C.Cleric,3,"Knowledge"),
        "xdGrave"=>PathIs(C.Cleric,3,"Grave"),
        "xdArcana"=>PathIs(C.Cleric,3,"Arcana"),
        _=>false
    };
    string DivineBlock(string id){
        if(!Ready || !DivineLearned(id) || Raging || Caster.stances?.stunner?.Stunned==true)return "Unavailable.";
        if(CastingSpell)return "Already casting.";
        if(Silenced && !(id=="xdArcana" && Ordained>=6))return "Silenced.";
        if(id is "xdAvenger" or "xdGrave" or "xdArcana" && Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence.";
        int next=SongPower(id)?taleReady:devotionLock;
        if(next>PowerTick)return "Ready in "+Remaining(next);
        return (SongPower(id)?SongLeft:Charges("channel",ChannelMax))>0?null:"No uses remaining.";
    }
    bool DivinePatient(Pawn p)=>Friendly(p) && !p.IsPrisoner && Creatures.Of(p).CanHeal &&
        InSight(Caster,p,12) && WorstWound(p)!=null;
    bool DivineAim(string id,Pawn p)=>id=="xdHealer"?DivinePatient(p):
        MartialEnemy(p,12) && !p.IsPrisoner && p.GetComp<OriginComp>() is OriginComp foe &&
        (id!="xdGrave" || foe.guideEnd<=PowerTick) && (!HostileAdventurer || AdventurerFoe(p));
    IEnumerable<OriginComp> DivineCompany(int radius)=>MartialAllies()
        .Where(p=>Friendly(p) && !p.IsPrisoner && InSight(Caster,p,radius))
        .Select(p=>p.GetComp<OriginComp>()).Where(c=>c?.Active==true && !c.LostTraining);

    void MarchByMoonlight(){
        foreach(var ally in DivineCompany(6).ToArray()){
            ally.GrantTemp(BardDie,"Moonlit March",PowerTick+720);
            ally.inspiringMoveUntil=Math.Max(ally.inspiringMoveUntil,PowerTick+360);
            if(BardFeature(MoonCollege,6) && Creatures.Of(ally.Caster).CanHeal)HealWounds(ally.Caster,6);
            if(BardFeature(MoonCollege,14) && ally.imagesEnd<=PowerTick){
                ally.mirrorStart=PowerTick;
                ally.images=1;
                ally.imagesEnd=PowerTick+720;
            }
            ally.Invalidate();
            SpellBursts.AccentAt(Signature.Song,ally.Caster,Caster,audible:false);
        }
    }
    void ShareKnowledge(){
        foreach(var ally in DivineCompany(Ordained>=17?16:8)){
            ally.guidanceUntil=Math.Max(ally.guidanceUntil,PowerTick+(Ordained>=17?10000:2500));
            if(Ordained>=6)ally.blessEnd=Math.Max(ally.blessEnd,PowerTick+1800);
            ally.Invalidate();
            SpellBursts.AccentAt(Signature.Aid,ally.Caster,Caster,audible:false);
        }
    }
    void ArcaneEdict(Pawn p){
        if(Ordained>=6)foreach(var ally in DivineCompany(6))ally.silenceEnd=0;
        bool saved=ReviewPass(p,"Arcane Abjuration",Ability.WIS);
        if(!saved){
            var foe=p.GetComp<OriginComp>();
            foe.silenceEnd=Math.Max(foe.silenceEnd,PowerTick+360);
            if(foe.CastingSpell && !foe.MentalCast(foe.spells.cast) && NeedsVoice(foe.spells.cast))foe.CancelCast();
            if(WardedFoe(p,true))foe.ApplyControl(Condition.Stunned,180,Caster);
        }
        SpellBursts.AccentAt(saved?Signature.Mind:Signature.SpellThief,p,Caster);
        if(Ordained>=17)PrayerHit(p,"xdArcana",RadiantDamage,saved?12:24,customContact:true);
    }
    bool DivineInvoke(string id,Pawn target=null){
        if(DivineBlock(id)!=null || id is not ("xdMoon" or "xdKnowledge") && !DivineAim(id,target))return false;
        if(SongPower(id)){
            if(!SpendSong())return false;
            taleReady=PowerTick+360;
        }else{
            if(!SpendCharge("channel",ChannelMax))return false;
            devotionLock=PowerTick+360;
        }
        int tale=SongPower(id)?2*BardDie+(BardFeature(SpiritsCollege,6)?6:0):0;
        switch(id){
            case "xdMoon":MarchByMoonlight();Cue(BattleCue.Inspire);break;
            case "xdKnowledge":ShareKnowledge();Cue(BattleCue.Glimpse);break;
            case "xdHealer":
                if(HealWounds(target,tale))SpellBursts.RestoreAt(target,id,Caster);
                if(BardFeature(SpiritsCollege,14))target.GetComp<OriginComp>()?.GrantTemp(12,"Tale of the Healer",PowerTick+1800);
                break;
            case "xdAvenger":
                SpellBursts.AccentAt(Signature.Flash,target,Caster);
                PrayerHit(target,id,RadiantDamage,ReviewPass(target,"Tale of the Avenger",Ability.WIS,true)?tale/2:tale,customContact:true);
                if(BardFeature(SpiritsCollege,14) && !target.Dead)target.GetComp<OriginComp>().guideEnd=PowerTick+600;
                break;
            case "xdGrave":
                target.GetComp<OriginComp>().guideEnd=PowerTick+600;
                SpellBursts.AccentAt(Signature.Mark,target,Caster);
                if(Ordained>=17 && MartialAllies().Where(DivinePatient).OrderBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault() is Pawn patient)
                    if(HealWounds(patient,17))SpellBursts.RestoreAt(patient,id,Caster,false);
                break;
            case "xdArcana":ArcaneEdict(target);break;
        }
        return true;
    }
    void DivineSelect(string id){
        if(DivineBlock(id)!=null)return;
        if(id is "xdMoon" or "xdKnowledge"){DivineInvoke(id);return;}
        Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetBuildings=false,canTargetPawns=true,validator=t=>DivineAim(id,t.Thing as Pawn)
        },t=>DivineInvoke(id,t.Thing as Pawn));
    }
    IEnumerable<CombatAction> ExpansionDivineActions(){
        foreach(var (id,name,icon) in new[]{
            ("xdMoon","Moonlit March",505), ("xdHealer","Tale of the Healer",FeatureArt.Recovery),
            ("xdAvenger","Tale of the Avenger",590), ("xdKnowledge","Knowledge of the Ages",625),
            ("xdGrave","Path to the Grave",135), ("xdArcana","Arcane Abjuration",FeatureArt.Book)
        }){
            if(!DivineLearned(id))continue;
            bool song=SongPower(id);
            C path=song?C.Bard:C.Cleric;
            int max=song?HeroCapacity(C.Bard):ChannelMax;
            string pool=song?"inspire":"channel",sub=Build.Subclass(path);
            var descriptions=ClassCatalog.For(path,sub).Where(f=>f.Subclass==sub && f.Rank<=Build.Rank(path) &&
                (f.Name==name || f.Rank>3 && f.Name!="Sentinel at Death’s Door")).Select(f=>f.Description);
            yield return new CombatAction{
                Id=id,Name=name,Icon=icon,Kind=TrayKind.Martial,Count=$"{Charges(pool,max)}/{max}",
                Description=string.Join("\n",descriptions)+"\n"+ChargeForecast(pool),
                Disabled=DivineBlock(id),Use=()=>DivineSelect(id)
            };
        }
    }

    bool RaidDivinePower(Pawn foe){
        if(BardFeature(MoonCollege,3) && TempHP<BardDie && DivineInvoke("xdMoon"))return true;
        if(BardFeature(SpiritsCollege,3) && taleReady<=PowerTick && SongLeft>0){
            if(DivinePatient(Caster) && DivineInvoke("xdHealer",Caster))return true;
            if(DivineInvoke("xdAvenger",foe))return true;
        }
        if(PathIs(C.Cleric,6,"Knowledge") && blessEnd<=PowerTick)return DivineInvoke("xdKnowledge");
        if(PathIs(C.Cleric,3,"Grave"))return DivineInvoke("xdGrave",foe);
        return PathIs(C.Cleric,3,"Arcana") && foe.GetComp<OriginComp>() is OriginComp enemy && !enemy.Silenced &&
            (enemy.CastingSpell || WardedFoe(foe,true) || Ordained>=17) && DivineInvoke("xdArcana",foe);
    }
}
