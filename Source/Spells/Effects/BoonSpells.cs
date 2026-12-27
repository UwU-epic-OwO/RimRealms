using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    // Timed benefits live on the beneficiary. The caster owns one concentration link.
    sealed class Benefit:IExposable{
        public string id;
        public bool fromItem;
        public int end,pulse,attack,foreseen,option;
        public Pawn author;
        public IntVec3 anchor;
        public List<Pawn> friends;
        public void ExposeData(){
            Scribe_Values.Look(ref id,"spell");
            Scribe_Values.Look(ref fromItem,"fromItem");
            Scribe_Values.Look(ref option,"rrTransmuteOption");
            Scribe_Values.Look(ref end,"end");
            Scribe_Values.Look(ref pulse,"pulse");
            Scribe_Values.Look(ref attack,"attack");
            if(id=="foresight")Scribe_Values.Look(ref foreseen,"rrForeseen");
            if(id=="meldStone")Scribe_Values.Look(ref anchor,"anchor");
            if(id=="telepathicBond")Scribe_Collections.Look(ref friends,"friends",LookMode.Reference);
            Scribe_References.Look(ref author,"caster");
        }
    }
    List<Benefit> boons;
    List<Pawn> boonRecipients;
    string boonFocus;
    int boonDeadline;
    bool BoonFocused=>boonFocus!=null && boonDeadline>PowerTick;
    string BoonFocusName=>BoonFocused?Pages[DivineIndex(boonFocus)].name:"";
    Pawn boonFoe;
    int boonLight,boonFlame;
    float sharedHarm;
    void ExposeBoons(){
        ExposeSending();
        ExposeTransmutation();
        ExposeWardCover();
        if(Scribe.mode==LoadSaveMode.Saving && boons==null && boonFocus==null && boonFoe==null && sharedHarm<=0)return;
        Scribe_Values.Look(ref sharedHarm,"rrSharedHarm");
        Scribe_References.Look(ref boonFoe,"rrBoonFoe");
        Scribe_Values.Look(ref boonLight,"rrBoonLight");
        Scribe_Values.Look(ref boonFlame,"rrBoonFlame");
        Scribe_Collections.Look(ref boons,"rrBeneficialSpells",LookMode.Deep);
        Scribe_Collections.Look(ref boonRecipients,"rrBlessedAllies",LookMode.Reference);
        Scribe_Values.Look(ref boonFocus,"rrSupportFocus");
        Scribe_Values.Look(ref boonDeadline,"rrSupportUntil");
    }
    bool BenefitActive(Benefit b){
        if(b==null || b.end<=PowerTick || !BoonSpell(b.id))return false;
        if(b.id=="beastSense" && (b.author==null || Caster.Faction!=b.author.Faction || !ScoutReady(Caster)))return false;
        if(b.id=="feignDeath" && !Caster.Downed && Caster.stances?.stunner?.Stunned!=true)return false;
        if(b.id=="meldStone" && (!Caster.Spawned || b.anchor!=Caster.Position))return false;
        if(b.id=="wardBond" && (b.author==null || b.author.Dead || b.author.Destroyed))return false;
        if(b.id is "invisibility" or "sanctuary" or "windWalk" or "disguiseSelf" or "seeming" or "ethereal" or "meldStone" && (Caster.LastAttackTargetTick>b.attack || CastingSpell))return false;
        if(b.fromItem || !BoonConcentration(b.id))return true;
        return Caster.Spawned && b.author?.Spawned==true && b.author.Map==Caster.Map &&
            b.author.GetComp<OriginComp>() is OriginComp source && source.boonFocus==b.id && source.boonDeadline==b.end;
    }
    bool HasBoon(string id){
        if(boons!=null)foreach(var b in boons)if(b?.id==id && BenefitActive(b))return true;
        return false;
    }
    internal bool DivinationHidden=>HasBoon("mindBlank") || sanctumCover>PowerTick || HasBoon("nondetection") || HasBoon("magicAura");
    internal bool FeigningDeath=>HasBoon("feignDeath");
    internal bool HopeBoon=>HasBoon("beacon");
    internal bool BarkskinActive=>HasBoon("barkskin");
    internal bool FearlessBoon=>HasBoon("sending") || HasBoon("magicCircle") || HasBoon("dispelEvil") || HasBoon("heroism") || HasBoon("feast") || HasBoon("protectEvil");
    internal bool FreeMoveBoon=>HasBoon("freedom");
    internal bool BoonInvisible=>Misleading || HasBoon("disguiseSelf") || HasBoon("seeming") || HasBoon("ethereal") || HasBoon("meldStone") || HasBoon("greaterInvis") || HasBoon("invisibility");
    internal bool MindBlankBoon=>hallowCover>PowerTick || HasBoon("mindBlank");
    internal bool PureBoon=>HasBoon("magicCircle") || HasBoon("dispelEvil") || HasBoon("purity") || HasBoon("protectEvil");
    bool SureFootedBoon=>HasBoon("flight") || HasBoon("spiderClimb");
    int NondetectionBonus(int actorId){
        if(actorId<=0 || actorId==Caster.thingIDNumber || !Caster.Spawned || !HasBoon("nondetection"))return 0;
        foreach(var source in Caster.Map.mapPawns.AllPawnsSpawned)
            if(source.thingIDNumber==actorId)return source.HostileTo(Caster)?3:0;
        return 0;
    }
    int BoonSaveBonus=>(HasBoon("foresight")?5:0)+(HasBoon("message")?2:0);
    void EndBoonFocus(){
        if(boonFocus==null)return;
        string prior=boonFocus;
        boonFocus=null;
        boonDeadline=0;
        if(boonRecipients==null)return;
        foreach(var p in boonRecipients){
            var target=p?.GetComp<OriginComp>();
            if(target?.boons==null)continue;
            if(target.boons.RemoveAll(b=>b?.author==Caster && b.id==prior)>0){
                if(prior=="heroism" && target.temporary?.source=="Heroism")target.temporary=null;
                target.Invalidate();
            }
        }
        boonRecipients=null;
    }
    IEnumerable<(string label,int end)> BoonSummary(){
        if(boons==null)yield break;
        foreach(var b in boons)if(BenefitActive(b))
            yield return (Pages[DivineIndex(b.id)].name+(b.id=="enhance"?" · "+(Ability)b.option:b.id=="enlarge"?b.option==1?" · smaller":" · larger":""),b.end);
    }
    bool PhaseDestination(IntVec3 cell){
        // Raid path danger and permitted work areas aren't physical barriers.
        var map=Caster.Map;
        if(!cell.InBounds(map) || SealedArrival(map,cell))return false;
        return HostileAdventurer
            ? cell.Standable(map) && cell.GetEdifice(map)==null && !cell.Fogged(map) &&
              !cell.ContainsStaticFire(map) && cell.GetFirstPawn(map)==null &&
              !cell.GetThingList(map).Exists(t=>t is Building_Trap)
            : SafeCell(cell);
    }
    bool CanPhaseTo(IntVec3 cell)=>Ready && Caster.Spawned && !CastingSpell && !InAntimagic && HasBoon("ethereal") &&
        !DragonRiding.Riding(Caster) && Caster.carryTracker?.CarriedThing==null && cell!=Caster.Position &&
        cell.InBounds(Caster.Map) && Caster.Position.InHorDistOf(cell,8f) && PhaseDestination(cell);
    void PhaseTo(IntVec3 cell){
        if(!CanPhaseTo(cell))return;
        Cue(BattleCue.Refraction);
        DragonRiding.Teleport(Caster,cell);
        Cue(BattleCue.Refraction);
    }
    IEnumerable<CombatAction> BoonCommands(){
        if(HasBoon("ethereal"))yield return new CombatAction{
            Id="phaseStep",Name="Ethereal Step",Kind=TrayKind.Spells,Icon=Pages[DivineIndex("ethereal")].icon,
            Description="Pass through walls to a clear, explored cell within 8 cells. Dismount and put down carried cargo first.",
            CanAuto=false,Use=()=>AimWithCaster(new TargetingParameters{
                canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,
                validator=t=>t.Map==Caster.Map && CanPhaseTo(t.Cell)
            },t=>PhaseTo(t.Cell),onUpdateAction:t=>{
                if(!Caster.Spawned || Find.CurrentMap!=Caster.Map || !HasBoon("ethereal"))Find.Targeter.StopTargeting();
                else GenDraw.DrawRadiusRing(Caster.Position,8);
            })
        };
        if(!BoonFocused)yield break;
        string id=boonFocus;
        if(id=="beastSense" && boonRecipients?.FirstOrDefault() is Pawn scout && scout.Spawned){
            yield return new CombatAction{
                Id="viewScout",Name="View scout",Kind=TrayKind.Spells,Icon=620,CanAuto=false,
                Count=scout.LabelShort,Description="Jump to the animal sharing its senses.",
                Use=()=>{if(boonFocus=="beastSense" && scout.Spawned)CameraJumper.TryJump(scout);}
            };
        }
        yield return new CombatAction{
            Id="endBoon",Name="End "+BoonFocusName,Kind=TrayKind.Spells,Icon=Pages[DivineIndex(id)].icon,
            Count=Remaining(boonDeadline),CanAuto=false,
            Description="Release concentration and end this spell for all recipients. The spell slot remains spent.",
            Use=()=>{if(boonFocus==id)EndBoonFocus();}
        };
    }

    static bool ScoutReady(Pawn p)=>p.Spawned && !p.Downed && !p.Dead && p.Awake() && !p.InMentalState &&
        p.health.capacities.CapableOf(PawnCapacityDefOf.Sight);

    bool BoonTarget(string id,Pawn p){
        if(id=="truthZone" && p?.IsPrisonerOfColony==true)return VisiblePawn(p) && !p.Downed && p.Awake() && !OracleBlocked(p);
        if(id=="sending" && p==Caster)return CanSendRemote();
        if(!Friendly(p) || p.GetComp<OriginComp>() is not OriginComp target)return false;
        if(id is "disguiseSelf" or "thaumaturgy" or "ethereal" or "meldStone" && p!=Caster)return false;
        if(id=="meldStone" && !GenAdj.CardinalDirections.Any(d=>{
            var cell=p.Position+d;
            var wall=cell.InBounds(p.Map)?cell.GetEdifice(p.Map):null;
            return wall!=null && (wall.def.building?.isNaturalRock==true || wall.def.defName=="Wall" &&
                wall.Stuff?.stuffProps?.categories?.Contains(StuffCategoryDefOf.Stony)==true);
        }))return false;
        if(id=="beastSense" && (p==Caster || !p.RaceProps.Animal || !target.IsBeast || !ScoutReady(p)))return false;
        if(id=="feignDeath" && (Unliving(p) || p.InMentalState || p.IsPrisoner || p.stances?.stunner==null))return false;
        if(id=="wardBond" && (p==Caster || HasBoon("wardBond")))return false;
        if(id is "message" or "sending" && p==Caster)return false;
        if(id is "sending" or "dream" or "telepathicBond" && p.needs?.mood==null)return false;
        if(id=="dream" && (p.Awake() || p.Downed))return false;
        if(id=="magicWeapon" && p.equipment?.Primary==null)return false;
        if(id=="shillelagh" && p.equipment?.Primary?.def.IsMeleeWeapon!=true)return false;
        if(id=="aid")return target.TempHP<18;
        return !target.HasBoon(id);
    }
    static int BoonRadius(string id)=>id switch{
        "truthZone"=>5,"findPath" or "waterWalk" or "seeming" or "telepathicBond"=>6,"magicCircle"=>4,
        "aid"=>5,"featherFall" or "globe"=>4,"beacon" or "purity" or "crusader" or "passTrace" or "lifeAura" or "windWalk"=>6,"feast"=>8,_=>0
    };
    void CastBoon(string id,Pawn p,int rank,int itemDuration=0){
        if(id=="truthZone" && p.IsPrisonerOfColony){
            if(!SpellSaved(id,p))ReadThoughts(p);
            return;
        }
        if(id=="sending" && p==Caster){SendRemote();return;}
        bool focus=itemDuration==0 && BoonConcentration(id);
        int end=PowerTick+(itemDuration>0?itemDuration:BoonTicks(id));
        int radius=BoonRadius(id);
        var targets=radius==0?new[]{p}:Caster.Map.mapPawns.AllPawnsSpawned
            .Where(q=>(id!="truthZone" || !q.IsPrisonerOfColony) && BoonTarget(id,q) && InSight(p,q,radius))
            .OrderByDescending(q=>q==p).ThenBy(q=>q.health.summaryHealth.SummaryHealthPercent)
            .ThenBy(q=>q.thingIDNumber).Take(id switch{"telepathicBond"=>8,"waterWalk"=>10,"findPath"=>11,"aid"=>3,"featherFall"=>5,"windWalk"=>11,"feast"=>12,_=>int.MaxValue}).ToArray();
        if(focus){
            EndConcentration();
            boonFocus=id;
            boonDeadline=end;
            boonRecipients=targets.ToList();
        }
        // The primary may be concealed. Let the first visible recipient
        // carry the one sound for the entire cast.
        bool audible=true;
        foreach(var q in targets){
            var t=q.GetComp<OriginComp>();
            bool visible=t.ShowMotion;
            if(id=="aid"){
                if(!t.GrantTemp(18,"Aid",end))continue;
            }
            else{
                (t.boons??=new()).RemoveAll(b=>b?.id==id);
                var benefit=new Benefit{fromItem=itemDuration>0,option=id=="enhance"?enhancePick:id=="enlarge"?sizePick:0,id=id,author=focus || id=="wardBond"?Caster:null,end=end,attack=q.LastAttackTargetTick,anchor=q.Position};
                if(id=="telepathicBond" && q==p)benefit.friends=targets.ToList();
                if(id is "sending" or "dream")ShareJoy(q);
                if(q.MentalState is CombatMind frightened && (id=="sending" || id=="message" && frightened.Fear))frightened.RecoverFromState();
                t.boons.Add(benefit);
                if(id=="feignDeath"){
                    t.CancelCast();
                    t.EndConcentration();
                    if(!q.Downed)q.stances.stunner.StunFor(BoonTicks(id),Caster);
                    t.CancelEnemyAim();
                }
                if(id=="foresight" && visible)t.OpenEyes();
                if(id=="contingency")SaveContingency(t);
                if(id is "disguiseSelf" or "seeming")t.RefreshFormVisual();
                if(id=="feast"){
                    if(q.needs?.food is Need_Food food)food.CurLevelPercentage=1f;
                    t.GrantTemp(30,"Heroes’ Feast",end);
                }
                if(id=="freedom"){
                    t.rootEnd=t.gripEnd=0;
                    t.grappler=null;
                    t.SyncLock();
                }
                if(id is "greaterInvis" or "invisibility" or "disguiseSelf" or "seeming" or "ethereal" or "meldStone")t.CancelEnemyAim();
                if(q.MentalState is CombatMind m)m.CheckEnd();
                t.PulseBoon(benefit);
                t.Invalidate();
            }
            if(visible && id!="foresight"){
                t.BoonArrival(id,rank,q==p?Caster:p,audible,id=="enlarge" && sizePick==1);
                audible=false;
            }
        }
    }
    static void ShareJoy(Pawn p)=>p.needs?.mood?.thoughts?.memories?.TryGainMemory(DefDatabase<ThoughtDef>.GetNamed("RimRealms_SharedJoy"));
    void PulseBoon(Benefit b){
        if(b.id=="beastSense"){
            b.pulse=PowerTick+360;
            Pawn nearest=null;
            int distance=int.MaxValue;
            foreach(var foe in Caster.Map.mapPawns.AllPawnsSpawned){
                if(foe.Downed || foe.Dead || !foe.HostileTo(Caster) || foe.Position.Fogged(Caster.Map))continue;
                int d=foe.Position.DistanceToSquared(Caster.Position);
                if(d>=distance || d>256 || foe.IsPsychologicallyInvisible() ||
                    foe.GetComp<OriginComp>()?.HiddenFromSearch==true || !InSight(Caster,foe,16))continue;
                nearest=foe;
                distance=d;
            }
            if(nearest!=null && Caster.Faction==Faction.OfPlayer)
                MoteMaker.ThrowText(nearest.DrawPos,Caster.Map,DisplayText.Get("Beast Sense")+" · "+nearest.LabelShort);
            return;
        }
        if(b.id=="faithShield"){b.pulse=0;return;}
        if(b.id=="foresight"){
            b.pulse=PowerTick+250;
            if(Caster.Spawned && Caster.Faction==Faction.OfPlayer){
                var next=Prophecy.Scheduled(Caster.Map,PowerTick,b.end-PowerTick,Find.Storyteller.incidentQueue).FirstOrDefault(s=>s.Threat);
                if(next!=null && b.foreseen!=PowerTick+next.wait){
                    b.foreseen=PowerTick+next.wait;
                    Messages.Message(DisplayText.Get($"Foresight · {Caster.LabelShort} foresees {next.Title} · {Prophecy.When(next.wait)}"),Caster,MessageTypeDefOf.CautionInput,false);
                }
            }
            return;
        }
        if(b.friends!=null){
            b.pulse=PowerTick+360;
            var group=b.friends.Where(p=>p?.Spawned==true && p.Map==Caster.Map && p.needs?.mood!=null && p.Faction==Caster.Faction)
                .OrderBy(p=>p.needs.mood.CurLevel).ToArray();
            if(group.Length>1 && group.Last().needs.mood.CurLevel>.7f && group[0].needs.mood.CurLevel<.5f)
                ShareJoy(group[0]);
        }
        if(b.id=="heroism"){
            GrantTemp(8,"Heroism",b.end);
            b.pulse=PowerTick+360;
        }
        // Reuse the quiet healing effect only when a wound actually closes.
        // The opening animation already marks the bearer on the initial pulse.
        bool opening=b.pulse==0;
        if(b.id=="lifeAura"){
            b.pulse=PowerTick+180;
            if(Caster.Downed && HealWounds(Caster,4) && !opening)
                SpellBursts.RestoreAt(Caster,b.id,audible:false);
        }
        if(b.id=="antilife"){
            b.pulse=PowerTick+180;
            foreach(var foe in PrayerEnemies(Caster,2))
                if(foe.RaceProps.IsFlesh && !Unliving(foe) && foe.Position.AdjacentTo8WayOrInside(Caster.Position) &&
                    foe.GetComp<OriginComp>() is OriginComp enemy)ApplyBlow(enemy,"Push");
        }
        if(b.id!="vitalityAura")return;
        b.pulse=PowerTick+180;
        Pawn patient=Caster.Map.mapPawns.AllPawnsSpawned.Where(q=>Friendly(q) && InSight(Caster,q,5) && WorstWound(q)!=null)
            .OrderBy(q=>q.health.summaryHealth.SummaryHealthPercent).ThenBy(q=>q.thingIDNumber).FirstOrDefault();
        if(patient!=null && HealWounds(patient,6) && (!opening || patient!=Caster))
            SpellBursts.RestoreAt(patient,b.id,Caster,audible:false);
    }
    void TickBoons(){
        if(Caster.ParentHolder is PawnFlyer)return;
        if(sharedHarm>0 && Caster.Spawned && !Caster.Dead){
            float amount=sharedHarm;
            sharedHarm=0;
            SpellHit(Caster,"psiStrike",new DamageInfo(DamageDefOf.Blunt,amount,1,-1,Caster));
            if(Caster.Dead || !Caster.Spawned)return;
        }
        if(boonFoe!=null || boonLight!=0 || boonFlame!=0){
            var foe=boonFoe;
            boonFoe=null;
            if(foe?.Spawned==true && Caster.Spawned && Caster.Map==foe.Map && foe.HostileTo(Caster)){
                if(boonFlame>0)PrayerHit(foe,"fireShield",DamageDefOf.Burn,boonFlame);
                if(boonLight>0)PrayerHit(foe,"pledgedStrike",RadiantDamage,boonLight);
            }
            boonLight=boonFlame=0;
        }
        if(boonFocus!=null){
            if(!BoonFocused || !LineageReady || boonRecipients==null || !boonRecipients.Any(p=>p?.ParentHolder is PawnFlyer && p.MapHeld==Caster.Map || p?.Spawned==true &&
                !p.Dead && p.Map==Caster.Map && p.GetComp<OriginComp>()?.HasBoon(boonFocus)==true))EndBoonFocus();
        }
        if(boons==null)return;
        for(int i=boons.Count-1;i>=0;i--){
            var b=boons[i];
            if(!BenefitActive(b)){
                if(b?.id=="heroism" && temporary?.source=="Heroism")temporary=null;
                boons.RemoveAt(i);
                if(b?.id is "disguiseSelf" or "seeming")RefreshFormVisual();
                Invalidate();
            }
            else if(b.pulse>0 && b.pulse<=PowerTick)PulseBoon(b);
        }
        if(boons.Count==0)boons=null;
    }

    internal double BoonFactor(string stat,StatNotes notes=null){
        if(boons==null)return 1;
        double result=1;
        foreach(var b in boons){
            if(!BenefitActive(b))continue;
            double value=(b.id,stat) switch{
                ("disk","CarryingCapacity")=>3,
                ("findPath","PawnTrapSpringChance")=>0,
                ("findPath","MoveSpeed")=>1.4,
                ("truthZone","NegotiationAbility")=>1.5,
                ("truthZone","TradePriceImprovement")=>1.2,
                ("waterWalk","MoveSpeed") when Caster.Spawned && Caster.Position.GetTerrain(Caster.Map).IsWater=>3,
                ("dream","RestRateMultiplier") when !Caster.Awake()=>2,
                ("ethereal","MoveSpeed")=>2,
                ("ethereal","PawnTrapSpringChance")=>0,
                ("thaumaturgy","SocialImpact")=>2,
                ("thaumaturgy","ArrestSuccessChance")=>1.5,
                ("shillelagh","MeleeDamageFactor") when Caster.equipment?.Primary?.def.IsMeleeWeapon==true=>1.25,
                ("shillelagh","MeleeHitChance") when Caster.equipment?.Primary?.def.IsMeleeWeapon==true=>1.2,
                ("expeditious" or "flight","MoveSpeed")=>2,
                ("featherFall","StaggerDurationFactor")=>.25,
                ("featherFall" or "flight" or "windWalk","PawnTrapSpringChance")=>0,
                ("enlarge","CarryingCapacity")=>b.option==1?.5:2,
                ("enlarge","MeleeDodgeChance") when b.option==1=>1.5,
                ("enlarge","MeleeDamageFactor")=>b.option==1?.75:1.4,
                ("enlarge","MoveSpeed")=>b.option==1?1.4:.85,
                ("passTrace","HuntingStealth")=>2,
                ("passTrace","PawnTrapSpringChance")=>.5,
                ("passTrace","FilthRate")=>0,
                ("spiderClimb","MoveSpeed")=>1.3,
                ("glibness","NegotiationAbility" or "SocialImpact" or "ArrestSuccessChance")=>2,
                ("foresight","ShootingAccuracyPawn" or "MeleeHitChance")=>1.35,
                ("windWalk","MoveSpeed")=>3,
                ("levitate","MoveSpeed")=>.5,
                ("bladeWard","IncomingDamageFactor")=>.85,
                ("bladeWard" or "barkskin","StaggerDurationFactor")=>.5,
                ("longstrider","MoveSpeed")=>1.3,
                ("jump","MoveSpeed")=>1.75,
                ("jump","PawnTrapSpringChance")=>.25,
                ("enhance",_)=>Enhanced(b.option,stat),
                ("magicWeapon","MeleeDamageFactor") when Caster.equipment?.Primary!=null=>1.3,
                ("magicWeapon","AimingDelayFactor") when Caster.equipment?.Primary!=null=>.75,
                ("beacon","InjuryHealingFactor")=>2,
                ("crusader","MeleeDamageFactor")=>1.25,
                ("crusader","RangedCooldownFactor")=>.8,
                ("freedom","MoveSpeed")=>1.25,
                ("purity","ImmunityGainSpeed")=>2,
                _=>1
            };
            result*=value;
            if(notes!=null && value!=1 && DivineIndex(b.id) is int i && i>=0)notes.Multiply(Pages[i].name,value);
        }
        return result;
    }
    Benefit BenefitFor(string id)=>boons?.FirstOrDefault(b=>b.id==id && BenefitActive(b));
    void BoonImpact(ref DamageInfo hit,ref bool absorbed){
        if(absorbed || !Caster.Spawned || hit.Amount<=0 || !hit.Def.ExternalViolenceFor(Caster))return;
        var enemy=hit.Instigator as Pawn;
        var source=enemy?.GetComp<OriginComp>();
        if(HasBoon("sphereWard") || source?.HasBoon("sphereWard")==true || HasBoon("ethereal") || HasBoon("meldStone")){
            hit.SetAmount(0);
            absorbed=true;
            Cue(BattleCue.Block);
            return;
        }
        if(enemy==null || !enemy.Spawned || enemy.Map!=Caster.Map || !enemy.HostileTo(Caster))return;
        if(windCover>PowerTick && hit.Def.isRanged)hit.SetAmount(hit.Amount*.5f);
        if(boons==null && source?.boons==null)return;
        bool melee=!hit.Def.isRanged && !hit.Def.isExplosive && enemy.Position.AdjacentTo8WayOrInside(Caster.Position) &&
            !TypedResistance.IsSpellImpact(Caster,hit) && hit.Def.armorCategory!=null;
        if(boons!=null){
            if(HasBoon("sanctuary"))hit.SetAmount(hit.Amount*.25f);
            if(HasBoon("protectEvil") && WardedFoe(enemy) || HasBoon("magicCircle") && WardedFoe(enemy,true))
                hit.SetAmount(hit.Amount*.5f);
            bool direct=!hit.Def.isExplosive && DirectImpact(hit);
            var blink=BenefitFor("blinkWard");
            bool phase=direct && blink!=null && blink.pulse<=PowerTick && hit.Amount>=10;
            if(melee && HasBoon("levitate") || phase){
                if(phase)blink.pulse=PowerTick+360;
                hit.SetAmount(0);absorbed=true;
                Cue(BattleCue.Dash);
                return;
            }
            if(direct && hit.Amount>=8 && hit.Def.armorCategory?.defName is "Sharp" or "Blunt" &&
               !TypedResistance.IsSpellImpact(Caster,hit) && BenefitFor("faithShield") is Benefit faith && faith.pulse<=PowerTick){
                int mod=faith.author.GetComp<OriginComp>()?.SpellCastingMod("faithShield")??0;
                faith.pulse=PowerTick+360;
                hit.SetAmount(Math.Max(0,hit.Amount-10-2*Math.Max(0,mod)));
                Cue(BattleCue.Block);
                if(hit.Amount<=0){absorbed=true;return;}
            }
            if(BenefitFor("wardBond")?.author is Pawn partner && partner.Spawned && partner.Map==Caster.Map &&
                partner.Position.InHorDistOf(Caster.Position,12) && partner.Faction==Caster.Faction &&
                partner.GetComp<OriginComp>() is OriginComp other && !other.HasBoon("sphereWard") && !other.HasBoon("ethereal") && !other.HasBoon("meldStone")){
                hit.SetAmount(hit.Amount*.5f);
                other.sharedHarm+=hit.Amount;
            }
            if(MeetsSafeguard(hit) && BenefitFor("contingency") is Benefit safeguard){
                safeguard.end=PowerTick;
                FireSafeguard();
                Cue(BattleCue.Guard);
            }
            if(melee && BenefitFor("fireShield") is Benefit shield && shield.pulse<=PowerTick && boonFoe==null){
                shield.pulse=PowerTick+60;
                boonFoe=enemy;
                boonFlame=12;
            }
        }
        if(source?.boons==null || hit.Weapon?.IsWeapon!=true || TypedResistance.IsSpellImpact(Caster,hit) ||
            source.boonFoe!=null && source.boonFoe!=Caster)return;
        if(source.BenefitFor("divineFavor") is Benefit favor && favor.pulse<=PowerTick){
            favor.pulse=PowerTick+60;
            source.boonFoe=Caster;
            source.boonLight+=6;
        }
        if(source.BenefitFor("trueStrike") is Benefit strike){
            strike.end=PowerTick;
            source.boonFoe=Caster;
            source.boonLight+=10;
        }
    }
    void BoonResists(ref Protections result){
        if(boons==null)return;
        foreach(var b in boons){
            if(!BenefitActive(b))continue;
            D types=b.id switch{
                "resistance" or "globe"=>D.Spell,
                "lifeAura"=>D.Necrotic,
                "feignDeath"=>D.Bludgeoning|D.Piercing|D.Slashing|D.Acid|D.Cold|D.Fire|D.Force|D.Lightning|D.Necrotic|D.Poison|D.Radiant|D.Thunder,
                "dispelEvil"=>D.Necrotic|D.Psychic,
                "fireShield"=>D.Cold,
                "energyWard"=>D.Acid|D.Cold|D.Fire|D.Lightning|D.Thunder,
                "stoneskin"=>D.Bludgeoning|D.Piercing|D.Slashing,
                "purity" or "feast"=>D.Poison,
                "mindBlank"=>D.Psychic,
                _=>D.Unknown
            };
            if(types!=D.Unknown)result.Grant(types,Pages[DivineIndex(b.id)].name,b.id is "mindBlank" or "feast" or "globe",
                result.lines==null?null:Remaining(b.end));
        }
    }
}
