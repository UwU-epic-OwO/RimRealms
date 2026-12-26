using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C = RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Store absolute deadlines by class. No running state is allocated on ordinary pawns.
    static readonly C[] HeroClasses = {
        C.Fighter, C.Barbarian, C.Monk, C.Rogue, C.Ranger, C.Paladin,
        C.Bard, C.Cleric, C.Druid, C.Sorcerer, C.Warlock
    };
    Dictionary<C,int> heroReady, heroUntil;

    int inspiredUntil, inspiration;

    internal static int HeroUnlock(C c) => c == C.Ranger ? 10 : c is C.Sorcerer or C.Warlock ? 3 : c is C.Monk or C.Rogue or C.Cleric or C.Druid ? 2 : 1;
    internal static bool HeroAvailable(C c,string subclass) => c switch
    {
        C.Sorcerer => subclass == "Draconic",
        C.Warlock => subclass == "Celestial",
        _ => HeroName(c).Length > 0
    };
    internal static string HeroName(C c) => c switch
    {
        C.Fighter => "Second Wind", C.Barbarian => "Rage", C.Monk => "Flurry of Blows",
        C.Rogue => "Cunning Action", C.Ranger => "Tireless", C.Paladin => "Lay on Hands",
        C.Bard => "Bardic Inspiration", C.Cleric => "Channel Divinity", C.Druid => "Wild Shape",
        C.Sorcerer => "Draconic Resilience", C.Warlock => "Healing Light", _ => ""
    };
    static int HeroHours(C c) => c switch
    {
        C.Warlock or C.Ranger => 24,
        _ => 6
    };
    static int Duration(C c,int rank) => c switch
    {
        C.Barbarian => rank>=15?60:30, C.Monk => 5 + rank/3, C.Rogue => 5 + rank/2,
        C.Bard => 30 + 2*rank,
        C.Sorcerer => 12 + rank, _ => 0
    };
    internal static string HeroDescription(C c,int rank)
    {
        int r = Math.Max(rank, HeroUnlock(c));
        string detail = c switch
        {
            C.Fighter => $"You draw on a reserve of stamina to heal up to {5+r} points of injury damage.",
            C.Barbarian => "While raging, you deal 30% more melee damage, roll twice on Strength saves and keep the higher roll, and halve bludgeoning, piercing and slashing damage.",
            C.Monk when r>=10 => "Reduce melee cooldown by 55% and increase melee hit chance by 15%.",
            C.Monk => "Reduce melee cooldown by 45% and increase melee hit chance by 15%.",
            C.Rogue => "Dash to move 50% faster and take 25% less ranged damage. Evasive Retreat instead grants 25% movement speed and 30% protection from all attacks.",
            C.Ranger => $"You catch your breath and recover {20+r}% Rest.",
            C.Paladin => $"Spend 1 or 5 points to mend that many fresh injury points on yourself or an adjacent ally, or spend 5 points to clear poison. Your pool holds {5*r} points.",
            C.Bard => $"Inspire another humanlike colonist in sight within 12 cells. Improve work speed and melee and shooting accuracy by {10+r}%.",
            C.Cleric => $"You and each ally you can see within 5 cells heal up to {3+r/2} points of injury damage.",
            C.Druid => "Choose a beast. Gain its body, natural attacks and vitality for up to one colony hour. Keep your mental scores. Beast Spells allows casting from Druid 18. Auto uses your last choice.",
            C.Sorcerer => "Draconic scales grant 70% of an armorskin gland’s protection, plus 10 percentage points per positive Charisma modifier (up to 140%). Stronger armor takes precedence.",
            C.Warlock => $"Mend fresh injuries on yourself or a visible ally within 12 cells. Each charge heals 6 damage. Spend only as many as needed, up to your Charisma modifier (minimum 1, maximum 5). Your pool holds {r+1} charges.",
            _ => ""
        };
        if (detail.Length == 0 || c==C.Druid) return detail;
        int seconds = Duration(c,r);
        return detail + "\n" + (seconds > 0 ? $"Duration   ·   {seconds} seconds   ·   " : "") + HeroRest(c).Trim();
    }

    internal static string HeroVariant(C c,string subclass) => (c,subclass) switch
    {
        (C.Fighter,"Champion") => "Second Wind heals 5 more damage.",
        (C.Barbarian,"Berserker") => "Rage also cuts melee cooldown by 15%.",
        (C.Monk,"Warrior of Mercy") => "Flurry also heals up to 3 damage on yourself.",
        (C.Rogue,"Thief") => "Cunning Action also speeds work by 30%.",
        (C.Ranger,"Hunter") => "Tireless restores an additional 10% rest.",
        (C.Paladin,"Oath of Devotion") => "Spend 5 points at once to heal 1 additional damage.",
        (C.Bard,"Dance") => "From level 6, the recipient moves 40% faster for 6 seconds.",
        (C.Bard,"Valor") => "Inspiration lasts 15 seconds longer. Combat Inspiration adds a damage die to every weapon hit throughout.",
        (C.Cleric,"Life") => "Channel Divinity heals 3 more damage per pawn.",
        (C.Druid,"Moon") => "Learn larger forms 3 levels earlier. Gain 3 vitality per Druid level instead of 1.",
        _ => ""
    };

    public void ExposeHeroes()
    {
        ExposeReactions();
        ExposeTechniques();
        ExposeHunt();
        ExposeNature();
        Scribe_Collections.Look(ref heroReady,"rimDndHeroReady",LookMode.Value,LookMode.Value);
        Scribe_Collections.Look(ref heroUntil,"rimDndHeroUntil",LookMode.Value,LookMode.Value);

        Scribe_Values.Look(ref inspiredUntil,"rimDndInspiredUntil");
        Scribe_Values.Look(ref inspiration,"rimDndInspiration");
    }
    bool Running(C c) => heroUntil != null && heroUntil.TryGetValue(c,out int end) && end > PowerTick;

    public void TickHeroes()
    {
        bool changed = false;
        if (heroUntil?.Count > 0)
            foreach (var c in HeroClasses)
                if (heroUntil.TryGetValue(c,out int end) && end <= PowerTick)
                {
                    heroUntil.Remove(c);
                    changed = true;
                }
        if(inspiringMoveUntil>0 && inspiringMoveUntil<=PowerTick){inspiringMoveUntil=0;changed=true;}
        if (inspiredUntil > 0 && inspiredUntil <= PowerTick)
        {
            valorDie = inspiration = inspiredUntil = 0;
            changed = true;
        }
        if (changed) Invalidate();
    }

    public double HeroFactor(string stat)=>HeroFactor(stat,null);
    internal double HeroFactor(string stat,StatNotes notes)
    {
        double Term(string label,double value){notes?.Multiply(label,value);return value;}
        double f = TechniqueFactor(stat,notes)*FeatFactor(stat,notes)*
            Term(stat=="MeleeHitChance"?"Feral Instinct":"Rage",InstinctFactor(stat))*
            Term(stat=="MoveSpeed"?"Instinctive Pounce":"Brutal Strike",BarbarianFactor(stat))*
            ReviewFactor(stat,notes)*DivineReviewFactor(stat,notes);
        if(stat=="MoveSpeed" && inspiringMoveUntil>PowerTick)f*=Term("Mantle of Inspiration",1.4);
        if (inspiredUntil > PowerTick && stat is "WorkSpeedGlobal" or "MeleeHitChance" or "ShootingAccuracyPawn")
            f *= Term("Bardic Inspiration",1+inspiration/100d);
        if (heroUntil == null || heroUntil.Count == 0) return f;
        switch (stat)
        {
            case "WorkSpeedGlobal":
                if (Running(C.Rogue) && Build.Subclass(C.Rogue) == "Thief") f *= Term("Fast Hands",1.30);
                break;
            case "MeleeDamageFactor":
                if (Running(C.Barbarian)) f *= Term("Rage",1.30);
                break;
            case "MoveSpeed":
                if (Running(C.Rogue)) f *= Term("Cunning Action",retreat?1.25:1.50);
                break;
            case "MeleeHitChance":
                if (Running(C.Monk)) f *= Term("Flurry of Blows",1.15);
                break;
            case "MeleeCooldownFactor":
                if (Running(C.Barbarian) && Build.Subclass(C.Barbarian) == "Berserker") f *= Term("Frenzy",.85);
                if (Running(C.Monk)) f *= Term("Flurry of Blows",HeightenedFocus?.45:.55);
                break;
        }
        return f;
    }

    bool ApplyOpeningStrike(ref DamageInfo dinfo)
    {
        if(!Caster.Spawned || dinfo.Amount<=0 || !dinfo.Def.ExternalViolenceFor(Caster) ||
            TypedResistance.TaggedImpact(Caster,dinfo))return false;
        if(dinfo.Instigator is not Pawn attacker || attacker==Caster || !attacker.Spawned || attacker.Map!=Caster.Map ||
            dinfo.Def.isExplosive || dinfo.Def.armorCategory?.defName is not ("Sharp" or "Blunt") ||
            !attacker.HostileTo(Caster) || attacker.GetComp<OriginComp>() is not OriginComp source)return false;
        int? projectile=CombatConversions.ProjectileId(Caster,attacker,dinfo,out bool secondary);
        if(secondary)return false;
        bool melee=!projectile.HasValue && !dinfo.Def.isRanged && dinfo.Weapon?.IsRangedWeapon!=true &&
            attacker.Position.AdjacentTo8WayOrInside(Caster.Position);
        if(!projectile.HasValue && !melee && dinfo.Weapon?.IsRangedWeapon!=true)return false;
        bool native=melee && ExtendedCritical.Owns(attacker);
        bool critical=GuildArmor.Find(Caster,"Adamantine",dinfo.HitPart)==null &&
            (native?ExtendedCritical.IsCritical(attacker):!Caster.Downed && !Elusive && source.RollWeaponCritical(projectile));
        if(critical)GuildWeaponHit.RecordCritical(attacker,Caster);
        // The projectile hooks already decided ranged avoidance. Never reroll at impact.
        if(!projectile.HasValue && !critical && MagicAvoidance>0 && Rand.Chance(MagicAvoidance*.01f)){
            dinfo.SetAmount(0);
            Cue(BattleCue.Dash);
            return false;
        }
        source.ControlAttack(ref dinfo);
        source.ControlRider(Caster,ref dinfo);
        if(!native)source.BasicCritical(Caster,ref dinfo,critical);
        if(!source.Active || source.LostTraining)return false;
        bool forceHit=source.MartialForceHit(melee);
        source.StudiedHit(Caster,ref dinfo);
        source.MarkHit(Caster,ref dinfo);
        source.OpeningStrike(Caster,ref dinfo,melee,critical && !native);
        source.StyleStrike(Caster,ref dinfo,melee);
        source.FeatStrike(Caster,ref dinfo,melee);
        source.ValorStrike(ref dinfo);
        source.StrikeEffects(Caster,ref dinfo,melee);
        return forceHit;
    }

    public void HeroDamage(ref DamageInfo dinfo, ref bool absorbed)=>HeroDamage(ref dinfo,ref absorbed,TypedResistance.Family(dinfo.Def));

    void HeroDamage(ref DamageInfo dinfo, ref bool absorbed,DamageFamily family)
    {
        if (absorbed || !Caster.Spawned || (!RimDndMod.Included(Caster) && CompanionOwner==null) ||
            dinfo.Amount <= 0 || !dinfo.Def.ExternalViolenceFor(Caster)) return;
        ReactToHit(ref dinfo,ref absorbed);
        if(absorbed)return;
        ProtectWithWords(ref dinfo,ref absorbed);
        if(absorbed || !Active)return;
        DodgeHit(ref dinfo);
        float f = TechniqueProtection(family);
        if(!dinfo.Def.isExplosive && dinfo.Def.armorCategory?.defName is "Sharp" or "Blunt" &&
            !TypedResistance.IsSpellImpact(Caster,dinfo))f*=UnarmoredFactor();
        if (Running(C.Rogue)) f *= retreat?.70f:dinfo.Def.isRanged?.75f:1f;
        if (f != 1) dinfo.SetAmount(dinfo.Amount * f);
    }

    internal float SkinStrength {
        get {
            float bark=BarkskinActive?1f:0f;
            return Running(C.Sorcerer) && Active && !LostTraining?
                Math.Max(bark,(7+Math.Clamp(SaveMod(Ability.CHA),0,7))*.1f):bark;
        }
    }

    internal float UnarmoredFactor()=>UnarmoredPath==C.Barbarian?
        1f-Math.Clamp(.10f+.05f*SaveMod(Ability.CON),.10f,.45f):1f;

    // Use the game's own healing eligibility, preserving scars, disease and missing parts.
    static Hediff_Injury WorstWound(Pawn p)=>RecoverableWound(p,false);
    static Hediff_Injury RecoverableWound(Pawn p,bool negative)
    {
        if(!(negative?Creatures.Of(p).JoeUndead || p is SummonedPawn {BoundMaster:not null}:Creatures.Of(p).CanHeal) || p.GetComp<OriginComp>()?.HealingBlocked==true)return null;
        Hediff_Injury worst = null;
        foreach (var h in p.health.hediffSet.hediffs)
            if (h is Hediff_Injury wound && wound.Severity > (worst?.Severity ?? 0) && SafeInjury(wound))
                worst = wound;
        return worst;
    }
    static bool HealWounds(Pawn p,int amount)=>RestoreInjuries(p,amount,false);
    static bool RestoreInjuries(Pawn p,int amount,bool negative)
    {
        if(!negative && p?.GetComp<OriginComp>()?.HopeBoon==true)amount+=amount/2;
        float budget=amount*BodyMultiplierFor(p);
        float left=budget;
        while (left > .001f && RecoverableWound(p,negative) is Hediff_Injury wound)
        {
            float points = Math.Min(left,wound.Severity);
            wound.Heal(points);
            left -= points;
        }
        if (left >= budget) return false;
        if(p.GetComp<OriginComp>() is OriginComp patient && patient.ShowMotion){
            FleckMaker.Static(p.DrawPos,p.Map,FleckDefOf.HealingCross,.85f);
            patient.MartialLabel($"+{budget-left:0.#} healed");
        }
        return true;
    }

    bool HeroTarget(C c,Pawn p,bool antidote=false,bool restoring=false)
    {
        if (p == null || p.Dead || !p.Spawned || !Caster.Spawned || p.Map != Caster.Map) return false;

        if (p.Faction != Caster.Faction || p.HostileTo(Caster)) return false;
        if (p != Caster && (!Caster.Position.InHorDistOf(p.Position,c is C.Bard or C.Warlock ? 12 : c == C.Cleric ? 5 : 1.5f)
            || !GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true))) return false;
        if (c == C.Bard) return p.RaceProps.Humanlike && p != Caster && p.GetComp<OriginComp>() is OriginComp ally &&
            ally.Active && (ally.CanAdvance || HostileAdventurer && ally.HostileAdventurer) && ally.inspiredUntil <= PowerTick;
        if(restoring)return c==C.Paladin && KnightRank>=14 && p.GetComp<OriginComp>()?.TouchCondition(true)==true;
        return antidote ? Remedies("antidote",p).Length>0 : WorstWound(p) != null;
    }

    string HeroProblem(C c)
    {
        if (!Ready || Build.Rank(c) < HeroUnlock(c) || !HeroAvailable(c,Build.Subclass(c))) return "Power unavailable.";
        if(Caster.stances?.stunner?.Stunned==true)return "Stunned.";
        if(c==C.Barbarian && Raging)return null;
        if(CastingSpell)return "Casting a spell.";
        if(c==C.Druid && HasForm)return "Already transformed.";
        if(Running(c))return "Already active.";
        if(HeroPool(c) is string pool && Charges(pool,HeroCapacity(c))==0)return "No uses remaining.";
        if (heroReady != null && heroReady.TryGetValue(c,out int next) && next > PowerTick)
            return (Running(c) ? $"Active for {Remaining(heroUntil[c])}. " : "") + $"Ready in {Remaining(next)}.";
        if(HeroPool(c)==null && heroReady?.ContainsKey(c)==true)return RecoveryBlock??"Ready shortly.";
        if (c is C.Monk or C.Barbarian && Caster.WorkTagIsDisabled(WorkTags.Violent))
            return "Incapable of violence.";
        if (c == C.Ranger && (Caster.needs?.rest == null || Caster.needs.rest.CurLevel >= 1f)) return "No rest needed.";
        if (c == C.Fighter && WorstWound(Caster) == null) return "No recoverable injuries.";
        return null;
    }

    internal bool TryHero(C c,Pawn target = null,int handLimit=5,bool evasive=false,string wild=null)
        =>UseHeroPower(c,target,handLimit,evasive,wild);
    bool UseHeroPower(C c,Pawn target,int handLimit=5,bool evasive=false,string wild=null,bool restoring=false)
    {
        if (HeroName(c) == "" || HeroProblem(c) != null) return false;
        if(c==C.Barbarian && Raging){EndRage();return true;}
        int cost=1;
        int r = Build.Rank(c);
        string sub = Build.Subclass(c);
        int end = PowerTick + 60 * (Duration(c,r) + (sub == "Valor" ? 15 : 0));
        switch (c)
        {
            case C.Druid:
                if(!StartForm("wild",wild??WildDefault,Caster,2500))return false;
                end=form.until;
                break;
            case C.Rogue:
                retreat=evasive;
                break;
            case C.Barbarian:
                if(temporary?.rage==true)temporary=null;
                EndConcentration();rageLimit=PowerTick+3600;
                break;
            case C.Fighter:
                if (!HealWounds(Caster,5+r+(sub == "Champion" ? 5 : 0))) return false;
                BannerRally(false);
                break;
            case C.Monk:
                openHandArmed=sub=="Warrior of the Open Hand" && openHandMode!=0;
                if(r>=6 && sub=="Warrior of the Mystic Arts")GrantTemp(r>=17?20:10,"Weave Guard",PowerTick+720);
                if (sub == "Warrior of Mercy") HealWounds(Caster,3);
                break;
            case C.Paladin:
                cost=handLimit==1?1:5;
                if(handLimit is not (1 or 5 or -5) || Charges("hands",HeroCapacity(c))<cost ||
                    !HeroTarget(c,target,handLimit==-5,restoring))return false;
                if(restoring){
                    if(handLimit!=5 || !target.GetComp<OriginComp>().CleanTouch(true))return false;
                }else if(handLimit==-5)ClearRemedies("antidote",target);
                else if(!HealWounds(target,cost+(cost==5 && sub=="Oath of Devotion"?1:0)))return false;
                break;
            case C.Cleric:
                bool healed = false;
                foreach (var pawn in Caster.Map.mapPawns.AllPawnsSpawned.ToArray())
                    if (HeroTarget(c,pawn) && HealWounds(pawn,3+r/2+(sub == "Life" ? 3 : 0))){
                        healed=true;
                        SpellBursts.AccentAt(Signature.Divinity,pawn,audible:false);
                    }
                if (!healed)
                {
                    MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("No injuries nearby"));
                    return false;
                }
                break;
            case C.Bard:
                if (!HeroTarget(c,target)) return false;
                var ally = target.GetComp<OriginComp>();
                if(BardFeature("Dance",6)){InspireMovement(target);Tandem(ally,end);}
                ally.inspiredUntil = end;
                ally.inspiration = 10+r;
                ally.valorDie=valorDamage && BardFeature("Valor",3)?BardDie:0;
                ally.Invalidate();
                ally.MartialLabel("Inspired");
                break;
            case C.Ranger:
                Caster.needs.rest.CurLevel = Math.Min(1f,Caster.needs.rest.CurLevel + (20+r+(sub == "Hunter" ? 10 : 0))/100f);
                break;
            case C.Warlock:
                if (!HeroTarget(c,target) || handLimit<=0)return false;
                float wounds=0;
                foreach(var h in target.health.hediffSet.hediffs)
                    if(h is Hediff_Injury lightWound && SafeInjury(lightWound))wounds+=lightWound.Severity;
                int limit=Math.Min(Math.Min(5,handLimit),Math.Max(1,SaveMod(Ability.CHA)));
                cost=Math.Min(limit,Math.Min(Charges("light",HeroCapacity(c)),(int)Math.Ceiling(wounds/6)));
                if(cost<=0 || !HealWounds(target,6*cost))return false;
                break;
        }
        if (end > PowerTick) (heroUntil ??= new())[c] = end;
        if(c==C.Barbarian){
            StartPathRage();
            StartInstincts();
            if(r>=7)pounceUntil=PowerTick+180;
        }
        var key=HeroPool(c);
        if(key!=null)SpendCharge(key,HeroCapacity(c),cost);
        (heroReady ??= new())[c] = PowerTick + (key==null?2500*HeroHours(c):360);
        if(c==C.Rogue)ThiefAction(end);
        Invalidate();
        if(c==C.Barbarian)Respond(Motion.Fury);
        else if(c is C.Paladin or C.Warlock or C.Bard)
            SpellBursts.AccentAt(c==C.Bard?Signature.Song:c==C.Paladin?Signature.Hands:Signature.Light,target,Caster);
        else if(c==C.Fighter)SpellBursts.AccentAt(Signature.Wind,Caster);
        else if(c==C.Rogue)SpellBursts.AccentAt(Signature.Escape,Caster);
        else if(c==C.Cleric){
            if(ShowMotion)CombatFeedback.Play(BattleCue.Heal,Caster.DrawPos,Caster.Map,particles:false);
        }else Cue(c switch {
            C.Druid=>BattleCue.Fury,
            C.Monk=>BattleCue.Dash,_=>BattleCue.Haste
        });
        MartialLabel(HeroName(c));
        return true;
    }

    void ActivateHero(C c,int handLimit=5)
    {
        if (HeroProblem(c) != null) return;
        if(c==C.Druid){ChooseForm("wild",id=>TryHero(c,wild:id));return;}
        if (c is C.Paladin or C.Bard or C.Warlock)
            Find.Targeter.BeginTargeting(new TargetingParameters {
                canTargetPawns = true, canTargetBuildings = false, canTargetSelf = c is C.Paladin or C.Warlock,
                validator = t => HeroTarget(c,t.Thing as Pawn,handLimit==-5)
            },t => TryHero(c,t.Thing as Pawn,handLimit));
        else TryHero(c);
    }

}
