using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using RimWorld;
using UnityEngine;
using D=RimDND.DamageFamily;
using static RimDND.Ability;

namespace RimDND;

public sealed partial class OriginComp
{
    // Radius is measured from the chosen foe, even if the first hit kills it.
    static class StrikeData
    {
        const string Arcane="Sorcerer Wizard";
        internal static readonly Dictionary<string,(string classes,D type,Ability? save,int range,int power,int extra,float radius)> Info=new(){
            ["eldritch"]=("Warlock",D.Force,null,24,13,0,0),
            ["frostRay"]=(Arcane,D.Cold,null,16,10,0,0),
            ["acidSplash"]=(Arcane,D.Acid,DEX,16,8,0,1.5f),
            ["poisonSpray"]=("Druid Warlock "+Arcane,D.Poison,CON,8,12,0,0),
            ["shockGrasp"]=(Arcane,D.Lightning,null,1,12,0,0),
            ["thornWhip"]=("Druid",D.Piercing,null,8,9,0,0),
            ["tollDead"]=("Cleric Warlock Wizard",D.Necrotic,WIS,16,10,0,0),
            ["starryWisp"]=("Bard Druid",D.Radiant,null,16,10,0,0),
            ["produceFlame"]=("Druid",D.Fire,null,12,12,0,0),
            ["magicMissile"]=(Arcane,D.Force,null,24,7,0,0),
            ["chromaticOrb"]=(Arcane,D.Acid,null,20,22,5,4),
            ["iceKnife"]=("Druid "+Arcane,D.Cold,DEX,16,18,4,2),
            ["acidArrow"]=("Wizard",D.Acid,null,20,14,3,0),
            ["scorchingSmite"]=("Paladin",D.Fire,null,1,18,6,0),
            ["mindWhip"]=(Arcane,D.Psychic,INT,20,20,5,0),
            ["eruptEarth"]=("Druid "+Arcane,D.Bludgeoning,DEX,20,30,6,3),
            ["tidalWave"]=("Druid Wizard",D.Bludgeoning,DEX,20,26,0,3),
            ["lightningArrow"]=("Ranger",D.Lightning,DEX,24,36,6,2),
            ["vitriolicSphere"]=(Arcane,D.Acid,DEX,24,40,6,4),
            ["negativeFlood"]=("Warlock Wizard",D.Necrotic,CON,16,48,0,0),
            ["chainLightning"]=(Arcane,D.Lightning,DEX,24,54,0,6),
            ["disintegrate"]=(Arcane,D.Force,DEX,16,88,14,0),
            ["fingerDeath"]=("Warlock "+Arcane,D.Necrotic,CON,16,84,0,0),
            ["gustWind"]=("Druid Sorcerer Wizard",D.Bludgeoning,STR,10,0,0,0),
            ["divineWord"]=("Cleric",D.Radiant,CHA,12,35,0,6),
            ["contagion"]=("Cleric Druid",D.Poison,CON,1,50,0,0),
            ["flameBlade"]=("Druid Sorcerer",D.Fire,null,1,18,4,0),
            ["elementalism"]=("Druid Sorcerer Wizard",D.Bludgeoning,null,6,0,0,0),
            ["harm"]=("Cleric",D.Necrotic,CON,16,70,0,0),
            ["sorcerousBurst"]=("Sorcerer",D.Fire,null,24,10,0,0),
            ["sicknessRay"]=("Sorcerer Wizard",D.Poison,CON,16,15,5,0),
            ["ensnaringStrike"]=("Ranger",D.Piercing,STR,20,14,4,0),
            ["burningHands"]=("Sorcerer Wizard",D.Fire,DEX,5,18,4,0),
            ["heatMetal"]=("Bard Druid",D.Fire,null,16,12,3,0),
            ["mindSpike"]=("Sorcerer Warlock Wizard",D.Psychic,WIS,16,24,5,0),
            ["shiningSmite"]=("Paladin",D.Radiant,null,1,25,6,0),
            ["moonbeam"]=("Druid",D.Radiant,CON,20,14,3,2),
            ["callLightning"]=("Druid",D.Lightning,DEX,24,18,4,2),
            ["dragonBreath"]=("Sorcerer Wizard",D.Fire,DEX,6,20,4,0),
            ["coneCold"]=("Sorcerer Wizard",D.Cold,CON,12,48,6,0),
            ["circleDeath"]=("Sorcerer Warlock Wizard",D.Necrotic,CON,24,48,10,7),
            ["freezingSphere"]=("Wizard",D.Cold,CON,24,58,6,6),
            ["sunbeam"]=("Cleric Druid Sorcerer Wizard",D.Radiant,CON,18,28,0,0),
            ["fireStorm"]=("Cleric Druid Sorcerer",D.Fire,DEX,24,66,0,AreaRule.FireStorm.Radius),
            ["prismSpray"]=("Sorcerer Wizard",D.Fire,DEX,12,64,0,0),
            ["tsunami"]=("Druid",D.Bludgeoning,STR,24,42,0,6),
            ["meteorSwarm"]=("Sorcerer Wizard",D.Fire,DEX,32,160,0,AreaRule.MeteorSwarm.Radius),
            ["weird"]=("Warlock Wizard",D.Psychic,WIS,24,38,0,6),
            ["stormVengeance"]=("Druid",D.Thunder,CON,32,45,0,8),
        };
    }
    internal static bool StrikeSpell(string id)=>id!=null && StrikeData.Info.ContainsKey(id);
    internal static string StrikeClasses(string id)=>StrikeData.Info[id].classes;
    static bool StrikeSingle(string id)=>StrikeSpell(id) && !WeaponStrike(id) && !StrikeConcentration(id) && !StrikeCone(id) && StrikeData.Info[id].radius==0 && id is not ("produceFlame" or "scorchingSmite");
    static bool StrikeUpcast(string id)=>StrikeSpell(id) && (id is "magicMissile" or "chainLightning" || StrikeData.Info[id].extra>0);
    string StrikeHigher(string id)=>id switch{
        "magicMissile"=>"Each rank above 1 adds another dart.",
        "chainLightning"=>"Each rank above 6 adds another secondary target.",
        "sicknessRay"=>"RR_ToxinRank".Translate().ToString(),
        _=>StrikeUpcast(id)?DamageByRank(id):null
    };
    static int StrikeRange(string id)=>StrikeData.Info[id].range;
    static Ability? StrikeSave(string id)=>StrikeData.Info[id].save;
    static string StrikeRule(string id)=>id switch{
        "tollDead" or "disintegrate" or "acidSplash"=>"No damage",
        "contagion"=>"No illness",
        "poisonSpray" or "sicknessRay"=>"No toxic buildup or slow",
        "gustWind"=>"No push or slow",
        "divineWord"=>"Half damage and no stun",
        "ensnaringStrike"=>"Half damage and no restraint",
        "mindSpike" or "moonbeam"=>"Half damage and no reveal",
        "coneCold"=>"Half damage and no stagger",
        "freezingSphere"=>"Half damage and no root",
        "tsunami"=>"Half damage and no push",
        "sunbeam" or "weird"=>"Half damage and no stun",
        "mindWhip"=>"Half damage and no control",
        "eruptEarth"=>"Half damage and no knockdown",
        "tidalWave"=>"Half damage and no push",
        _=>"Half damage"
    };
    internal static D StrikeFamily(string id)=>StrikeData.Info[id].type;
    int StrikeTier=>EchoLevel>=17?4:EchoLevel>=11?3:EchoLevel>=5?2:1;
    int StrikeAmount(string id,int rank){
        var rule=StrikeData.Info[id];
        int level=Pages[DivineIndex(id)].rank;
        return level==0 && id!="eldritch"?rule.power*StrikeTier:rule.power+rule.extra*Math.Max(0,rank-level);
    }
    string StrikeProse(string id){
        var page=Pages[DivineIndex(id)];
        if(page.rank!=0 || id is "eldritch" or "elementalism")return page.detail;
        int baseAmount=StrikeData.Info[id].power;
        string detail=DisplayText.Get(page.detail).Replace(baseAmount.ToString(),StrikeAmount(id,0).ToString());
        if(id=="tollDead")detail=detail.Replace("16",(16*StrikeTier).ToString());
        return detail+" "+DisplayText.Get("The effect scales at character levels 5, 11 and 17.");
    }
    bool AlliedUndead(Pawn p)=>VisiblePawn(p) && p.Faction==Caster.Faction && !p.HostileTo(Caster) && Unliving(p);
    bool StrikeTarget(string id,Pawn p)=>id=="dragonBreath"?Friendly(p) && p.drafter!=null && p.GetComp<OriginComp>() is OriginComp recipient && recipient.breathUntil<=PowerTick && !p.WorkTagIsDisabled(WorkTags.Violent):WeaponStrike(id)?p==Caster && !Primed:
        id=="negativeFlood" && AlliedUndead(p)?p.GetComp<OriginComp>() is OriginComp t && (t.TempHP<48 || RecoverableWound(p,true)!=null):
        StrikeSpell(id) && OffensiveCandidate(p) &&
        (id!="contagion" || p.GetComp<OriginComp>()?.CanInfect==true) &&
        (id!="heatMetal" || CarriedMetal(p)) && (id!="callLightning" || !p.Position.Roofed(p.Map)) &&
        (id is not ("negativeFlood" or "harm" or "poisonSpray" or "sicknessRay" or "contagion") || Creatures.Of(p).LivingBody);

    void PullThorn(Pawn p){
        var step=p.Position;
        for(int n=0;n<2;n++){
            var delta=Caster.Position-step;
            var cell=step+new IntVec3(Math.Sign(delta.x),0,Math.Sign(delta.z));
            if(!cell.InBounds(p.Map) || !cell.Standable(p.Map) || cell.GetEdifice(p.Map)!=null ||
                cell.GetFirstPawn(p.Map)!=null || !GenSight.LineOfSight(p.Position,cell,p.Map,true))break;
            step=cell;
        }
        if(step!=p.Position)Transport(p,step);
    }
    void StrikeTrace(IntVec3 source,Thing target,D type,bool sound,string id=null,int rank=0,bool stopped=false){
        if(target is Pawn p && p.GetComp<OriginComp>()?.ShowMotion!=true)return;
        var to=target.DrawPos;
        var from=source==Caster.Position?ShowMotion?Caster.DrawPos:to:source.ToVector3Shifted();
        target.Map.GetComponent<SpellBursts>().RaySign(id,type,from,to,rank,StrikeCount(id,rank),sound,stopped);
    }
    static BattleCue StrikeCue(D type)=>type switch{
            D.Fire=>BattleCue.Impact,D.Cold=>BattleCue.Frost,D.Lightning or D.Thunder=>BattleCue.Storm,
            D.Acid or D.Poison=>BattleCue.Venom,D.Radiant=>BattleCue.Grace,
            D.Necrotic or D.Psychic=>BattleCue.Curse,_=>BattleCue.Strike};
    static bool CarriedMetal(Pawn p){
        bool Metal(Thing t)=>t?.Stuff?.stuffProps?.categories?.Contains(StuffCategoryDefOf.Metallic)==true;
        return Metal(p.equipment?.Primary) || p.apparel?.WornApparel.Any(Metal)==true;
    }
    static bool StrikeCone(string id)=>id is "gustWind" or "burningHands" or "dragonBreath" or "coneCold" or "prismSpray";
    static bool StrikeConcentration(string id)=>id is "flameBlade" or "sunbeam" or "heatMetal" or "moonbeam" or "callLightning" or "tsunami" or "weird" or "stormVengeance";
    const int StrikeSlowTicks=180,StrikeFocusTicks=720,StrikeGrantTicks=1800;
    static string StrikeDuration(string id)=>id switch{
        "frostRay" or "sicknessRay" or "gustWind"=>"RR_CastRider".Translate(StrikeSlowTicks/60).ToString(),
        "dragonBreath"=>$"{StrikeGrantTicks/60} seconds",
        "contagion"=>"Up to 1 minute",
        _ when WeaponStrike(id)=>$"Up to {StrikeGrantTicks/60} seconds",
        _ when StrikeConcentration(id)=>$"{StrikeFocusTicks/60} seconds",
        _=>null
    };
    // Areas persist at the chosen point. Heat Metal and Flame Blade stay bound to their victim.
    static bool StationaryStrike(string id)=>id is "callLightning" or "moonbeam" or "tsunami" or "stormVengeance" or "weird" or "sunbeam";
    IntVec3 strikePoint=IntVec3.Invalid;
    Map strikeMap;
    Pawn strikeAnchor;
    string strikeId;
    int strikeEnd,strikeNext,strikeRank,strikeDC;
    bool strikeManual;
    bool StrikeFocused=>strikeId!=null;
    string StrikeFocusName=>StrikeFocused?Pages[DivineIndex(strikeId)].name:"";
    CombatAction StrikeDismiss()=>new(){
        Id="endStrikeMagic",Name="End "+StrikeFocusName,Kind=TrayKind.Spells,
        Icon=Pages[DivineIndex(strikeId)].icon,CanAuto=false,Count=Remaining(strikeEnd),
        Description="Release your concentration and stop further strikes.",Use=EndConcentration
    };
    void ExposeStrikeSpells(){
        ExposeStrikeChoices();
        ExposeContagion();
        if(Scribe.mode!=LoadSaveMode.Saving || strikePoint.IsValid){
            Scribe_Values.Look(ref strikePoint,"rrStrikePoint",IntVec3.Invalid);
            Scribe_References.Look(ref strikeMap,"rrStrikeMap");
        }
        Scribe_References.Look(ref strikeAnchor,"rrStrikeAnchor");
        Scribe_Values.Look(ref strikeId,"rrStrikeId");
        Scribe_Values.Look(ref strikeEnd,"rrStrikeEnd");
        Scribe_Values.Look(ref strikeNext,"rrStrikeNext");
        Scribe_Values.Look(ref strikeRank,"rrStrikeRank");
        Scribe_Values.Look(ref strikeDC,"rrStrikeDC");
    }
    void EndStrikeFocus(){strikeAnchor=null;strikeId=null;strikePoint=IntVec3.Invalid;strikeMap=null;strikeManual=false;}
    void TickStrikeSpells(){
        if(!StrikeFocused)return;
        bool area=StationaryStrike(strikeId);
        if(area && !strikePoint.IsValid && strikeAnchor?.Spawned==true){
            strikePoint=strikeAnchor.Position;
            strikeMap=strikeAnchor.Map;
            strikeAnchor=null;
        }
        if(PowerTick>=strikeEnd || !LineageReady || !StrikeConcentration(strikeId) ||
            (area ? strikeMap!=Caster.Map || !strikePoint.InBounds(Caster.Map) : strikeAnchor?.Spawned!=true ||
            strikeAnchor.Map!=Caster.Map || !StrikeTarget(strikeId,strikeAnchor) || !InCastPosition(strikeId,strikeAnchor))){
            EndStrikeFocus();return;
        }
        if(PowerTick<strikeNext)return;
        int pulse=4-(strikeEnd-strikeNext)/180;
        strikeNext+=180;
        StrikePulse(strikeId,strikeAnchor,strikeRank,strikeDC,pulse,strikeManual);
    }
    void CastStrike(string id,Pawn p,int rank,bool manual=false,IntVec3? groundAim=null){
        if(id=="dragonBreath"){
            var t=p.GetComp<OriginComp>();
            t.breathType=breathPick;t.breathDC=SpellDC(id);t.breathRank=rank;
            t.breathReady=0;t.breathUntil=PowerTick+StrikeGrantTicks;
            CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map);
            return;
        }
        int dc=SpellDC(id);
        if(WeaponStrike(id)){
            primedStrike=id;primeDC=dc;primeRank=rank;primeUntil=PowerTick+StrikeGrantTicks;
            MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get(Pages[DivineIndex(id)].name+" · armed"));
            return;
        }
        if(id=="negativeFlood" && AlliedUndead(p)){
            if(Creatures.Of(p).JoeUndead)RestoreInjuries(p,24,true);
            p.GetComp<OriginComp>()?.GrantTemp(48,"Negative Energy Flood",PowerTick+1800);
            CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map);
            return;
        }
        if(StrikeConcentration(id)){
            EndConcentration();
            strikeId=id;strikeManual=manual;
            strikeAnchor=StationaryStrike(id)?null:p;
            if(strikeAnchor==null){strikePoint=p?.Position??groundAim??IntVec3.Invalid;strikeMap=Caster.Map;}
            strikeNext=PowerTick+180;
            strikeEnd=PowerTick+StrikeFocusTicks;
            strikeRank=rank;
            strikeDC=dc;
        }
        StrikePulse(id,p,rank,dc,0,manual,groundAim);
    }
    static string OrbType()=>Rand.Range(0,5) switch{
        0=>"acidArrow",1=>"frostRay",2=>"produceFlame",3=>"shockGrasp",_=>"shatter"};
    static bool HazardousStrike(string id)=>StrikeConeOrLine(id) ||
        StrikeData.Info[id].radius>0 && id is not ("chromaticOrb" or "chainLightning");
    static DamageDef StrikeInjury(D type)=>type switch{
        D.Acid=>DefDatabase<DamageDef>.GetNamed("AcidBurn"),D.Cold=>DefDatabase<DamageDef>.GetNamed("Frostbite"),
        D.Fire or D.Lightning=>DamageDefOf.Burn,D.Radiant or D.Psychic=>RadiantDamage,D.Necrotic=>NecroticDamage,
        D.Piercing=>DamageDefOf.Stab,_=>DamageDefOf.Blunt};
    static bool StrikeNegated(string id)=>id is "tollDead" or "disintegrate" or "acidSplash" or "poisonSpray" or "sicknessRay" or "contagion";
    static int ChainTargets(int rank)=>3+Math.Max(0,rank-6);
    int StrikeCount(string id,int rank)=>id switch{"acidArrow"=>2,"magicMissile"=>rank+2,"eldritch"=>StrikeTier,_=>1};
    static float StrikePenetration(string id)=>id=="disintegrate"?.95f:.35f;
    static int SplashPower(int amount)=>amount/2;
    int StrikeImpactAmount(string id,int rank,bool saved,Pawn victim,bool secondary,int craft=0){
        if(saved && StrikeNegated(id))return 0;
        int amount=id=="tollDead" && victim!=null && victim.health.summaryHealth.SummaryHealthPercent<1f?16*StrikeTier:StrikeAmount(id,rank);
        amount+=craft;
        if(secondary && id is "chromaticOrb" or "lightningArrow")amount=SplashPower(amount);
        if(id=="sorcerousBurst" && Rand.Chance(.125f))amount*=2;
        return StrikeNegated(id)?amount:SaveDamage(victim,StrikeSave(id),amount,saved);
    }
    void StrikePulse(string id,Pawn p,int rank,int dc,int pulse,bool manual=false,IntVec3? aim=null){
        var map=Caster.Map;
        var center=p?.Position??aim??strikePoint;
        var rule=StrikeData.Info[id];
        if(id=="meteorSwarm"){
            map.GetComponent<MeteorFlights>().Release(Caster,center,dc,StrikeAmount(id,rank),SculptsFire);
            return;
        }
        var area=AreaRule.For(id)?.Resolve(map,center);
        var areaCells=area?.Cells??StrikeEffectCells(id,center);
        var targets=new List<Pawn>();
        if(p!=null)targets.Add(p);
        bool hazardous=HazardousStrike(id);
        bool Exposed(Pawn q)=>q!=p && !q.Dead && !(Sculpted(q) && Pages[DivineIndex(id)].school=="Evocation");
        bool directional=StrikeConeOrLine(id);
        if(directional || rule.radius>0){
            // Snapshot before ignition. Keep the primary first, preserve map order
            // for directional spells and break distance ties by pawn ID for bursts.
            var affected=new HashSet<IntVec3>(areaCells);
            var nearby=map.mapPawns.AllPawnsSpawned.Where(q=>affected.Contains(q.Position) && Exposed(q));
            if(directional)targets.AddRange(nearby.Where(q=>q!=Caster));
            else{
                int cap=id=="chromaticOrb"?1:id=="chainLightning"?ChainTargets(rank):int.MaxValue;
                targets.AddRange(nearby.Where(q=>hazardous || q!=Caster && !q.Downed && q.HostileTo(Caster))
                    .OrderBy(q=>q.Position.DistanceToSquared(center)).ThenBy(q=>q.thingIDNumber).Take(cap));
            }
        }
        // Only the fiery and lightning versions of Dragon's Breath can kindle a fire.
        // Storm of Vengeance cycles through other elements between lightning strikes.
        string fireSource=id switch{
            "dragonBreath"=>breathType switch{2=>"breathFire",3=>"breathLightning",_=>null},
            "stormVengeance" when pulse!=2=>null,
            _=>id
        };
        if(area!=null)area.Impact(map,Caster);
        else if(SpellBalance.IgnitesGroundCell(fireSource)){
            var ignition=id=="chainLightning"?targets.Select(q=>q.Position).Append(center):areaCells;
            SpellIgnition.IgniteArea(fireSource,ignition,map,Caster);
        }
        string selected=id switch{
            "chromaticOrb" or "sorcerousBurst"=>OrbType(),
            "dragonBreath"=>BreathTypes[breathType],
            "stormVengeance"=>pulse switch{1=>"acidArrow",2=>"shockGrasp",3=>"frostRay",_=>"shatter"},
            _=>id};
        if(directional)map.GetComponent<SpellBursts>().Spread(id,Caster,center,areaCells,
            selected=="shatter"?D.Thunder:StrikeFamily(selected));
        // Point bursts own their one impact cue, including on bare ground.
        // Projectile jumps still trace each of the actual victims separately.
        bool splash=id is "iceKnife" or "acidSplash" or "lightningArrow";
        bool disc=area==null && (StrikeAreaPoint(id) || splash);
        if(disc)map.GetComponent<SpellBursts>().StrikeDisc(id,center,rule.radius,areaCells,selected);
        bool audible=!disc;
        if(splash || p==null && StrikeProjectile(id)){
            string beamEffect=id=="prismSpray"?OrbType():selected;
            D beamType=beamEffect=="shatter"?D.Thunder:StrikeFamily(beamEffect);
            var to=center.ToVector3Shifted();
            map.GetComponent<SpellBursts>().RaySign(id,beamType,ShowMotion?Caster.DrawPos:to,to,rank,StrikeCount(id,rank),audible);
            audible=false;
        }
        // Reuse the resolved cells, including delayed pulses. A ground projectile
        // and the selected object share a single impact, never two damage rolls.
        if((hazardous || p==null && StrikeProjectile(id)) && TrainingDummy.OnRange(Caster,map)){
            foreach(var cell in areaCells){
                if(!hazardous && cell!=center)continue;
                if(cell.GetEdifice(map) is TrainingDummy d && d.Simulates(Caster))
                    PracticeStrike(d,id,id=="prismSpray"?OrbType():selected,rank,dc);
            }
        }
        int craft=pulse==0?CraftBonus(id):0;
        foreach(var q in targets.OrderBy(t=>t==Caster)){
            if(!q.Spawned || q.Map!=map || q.Dead || q.Downed && !hazardous && !manual)continue;
            string effect=id=="prismSpray"?OrbType():selected;
            D type=effect=="shatter"?D.Thunder:StrikeFamily(effect);
            DamageDef injury=StrikeInjury(type);
            var c=q.GetComp<OriginComp>();
            bool blocked=id=="magicMissile" && c?.Shielded==true;
            bool saved=!blocked && rule.save.HasValue && SpellSaved(id,q,false,dc);
            bool negates=StrikeNegated(id);
            if(area==null && !directional && !disc)
                StrikeTrace(q==p?Caster.Position:center,q,type,audible,id,rank,blocked || saved && negates);
            audible=false;
            if(blocked){
                c.MartialLabel("Shield");
                continue;
            }
            if(saved && negates)continue;
            if(id is "gustWind" or "elementalism"){
                if(!saved){
                    if(c!=null)ApplyBlow(c,"Push");
                    if(id=="gustWind")q.stances?.stagger.StaggerFor(StrikeSlowTicks,.5f);
                }
                continue;
            }
            if(id=="contagion"){c?.ContractFever(Caster,dc);continue;}
            if(id is "poisonSpray" or "sicknessRay"){
                float toxin=.01f*StrikeAmount(id,rank)*Mathf.Clamp01(1-q.GetStatValue(StatDefOf.ToxicResistance))*(c?.CloudkillFactor??1f);
                if(toxin>0){
                    HealthUtility.AdjustSeverity(q,HediffDefOf.ToxicBuildup,toxin);
                    if(id=="sicknessRay" && q.Spawned && !q.Dead)q.stances?.stagger.StaggerFor(StrikeSlowTicks,.5f);
                }
                continue;
            }
            bool weak=id=="divineWord" && c!=null && c.CurrentVitality<=50;
            int amount=StrikeImpactAmount(id,rank,saved,q,q!=p,craft);
            if(amount>0)craft=0;
            if(amount==0 && saved)continue;
            int hits=StrikeCount(id,rank);
            for(int i=0;i<hits && q.Spawned && !q.Dead && (hazardous || manual || !q.Downed);i++){
                if(id=="magicMissile" && c?.Shielded==true)break;
                SpellHit(q,effect,new DamageInfo(injury,amount,StrikePenetration(id),-1,Caster),id);
            }
            if(q.Dead && id is "negativeFlood" or "fingerDeath")BindVictim(q.Corpse);
            if(saved || !q.Spawned || q.Map!=map || q.Dead || q.Downed)continue;
            switch(id){
                case "ensnaringStrike":c?.ApplyControl(Condition.Restrained,360,Caster);break;
                case "coneCold":q.stances?.stagger.StaggerFor(240,.5f);break;
                case "freezingSphere":c?.ApplyControl(Condition.Halted,180,Caster);break;
                case "sunbeam":case "weird":c?.ApplyControl(Condition.Stunned,90,Caster);break;
                case "divineWord":if(weak)c?.ApplyControl(Condition.Stunned,240,Caster);break;
                case "thornWhip":PullThorn(q);break;
                case "frostRay":q.stances?.stagger.StaggerFor(StrikeSlowTicks,.5f);break;
                case "tidalWave":case "tsunami":if(c!=null)ApplyBlow(c,"Push");break;
                case "eruptEarth":c?.ApplyControl(Condition.Prone,120,Caster);break;
                case "moonbeam":case "mindSpike":case "shiningSmite":case "starryWisp":
                    if(id=="moonbeam" && c?.HasForm==true)MoteMaker.ThrowText(q.DrawPos,map,DisplayText.Get("True form · "+q.def.LabelCap));
                    if(c!=null){c.cloakEnd=c.psychicVeilEnd=c.disguiseUntil=0;c.Invalidate();}
                    if(q.IsPsychologicallyInvisible())InvisibilityUtility.GetInvisibilityComp(q)?.DisruptInvisibility();
                    break;
                case "mindWhip":case "shockGrasp":
                    if(c!=null)c.reactionUntil=Math.Max(c.reactionUntil,PowerTick+360);
                    if(id=="mindWhip")c?.ApplyControl(Condition.Halted,120,Caster);
                    break;
            }
        }
    }

    bool ReleaseStrikeAtPoint(string id,int rank,bool manual){
        var map=Caster.Map;
        var cell=spells.destination;
        var objectTarget=spells.objectTarget;
        bool valid=CastProblem(id,rank,true)==null && StrikePointValid(id,cell) &&
            (objectTarget==null || objectTarget.Spawned && objectTarget.Map==map && objectTarget.Position==cell);
        if(!CommitPointCast(id,rank,valid,out int effective))return false;
        if(objectTarget!=null && StrikeProjectile(id) && !(objectTarget is TrainingDummy dummy && dummy.Simulates(Caster)))
            StrikeObjectImpact(id,objectTarget,effective);
        CastStrike(id,null,effective,manual,cell);
        return true;
    }

    void StrikeObjectImpact(string id,Thing target,int rank){
        if(id is "poisonSpray" or "sicknessRay")return;
        string effect=id is "chromaticOrb" or "sorcerousBurst" ? OrbType() : id;
        D type=effect=="shatter"?D.Thunder:StrikeFamily(effect);
        DamageDef injury=StrikeInjury(type);
        int amount=StrikeAmount(id,rank);
        if(id=="sorcerousBurst" && Rand.Chance(.125f))amount*=2;
        int damage=SpellBalance.Convert(Pages[DivineIndex(id)].rank,amount);
        int hits=StrikeCount(id,rank);
        for(int i=0;i<hits;i++){
            if(!target.Spawned || target.Destroyed || target.Map!=Caster.Map)break;
            using(TypedResistance.Spell(target,Caster,injury,effect))
                target.TakeDamage(new DamageInfo(injury,damage,.35f,-1,Caster));
        }
    }
}
