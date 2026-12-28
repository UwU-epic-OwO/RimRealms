using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal int guidanceUntil;
    int silenceEnd, guideEnd, imagesEnd, images;
    int spiritDC,bladeDC;
    int spiritsLeft, bladesLeft, weaponLeft;
    System.Collections.Generic.Dictionary<int,int> spiritSaves,bladeSaves;
    internal bool Silenced => silenceEnd > PowerTick;
    void ApplySilence(int ticks){
        silenceEnd=Math.Max(silenceEnd,PowerTick+ticks);
        if(CastingSpell && SilenceBlocks(spells.cast))CancelCast();
        if(echoCast!=null && SilenceBlocks(echoCast))CancelEcho();
    }

    void ExposePrayers()
    {
        if(Scribe.mode!=LoadSaveMode.Saving || spiritSaves!=null)
            Scribe_Collections.Look(ref spiritSaves,"rrSpiritSaves",LookMode.Value,LookMode.Value);
        if(Scribe.mode!=LoadSaveMode.Saving || bladeSaves!=null)
            Scribe_Collections.Look(ref bladeSaves,"rrBladeSaves",LookMode.Value,LookMode.Value);
        Scribe_Values.Look(ref spiritDC,"rrSpiritDC");
        Scribe_Values.Look(ref bladeDC,"rrBladeDC");
        Scribe_Values.Look(ref guidanceUntil,"rdGuidance");
        Scribe_Values.Look(ref silenceEnd,"rdSilenceEnd");
        Scribe_Values.Look(ref guideEnd,"rdGuideEnd");
        Scribe_Values.Look(ref imagesEnd,"rdImagesEnd");
        Scribe_Values.Look(ref images,"rdImages");
        Scribe_Values.Look(ref spiritsLeft,"rdSpiritsLeft");
        Scribe_Values.Look(ref bladesLeft,"rdBladesLeft");
        Scribe_Values.Look(ref weaponLeft,"rdWeaponLeft");
    }

    static bool CombatPrayer(string id)=>id is "hold" or "guidance" or "food" or "guiding" or "inflict" or "silence" or
        "spirits" or "strike" or "blade" or "sun" or "lifePrayer" or "flare" or "mirror" or "weapon";

    bool CombatPrayerTarget(string id,Pawn p) => PrayerCandidate(id,p) && InCastPosition(id,p);
    bool PrayerCandidate(string id,Pawn p) => id switch {
        "hold" => OffensiveCandidate(p) && p.GetComp<OriginComp>()?.IsPerson==true,
        "guidance" => Friendly(p) && p.GetComp<OriginComp>() is OriginComp worker && worker.FormHumanlike && worker.guidanceUntil<=PowerTick,
        "food" => p==Caster,
        "spirits" => p==Caster && spiritsLeft==0,
        "blade" => p==Caster && bladesLeft==0,
        "weapon" => p==Caster && weaponLeft==0,
        "mirror" => p==Caster && (images==0 || imagesEnd<=PowerTick),
        "lifePrayer" => Patient(p) && WorstWound(p)!=null,
        "inflict" => DirectedAttack(p),
        _ when AreaPrayer(id) => DirectedAttack(p),
        "guiding" => OffensiveCandidate(p),
        _ => false
    };

    void PrayerDamage(ref DamageInfo hit,ref bool absorbed)
    {
        if(absorbed || (imagesEnd|guideEnd)==0 || !DirectImpact(hit))return;
        if(imagesEnd>PowerTick && images>0){
            if(--images==0)imagesEnd=0;
            hit.SetAmount(0);
            absorbed=true;
            Cue(BattleCue.Block);
        }else if(guideEnd>PowerTick){
            guideEnd=0;
            hit.SetAmount(hit.Amount*1.5f);
        }
    }

    static int PrayerRadius(string id)=>id switch{
        "strike"=>AreaRule.FlameStrike.Radius,"sun"=>AreaRule.Sunburst.Radius,
        "silence"=>4,"flare"=>3,_=>0
    };
    static bool AreaPrayer(string id)=>PrayerRadius(id)>0;
    bool PrayerEnemy(Pawn p,Pawn center,int radius)=>p!=Caster && !p.Dead && !p.Downed && !p.Position.Fogged(p.Map) &&
        (p.HostileTo(Caster) || p==center) && InSight(center,p,radius);
    bool EnoughPrayerEnemies(Pawn center,int radius,int needed){
        foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned)
            if(PrayerEnemy(p,center,radius) && --needed==0)return true;
        return false;
    }
    Pawn[] PrayerEnemies(Pawn center,int radius) => Caster.Map.mapPawns.AllPawnsSpawned
        .Where(p=>PrayerEnemy(p,center,radius))
        .OrderBy(p=>p.Position.DistanceToSquared(center.Position)).ToArray();

    int DirectPrayerPower(string id,bool saved)=>id switch{
        "sacred"=>saved?0:SacredPower,"guiding"=>18,"chill"=>8,"drain"=>24,
        "blight"=>saved?22:44,"inflict"=>saved?14:28,_=>0
    };
    static int AreaPrayerPower(string id)=>id=="sun"?54:id=="strike"?36:22;

    void SacredImpact(Pawn p,bool audible){
        var point=SpellBursts.PrayerAt(p);
        bool landed=!SpellSaved("sacred",p) &&
            SpellHit(p,"sacred",new DamageInfo(RadiantDamage,DirectPrayerPower("sacred",false),.3f,-1,Caster)).totalDamageDealt>0;
        point.Play("sacred",landed,audible);
    }
    void PrayerHit(Pawn p,string id,DamageDef type,int damage,float penetration=.3f,bool allowDowned=false,bool audible=true,bool customContact=false)
    {
        if(!p.Spawned || p.Dead || p.Downed && !allowDowned)return;
        bool direct=id is "guiding" or "inflict" or "chill" or "blight";
        var point=direct?SpellBursts.PrayerAt(p):default;
        if(!customContact && !direct && AreaRule.For(id)==null && !SpellBursts.FeatureContact(p,id,type.defName))
            CombatFeedback.Play(BattleCue.Impact,p.DrawPos,p.Map,false);
        var result=SpellHit(p,id,new DamageInfo(type,damage,penetration,-1,Caster));
        if(direct)point.Play(id,result.totalDamageDealt>0,audible);
    }

    void TickPrayers(int delta)
    {
        if(guidanceUntil!=0 && guidanceUntil<=PowerTick){guidanceUntil=0;Invalidate();}
        if((spiritsLeft|bladesLeft|weaponLeft)==0 || delta<=0)return;
        if(!Caster.Spawned || Caster.Downed || Caster.Dead || Caster.WorkTagIsDisabled(WorkTags.Violent)){
            spiritsLeft=bladesLeft=weaponLeft=0;
            return;
        }
        void Pulse(ref int remaining,int range,DamageDef type,int amount,bool single=false)
        {
            int before=remaining;
            remaining=Math.Max(0,remaining-delta);
            if((before+59)/60==(remaining+59)/60)return;
            foreach(var p in type==DamageDefOf.Cut && BladesPlaced?BladeVictims():PrayerEnemies(Caster,range)){
                bool saved=!single && (type==DamageDefOf.Cut?AreaSaved("blade",p,ref bladeSaves,bladeDC):AreaSaved("spirits",p,ref spiritSaves,spiritDC));
                string id=single?"weapon":type==DamageDefOf.Cut?"blade":"spirits";
                int dealt=SaveDamage(p,SaveAbility(id),amount,saved);
                if(dealt>0)PrayerHit(p,id,type,dealt);
                if(single)break;
            }
        }
        Pulse(ref spiritsLeft,4,RadiantDamage,5);
        Pulse(ref bladesLeft,3,DamageDefOf.Cut,12);
        Pulse(ref weaponLeft,8,DamageDefOf.Blunt,7,true);
    }

    int mirrorStart=-100;
    bool ResolveCombatPrayer(string id,Pawn p,bool audible=true)
    {
        if(!CombatPrayerTarget(id,p))return false;
        if(id=="mirror")CombatFeedback.Play(BattleCue.Refraction,p.DrawPos,p.Map,audible);
        else if(id is "guidance" or "spirits" or "weapon" or "blade" || AreaPrayer(id) && AreaRule.For(id)==null)
            SpellBursts.PrayerAt(p).Play(id,audible:audible);
        switch(id){
            case "guidance":
                var worker=p.GetComp<OriginComp>();
                worker.guidanceUntil=PowerTick+2500;
                worker.Invalidate();
                MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get("Guidance +25%"));
                return true;
            case "food":
                var meals=ThingMaker.MakeThing(ThingDefOf.MealSimple);
                meals.stackCount=3;
                if(!GenPlace.TryPlaceThing(meals,Caster.Position,Caster.Map,ThingPlaceMode.Near))return false;
                SpellBursts.PrayerAt(p).Play(id,audible:audible);
                return true;
            case "mirror": mirrorStart=PowerTick; images=PathIs(PathClass.Wizard,14,"Illusion")?5:3; imagesEnd=PowerTick+(PathIs(PathClass.Wizard,3,"Illusion")?2400:1200); return true;
            case "hold":
                StartHold(p);
                SpellBursts.PrayerAt(p).Play(id,held==p || twinHeld==p,audible);
                var second=held==p?twinHeld:held;
                if(second!=null)SpellBursts.PrayerAt(second).Play(id,audible:false);
                return true;
            case "spirits": spiritDC=SpellDC(id);spiritSaves=null;spiritsLeft=600; return true;
            case "blade": bladeAnchor=IntVec3.Invalid;bladeMove=0;bladeDC=SpellDC(id);bladeSaves=null;bladesLeft=600; return true;
            case "weapon": weaponLeft=600; return true;
            case "lifePrayer":
                bool helpedOther=false,heard=!audible;
                foreach(var ally in Caster.Map.mapPawns.AllPawnsSpawned
                    .Where(a=>(a==p || Friendly(a)) && InSight(p,a,6) && WorstWound(a)!=null)
                    .OrderByDescending(a=>a==p).ThenByDescending(MendPriority).Take(6).ToArray())
                    if(HealWounds(ally,MendAmount("lifePrayer"))){
                        if(ally!=Caster)helpedOther=true;
                        heard|=SpellBursts.RestoreAt(ally,id,ally==p?Caster:p,!heard);
                    }
                BlessedHealer(id,helpedOther);
                return true;
            case "inflict": PrayerHit(p,id,NecroticDamage,DirectPrayerPower(id,SpellSaved(id,p)),0f,ManualAllowsDowned(p),audible); return true;
            case "guiding":
                PrayerHit(p,id,RadiantDamage,DirectPrayerPower(id,false),allowDowned:ManualAllowsDowned(p),audible:audible);
                if(!p.Dead && p.GetComp<OriginComp>() is OriginComp marked)marked.guideEnd=PowerTick+600;
                return true;
        }
        return ResolvePrayerArea(id,p.Position,p);
    }

    bool ResolvePrayerArea(string id,IntVec3 center,Pawn selected=null)
    {
        var map=Caster.Map;
        int radius=PrayerRadius(id);
        var area=AreaRule.For(id)?.Resolve(map,center);
        if(area!=null)area.Impact(map,Caster);
        else if(selected==null)CombatFeedback.Play(BattleCue.Grace,center.ToVector3Shifted(),map,true);
        if(id!="silence" && TrainingDummy.OnRange(Caster,map)){
            foreach(var cell in area?.Cells??SpellGeometry.Disc(map,center,radius,policy:CellPolicy.VisibleField)){
                if(cell.GetEdifice(map) is not TrainingDummy d || !d.Simulates(Caster))continue;
                int amount=AreaPrayerPower(id);
                if(PracticeSave(d,id,SpellDC(id)))amount/=2;
                PracticeHit(d,id,id=="strike"?DamageDefOf.Burn:RadiantDamage,amount);
            }
        }
        var victims=map.mapPawns.AllPawnsSpawned.Where(p=>p!=Caster && !p.Dead && (!p.Downed || p==selected && ManualAllowsDowned(p)) &&
            (p==selected || p.HostileTo(Caster)) && !p.Position.Fogged(map) &&
            (area?.Contains(p.Position) ?? (center.InHorDistOf(p.Position,radius) && FieldReaches(center,p.Position,map))))
            .OrderBy(p=>p.Position.DistanceToSquared(center)).ToArray();
        foreach(var enemy in victims){
            if(id=="silence"){
                var c=enemy.GetComp<OriginComp>();
                if(c==null)continue;
                c.ApplySilence(720);
                MoteMaker.ThrowText(enemy.DrawPos,enemy.Map,DisplayText.Get("Silenced"));
            }else{
                bool saved=SpellSaved(id,enemy);
                if(id=="sun" && !saved && !enemy.Downed)enemy.stances.stunner.StunFor(180,Caster);
                int amount=AreaPrayerPower(id);
                int dealt=SaveDamage(enemy,SaveAbility(id),amount,saved);
                if(dealt>0)PrayerHit(enemy,id,id=="strike"?DamageDefOf.Burn:RadiantDamage,dealt,allowDowned:ManualAllowsDowned(enemy));
            }
        }
        return true;
    }
}
