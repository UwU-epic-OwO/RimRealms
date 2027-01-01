using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    int blessEnd, holyEnd, deathEnd, nextTriage;
    Dictionary<string,int> divineReady;
    int BlessBonus=>blessEnd>PowerTick?3:0;
    static int DivineIndex(string id)
    {
        int i=id==null?-1:SpellLists.Index(id);
        return i>=ArcanePages?i:-1;
    }
    void ExposeDivine()
    {
        ExposeFormFocus();
        ExposeMending();
        ExposeFields();
        ExposeSaves();
        Scribe_Values.Look(ref poisonWardEnd,"rdPoisonWard");
        ExposePrayers();
        Scribe_Values.Look(ref blessEnd,"rdBless");
        Scribe_Values.Look(ref holyEnd,"rdHoly");
        Scribe_Values.Look(ref deathEnd,"rdDeathWard");
        if(Scribe.mode!=LoadSaveMode.Saving || divineReady!=null)
            Scribe_Collections.Look(ref divineReady,"rdDivineReady",LookMode.Value,LookMode.Value);
    }
    void TickDivine(int delta)
    {
        if(trickEnd>0 && trickEnd<=PowerTick){
            if(trickAuthor?.GetComp<OriginComp>() is OriginComp source && source.trickTarget==Caster)source.trickTarget=null;
            trickEnd=0;
            trickAuthor=null;
            Invalidate();
        }
        if(formFocus!=null)TickFormFocus();
        if(regenerationTicks>0)TickMending(delta);
        if(focusField!=null || greaseField!=null)TickFields();
        if(held!=null || twinHeld!=null)TickHold();
        if((wordEnd|weakenNext)!=0)TickWeakness();
        if(poisonWardEnd!=0 && poisonWardEnd<=PowerTick){
            poisonWardEnd=0;
            StatDefOf.ToxicResistance.Worker.ClearCacheForThing(Caster);
        }
        if((guidanceUntil|spiritsLeft|bladesLeft|weaponLeft)!=0)TickPrayers(delta);
        if((blessEnd|holyEnd|deathEnd)==0)return;
        int now=PowerTick;
        if(blessEnd!=0 && blessEnd<=now){blessEnd=0;Invalidate();}
        if(holyEnd<=now)holyEnd=0;
        if(deathEnd<=now)deathEnd=0;
        if(Caster.Spawned && !Caster.Dead && (now+Caster.thingIDNumber)%120==0)
            CombatFeedback.Play(BattleCue.Grace,Caster.DrawPos,Caster.Map,false);
    }
    void DivineGuard(ref DamageInfo hit,ref bool absorbed)
    {
        if(hit.Amount<=0 || (deathEnd|holyEnd)==0 || !hit.Def.ExternalViolenceFor(Caster))return;
        if(holyEnd>PowerTick)hit.SetAmount(hit.Amount*.5f);
    }
    int SacredPower=>Math.Max(1,12*(Build.Level>=17?4:Build.Level>=11?3:Build.Level>=5?2:1)
        +SpellCastingMod("sacred"));
    static int TargetRadius(string id)=>id switch{
        _ when AreaPrayer(id)=>PrayerRadius(id),"lifePrayer"=>6,
        _ when ControlSpell(id)=>ControlRadius(id),_ when BoonSpell(id)=>BoonRadius(id),_=>0};
    static int Radius(string id)=>id switch{"bless"=>5,"massWord" or "massCure"=>6,"holyAura"=>9,"massHeal"=>16,_=>0};
    static int Limit(string id)=>id switch{"bless"=>3,"massWord" or "massCure"=>6,_=>int.MaxValue};
    static DamageDef RadiantDamage=>DefDatabase<DamageDef>.GetNamed("Beam");
    static float Reach(string id)=>id switch{"cure" or "regenerate" or "deathWard" or "antidote" or "restore" or "greater"=>1.5f,"spare"=>6,"sacred"=>24,_=>18};
    static bool AutomaticPrayer(string id)=>id is "rebuke" or "magicalSilence" or "word" or "cure" or "spare" or "heal" or "massWord" || AutoOffense(id) || AutoDefense(id);
    string DivineProblem(string id,int rank,bool releasing,bool automatic)
    {
        int i=DivineIndex(id);
        if(!AvailablePage(i) || (Pages[i].rank!=rank && !((id is "daggers" or "shadowCreation" || Blast(id) || StrikeSpell(id) && StrikeUpcast(id)) && rank>Pages[i].rank && rank<=9) && !(rank==0 && OptionalRitual(id))) || !Prepared(id))return "Prepare this spell first";
        if(id=="fabricate" && Caster.Drafted)return "Undraft to work at a bench";
        if(id=="fabricate" && Fabricating)return "Finish the enchanted bill at "+fabricationTable.LabelShort+" · "+Remaining(fabricationUntil);
        if(!releasing && WeaponStrike(id) && Primed)return "Already active";
        if(id=="weather" && !SkyWard.Options(Caster.Map).Any())return "No suitable weather for this map";
        if(id=="magicalSilence" && reactionUntil>PowerTick)return "Reactions in "+Remaining(reactionUntil);
        if(id=="rebuke" && !RebukeReady)return "Requires a recent attacker within 18 cells and a free reaction";
        if(!releasing && CastingSpell)return "Already casting";
        if(divineReady!=null && divineReady.TryGetValue(id,out int end) && end>PowerTick)return "Ready in "+Remaining(end);
        if(IsSpirit(id) && Spirit(id)!=null)return "This spirit already serves you";
        if(id=="earth" && HasEarth)return "An earth elemental already serves you";
        if(id=="fey" && HasFey)return "A woodland spirit already serves you";
        if(id=="familiar" && HasFamiliar)return "Already bonded";
        if(id=="unseen" && HasServant)return "Already serving this caster";
        if(MaterialProblem(id) is string shortfall)return shortfall;
        if(rank>0 && !Ritual(id,rank) && GiftCast(id,rank,false)==null && !PactAvailable(id,rank) && Capacity(rank)<=SharedUnavailable(rank))return $"Requires a rank {rank} slot";
        return (id is "magicJar" or "rebuke" or "createUndead" || ZoneSpell(id) || Blast(id) || StrikeSpell(id) || (ControlSpell(id) && id is not ("modifyMemory" or "sequester")) || id is "pwk" or "pws" or "hold" or "steel" or "daggers" or "tentacles" or "cloudkill" or "sacred" or "guiding" or "inflict" or "strike" or "sun" or "flare" or "blade" or "weapon" or "spirits" || GraveSpell(id) && id!="falseLife") && Caster.WorkTagIsDisabled(WorkTags.Violent)?"Incapable of violence":null;
    }
    bool Friendly(Pawn p)=>p!=null && p.Spawned && !p.Dead && p.Map==Caster.Map && p.Faction==Caster.Faction &&
        !p.HostileTo(Caster) && p.RaceProps.IsFlesh && RimDndMod.Included(p) && !p.Position.Fogged(p.Map);
    static bool InSight(Pawn from,Pawn to,float range)=>from.Position==to.Position ||
        from.Position.InHorDistOf(to.Position,range) && GenSight.LineOfSight(from.Position,to.Position,from.Map,true);
    bool Eligible(string id,Pawn p)
    {
        var c=p.GetComp<OriginComp>();
        if(Medical(id) && !Creatures.Of(p).CanHeal)return false;
        return id switch{
            "restore" or "greater"=>p.health.hediffSet.hediffs.Any(h=>Remedy(id,h)),
            "antidote"=>c!=null && (!c.PoisonWard || p.health.hediffSet.hediffs.Any(h=>Remedy(id,h))),
            "bless"=>c!=null && c.blessEnd<=PowerTick,
            "deathWard"=>c!=null && c.deathEnd<=PowerTick,
            "holyAura"=>c!=null && c.holyEnd<=PowerTick,
            _=>CanMend(id,p)
        };
    }
    bool DivineTarget(string id,Pawn p,bool automatic)=>DivineCandidate(id,p,automatic) && InCastPosition(id,p);
    TargetingParameters PrayerTargets(string id)=>new(){
        canTargetSelf=true,canTargetPawns=true,canTargetAnimals=true,canTargetBuildings=PracticeSpell(id),
        mapObjectTargetsMustBeAutoAttackable=false,
        canTargetLocations=AreaPrayer(id),
        validator=t=>t.HasThing?ManualTarget(id,t.Thing):AreaPrayer(id) && t.Map==Caster.Map && GroundTarget(id,t.Cell)
    };
    void AimPrayer(string id,int rank){
        if(Inscription(id)){Inscribe(id,rank);return;}
        if(StrikeGroundCast(id)){AimAttackSpell(id,rank);return;}
        if(AimTransmutation(id,rank) || AimMindChoice(id,rank))return;
        if(ControlGroundCast(id)){AimControlAtPoint(id,rank);return;}
        if(AimSpecialStrike(id,rank))return;
        if(id is "modifyMemory" or "command" or "suggestion" or "massSuggestion"){AimDirective(id,rank);return;}
        if(id=="animalShapes"){
            ChooseForm("animalShapes",animal=>{if(!CastingSpell){animalForm=animal;AimSpell(id,rank);}});
            return;
        }
        if(id is "pwk" or "pws"){AimOffensiveWord(id,rank);return;}
        if(id=="hand"){AimHand();return;}
        if(id=="scrying"){if(!BeginGround(id,rank,Caster.Position))RejectSpell(id,rank);return;}
        if(id=="messenger"){AimMessenger(rank);return;}
        if(id=="friendship"){
            bool Allowed(Pawn animal)=>ManualTarget(id,animal);
            TargetSpell(id,AnimalTargets(Allowed),t=>{
                if(PickAnimal(t.Thing,t.Cell,Allowed) is Pawn animal)OrderCast(id,rank,animal);
                else RejectSpell(id,rank);
            });
            return;
        }
        if(GroundSpell(id)){AimGround(id,rank);return;}
        if(ReturnSpell(id)){AimReturn(id,rank);return;}
        if(id is "restore" or "greater"){AimRemedy(id,rank);return;}
        TargetSpell(id,PrayerTargets(id),t=>{
            if(t.HasThing)OrderCast(id,rank,t.Thing);
            else if(!BeginGround(id,rank,t.Cell))RejectSpell(id,rank);
        },preview:t=>{if(StrikeSpell(id))PreviewStrike(id,t.Thing as Pawn);
            else if(t.IsValid && AreaRule.For(id) is { } rule){
                using var preview=SpellGeometry.Preview();
                GenDraw.DrawFieldEdges(SpellGeometry.Disc(Caster.Map,t.Cell,rule.Radius,
                    policy:CellPolicy.VisibleField,buffer:preview.Cells),UnityEngine.Color.yellow);
            }else if(t.IsValid){
                int radius=TargetRadius(id);
                if(radius>0)GenDraw.DrawRadiusRing(t.Cell,radius,UnityEngine.Color.yellow,c=>FieldReaches(t.Cell,c,Caster.Map));
            }});
    }
    // Cache only the tray hint. The targeter and release still validate the actual choice.
    Dictionary<string,(int tick,Map map,bool any)> targetHints;
    string PrayerHint(string id,bool self){
        if(self)return DivineTarget(id,Caster,false)?null:"Already active";
        if(!Prepared(id) || GroundSpell(id) || ControlGroundCast(id) || Inscription(id) || id is "sending" or "wish" or "rebuke" ||
            !(ReturnSpell(id) || BoonSpell(id) || ControlSpell(id) || id is "magicalSilence" or "darkvision"))return null;
        var map=Caster.Map;
        if(map==null)return "Caster unavailable";
        targetHints??=new();
        if(!targetHints.TryGetValue(id,out var hint) || hint.map!=map || PowerTick-hint.tick>=15){
            bool any=ReturnSpell(id)?map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).Any(t=>ManualTarget(id,t)):
                map.mapPawns.AllPawnsSpawned.Any(p=>id=="modifyMemory"?CanRewrite(p):ManualTarget(id,p));
            if(!any && PracticeSpell(id))any=TrainingDummy.Installed(map)
                .Any(t=>t is TrainingDummy d && PracticeTarget(id,d));
            targetHints[id]=hint=(PowerTick,map,any);
        }
        return hint.any?null:"RR_NoSpellTarget".Translate().ToString();
    }
    IEnumerable<CombatAction> DivineActions(bool preparedOnly,TrayKind? tray)
    {
        for(int i=ArcanePages;i<Pages.Length;i++){
            var kind=Pages[i].id is "rebuke" or "magicalSilence"?TrayKind.Reactions:TrayKind.Spells;
            if(tray.HasValue && kind!=tray.Value)continue;
            if(!AvailablePage(i))continue;
            if(preparedOnly && !Prepared(Pages[i].id))continue;
            yield return DivineButton(i,kind,tray.HasValue);
        }
    }
    // Keep captured spell arguments outside the page loop. Skipped pages
    // should never allocate command closures or run a map-wide target hint.
    CombatAction DivineButton(int i,TrayKind kind,bool deferText)
    {
        var page=Pages[i];
        string id=page.id;
        int rank=page.rank;
        if(id=="unseen" && HasServant || id=="familiar" && HasFamiliar || id=="earth" && HasEarth || id=="fey" && HasFey || IsSpirit(id) && Spirit(id)!=null){
            Thing helper=IsSpirit(id)?Spirit(id):id=="unseen"?unseenServant:id=="earth"?earth:id=="fey"?fey:familiar;
            return new CombatAction{
                Id=id,Name=page.name,Rank=rank,Kind=TrayKind.Spells,Icon=page.icon,CanAuto=false,
                Count="Active · Locate",Description=(helper as SummonedPawn)?.BondLabel??"Select your companion to inspect or dismiss it.",
                Disabled=helper.Spawned?null:"Away from the map",
                Use=()=>{if(helper.Spawned)CameraJumper.TryJumpAndSelect(helper);}
            };
        }
        // A ritual remains usable when the last slot (including Pact or a free use)
        // is spent. Keep the book rank for grouping and the actual cost on the button.
        int primary=OptionalRitual(id) && CastSlots(id,rank)==0?0:rank;
        bool self=id is "ethereal" or "disguiseSelf" or "thaumaturgy" or "meldStone" || UtilitySelf(id) || IsSpirit(id) || id is "shapechange" or "alterSelf" or "earth" or "fey" or "familiar" or "unseen" or "falseLife" or "food" or "mirror" or "spirits" or "blade" or "weapon";
        bool auto=AutomaticPrayer(id);
        return new CombatAction{
            Id=id,Name=page.name,Rank=rank,Kind=kind,Icon=page.icon,
            Count=(Ritual(id,primary)?"Ritual":rank==0?"Free":CastCost(id,rank))+$" · {Warmup(id,primary)/60f:0.##}s · "+(MentalCast(id)?"Mental":Components(id)),
            Description=deferText?null:SpellSummary(i,primary),describe=deferText?()=>SpellSummary(i,primary):null,
            Disabled=CastProblem(id,primary)??PrayerHint(id,self),
            CanAuto=auto,CanReserve=rank>0 && auto,
            Policy=id=="magicalSilence"?"Rank 3+ threats to allies or areas / rank 1+ threats or any rank 4+ / any hostile cast. Highest rank first.":id=="rebuke"?"Return fire after 20 / 10 / any damage.":AutoDefense(id)?DefensePolicy(id):AutoOffense(id)?OffensePolicy(id):id=="massWord"?"RR_GroupTriage".Translate(Radius(id)).ToString():"Downed or critical / also bleeding or below 70% / any eligible injury. Drafted allies and civilians are eligible.",
            ChooseRank=id=="shadowCreation" && Capacity(6)>0?CreationRanks:StrikeSpell(id) && StrikeUpcast(id) && (Capacity(rank+1)>0 || PactTier>rank)?()=>ChooseStrike(id):id=="daggers" && (Capacity(3)>0 || PactTier>2 && WarlockSpell(id))?ChooseDaggers:Blast(id) && (Capacity(rank+1)>0 || PactTier>rank)?()=>ChooseBlast(id):null,
            RitualCast=OptionalRitual(id)?()=>{
                var problem=CastProblem(id,0);
                if(problem==null){if(self)BeginSpell(id,0,Caster);else AimPrayer(id,0);}
                else Messages.Message(DisplayText.Get(problem),Caster,MessageTypeDefOf.RejectInput,false);
            }:null,
            Use=()=>{if(id=="wish")AimWish();else if(id=="rebuke")BeginSpell(id,rank,rebukeTarget);else if(id=="sending")AimSending(rank);else if(FormSpell(id))AimForm(id,rank);else if(self)BeginSpell(id,primary,Caster);else AimPrayer(id,primary);}
        };
    }
    static readonly string[] Triage={"spare","massWord","cure","word","heal"};
    bool AutoDivine()=>AutoDivine(out _,out _);
    bool AutoDivine(out Pawn enemy,out bool rays)
    {
        enemy=null;
        rays=false;
        if(AutoPaused || !Caster.Drafted)return false;
        if(CounterIncoming())return true;
        if(PowerTick>=nextTriage){
            nextTriage=PowerTick+30;
            Pawn patient=null;
            string choice=null;
            int priority=0;
            foreach(string id in Triage){
                if(Mode(id)==AutoMode.Off)continue;
                int rank=Pages[DivineIndex(id)].rank;
                if(!Auto(id,1,rank>0 && LastCastUse(id,rank)) || CastProblem(id,rank,automatic:true)!=null)continue;
                foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
                    if(!p.Position.InHorDistOf(Caster.Position,Reach(id)))continue;
                    int weight=MendPriority(p);
                    if(weight<=priority || !DivineTarget(id,p,true) || RaidReserved(p,id))continue;
                    priority=weight;patient=p;choice=id;
                }
                if(priority==3)break;
            }
            if(patient!=null && BeginSpell(choice,Pages[DivineIndex(choice)].rank,patient,true))return true;
        }
        var choices=AutoAttackChoices();
        rays=choices.ray;
        bool configured=choices.divine || choices.basic || rays;
        if(!configured && spellOrder==null)return false;
        var threat=configured?EngagedTarget():null;
        enemy=spellOrder==null?threat:SpellAttackTarget();
        // Keep counterspells and triage ahead of burst damage. At close
        // range or after a hit, allow defensive reactions to go first.
        bool tactics=Delegated && enemy!=null && delegateLevel>=2 && !Caster.WorkTagIsDisabled(WorkTags.Violent);
        bool pressure=tactics && UnderPressure(Caster.Position.DistanceToSquared(enemy.Position));
        if(tactics && !pressure && TryTeamBlast(OffensiveOrder,enemy))return true;
        if(threat!=null && TryAutoDefense(threat))return true;
        if(pressure && TryTeamBlast(OffensiveOrder,enemy))return true;
        return enemy!=null && choices.divine && AutoOffensiveSpell(enemy);
    }
    bool ReleaseDivine(string id,int rank,Pawn target){
        var previous=manualDownedTarget;
        bool manual=spells!=null && !spells.automatic && !spells.adventurerCast;
        if(manual && target?.Downed==true)manualDownedTarget=target;
        try{return ReleaseDivineCore(id,rank,target,manual);}
        finally{manualDownedTarget=previous;}
    }
    bool ReleaseDivineCore(string id,int rank,Pawn target,bool manual)
    {
        if(spells.objectTarget is TrainingDummy dummy && PracticeSpell(id))return ReleasePractice(id,rank,dummy);
        if(id is "disintegrate" or "elementalism" && spells.target==null)return ReleaseSpecialStrike(id,rank);
        if(StrikeGroundCast(id) && spells.target==null && spells.destination.IsValid)return ReleaseStrikeAtPoint(id,rank,manual);
        if(ControlGroundCast(id) && spells.target==null && spells.destination.IsValid)return ReleaseControlAtPoint(id,rank);
        if(ReturnSpell(id))return ReleaseReturn(id,rank);
        bool valid=(id!="contingency" || CanStore(runePayload)) && CastProblem(id,rank,true)==null && DivineTarget(id,target,spells.automatic) &&
            (!spells.automatic || Auto(id,1,rank>0 && CastSlots(id,rank)==0));
        string form=spells.chosenForm;
        if(valid && (FormSpell(id) || id is "pwk" or "pws"))
            valid=target.HostileTo(Caster)==spells.hostile && (id is "pwk" or "pws" || ValidForm(id,target,form));
        Hediff treatment=null;
        if(valid && id is ("restore" or "greater")){
            treatment=target.health.hediffSet.hediffs.FirstOrDefault(h=>h.loadID==spells.remedy && Remedy(id,h));
            valid=treatment!=null;
        }
        CancelCast(valid);
        if(!valid)return false;
        if(id is "unseen" or "familiar"){
            if(!(id=="unseen"?SummonServant():SummonFamiliar()))return false;
            CommitSpell(id,rank);
            return true;
        }
        if(id=="messenger"){
            var recipient=deliveryTarget;
            deliveryTarget=null;
            if(recipient==null || !target.GetComp<OriginComp>().DispatchAnimal(recipient)){
                Messages.Message(DisplayText.Get("The animal cannot reach that colonist."),MessageTypeDefOf.RejectInput,false);
                return false;
            }
        }
        if(id=="earth" && !SummonEarth())return false;
        if(id=="fey" && !SummonFey())return false;
        // Recheck on release before spending. Shield can claim the reaction
        // during warmup. A successful enemy save still costs the reaction.
        if(id=="magicalSilence"){ResolveCounter(target);return true;}
        if(id=="rebuke")reactionUntil=PowerTick+360;
        if(StolenBy(target,rank)){
            if(id=="wish")wishPatient=null;
            releasingMeta&=~Meta.Twinned;
            CommitSpell(id,rank);
            return true;
        }
        if(id=="wish" && wishChoice>=3 && !TrySpecialWish()){
            Messages.Message(DisplayText.Get("The wish could not be fulfilled. You keep the spell slot."),Caster,MessageTypeDefOf.RejectInput,false);
            return false;
        }
        if(SoulSpell(id) || AnimalSpell(id) || StrikeSpell(id) || ControlSpell(id) || BoonSpell(id) || UtilitySpell(id)){
            int effective=CommitSpell(id,rank);
            if(StrikeSpell(id)){
                CastStrike(id,target,effective,manual);
                if(releasingTwin?.Spawned==true && releasingTwin.Map==Caster.Map && StrikeTarget(id,releasingTwin))
                    CastStrike(id,releasingTwin,effective,manual);
            }else if(ControlSpell(id))CastControl(id,target,effective);
            else if(BoonSpell(id))CastBoon(id,target,effective);
            else if(SoulSpell(id))CastSoul(id,target,effective);
            else if(AnimalSpell(id))CastAnimal(id,target,effective);
            else CastUtility(id,target,effective);
            return true;
        }
        if(IsSpirit(id) && !CallSpirit(id))return false;
        if((FormSpell(id) || id=="pwk") && !ResolveTransformation(id,target,form))return false;
        bool combat=CombatPrayer(id);
        if(GraveSpell(id) && !ResolveGrave(id,target,manual))return false;
        if(combat && !ResolveCombatPrayer(id,target))return false;
        if(releasingTwin!=null && id!="hold"){
            if(id=="sacred")SacredImpact(releasingTwin,false);
            else if(GraveSpell(id))ResolveGrave(id,releasingTwin,manual,false);
            else ResolveCombatPrayer(id,releasingTwin,false);
        }
        PayMaterial(id);
        int paidRank=IsSpirit(id)?PaySummon(id,rank,Spirit(id)):
            id is "earth" or "fey"?PaySummon(id,rank,id=="earth"?earth:fey):PayCast(id,rank);
        StartSpellCooldown(id,paidRank);
        if(id is "pwh" or "pws"){ResolveWord(id,target);return true;}
        if(IsSpirit(id) || FormSpell(id) || id=="pwk" || combat || GraveSpell(id) || id is "fey" or "earth")return true;
        if(id=="sacred"){
            SacredImpact(target,true);
            return true;
        }
        var recipients=Radius(id)==0?new[]{target}:Caster.Map.mapPawns.AllPawnsSpawned
            .Where(p=>(p==target || Friendly(p)) && InSight(target,p,Radius(id)) && InSight(Caster,p,Reach(id)+Radius(id)) && Eligible(id,p))
            .OrderByDescending(p=>p==target).ThenByDescending(p=>id=="bless"?0:MendPriority(p))
            .ThenBy(p=>p.Position.DistanceToSquared(target.Position)).Take(Limit(id)).ToArray();
        int craft=CraftBonus(id,true);
        bool helpedOther=false,heard=false;
        foreach(var p in recipients){
            var c=p.GetComp<OriginComp>();
            switch(id){
                case "bless":c.blessEnd=PowerTick+1800;c.Invalidate();break;
                case "holyAura":c.holyEnd=PowerTick+1800;break;
                case "deathWard":c.deathEnd=PowerTick+15000;break;
                case "antidote":
                    ClearRemedies(id,p);
                    c.poisonWardEnd=PowerTick+2500;
                    StatDefOf.ToxicResistance.Worker.ClearCacheForThing(p);
                    break;
                case "greater":
                case "restore":
                    string label=treatment.Label;
                    p.health.RemoveHediff(treatment);
                    MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get("Treated "+label));
                    break;
                default:
                    if(MendInjury(id,p,craft)){
                        craft=0;
                        if(p!=Caster)helpedOther=true;
                    }
                    break;
            }
            if(p==Caster)ShareCompanionSpell(id);
            if(id is "holyAura" or "bless" or "deathWard")SpellBursts.PrayerAt(p).Play(id,audible:p==target);
            else heard|=SpellBursts.RestoreAt(p,id,p==target?Caster:target,!heard);
            if(id is "holyAura" or "bless" or "deathWard" or "spare" or "antidote")
                c.MartialLabel(Pages[DivineIndex(id)].name);
        }
        BlessedHealer(id,helpedOther);
        return true;
    }
}
