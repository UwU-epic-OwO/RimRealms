using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    const string GenieOath="Oath of the Noble Genies";
    int shotMode,arcaneShotNext,mysticNext,wardenNext,efreetNext,distantPalmNext;
    bool mysticOn=true,wardenOn=true,bannerOn=true;

    void ExposeExpansionMartial(){
        Scribe_Values.Look(ref shotMode,"xmShotMode");
        if(shotMode<0 || shotMode>=ArcaneShots.Length)shotMode=0;
        Scribe_Values.Look(ref arcaneShotNext,"xmShotNext");
        Scribe_Values.Look(ref mysticNext,"xmMysticNext");
        Scribe_Values.Look(ref distantPalmNext,"xmPalmNext");
        Scribe_Values.Look(ref wardenNext,"xmWardenNext");
        Scribe_Values.Look(ref efreetNext,"xmEfreetNext");
        Scribe_Values.Look(ref mysticOn,"xmMysticOn",true);
        Scribe_Values.Look(ref wardenOn,"xmWardenOn",true);
        Scribe_Values.Look(ref bannerOn,"xmBannerOn",true);
    }

    void BannerRally(bool surge){
        if(!bannerOn || !PathIs(C.Fighter,surge?10:3,"Banneret") || !Caster.Spawned || Caster.Faction==null)return;
        if(surge && Fighter>=18)GrantTemp(24,"Inspiring Surge",PowerTick+1800);
        var allies=MartialAllies().Where(p=>p!=Caster && !p.IsPrisoner && !p.Dead && p.Faction==Caster.Faction &&
            !p.HostileTo(Caster) && InSight(Caster,p,Fighter>=15?12:8) &&
            (surge?p.GetComp<OriginComp>() is OriginComp ally && ally.TempHP<(Fighter>=18?24:12):WorstWound(p)!=null))
            .OrderByDescending(p=>p.Downed).ThenBy(p=>p.health.summaryHealth.SummaryHealthPercent)
            .Take(Fighter>=15?6:3).ToArray();
        // Surge and Second Wind already own the sound. Show the recipients.
        foreach(var p in allies){
            if(surge){
                if(p.GetComp<OriginComp>().GrantTemp(Fighter>=18?24:12,"Inspiring Surge",PowerTick+1800))
                    SpellBursts.AccentAt(Signature.Intercede,p,Caster,false);
            }else if(HealWounds(p,Fighter))SpellBursts.RestoreAt(p,"rallyingCry",Caster,false);
        }
    }

    // Automatic follow-up attacks respect the same concealment as ordinary target searches.
    bool VisibleSecondary(Pawn p)=>!p.IsPsychologicallyInvisible() &&
        (p.GetComp<OriginComp>()?.HiddenFromSearch!=true || SeesDisguise(p)) &&
        GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true);

    // Snapshot secondary targets before the first impact can drop the primary.
    IEnumerable<Pawn> AdjacentFoes(Pawn target,int radius,int limit)=>PrayerEnemies(target,radius)
        .Where(p=>p!=target && !p.IsPrisoner && (!HostileAdventurer || AdventurerFoe(p)) && VisibleSecondary(p)).Take(limit);

    static readonly (string name,string text)[] ArcaneShots={
        ("Binding Shot","Restrain for 3 seconds unless the target passes a Strength save."),
        ("Bursting Shot","Hit two other visible foes within 3 cells, or four from Fighter level 10."),
        ("Dread Shot","Frighten for 3 seconds unless the target passes a Wisdom save."),
        ("Toppling Shot","Knock prone for 2 seconds unless the target passes a Dexterity save."),
        ("Warding Shot","Gain temporary HP equal to the shot's base force damage for 12 seconds."),
        ("Piercing Shot","Use 100% armor penetration for the extra force damage."),
        ("Off","")
    };

    void ChooseArcaneShot(){
        var choices=ArcaneShots.Select((shot,i)=>new FloatMenuOption((shotMode==i?"✓ ":"")+DisplayText.Get(shot.name)+
            (shot.text==""?"":"\n"+DisplayText.Get(shot.text)),()=>shotMode=i)).ToList();
        Find.WindowStack.Add(ChoiceMenu.Create(choices,"Arcane Shot"));
    }

    void FireArcaneShot(Pawn target){
        arcaneShotNext=PowerTick+(Fighter>=15?360:720);
        int damage=Fighter>=18?16:8;
        int dc=8+Proficiency+SaveMod(Ability.INT);
        string shot=ArcaneShots[shotMode].name;
        var foe=target.GetComp<OriginComp>();
        bool applied=false;
        SubclassSign sign;
        switch(shot){
            case "Binding Shot":
                sign=SubclassSign.Bind;
                if(foe!=null && !foe.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.STR,dc,shot)){
                    int previous=foe.rootEnd;
                    foe.ApplyControl(Condition.Restrained,180,Caster);
                    applied=foe.rootEnd>previous;
                }
                break;
            case "Bursting Shot":
                sign=SubclassSign.Burst;
                foreach(var p in AdjacentFoes(target,3,Fighter>=10?4:2)){
                    SpellBursts.SubclassHit(SubclassSign.Fragment,p,target);
                    PrayerHit(p,"psiStrike",DamageDefOf.Blunt,damage,customContact:true);
                }
                break;
            case "Dread Shot":
                sign=SubclassSign.Dread;
                applied=foe?.AffectMind(Caster,true,180,dc,shot)==true;
                break;
            case "Toppling Shot":
                sign=SubclassSign.Topple;
                if(foe!=null && !foe.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.DEX,dc,shot)){
                    int previous=foe.proneEnd;
                    foe.ApplyControl(Condition.Prone,120,Caster);
                    applied=foe.proneEnd>previous;
                }
                break;
            case "Warding Shot":
                sign=SubclassSign.Ward;
                applied=GrantTemp(damage,shot,PowerTick+720);
                break;
            default:sign=SubclassSign.Pierce;break;
        }
        SpellBursts.SubclassHit(sign,target,Caster,applied);
        PrayerHit(target,"psiStrike",DamageDefOf.Blunt,damage,shot=="Piercing Shot"?1f:.3f,customContact:true);
    }

    void ExpansionWeaponHit(Pawn target,bool melee){
        if(!Ready || target.IsPrisoner || HostileAdventurer && !AdventurerFoe(target))return;
        if(!melee && shotMode<ArcaneShots.Length-1 && arcaneShotNext<=PowerTick && PathIs(C.Fighter,3,"Arcane Archer"))
            FireArcaneShot(target);
        if(melee && mysticOn && mysticNext<=PowerTick && Running(C.Monk) && PathIs(C.Monk,3,"Warrior of the Mystic Arts")){
            mysticNext=PowerTick+240;
            int rank=build.Rank(C.Monk),damage=rank>=17?16:8;
            if(rank>=11)foreach(var p in AdjacentFoes(target,4,1)){
                SpellBursts.SubclassHit(SubclassSign.Echo,p,target);
                PrayerHit(p,"psiStrike",DamageDefOf.Blunt,damage,customContact:true);
            }
            SpellBursts.SubclassHit(SubclassSign.Mystic,target,Caster);
            PrayerHit(target,"psiStrike",DamageDefOf.Blunt,damage,customContact:true);
        }
        if(!target.Spawned || target.Dead || target.Downed)return;
        if(efreetNext<=PowerTick && pledgeEnd>PowerTick && Oath==GenieOath){
            efreetNext=PowerTick+180;
            SpellBursts.SubclassHit(SubclassSign.Efreet,target,Caster);
            PrayerHit(target,"elementalFury",DamageDefOf.Burn,8,customContact:true);
        }
        if(!wardenOn || wardenNext>PowerTick || !target.Spawned || target.Dead || target.Downed)return;
        if(PathIs(C.Ranger,3,"Winter Walker")){
            wardenNext=PowerTick+360;
            if(RangerLevel>=15)GrantTemp(10,"Glacial Shell",PowerTick+360);
            if(RangerLevel>=11)foreach(var p in AdjacentFoes(target,3,2))RimeHit(p,target);
            RimeHit(target,null);
        }else if(PathIs(C.Ranger,3,"Hollow Warden")){
            wardenNext=PowerTick+360;
            bool gained=GrantTemp(RangerLevel>=15?12:5,"Hollow Hunger",PowerTick+720);
            if(RangerLevel>=15)gained|=HealWounds(Caster,4);
            bool rooted=false;
            if(RangerLevel>=11 && !ReviewPass(target,"Clutching Roots",Ability.STR) && target.GetComp<OriginComp>() is OriginComp foe){
                int previous=foe.rootEnd;
                foe.ApplyControl(Condition.Restrained,120,Caster);
                rooted=foe.rootEnd>previous;
            }
            SpellBursts.SubclassHit(SubclassSign.Hunger,target,Caster,gained,rooted);
            PrayerHit(target,"mercyHarm",NecroticDamage,RangerLevel>=11?12:6,customContact:true);
        }
    }

    void RimeHit(Pawn p,Pawn primary){
        bool halted=false;
        if(!ReviewPass(p,"Rime Strike",Ability.CON) && p.GetComp<OriginComp>() is OriginComp foe){
            int previous=foe.haltEnd;
            foe.ApplyControl(Condition.Halted,120,Caster);
            halted=foe.haltEnd>previous;
        }
        SpellBursts.SubclassHit(primary==null?SubclassSign.Rime:SubclassSign.Splinter,p,primary??Caster,halted);
        PrayerHit(p,"furyCold",DefDatabase<DamageDef>.GetNamed("Frostbite"),RangerLevel>=11?10:6,customContact:true);
    }

    string DistantPalmProblem(){
        if(!ValidMartialUser || CastingSpell || !PathIs(C.Monk,3,"Warrior of the Mystic Arts"))return "Unavailable.";
        if(Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence.";
        if(distantPalmNext>PowerTick)return "Ready in "+Remaining(distantPalmNext);
        return Charges("focus",HeroCapacity(C.Monk))<2?"No uses remaining.":null;
    }

    bool PalmTargetValid(Pawn p)=>p!=null && Caster.Spawned && p.Spawned && Caster.Map==p.Map && !p.IsPrisoner &&
        !p.Dead && !p.Downed && p.HostileTo(Caster) && !p.Position.Fogged(p.Map) && InSight(Caster,p,10) &&
        (!HostileAdventurer || AdventurerFoe(p));

    bool DistantPalm(Pawn p){
        if(DistantPalmProblem()!=null || !PalmTargetValid(p) || !SpendCharge("focus",HeroCapacity(C.Monk),2))return false;
        distantPalmNext=PowerTick+480;
        bool prone=false;
        if(!ReviewPass(p,"Distant Palm",Ability.DEX) && p.GetComp<OriginComp>() is OriginComp foe){
            int previous=foe.proneEnd;
            foe.ApplyControl(Condition.Prone,120,Caster);
            prone=foe.proneEnd>previous;
        }
        SpellBursts.SubclassHit(SubclassSign.Palm,p,Caster,prone);
        PrayerHit(p,"psiStrike",DamageDefOf.Blunt,12,customContact:true);
        return true;
    }

    IEnumerable<CombatAction> ExpansionMartialActions(){
        CombatAction Switch(string id,string name,string description,int icon,bool on,System.Action change)=>new(){
            Id=id,Name=name,Description=description,Icon=icon,Kind=TrayKind.Martial,Count=on?"On":"Off",
            Toggle=true,CanAuto=false,Use=change
        };
        if(PathIs(C.Fighter,3,"Arcane Archer"))yield return new CombatAction{
            Id="xmShot",Name="Arcane Shot",Icon=51,Kind=TrayKind.Martial,CanAuto=false,
            Description=shotMode==ArcaneShots.Length-1?DisplayText.Get("Arcane Shot is off. Click to choose a shot."):
                string.Format(DisplayText.Get("A ranged hit deals {0} extra force damage every {1} seconds. Click to choose a shot."),Fighter>=18?16:8,Fighter>=15?6:12)+
                "\n"+DisplayText.Get(ArcaneShots[shotMode].text),
            Count=DisplayText.Get(ArcaneShots[shotMode].name)+(arcaneShotNext>PowerTick?" · "+Remaining(arcaneShotNext):""),Use=ChooseArcaneShot
        };
        if(PathIs(C.Fighter,3,"Banneret"))yield return Switch("xmbanner","Rallying Cry",
            string.Format(DisplayText.Get("Second Wind heals up to {0} wounded allies within {1} cells for your Fighter level each."),Fighter>=15?6:3,Fighter>=15?12:8)+
            (Fighter>=10?"\n"+DisplayText.Get(Fighter>=18?"Action Surge grants you and nearby allies 24 temporary HP for 30 seconds.":"Action Surge grants those nearby allies 12 temporary HP for 30 seconds."):""),28,bannerOn,()=>bannerOn=!bannerOn);
        if(PathIs(C.Monk,3,"Warrior of the Mystic Arts"))yield return Switch("xmmystic","Mystic Flurry",
            string.Format(DisplayText.Get("During Flurry of Blows, a melee hit deals {0} extra force damage every 4 seconds."),Build.Rank(C.Monk)>=17?16:8)+
            (Build.Rank(C.Monk)>=11?"\n"+DisplayText.Get("Mystic Flurry also strikes the nearest other visible enemy within 4 cells of the target."):""),49,mysticOn,()=>mysticOn=!mysticOn);
        if(PathIs(C.Monk,3,"Warrior of the Mystic Arts"))yield return new CombatAction{
            Id="xmPalm",Name="Distant Palm",Kind=TrayKind.Martial,Icon=FeatureArt.Attack,CanAuto=false,
            Description="Spend 2 Focus to strike a visible foe within 10 cells for 12 force damage. Knock it prone for 2 seconds on a failed Dexterity save. Recharges in 8 seconds.",
            Count=$"{Charges("focus",HeroCapacity(C.Monk))}/{HeroCapacity(C.Monk)}",Disabled=DistantPalmProblem(),
            Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                validator=t=>PalmTargetValid(t.Thing as Pawn)},t=>DistantPalm(t.Thing as Pawn))
        };
        if(PathIs(C.Ranger,3,"Winter Walker"))yield return Switch("xmwarden","Rime Strike",
            RangerLevel>=11?DisplayText.Get("Every 6 seconds, deal 10 cold damage to the target and up to two other foes. A Constitution save prevents a 2-second halt.")+
            (RangerLevel>=15?"\n"+DisplayText.Get("Rime Strike grants you 10 temporary HP for 6 seconds."):""):
            "Every 6 seconds, a weapon hit adds 6 cold damage and stops movement for 2 seconds. A Constitution save prevents the stop.",31,wardenOn,()=>wardenOn=!wardenOn);
        if(PathIs(C.Ranger,3,"Hollow Warden"))yield return Switch("xmwarden","Hollow Hunger",
            RangerLevel>=15?"Every 6 seconds, deal 12 necrotic damage, gain 12 temporary HP for 12 seconds and heal 4 injury points. A failed Strength save restrains the target for 2 seconds.":RangerLevel>=11?"Every 6 seconds, deal 12 necrotic damage and gain 5 temporary HP for 12 seconds. A failed Strength save restrains the target for 2 seconds.":
            "Every 6 seconds, a weapon hit adds 6 necrotic damage and grants you 5 temporary HP for 12 seconds.",49,wardenOn,()=>wardenOn=!wardenOn);
    }
}
