using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Convert each native-rank hit after applying slot growth. Rounding makes a
    // single fixed increment inaccurate for spells such as Cloud of Daggers.
    int RankedPower(string id,int rank)=>id=="rebuke"?RebukePower(rank):id=="daggers"?DaggerDamage(rank):Blast(id)?BlastDamage(id,rank):StrikeAmount(id,rank);
    string RankEffect(string id,int rank){
        int raw=RankedPower(id,rank);
        if(id=="sicknessRay")return "RR_CastToxin".Translate(raw);
        int damage=SpellBalance.Damage(id,raw);
        if(id=="chainLightning")return "RR_CastFork".Translate(damage,ChainTargets(rank));
        int hits=StrikeCount(id,rank);
        if(hits>1)return "RR_CastHits".Translate(hits,damage);
        string result=(id=="daggers" || StrikeConcentration(id)?"RR_CastPulse":"RR_SpellDamage").Translate(damage);
        if(id is "chromaticOrb" or "lightningArrow")result+="   ·   "+"RR_CastSplash".Translate(SpellBalance.Damage(id,SplashPower(raw)));
        if(id is "shatter" or "disintegrate")result+="   ·   "+"RR_CastStructure".Translate(raw*(id=="shatter"?2:10));
        return result;
    }
    bool Promoted(string id,int rank)=>(Blast(id) || id is "daggers" or "rebuke" || StrikeUpcast(id)) &&
        PreviewSpellRank(id,rank)>Pages[DivineIndex(id)].rank;
    string RankLabel(string id,int rank){
        int actual=PreviewSpellRank(id,rank);
        return "RR_CastOutput".Translate(actual,RankEffect(id,actual));
    }
    string DamageByRank(string id){
        int first=Pages[DivineIndex(id)].rank;
        var values=new List<string>();
        for(int rank=first;rank<=9;rank++){
            int raw=RankedPower(id,rank);
            values.Add(rank+" → "+SpellBalance.Damage(id,raw));
        }
        return "RR_SpellDamageRanks".Translate().ToString()+"\n"+string.Join("   ·   ",values);
    }

    static bool Concentration(string id)=>ZoneConcentration(id) || StrikeSpell(id) && StrikeConcentration(id) || BoonSpell(id) && BoonConcentration(id) || ControlSpell(id) && ControlConcentration(id) || FormSpell(id) || id is "silence" or "magicJar" or "fog" or "gate" or "hold" or "haste" or "web" or "daggers" or "tentacles" or "cloudkill";
    string Duration(string id)=>Sustain(id)?"Until dismissed or lost":id switch{
        "weather"=>"8 colony hours","fabricate"=>"One bill within a day",
        "createUndead"=>"3 colony days","stopTime"=>"12 seconds",
        "ropeTrick"=>"Up to 30 seconds","astralScout"=>"60 seconds","refugePlane"=>"12 seconds",
        _ when CallSpell(id)=>CallDuration(id),
        _ when CraftSpell(id)=>CraftDuration(id),
        _ when SoulSpell(id)=>SoulDuration(id),
        _ when AnimalSpell(id)=>AnimalDuration(id),
        _ when StructureSpell(id)=>StructureDuration(id),
        _ when ZoneSpell(id)=>ZoneDuration(id),
        _ when StrikeSpell(id)=>StrikeDuration(id)??"Instantaneous",
        _ when UtilitySpell(id)=>UtilityTime(id) switch{2500=>"1 colony hour",20000=>"8 colony hours",1800=>"30 seconds",_=>"Instantaneous"},
        _ when BoonSpell(id)=>BoonDuration(id),
        _ when ControlSpell(id)=>ControlDuration(id),
        "pws"=>"Up to 24 seconds",
        "meteorSwarm"=>$"{MeteorPattern.Sites[MeteorPattern.Sites.Length-1].Delay/60f:0.##} seconds",
        "truePoly"=>"24 colony hours", "shapechange" or "poly" or "alterSelf" or "mistForm"=>"1 colony hour",
        "circle"=>"Until used or dismissed", "gate"=>"60 seconds", "hold"=>$"{HoldTicks/60} seconds",
        "armor" or "deathWard"=>"6 colony hours",
        _ when IsSpirit(id)=> "24 colony hours",
        "earth" or "fey"=>"24 colony hours",
        "shield" or "chill"=>"6 seconds",
        "mirror" when PathIs(PathClass.Wizard,3,"Illusion")=>"40 seconds",
        "haste"=>$"{HasteTicks/60} seconds",
        "mirror"=>"20 seconds",
        "bless" or "regenerate" or "holyAura" or "falseLife"=>"30 seconds",
        "guiding" or "spirits" or "blade" or "weapon" or "tentacles"=>"10 seconds",
        "silence" or "enfeeble" or "cloudkill"=>"12 seconds",
        "guidance" or "antidote"=>"1 colony hour", "repose"=>"10 colony days",
        "animate"=>"1 colony day", "unseen" or "familiar"=>"Until dismissed or lost",
        "grease" or "web"=>"15 seconds", "daggers"=>"8 seconds",
        "fog"=>"Until the smoke disperses", _=>"Instantaneous"
    };
    string SpellRange(string id){
        if(id is "ethereal" or "disguiseSelf" or "thaumaturgy" or "meldStone")return "Self";
        if(id is "tongues" or "trueSeeing")return "Touch";
        if(id is "haste" or "armor")return (id=="haste"?"RR_HasteRange":"RR_MageArmorRange").Translate(ManualRange(id));
        if(id=="scrying")return "RR_ScryMaps".Translate();
        if(id=="prismWall")return "RR_PrismRange".Translate();
        if(id=="conjureMinor")return "Self · 4-cell radius";
        if(WeaponStrike(id))return WithRadius("Self · next weapon hit",StrikeData.Info[id].radius);
        if(UtilitySelf(id))return UtilityData.Book[id].radius>0?$"Self · {UtilityData.Book[id].radius}-cell radius":"Self";
        if(IsSpirit(id) || id is "alterSelf" or "shapechange" or "shield" or "unseen" or "familiar" or "earth" or "fey" or "falseLife" or
            "mirror" or "food" or "spirits" or "blade" or "weapon")return "Self";
        if(id=="teleport")return "Local or world · same layer";
        if(id=="hand")return "12 cells";
        if(id=="meteorSwarm")return "RR_MeteorRange".Translate(ManualRange(id),MeteorPattern.Sites.Length,AreaRule.MeteorSwarm.Radius);
        if(id=="thunderwave" || ControlCone(id) || StrikeCone(id) && id!="dragonBreath")
            return "RR_ConeRange".Translate(id=="thunderwave"?FieldRadius(id):ManualRange(id));
        if(id is "lightningBolt" or "sunbeam")
            return "RR_BeamRange".Translate(id=="lightningBolt"?GroundRange(id):ManualRange(id));
        float reach=GroundSpell(id)?GroundRange(id):ManualRange(id);
        string range=reach>=600?"Local map":reach<2?"Touch":$"{reach} cells";
        var radius=AreaRule.For(id)?.Radius??FieldRadius(id);
        if(radius<=0)radius=StrikeSpell(id)?StrikeData.Info[id].radius:Math.Max(TargetRadius(id),Radius(id));
        return WithRadius(range,radius);
    }
    static string WithRadius(string range,float radius){
        return radius>0?"RR_CastRadius".Translate(DisplayText.Get(range),radius.ToString("0.##")).ToString():range;
    }
    internal string SpellProse(int index){
        var page=Pages[index];
        string id=page.id;
        int bonus=CraftBonus(id,MendAmount(id)>0);
        var hint=bonus>0 && id!="bolt"?"\n"+"RR_SavantHint".Translate(bonus).ToString():"";
        if(StrikeSpell(id))return StrikeProse(id)+hint;
        if(id=="mirror" && PathIs(PathClass.Wizard,14,"Illusion"))return "RR_FiveImages".Translate();
        if(id=="hand")return DisplayText.Get(page.detail).Replace("5",HandLimit.ToString());
        if(id=="misty" && CanCarryPassenger(id))return page.detail+" You may bring one adjacent ally.";
        if(id=="regenerate")return DisplayText.Get($"You immediately heal up to {MendAmount(id)} points of injury damage.")+" "+DisplayText.Get(page.detail);
        string prose=DisplayText.Get(page.detail)+(MendAmount(id)>0 || id is "shatter" or "fireball" or "thunderwave"?hint:"");
        if(MendAmount(id)>0)return prose+" "+(id is "massCure" or "massWord" or "massHeal" or "lifePrayer"?"RR_MendGroup":"RR_MendOne").Translate(MendAmount(id));
        return prose+(id switch{
            "bolt"=>" "+"RR_BoltHit".Translate(SpellDamage(false)),
            "ray"=>" "+"RR_RayHit".Translate(SpellBalance.Damage("ray",SpellDamage(true))),
            "sacred"=>" "+"RR_SacredHit".Translate(SacredPower),
            "shield"=>" "+"RR_ShieldHit".Translate(ShieldCapacity),
            "armor"=>$"\n\n{MageArmor.Ratings}",
            _=>""
        });
    }
    string RepeatText(string id,int rank)=>"RR_SpellCooldown".Translate(RepeatTicks(id,PreviewSpellRank(id,rank))/60).ToString();
    string SpellSummary(int i,int rank){
        string id=Pages[i].id;
        string duration=Duration(id);
        string timing=duration=="Instantaneous"?"":"   ·   "+(Concentration(id)?"Concentration, up to ":"")+duration;
        string save=SaveAbility(id) is Ability a?$"\n{a} save   ·   DC {SpellDC(id)}   ·   {SaveRule(id)}":"";
        if(Blast(id))save+="\n"+(SculptsFire?"Sculpt Spells protects your faction from direct damage.":"Friendly fire · Check the highlighted area before casting.");
        if(id=="meteorSwarm")save+="\n"+"RR_MeteorPattern".Translate();
        string prose=SpellProse(i);
        if(Promoted(id,rank))
            prose=RankLabel(id,rank)+"\n"+"RR_CastBase".Translate(Pages[i].rank)+"\n"+prose;
        return DisplayText.Get(SpellRange(id))+timing+(Ritual(id,rank)?"   ·   No slot":"")+"   ·   "+RepeatText(id,rank)+"\n"+prose+save;
    }
    internal IEnumerable<(string label,string value)> SpellFacts(int i){
        var page=Pages[i];
        string id=page.id;
        bool ritual=Ritual(id,page.rank);
        string time=id is "rebuke" or "magicalSilence"?"Reaction":id=="shield"?"Reaction (instant)":$"{Warmup(id,page.rank)/60f:0.##} s";
        if(ritual)time+="   ·   Ritual, no spell slot";
        if(OptionalRitual(id))time+=$"   ·   {Warmup(id,0)/60f:0.##} s as a ritual";
        if(LineageSpell(id)){
            yield return ("Ancestry",LineageSource(id,out _)+" · Use the highest of Intelligence, Wisdom and Charisma.");
            if(page.rank>0)yield return ("Free casts",LineageStatus(id,page.rank)+"\n"+ChargeForecast("ancestry."+id));
        }
        if(Initiated(id))for(int n=build.InitiateIndex(id);n>=0;n=build.InitiateIndex(id,n+1)){
            string pool=Progression.InitiatePool(n);
            yield return ("Magic Initiate",build.InitiateList(n)+" · "+build.InitiateStat(n)+
                (page.rank==1?" · "+Charges(pool,1)+"/1\n"+ChargeForecast(pool):""));
        }
        if(build?.TouchSource(id) is string feat){
            string pool=Progression.TouchPool(id,feat);
            yield return (feat,build.FeatAbility(feat)+" · "+Charges(pool,1)+"/1\n"+ChargeForecast(pool));
        }
        if(RitualFeat(id)){
            yield return ("Ritual Caster",build.FeatAbility("Ritual Caster")+" · Ritual");
            if(!ritual)yield return ("Quick Ritual",Charges("quickRitual",1)+"/1\n"+ChargeForecast("quickRitual"));
        }
        if(build?.WizardGift(id,page.rank) is string gift){
            if(gift=="mastery")yield return ("Spell Mastery","Mastery · free");
            else yield return ("Signature Spells",Charges(gift,1)+"/1\n"+ChargeForecast(gift));
        }
        if(Promoted(id,page.rank))yield return ("RR_CastNow".Translate().ToString(),RankLabel(id,page.rank));
        yield return ("Casting time",time);
        yield return ("Range",SpellRange(id));
        yield return ("Components",MentalCast(id)?"Mental · no voice or gesture":Components(id)+"   ·   "+(!NeedsVoice(id)?"25% Manipulation":NeedsHands(id)?"25% Talking and Manipulation":"25% Talking"));
        yield return ("Duration",(Concentration(id)?"Concentration, up to ":"")+Duration(id));
        if(SaveAbility(id) is Ability save)yield return ("Saving throw",$"{save}   ·   DC {SpellDC(id)}   ·   {SaveRule(id)}");
        int seconds=RepeatTicks(id,page.rank)/60;
        bool scales=seconds==3 && page.rank>0 && (id is "daggers" or "ray" || Blast(id) ||
            StrikeSpell(id) && StrikeUpcast(id) || PactTier>=4 && PactEligible(id,page.rank));
        yield return ("Cooldown",id=="shield"?"12 seconds   ·   6 seconds between reactions":
            scales?"RR_RankCooldown".Translate(seconds,RepeatTicks(id,4)/60).ToString():"RR_RepeatTime".Translate(seconds).ToString());
    }
    internal IEnumerable<(string label,string value)> SpellNotes(int i){
        string id=Pages[i].id;
        if(Prophecy.Oracle(id))yield return ("Omens","A scheduled event may still be cancelled. Cycles show opportunities, and random events can arise without warning.");
        if(id=="shadowCreation")yield return ("Higher ranks","Right-click in the tray to choose a higher slot before picking materials.");
        if(id=="meteorSwarm")yield return ("Area","RR_MeteorPattern".Translate().ToString());
        if(id=="wish")yield return ("Artifact","A new hostile ancient arrives 4–8 cells away wielding the requested legendary weapon. This leaves existing relics and quest characters untouched.");
        if(id=="pwk"){
            yield return ("Control","Player casts are manual. Hostile adventurers may use it only when All ranks is allowed; their UI never previews the outcome for you.");
        }
        if(id is "pwk" or "pws" or "divineWord")yield return ("Vitality","RR_WordRule".Translate().ToString());
        if(CanSustain(id))yield return ("Long-term",BondHint(id));
        if(CanRetry(id))yield return ("Repeat saves","On a failure, the target can try again after 6 seconds. Constitution and Wisdom can shorten this interval.");
        if(Concentration(id))yield return ("Concentration","Damage can break the spell. Casting another concentration spell ends it.");
        if(FormSpell(id))yield return ("Reversion","At zero vitality, the form ends. Excess damage carries over. Instant death kills the creature outright.");
        if(id=="ray")yield return ("Higher ranks","Each rank above 2 adds one ray. All ranks share a cooldown.");
        if(id=="bolt")yield return ("Cantrip growth","Your damage increases at character levels 5, 11 and 17.");
        if(id is "restore" or "greater")yield return ("Treatment","Press Tab while aiming to cycle through ailments you can cure.");
        if(id=="shield")yield return ("Reactions","Use the Reactions tray to raise the barrier or set an automatic trigger.");
        if(id=="door")yield return ("Passenger","Choose an adjacent ally before selecting your destination. If either landing is blocked, you keep the spell slot.");
        if(StrikeSpell(id) && StrikeUpcast(id))yield return ("Higher ranks",StrikeHigher(id));
        if(Blast(id)){
            yield return ("Area",SculptsFire?"Sculpt Spells spares your faction from the direct blast. Other creatures, structures and spreading fires remain hazardous.":"The blast can hit allies and neutral creatures. A red outline warns of friendly fire.");
            yield return ("Higher ranks",DamageByRank(id)+(id=="shatter"?"\n"+"RR_SpellStructureRanks".Translate():""));
        }
        if(id=="steel")yield return ("Destination","Choose an empty cell beside a foe. The spell favors enemies closest to that cell.");
        if(id=="gate")yield return ("Passage","Cross for free from within 1.5 cells. The exit must be clear.");
        if(id=="circle")yield return ("Passage","Circles always reach their mark. Bind a circle to reuse it. Each new passage requires another casting.");
        if(id=="teleport"){
            yield return ("Local","Bring drafted or downed allies you can see within 4 cells to explored ground.");
            yield return ("World","Choose a destination, then gather at the rune. The odds appear before you commit. A miss lands you up to three tiles away.");
        }
        if(IsSpirit(id) || id is "earth" or "fey"){
            var gift=SummonedPawn.Gift(id);
            yield return (gift.name,gift.detail);
        }
        if(IsSpirit(id))yield return ("Binding","You may have one such spirit at a time. Draft it to fight or dismiss it to release its bond.");
        if(id is "earth" or "fey" or "fiend" or "construct" or "animateObjects"){
            yield return ("Anatomy",id switch{
                "earth"=>"Mining and Stone fist require a resonance core and one fist. A single fist suffices for hauling.",
                "fey"=>"Flowering antlers sustain plant work (Plants 12) and Briar sting. Hauling requires a sound jaw.",
                "fiend"=>"The ember tail powers Hellfire claws and firefighting. Hauling requires a sound jaw.",
                _=>"Interpose requires a ward crystal and one arm. Hauling requires both arms."
            });
            yield return ("Injuries","Each required part must have at least half its health. This spirit fights without weapons or apparel.");
        }
        if(OptionalRitual(id))yield return ("Ritual","Right-click to cast without a slot. When no fast cast is available, left-click also performs the ritual. Material costs still apply.");
        if(Medical(id))yield return ("Targets","You may aid a creature of any faction. Automatic care and additional healing are limited to your faction.");
        if(ReturnSpell(id))yield return ("Remains",id is "animate" or "createUndead" or "repose"?"Choose an exposed body.":"Choose an unburied ally. The time limit is checked when you finish casting.");
        if(SilverCost(id)>0)yield return ("Materials",(ReusableFocus(id)?"Keep ":"A successful cast consumes ")+SilverCost(id)+(ReusableFocus(id)?" silver in reachable storage. You keep the silver.":" silver from colony storage.")+" One gold counts as 10 silver.");
        if(id=="daggers"){
            yield return ("Move Daggers","Every 2 seconds, you can move the cloud up to 12 cells within range at no cost.");
            yield return ("Higher ranks",DamageByRank(id));
        }
    }
}

internal sealed partial class Spellbook
{
    void DrawEntry(float x,float w,float foot,bool unlocked){
        var page=OriginComp.Pages[selected];
        TextLine(new(x,0,w,24),owner.SlotSummary,Style.Muted,Mid);
        TooltipHandler.TipRegion(new Rect(x,0,w,24),DisplayText.Get(owner.SlotForecast));
        FeatureArt.Draw(page.icon,x+2,28,58);
        TextLine(new(x+70,24,w-72,35),page.name,Gold,TextAnchor.MiddleLeft,true);
        string subtitle=(page.rank==0?"Cantrip":"Rank "+page.rank)+"   ·   "+DisplayText.School(page.school)+"   ·   "+string.Join(", ",tags[selected][2]);
        TextLine(new(x+70,58,w-72,24),subtitle,Style.Muted);
        ClassWindow.OverviewRule(x,90,w);
        var view=new Rect(x,98,w,Math.Max(48,foot-150));
        float width=w-20;
        Text.Font=GameFont.Small;
        Text.Anchor=TextAnchor.UpperLeft;
        Text.WordWrap=true;
        var rows=new List<(Rect rect,string text,Color tint)>();
        float y=0;
        void Row(string label,string text,Color tint){
            label=DisplayText.Get(label);
            text=DisplayText.Get(text);
            float indent=label==null?0:116;
            float labelHeight=label==null?0:Text.CalcHeight(label,109)+2;
            float height=Math.Max(Math.Max(22,labelHeight),Text.CalcHeight(text,width-indent)+2);
            if(label!=null)rows.Add((new Rect(0,y,109,labelHeight),label,Gold));
            rows.Add((new Rect(indent,y,width-indent,height),text,tint));
            y+=height;
        }
        foreach(var fact in owner.SpellFacts(selected))Row(fact.label,fact.value,Light);
        y+=10;
        Row(null,owner.SpellProse(selected),Light);
        foreach(var note in owner.SpellNotes(selected)){
            y+=9;
            Row(note.label,note.value,Light);
        }
        if(!unlocked){
            y+=10;
            Row(null,"Requires "+string.Join(" or ",owner.SpellClasses(selected,true))+".",Style.Muted);
        }
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,width,y+6));
        try{
            foreach(var row in rows){
                GUI.color=row.tint;
                Widgets.Label(row.rect,row.text);
            }
        }finally{Widgets.EndScrollView();GUI.color=Color.white;Text.WordWrap=false;}
    }
}
