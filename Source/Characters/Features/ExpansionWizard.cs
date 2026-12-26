using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    bool School(string sub,int level=3)=>PathIs(C.Wizard,level,sub);
    string SavantSchool=>build?.Subclass(C.Wizard) switch{
        "Conjurer"=>"Conjuration","Enchanter"=>"Enchantment","Necromancer"=>"Necromancy",
        "Transmuter"=>"Transmutation",var sub=>sub
    };

    int songUntil,weaveUntil,stoneReady;
    bool splitSpirit=true,instinct=true,songDefense;
    D stone;
    static readonly D[] stones={D.Unknown,D.Acid,D.Cold,D.Fire,D.Lightning,D.Poison,D.Thunder};
    static string StoneName(D d)=>d==D.Unknown?"Movement":d.ToString();
    void ExposeExpansionWizard(){
        Scribe_Values.Look(ref songUntil,"rrSongUntil");
        Scribe_Values.Look(ref weaveUntil,"rrWeaveUntil");
        Scribe_Values.Look(ref stoneReady,"rrStoneReady");
        Scribe_Values.Look(ref splitSpirit,"rrSplitSpirit",true);
        Scribe_Values.Look(ref instinct,"rrInstinctiveCharm",true);
        Scribe_Values.Look(ref songDefense,"rrSongDefense");
        Scribe_Values.Look(ref stone,"rrWizardStone");
    }
    bool SingerGear=>Caster.equipment?.Primary?.def.IsMeleeWeapon==true && !TorsoArmor && !PhysicalShield;
    bool Singing=>songUntil>PowerTick && School("Bladesinger") && !LostTraining && SingerGear;
    void TickExpansionWizard(){
        if(songUntil!=0 && (!Singing || Caster.Downed)){
            songUntil=weaveUntil=0;
            Invalidate();
        }
    }
    bool StartSong(){
        if(!Ready || CastingSpell || InAntimagic || !School("Bladesinger") || !SingerGear || Singing || !SpendCharge("xwSong",Proficiency))return false;
        songUntil=PowerTick+1800;
        Invalidate();
        SpellBursts.AccentAt(Signature.BladeSong,Caster);
        return true;
    }
    float WizardFactor(string stat){
        if(stat=="MoveSpeed" && stone==D.Unknown && School("Transmuter") && !LostTraining)return 1.3f;
        if(stat is "MoveSpeed" or "MeleeHitChance" && Singing)return stat=="MoveSpeed"?1.35f:1.25f;
        return 1f;
    }
    void SongStrike(ref DamageInfo hit){
        if(!Singing)return;
        int bonus=Wizard>=14?2*Math.Max(1,SaveMod(Ability.INT)):0;
        if(weaveUntil>PowerTick){bonus+=10;weaveUntil=0;}
        if(bonus>0)hit.SetAmount(hit.Amount+bonus);
    }
    void WizardReaction(ref DamageInfo hit,ref bool absorbed){
        if(!Ready || AutoPaused || reactionUntil>PowerTick || !DirectImpact(hit) || hit.Instigator is not Pawn enemy ||
            !enemy.HostileTo(Caster) || InAntimagic)return;
        if(hit.Amount>=18 && songDefense && Singing && Wizard>=10 && !CastingSpell){
            for(int r=1;r<=9;r++)if(SlotsLeft(r)>0){
                PaySlot(r);
                reactionUntil=PowerTick+360;
                hit.SetAmount(Math.Max(0,hit.Amount-10*r));
                absorbed=hit.Amount<=0;
                SpellBursts.AccentAt(Signature.BladeSong,Caster);
                return;
            }
        }
        if(hit.Amount>=12 && instinct && School("Enchanter",10) && CanGaze(enemy,12) && SpendCharge("xwCharm",1)){
            reactionUntil=PowerTick+360;
            if(CharmAttacker(enemy,180,"Instinctive Charm")){
                hit.SetAmount(0);absorbed=true;SpellBursts.AccentAt(Signature.Charm,enemy,Caster);
            }
        }
    }
    bool CanGaze(Pawn p,int range)=>MartialEnemy(p,range) && !p.IsPrisoner && !p.InMentalState &&
        p.GetComp<OriginComp>()?.CanInfluence(false)==true;
    bool CharmAttacker(Pawn p,int ticks,string name)=>p.GetComp<OriginComp>().AffectMind(Caster,false,ticks,
        8+Proficiency+SaveMod(Ability.INT),name);
    bool WizardGaze(Pawn p){
        if(!Ready || CastingSpell || InAntimagic || !School("Enchanter") || !CanGaze(p,5) || !SpendCharge("xwGaze",2))return false;
        bool charmed=CharmAttacker(p,Wizard>=14?720:360,"Hypnotic Gaze");
        SpellBursts.AccentAt(charmed?Signature.Charm:Signature.Mind,p,Caster);
        return true;
    }
    bool Enchants(string id)=>School("Enchanter",6) && Pages[DivineIndex(id)].school=="Enchantment";
    Pawn[] SplitControl(string id,Pawn target){
        if(id=="modifyMemory" || !Enchants(id) || !target.HostileTo(Caster))return new[]{target};
        var next=PrayerEnemies(target,4).Where(p=>p!=target && !p.IsPrisoner && VisibleSecondary(p) && ControlTarget(id,p) &&
            InSight(Caster,p,36)).OrderBy(p=>p.Position.DistanceToSquared(target.Position)).FirstOrDefault();
        return next==null?new[]{target}:new[]{target,next};
    }
    bool CanTranspose(LocalTargetInfo t){
        if(!Ready || !School("Conjurer") || CastingSpell || InAntimagic || Charges("xwStep",2)==0 ||
            !t.IsValid || t.HasThing && (!t.Thing.Spawned || t.Thing.Map!=Caster.Map))return false;
        var cell=t.Cell;var map=Caster.Map;
        if(!cell.InBounds(map) || !Caster.Position.InHorDistOf(cell,Wizard>=6?24:12) || cell==Caster.Position ||
            cell.Fogged(map) || !cell.Standable(map) || cell.ContainsStaticFire(map) || SealedArrival(map,cell) ||
            !GenSight.LineOfSight(Caster.Position,cell,map,true))return false;
        if(t.Pawn is not Pawn p)return cell.GetFirstPawn(map)==null;
        return Friendly(p) && !p.IsPrisoner && !p.InMentalState && !p.Downed && !DragonRiding.Occupied(p) &&
            !DragonRiding.Riding(p) && !DragonRiding.Riding(Caster) && !Caster.Position.ContainsStaticFire(map) &&
            !SealedArrival(map,Caster.Position) && Caster.Position.Standable(map);
    }
    void Transpose(LocalTargetInfo t){
        if(!CanTranspose(t) || !SpendCharge("xwStep",2))return;
        var from=Caster.Position;var to=t.Cell;
        TravelBySpell("xwStep",Caster,to);
        if(t.Pawn!=null)TravelBySpell("xwStep",t.Pawn,from,false);
    }

    void ReinforceSpirit(SummonedPawn first){
        if(!School("Conjurer",6) || !IsSpirit(first.SpiritId))return;
        first.GetComp<OriginComp>()?.GrantTemp(30,"Distant Transposition",PowerTick+SlotDay);
        if(!splitSpirit || AutoPaused || Wizard<14 || Charges("xwSplit",1)==0)return;
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(first).FirstOrDefault(c=>c.InBounds(map) && !c.Fogged(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null && !c.ContainsStaticFire(map) && GenSight.LineOfSight(first.Position,c,map,true),IntVec3.Invalid);
        if(!cell.IsValid || !SpendCharge("xwSplit",1))return;
        var echo=SummonedPawn.BindSpirit(Caster,first.SpiritId,cell,audible:false);
        echo.ShortEcho(PowerTick+2500);
        spiritsBound.Add(echo);
    }
    internal bool OwnsBoundSpirit(SummonedPawn p)=>spiritsBound?.Contains(p)==true;
    internal void DeathBurst(SummonedPawn dead){
        if(!School("Necromancer",14) || !dead.Spawned || dead.Faction!=Caster.Faction || Caster.Dead)return;
        var foes=dead.Map.mapPawns.AllPawnsSpawned.Where(p=>p!=dead && !p.Dead && !p.Downed &&
            p.HostileTo(dead) && InSight(dead,p,4)).ToArray();
        foreach(var p in foes)if(p.Spawned && !p.Dead)PrayerHit(p,"mercyHarm",NecroticDamage,24);
    }
    bool CanHarvest(Pawn p)=>p is SummonedPawn servant && servant.BoundMaster==Caster && p.Spawned && !p.Dead &&
        Caster.Spawned && p.Map==Caster.Map && p.Faction==Caster.Faction && InSight(Caster,p,12) && WorstWound(Caster)!=null;
    void WizardRelease(string id,int rank){
        if(Wizard<3)return;
        if(Singing && Wizard>=6)weaveUntil=PowerTick+360;
        if(rank<=0)return;
        int index=SpellLists.Index(id);
        if(index<0 || Pages[index].school!=SavantSchool)return;
        if(School("Transmuter",6))GrantTemp(12,"Mutable Form",PowerTick+1800);
        if(School("Enchanter",10))RestoreCharge("xwCharm",1);
        if(School("Necromancer") && Caster.Spawned){
            foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction).Where(p=>
                !p.Dead && InSight(Caster,p,12) && (p is SummonedPawn {BoundMaster:not null} || Creatures.Of(p).JoeUndead)).ToArray())
                RestoreInjuries(p,5*rank,true);
        }
    }
    string WizardSchoolGift(string id,int rank,bool spend){
        string gift=id switch{
            "animate" when rank==3 && School("Necromancer",6)=>"Undead Thralls",
            "alterSelf" when rank==2 && School("Transmuter",6)=>"Mutable Form",
            "poly" when rank==4 && School("Transmuter",10)=>"Shapechanger",
            _=>null};
        if(gift==null || Charges("xw"+id,1)==0)return null;
        if(spend)SpendCharge("xw"+id,1);
        return gift;
    }

    void ChooseStone(){
        Find.WindowStack.Add(ChoiceMenu.Create(stones.Select(d=>new FloatMenuOption(
            (stone==d?"✓ ":"")+DisplayText.Get(StoneName(d)),()=>{
                if(!Ready || !School("Transmuter") || stone==d || stoneReady>PowerTick || CastingSpell)return;
                stone=d;
                stoneReady=Wizard>=10?0:PowerTick+360;
                Invalidate();
                SpellBursts.AccentAt(Signature.Stone,Caster);
            })).ToList(),"Transmuter’s Stone"));
    }
    IEnumerable<CombatAction> ExpansionWizardActions(){
        if(Wizard<3)yield break;
        string sub=build.Subclass(C.Wizard);
        string busy=!Ready || CastingSpell?"Finish current action":InAntimagic?"Inside an antimagic field":null;
        CombatAction Power(string id,string name,int icon,Action use,int max=0,string problem=null){
            var f=ClassCatalog.For(C.Wizard,sub).First(x=>x.Name==name && x.Subclass==sub);
            return new CombatAction{Id=id,Name=name,Kind=TrayKind.Martial,Icon=icon,CanAuto=false,Use=use,
                Description=DisplayText.Get(id switch{
                    "xwStep" when Wizard>=6=>"Teleport up to 24 cells in sight or swap with a willing ally. Two uses per day.",
                    "xwGaze" when Wizard>=14=>"Charm a hostile creature within 5 cells for 12 seconds on a failed Wisdom save. Two uses per day.",
                    "xwStone" when Wizard>=10=>"Gain Constitution save proficiency. Choose 30% faster movement or one damage resistance. Switch instantly.",
                    _=>f.Description
                })+(max>0?" "+ChargeForecast(id):""),
                Count=max>0?$"{Charges(id,max)}/{max}":"Ready",Disabled=busy??problem??(max>0 && Charges(id,max)==0?"Already used":null)};
        }
        CombatAction Switch(string id,string name,bool on,Action use,bool reaction){
            var a=Power(id,name,FeatureArt.Armor,use);
            a.Kind=reaction?TrayKind.Reactions:TrayKind.Martial;
            a.Toggle=true;a.Disabled=null;a.Count=on?"On":"Off";
            if(id!="xwDefense")a.Count+=" · "+Charges(id,1)+"/1";
            return a;
        }
        void Pick(Func<Pawn,bool> valid,Action<Pawn> use)=>Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetPawns=true,canTargetSelf=true,canTargetBuildings=false,validator=t=>valid(t.Thing as Pawn)
        },t=>{if(Ready && !CastingSpell && !InAntimagic && School(sub) && valid(t.Pawn))use(t.Pawn);});
        switch(sub){
            case "Conjurer":
                yield return Power("xwStep","Benign Transposition",FeatureArt.Haste,()=>Find.Targeter.BeginTargeting(
                    new TargetingParameters{canTargetLocations=true,canTargetPawns=true,canTargetBuildings=false,
                        validator=t=>t.Map==Caster.Map && CanTranspose(t.Thing!=null?new LocalTargetInfo(t.Thing):new LocalTargetInfo(t.Cell))},
                    Transpose,highlightAction:null,targetValidator:null,onUpdateAction:t=>{
                        if(!Caster.Spawned || Find.CurrentMap!=Caster.Map)Find.Targeter.StopTargeting();
                        else GenDraw.DrawRadiusRing(Caster.Position,Wizard>=6?24:12);
                    }),2);
                if(Wizard>=14)yield return Switch("xwSplit","Splintered Summons",splitSpirit,()=>splitSpirit=!splitSpirit,false);
                break;
            case "Enchanter":
                yield return Power("xwGaze","Hypnotic Gaze",FeatureArt.Book,()=>Pick(p=>CanGaze(p,5),p=>WizardGaze(p)),2);
                if(Wizard>=10)yield return Switch("xwCharm","Instinctive Charm",instinct,()=>instinct=!instinct,true);
                break;
            case "Necromancer":
                if(Wizard>=10)yield return Power("xwHarvest","Harvest Undead",FeatureArt.Recovery,()=>Pick(CanHarvest,p=>{
                    if(HealWounds(Caster,40))((SummonedPawn)p).Dissolve();
                }),problem:WorstWound(Caster)==null?"No fresh injuries":!Caster.Spawned ||
                    !Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction).Any(CanHarvest)?"No eligible thrall":null);
                break;
            case "Transmuter":
                var tune=Power("xwStone","Transmuter’s Stone",FeatureArt.Armor,ChooseStone,problem:stoneReady>PowerTick?"Recovering":null);
                tune.Count=stoneReady>PowerTick?Remaining(stoneReady):StoneName(stone);
                yield return tune;
                if(Wizard>=14)yield return Power("xwMend","Master Transmuter",FeatureArt.Recovery,()=>Pick(
                    p=>Friendly(p) && InSight(Caster,p,6) && Creatures.Of(p).LivingBody && WorstWound(p)!=null,
                    p=>{
                        if(Charges("xwMend",1)<=0 || !HealWounds(p,80))return;
                        SpendCharge("xwMend",1);
                        SpellBursts.RestoreAt(p,"xwMend",Caster);
                    }),1);
                break;
            case "Bladesinger":
                var song=Power("xwSong","Bladesong",FeatureArt.Attack,()=>StartSong(),Proficiency,
                    !SingerGear?"Requires a melee weapon, no torso armor and no physical shield.":Singing?"Active":null);
                song.CanAuto=true;song.CanReserve=true;song.Policy=TalentPolicy("xwSong");
                if(Singing)song.Count=Remaining(songUntil);
                yield return song;
                if(Wizard>=10)yield return Switch("xwDefense","Song of Defense",songDefense,()=>songDefense=!songDefense,true);
                break;
        }
    }
}

public sealed partial class ReposeComp
{
    internal Pawn BoundCaster=>Bound?master:null;
}

public sealed partial class SummonedPawn
{
    internal Pawn BoundMaster=>anchor?.GetComp<ReposeComp>()?.BoundCaster;
    internal void ShortEcho(int end)=>expires=end;
    bool bursting;
    void OnBoundDeath(){
        if(bursting || dissolving || !Spawned || Destroyed)return;
        bursting=true;
        BoundMaster?.GetComp<OriginComp>()?.DeathBurst(this);
    }
}
