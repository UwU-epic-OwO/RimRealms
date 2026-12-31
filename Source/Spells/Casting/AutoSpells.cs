using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Interrupt active casting before group control and single-target damage.
    static readonly string[] OffensiveOrder=new string[]{
        "silence","fear","slow","entangle","iceStorm","fireball","lightningBolt","shatter","thunderwave",
        "hypnoticPattern","synapticStatic","confusion","colorSpray","sleep","holdMonster","blindness","laughter",
        "hold","enfeeble","flare","sun","drain","inflict","guiding","blight","chill","sacred"
    }.Concat(StrikePages.Where(p=>StrikeSingle(p.id)).OrderByDescending(p=>p.rank).Select(p=>p.id)).Concat(new[]{"mindSliver","mockery","whispers"}).ToArray();
    static readonly System.Collections.Generic.HashSet<string> OffensivePolicies=new(OffensiveOrder,StringComparer.Ordinal);
    static bool AutoOffense(string id)=>OffensivePolicies.Contains(id);

    // A drafted pawn may only have a reaction or martial toggle. Inspect the
    // selected policies once before asking for a target or enumerating rays.
    (bool divine,bool basic,bool ray) AutoAttackChoices(){
        if(Delegated)return (true,true,delegateLevel>=2);
        bool divine=false,basic=false,ray=false;
        if(policies!=null)foreach(var entry in policies){
            if(entry.Value==AutoMode.Off)continue;
            var id=entry.Key;
            if(id is "armor" or "haste" or "bolt")basic=true;
            else if(id is "ray" or "ray3" or "ray4" or "ray5" or "ray6" or "ray7" or "ray8" or "ray9")ray=true;
            else if(!divine && (AutoOffense(id) || AutoDefense(id)))divine=true;
            if(divine && basic && ray)break;
        }
        return (divine,basic,ray);
    }
    bool FocusFree=>!ZoneFocused && !StrikeFocused && !BoonFocused && !ControlFocused && formFocus==null && held==null && focusField==null && !HasteConcentrationActive && !MarkActive;
    string OffensePolicy(string id)
    {
        if(AutoArea(id))return AreaPolicy(id);
        if(id=="sacred")return SpellPolicy;
        if(ControlSpell(id)){
            float reach=Math.Min(ManualRange(id),24f);
            return (id=="blindness"?"RR_AutoBlind":"RR_AutoControl").Translate(
                Math.Min(8f,reach),Math.Min(16f,reach),ManualRange(id)).ToString();
        }
        string range=ManualRange(id) switch {
            1.5f=>"Adjacent hostile only.",
            18f=>"Hostile within 8 / 16 / 18 cells.",
            36f=>"Hostile within 8 / 16 / 36 cells.",
            _=>"Hostile within 8 / 16 / 24 cells."
        };
        return range+" "+(id switch {
            "hold"=>"Unstunned humanoid. Keeps existing concentration.",
            "silence"=>"Only against verbal casting while free to concentrate and outside the sphere.",
            "enfeeble"=>"Only against adjacent melee threats.",
            "flare" or "sun"=>"Requires at least two enemies in the area.",
            "drain"=>"Only while wounded.",
            "guiding"=>"Skip already marked targets.",
            _=>"Stand still."
        });
    }

    // Called at both start and release. Reuse manual eligibility for race and effect rules.
    bool AutoOffenseCandidate(string id,Pawn p)
    {
        if(AutoArea(id) || !OffensiveCandidate(p) || AttackMode(id)==AutoMode.Off ||
            !p.Position.InHorDistOf(Caster.Position,AutoReach(id)))return false;
        if(StrikeSpell(id))return StrikeSingle(id) && StrikeTarget(id,p) && InCastPosition(id,p);
        if(id=="sacred")return true;
        if(ControlSpell(id)){
            if(!p.HostileTo(Caster) || !InCastPosition(id,p) || !ControlTarget(id,p) || RaidReserved(p,id))return false;
            if(ControlConcentration(id) && !FocusFree)return false;
            var target=p.GetComp<OriginComp>();
            return id switch{
                "blindness"=>target.blindEnd<=PowerTick && p.equipment?.Primary?.def.IsRangedWeapon==true,
                "holdMonster" or "laughter"=>CanDisable(p),
                "mockery"=>target.mockeryEnd<=PowerTick,
                "mindSliver" or "whispers"=>true,
                _=>false
            };
        }
        if(!p.HostileTo(Caster) || !InCastPosition(id,p) ||
            !(GraveSpell(id)?GraveCandidate(id,p):PrayerCandidate(id,p)))return false;
        var foe=p.GetComp<OriginComp>();
        return id switch {
            "hold"=>FocusFree && CanDisable(p) && !RaidReserved(p,id),
            "silence"=>FocusFree && !InSilence(Caster.Map,p.Position,Caster.Position) && foe?.CastingSpell==true && !foe.Silenced &&
                foe.SilenceBlocks(foe.spells.cast),
            "enfeeble"=>p.Position.AdjacentTo8WayOrInside(Caster.Position) && !p.stances.stunner.Stunned &&
                p.equipment?.Primary?.def.IsRangedWeapon!=true,
            "flare" or "sun"=>EnoughPrayerEnemies(p,PrayerRadius(id),2),
            "drain"=>WorstWound(Caster)!=null,
            "guiding"=>(foe==null || foe.guideEnd<=PowerTick) && !RaidReserved(p,id),
            "chill"=>foe!=null && foe.chillEnd<=PowerTick,
            "inflict" or "blight"=>true,
            _=>false
        };
    }

    bool AutoOffensiveSpell(Pawn enemy)
    {
        if(enemy==null)return false;
        if(Delegated)return RankedOffense(OffensiveOrder,enemy,raid:false);
        foreach(string id in OffensiveOrder){
            if(Mode(id)!=AutoMode.Off && TryAutoAttack(id,enemy))return true;
        }
        return false;
    }

    bool TryAutoAttack(string id,Pawn enemy){
        int rank=Pages[DivineIndex(id)].rank;
        if(!Auto(id,1,rank>0 && LastCastUse(id,rank)))return false;
        return AutoArea(id)?TryPlayerArea(id,rank,enemy):BeginSpell(id,rank,enemy,true);
    }
}
