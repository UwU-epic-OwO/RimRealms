using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Try control before damage and leave persistent fields and fire placement to the player.
    static readonly string[] OffensiveOrder=new string[]{
        "silence","hold","enfeeble","flare","sun","drain","inflict","guiding","blight","chill","sacred"
    }.Concat(StrikePages.Where(p=>StrikeSingle(p.id)).OrderByDescending(p=>p.rank).Select(p=>p.id)).ToArray();
    static readonly string[] DefensiveOrder={"mirror","falseLife","spirits","blade","weapon"};
    static bool AutoDefense(string id)=>Array.IndexOf(DefensiveOrder,id)>=0;
    static string DefensePolicy(string id)=>id switch{
        "spirits"=>"Visible hostile within 2 / 3 / 4 cells.",
        "blade"=>"Visible hostile within 1 / 2 / 3 cells.",
        "weapon"=>"Visible hostile within 4 / 6 / 8 cells.",
        _=>"Visible hostile within 6 / 12 / 18 cells."
    };
    bool DefensiveThreat(string id,Pawn foe){
        int mode=(int)Mode(id);
        int range=id switch{"spirits"=>mode+1,"blade"=>mode,"weapon"=>mode*2+2,_=>mode*6};
        return mode>0 && foe!=null && foe.HostileTo(Caster) && !foe.Downed && foe.Position.InHorDistOf(Caster.Position,range);
    }
    bool AutoDefenseCandidate(string id,Pawn p)=>p==Caster && DefensiveThreat(id,EngagedTarget()) &&
        (id=="falseLife"?TempHP<=0 && GraveCandidate(id,p):PrayerCandidate(id,p));
    bool TryAutoDefense(Pawn enemy){
        foreach(string id in DefensiveOrder){
            if(!DefensiveThreat(id,enemy) || id=="falseLife" && TempHP>0)continue;
            int rank=Pages[DivineIndex(id)].rank;
            if(Auto(id,1,LastCastUse(id,rank)) && BeginSpell(id,rank,Caster,true))return true;
        }
        return false;
    }
    static readonly System.Collections.Generic.HashSet<string> OffensivePolicies=new(OffensiveOrder,StringComparer.Ordinal);
    static bool AutoOffense(string id)=>OffensivePolicies.Contains(id);

    // A drafted pawn may only have a reaction or martial toggle. Inspect the
    // selected policies once before asking for a target or enumerating rays.
    (bool divine,bool basic,bool ray) AutoAttackChoices(){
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
        if(id=="sacred")return SpellPolicy;
        string range=ManualRange(id) switch {
            1.5f=>"Adjacent hostile only.",
            18f=>"Hostile within 8 / 16 / 18 cells.",
            36f=>"Hostile within 8 / 16 / 36 cells.",
            _=>"Hostile within 8 / 16 / 24 cells."
        };
        return range+" "+(id switch {
            "hold"=>"Unstunned humanoid. Keeps existing concentration.",
            "silence"=>"Only while the target casts a verbal spell.",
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
        if(!OffensiveCandidate(p) || Mode(id)==AutoMode.Off ||
            !p.Position.InHorDistOf(Caster.Position,AutoReach(id)))return false;
        if(StrikeSpell(id))return StrikeSingle(id) && StrikeTarget(id,p) && InCastPosition(id,p);
        if(id=="sacred")return true;
        if(!p.HostileTo(Caster) || !InCastPosition(id,p) ||
            !(GraveSpell(id)?GraveCandidate(id,p):PrayerCandidate(id,p)))return false;
        var foe=p.GetComp<OriginComp>();
        return id switch {
            "hold"=>FocusFree && foe?.Controlled(Condition.Incapacitated)!=true,
            "silence"=>foe?.CastingSpell==true && !foe.Silenced &&
                !foe.MentalCast(foe.spells.cast) && NeedsVoice(foe.spells.cast),
            "enfeeble"=>p.Position.AdjacentTo8WayOrInside(Caster.Position) && !p.stances.stunner.Stunned &&
                p.equipment?.Primary?.def.IsRangedWeapon!=true,
            "flare" or "sun"=>EnoughPrayerEnemies(p,PrayerRadius(id),2),
            "drain"=>WorstWound(Caster)!=null,
            "guiding"=>foe==null || foe.guideEnd<=PowerTick,
            "chill"=>foe!=null && foe.chillEnd<=PowerTick,
            "inflict" or "blight"=>true,
            _=>false
        };
    }

    bool AutoOffensiveSpell(Pawn enemy)
    {
        if(enemy==null)return false;
        if(TryAutoDefense(enemy))return true;
        foreach(string id in OffensiveOrder){
            if(Mode(id)==AutoMode.Off)continue;
            int rank=Pages[DivineIndex(id)].rank;
            if(Auto(id,1,rank>0 && LastCastUse(id,rank)) && BeginSpell(id,rank,enemy,true))return true;
        }
        return false;
    }
}
