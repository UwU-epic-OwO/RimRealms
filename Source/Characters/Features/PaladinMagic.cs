using System;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    const string DevotionOath="Oath of Devotion",GloryOath="Oath of Glory",
        AncientsOath="Oath of the Ancients",VengeanceOath="Oath of Vengeance";
    int oathEnd,oathPulse;
    string Oath=>build?.Subclass(C.Paladin);

    // The map cache only identifies candidates. Check allegiance, readiness and range live.
    bool ProjectsTo(Pawn recipient,int rank,string oath=null){
        var p=Caster;
        if(build==null || build.Rank(C.Paladin)<rank || oath!=null && Oath!=oath ||
           !p.Spawned || !recipient.Spawned || p.Map!=recipient.Map || p.Faction==null ||
           p.Faction!=recipient.Faction)return false;
        return p.Position.InHorDistOf(recipient.Position,build.Rank(C.Paladin)>=18?12f:6f) && Ready;
    }

    bool HasAura(int rank,string oath=null){
        if(!Caster.Spawned || Caster.Faction==null || Caster.IsPrisoner || !RimDndMod.Included(Caster))return false;
        if(ProjectsTo(Caster,rank,oath))return true;
        var cache=Caster.Map.GetComponent<PaladinAuras>();
        if(cache!=null)foreach(var source in cache.Sources())
            if(source!=this && source.ProjectsTo(Caster,rank,oath))return true;
        return false;
    }
    bool AncientsWard=>HasAura(7,AncientsOath);
    int PaladinSaveBonus{
        get{
            int best=0;
            if(Caster.Spawned && Caster.Faction!=null && !Caster.IsPrisoner && RimDndMod.Included(Caster)){
                if(ProjectsTo(Caster,6))best=Math.Max(1,SaveMod(Ability.CHA));
                var cache=Caster.Map.GetComponent<PaladinAuras>();
                if(cache!=null)foreach(var source in cache.Sources())
                    if(source!=this && source.ProjectsTo(Caster,6))
                        best=Math.Max(best,Math.Max(1,source.SaveMod(Ability.CHA)));
            }
            return best+(oathEnd>PowerTick && Oath==GloryOath?5:0);
        }
    }

    internal double PaladinFactor(string stat,StatNotes notes=null){
        double factor=stat switch{
            "MoveSpeed" when HasAura(7,GloryOath)=>1.12,
            "PainShockThreshold" when HasAura(10)=>1.15,
            "StaggerDurationFactor" when HasAura(7,DevotionOath)=>.8,
            "MentalBreakThreshold" when HasAura(7,DevotionOath)=>.8,
            _=>1
        };
        if(stat is "MeleeHitChance" or "ShootingAccuracyPawn")factor*=DoubleAura();
        notes?.Multiply(stat switch{
            "MoveSpeed"=>"Aura of Alacrity","PainShockThreshold"=>"Aura of Courage",
            "MeleeHitChance" or "ShootingAccuracyPawn"=>"Invoke Duplicity",_=>"Aura of Devotion"
        },factor);
        if(oathEnd==0 || oathEnd<=PowerTick || build?.Rank(C.Paladin)!=20)return factor;
        double power=(Oath,stat) switch{
            (GloryOath,"MeleeDamageFactor")=>1.6,
            (GloryOath,"MeleeCooldownFactor" or "RangedCooldownFactor")=>.6,
            (AncientsOath,"MeleeCooldownFactor")=>.6,
            (GenieOath,"MoveSpeed")=>1.5,
            (VengeanceOath,"MoveSpeed")=>1.8,
            (VengeanceOath,"MeleeDamageFactor")=>1.5,
            (VengeanceOath,"IncomingDamageFactor")=>.65,
            _=>1
        };
        notes?.Multiply(Oath,power);
        return factor*power;
    }

    static (string title,string text,int icon) OathPower(string sub)=>sub switch{
        DevotionOath=>("Holy Nimbus","Deal 8 radiant damage each second to visible enemies within 6 cells.",123),
        GloryOath=>("Living Legend","Gain +5 to saves, deal 60% more melee damage and recover 40% faster between attacks.",FeatureArt.Champion),
        AncientsOath=>("Elder Champion","Heal 4 injury points every second and reduce melee recovery time by 40%.",110),
        GenieOath=>("Marid Ascendant","Move 50% faster and heal 3 injury points each second.",110),
        _=>("Avenging Angel","Move 80% faster, hit 50% harder in melee and take 35% less damage.",111)
    };

    string OathProblem(){
        if(!Ready || build.Rank(C.Paladin)<20 || CastingSpell)return "Paladin unavailable";
        if(Oath==DevotionOath && Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence";
        if(oathEnd>PowerTick)return "Already active";
        return Charges("oathPower",1)==0?"Recharging":null;
    }

    CombatAction OathAction(){
        var power=OathPower(Oath);
        return new CombatAction{
            Id="oathPower",Name=power.title,Kind=TrayKind.Martial,Icon=power.icon,CanReserve=true,Policy=CombatPolicy,
            Description=power.text+" Lasts 60 seconds. "+ChargeForecast("oathPower"),
            Disabled=OathProblem(),Count=oathEnd>PowerTick?Remaining(oathEnd):Charges("oathPower",1)+"/1",
            Use=()=>{
                if(OathProblem()!=null || !SpendCharge("oathPower",1))return;
                oathEnd=PowerTick+3600;
                oathPulse=PowerTick+60;
                Invalidate();
                SpellBursts.AccentAt(Oath switch{
                    DevotionOath=>Signature.Nimbus,AncientsOath=>Signature.Elder,
                    GloryOath=>Signature.Legend,GenieOath=>Signature.Marid,_=>Signature.Vengeance
                },Caster);
            }
        };
    }

    void TickOath(){
        if(oathEnd==0)return;
        if(!Ready || build.Rank(C.Paladin)<20){
            oathEnd=0;
            Invalidate();
            return;
        }
        if(PowerTick>=oathPulse && oathPulse<=oathEnd){
            oathPulse=PowerTick+60;
            if(Oath==AncientsOath)HealWounds(Caster,4);
            else if(Oath==GenieOath)HealWounds(Caster,3);
            else if(Oath==DevotionOath && !Caster.WorkTagIsDisabled(WorkTags.Violent))
                foreach(var enemy in PrayerEnemies(Caster,6))
                    PrayerHit(enemy,"smite",RadiantDamage,8);
        }
        if(PowerTick>=oathEnd){oathEnd=0;Invalidate();}
    }
}
