using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    Pawn OrderedTarget()
    {
        var job = Caster.CurJob;
        return job?.playerForced == true && (job.def == JobDefOf.AttackStatic || job.def == JobDefOf.AttackMelee)
            ? job.targetA.Thing as Pawn : null;
    }

    bool AutoTarget(Pawn target) => ValidSpellTarget(target) && !target.Downed &&
        (target.HostileTo(Caster) || target == OrderedTarget() && target.Faction == null && target.RaceProps.Animal);

    bool AttackingParty(Pawn p){
        if(FightingUs(p))return true;
        var foe=p.GetComp<OriginComp>();
        return foe!=null && (foe.CastingSpell && (Friendly(foe.spells.target) || foe.spells.objectTarget?.Faction==Caster.Faction)
            || Friendly(foe.held) || Friendly(foe.twinHeld));
    }

    int nextThreatCheck;
    Pawn nearbyAttacker;
    Pawn EngagedTarget()
    {
        if (OrderedTarget() is Pawn order) return AutoTarget(order) ? order : null;
        if(Delegated)return DelegateTarget();
        if (Caster.LastAttackTargetTick > 0 && PowerTick-Caster.LastAttackTargetTick <= 300 &&
            Caster.LastAttackedTarget.Thing is Pawn recent && AutoTarget(recent)) return recent;
        var enemy = Caster.mindState?.enemyTarget as Pawn;
        if(AutoTarget(enemy))return enemy;
        // Idle defenders may have no weapon target. Only assist against an actual attacker.
        if(!Caster.Drafted || !Caster.Spawned)return null;
        if(PowerTick>=nextThreatCheck){
            nextThreatCheck=PowerTick+30;
            nearbyAttacker=null;
            int best=int.MaxValue,priority=int.MinValue;
            foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
                if(p==Caster || p.Faction==Caster.Faction || !p.Position.InHorDistOf(Caster.Position,ManualRange("bolt")) ||
                    !AttackingParty(p))continue;
                int value=SpellThreat(p,true),distance=Caster.Position.DistanceToSquared(p.Position);
                if(value<priority || value==priority && distance>=best || !AutoTarget(p))continue;
                nearbyAttacker=p;best=distance;priority=value;
            }
        }
        return AutoTarget(nearbyAttacker) && AttackingParty(nearbyAttacker)?nearbyAttacker:null;
    }

    // Direct projectiles have no blast radius. Check nearby bystanders for secondary fire.
    bool SafeShot(Pawn target,bool ray)
    {
        if (!AutoTarget(target)) return false;
        var map = Caster.Map;
        bool Protected(Thing t) => t != Caster && t != target &&
            (t is Pawn || t is Building) && !t.HostileTo(Caster);
        foreach (var cell in GenSight.PointsOnLineOfSight(Caster.Position,target.Position))
            foreach (var thing in cell.GetThingList(map))
                if (Protected(thing)) return false;
        int cells = GenRadial.NumCellsInRadius(ray?2f:1.5f);
        for (int i=0;i<cells;i++)
        {
            var cell = target.Position+GenRadial.RadialPattern[i];
            if (!cell.InBounds(map)) continue;
            foreach (var thing in cell.GetThingList(map))
                if (Protected(thing)) return false;
        }
        return true;
    }

    internal string AutoHint(CombatAction action)
    {
        bool offense=AutoOffense(action.Id);
        if(!offense && action.Id!="bolt" && !action.Id.StartsWith("ray",StringComparison.Ordinal))return null;
        if(AttackMode(action.Id)==AutoMode.Off)return null;
        if(AutoPaused)return "Auto paused";
        if(!Caster.Drafted)return "Waiting for draft";
        if(CastingSpell)return "Casting "+CastName;
        if(Caster.pather.Moving)return "Waiting for movement to stop";
        var target=SpellAttackTarget();
        if(target==null && spellOrder!=null)return "RR_WaitSpellTarget".Translate();
        if(target==null)return "Waiting for a visible target or attack order";
        if(!AutoArea(action.Id) && !Caster.Position.InHorDistOf(target.Position,AutoReach(action.Id)))return "Target beyond Auto range";
        if(offense){
            if(action.CanReserve && Reserve(action.Id) && LastCastUse(action.Id,action.Rank))return "Holding the last slot";
            if(!FocusFree && Concentration(action.Id))return "RR_KeepFocus".Translate();
            if(AutoArea(action.Id)){
                if(!SafeAutoArea(action.Id,target.Position))return "RR_AutoClusterWait".Translate();
            }else if(!DivineTarget(action.Id,target,true))return "Waiting for an eligible target in spell range";
            return CastProblem(action.Id,action.Rank,automatic:true)??"Tracking "+target.LabelShortCap;
        }
        if(action.CanReserve && Reserve(action.Id) && LastCastUse("ray",action.Id=="ray"?2:int.Parse(action.Id.Substring(3))))
            return "Holding the last slot";
        if(!SafeShot(target,action.Id!="bolt"))return "Unsafe line or impact area";
        return action.Disabled??"Tracking "+target.LabelShortCap;
    }

    bool WeaponRecovery => Caster.stances.curStance is Stance_Cooldown cd &&
        cd.verb?.Bursting != true && Caster.equipment?.PrimaryEq?.PrimaryVerb?.Bursting != true;

    bool ContinueWarmup()
    {
        if (Caster.stances.curStance is SpellWarmup) return true;
        if (!spells.weaving || Caster.pather.Moving) return false;
        if (WeaponRecovery) return true;
        if (Caster.stances.curStance is not Stance_Mobile) return false;
        // The weapon recovered first. Hold only the remaining spell warmup.
        spells.weaving = false;
        if (spells.release > PowerTick)
            Caster.stances.SetStance(spells.destination.IsValid && spells.target==null
                ?new SpellWarmup(spells.release-PowerTick,Caster){focusTarg=spells.destination}
                :new SpellWarmup(spells.release-PowerTick,spells.target));
        return true;
    }

    void TickSpells(int delta)
    {
        if(spellOrder!=null)CheckSpellOrder();
        if (spells?.hasteUntil > 0 && (!HasteConcentrationActive || !Ready || Raging)) EndConcentration();
        if (CastingSpell)
        {
            if (!SpellReady || ComponentProblem(spells.cast)!=null || Caster.Position != spells.origin || !ContinueWarmup() ||
                spells.automatic && !Auto(CastId(spells.cast,spells.rank))) CancelCast();
            else if (PowerTick >= spells.release) ReleaseSpell();
            else TickCastingCounter();
            return;
        }
        if (Approaching || PowerTick < nextSpellCheck || spellOrder==null && !Delegated && policies?.Count is not >0 || AutoPaused || !Caster.Drafted) return;
        nextSpellCheck = PowerTick + (Delegated?15:6);
        if(Delegated && (!DelegateStationary || spellOrder==null && DelegateTarget()==null && !MobileCleric))return;
        if (!SpellReady || (Caster.stances.FullBodyBusy && !WeaponRecovery) || Caster.pather.Moving) return;
        if(!HasBook || AutoDivine(out var enemy,out var rays))return;

        if (Mode("recovery")!=AutoMode.Off && Recoverable>0 && Auto("recovery",Slots==0?1:Slots*2<=MaxSlots?2:3,true)) { Recover(); return; }

        if (enemy == null) return;

        int danger = enemy.Position.InHorDistOf(Caster.Position,8f) ? 1 :
            enemy.Position.InHorDistOf(Caster.Position,16f) ? 2 : 3;
        if (Caster.WorkTagIsDisabled(WorkTags.Violent)) return;
        if (rays && AvailablePage(3))
            foreach (int rank in RayRanks)
            {
                var id=CastId("ray",rank);
                if (!Auto(id,danger) || Reserve(id) && LastCastUse("ray",rank) || CastProblem("ray",rank,automatic:true)!=null) continue;
                if (SafeShot(enemy,true) && BeginSpell("ray",rank,enemy,true)) return;
            }
        if (Auto("bolt",danger) && CastProblem("bolt",0,automatic:true)==null && SafeShot(enemy,false)
            && BeginSpell("bolt",0,enemy,true))return;
        if(spellOrder!=null)OrderedCantrip(enemy);
    }

    static string BasicPolicy(float reach)=>reach>24?"Hostile or ordered wildlife within 8 / 16 / 36 cells. Stand still.":"Hostile or ordered wildlife within 8 / 16 / 24 cells. Stand still.";
    CombatAction SpellCommand(string id,string name,int icon,int rank,string detail)
    {
        bool buff = id is "haste" or "armor";
        string range=buff?SpellRange(id):"RR_FireRange".Translate(ManualRange(id)).ToString();
        string cost = rank==0 ? "Free" : CastCost(id,rank);
        return new CombatAction {
            Id=CastId(id,rank), Name=name, Kind=TrayKind.Spells, Icon=icon, CanReserve=rank>0,
            Count=cost+" · "+(Warmup(id)/60f).ToString("0.##")+"s · "+Components(id),
            Disabled=CastProblem(id,rank),
            Description=DisplayText.Get(detail)+" "+RepeatText(id,rank)+" "+range,
            Policy=buff?WardPolicy(id):
                BasicPolicy(ManualRange(id))+" Can cast during weapon recovery. Avoids nearby allies.",
            Use=()=>AimSpell(id,rank)
        };
    }

    // Follow-ups belong to the effect already in play, even if preparation
    // changes or the caster can no longer start another spell.
    IEnumerable<CombatAction> SpellFollowUps()
    {
        if (CastingSpell)
            yield return new CombatAction {
                Id="cancelCast", Name="Cancel cast", Kind=TrayKind.Spells, Icon=FeatureArt.Book, CanAuto=false,
                Count=CastName+" · "+Remaining(spells.release), Description="Stop casting and release the reserved slot.", Use=()=>CancelCast()
            };
        foreach(var action in BoonCommands())yield return action;
        if(ZoneFocused)yield return ZoneDismiss();
        if(Primed)yield return ReleaseWeaponSpell();
        if(StrikeFocused)yield return StrikeDismiss();
        if(ControlFocused)yield return ControlDismiss();
        // A self-transformation already has the Revert command.
        if(formFocus!=null && !(formFocus==Caster && CanDismissForm))yield return new CombatAction{
            Id="endFormFocus",Name="End "+FormSpellName,Kind=TrayKind.Spells,Icon=Pages[DivineIndex(formSpell)].icon,CanAuto=false,
            Count=formFocus.LabelShort+" · "+Remaining(formDeadline),Description="Release concentration and restore the creature’s original shape.",Use=EndFormFocus
        };
        if(held!=null)yield return new CombatAction{
            Id="endHold",Name="End Hold Person",Kind=TrayKind.Spells,Icon=151,CanAuto=false,
            Count=held.LabelShort+(twinHeld==null?"":" + "+twinHeld.LabelShort)+" · "+Remaining(holdEnd),Description="Release your concentration and let the creature move again.",Use=EndConcentration
        };

        if(focusField!=null){
            var field=Pages[DivineIndex(focusField.id)];
            if(field.id=="gate")yield return GateCommand(focusField);
            if(field.id=="daggers")yield return MoveDaggersCommand(focusField);
            yield return new CombatAction{
                Id="endField",Name="End "+field.name,Kind=TrayKind.Spells,Icon=field.icon,CanAuto=false,
                Count=Remaining(focusField.end),Description="Release concentration and clear the field. The spent slot stays spent.",Use=EndConcentration
            };
        }
        if (HasteConcentrationActive)
            yield return new CombatAction {
                Id="endHaste", Name="End Haste", Kind=TrayKind.Spells, Icon=FeatureArt.Haste, CanAuto=false,
                Count=Remaining(spells.hasteUntil), Description="End concentration now, ending Haste on its beneficiary. The spent slot stays spent.", Use=EndConcentration
            };
    }

    // Menu audits can explicitly enumerate the entire book. The live tray
    // requests prepared spells only, before building labels, costs and targets.
    internal IEnumerable<CombatAction> SpellActions(bool preparedOnly=false,TrayKind? tray=null)
    {
        if (!HasBook) yield break;
        if(tray!=TrayKind.Martial)
            foreach(var entry in DivineActions(preparedOnly,tray))yield return entry;
        bool showSpells=tray==null || tray==TrayKind.Spells;
        if(showSpells)foreach(var action in StrikeOptions())yield return action;
        if(showSpells && AvailablePage(0) && (!preparedOnly || Prepared("bolt"))){
            bool inherited=LineageSpell("bolt"),featBolt=Initiated("bolt");
            var bolt = SpellCommand("bolt","Fire Bolt",FeatureArt.Bolt,0,
                "RR_BoltHit".Translate(SpellDamage(false)).ToString());
            bolt.Source = featBolt?"Magic Initiate · "+build.InitiateStat(build.InitiateIndex("bolt")):inherited?"Infernal legacy":UseCharisma ? (Sorcerer>0?"Sorcerer · CHA":"Bard · CHA") : Wizard>0 ? "Wizard · INT" :
                ArcaneFighter>0 ? "Eldritch Knight · INT" : "Arcane Trickster · INT";
            if (!featBolt && !inherited && HasIntCasting && HasChaBolt && !CastingSpell)
                bolt.CycleSource = ()=>{ if(!CastingSpell) Ledger.charisma = !UseCharisma; };
            bolt.Description+=" "+DisplayText.Get(bolt.Source)+".";
            yield return bolt;
        }
        if(showSpells && AvailablePage(1) && (!preparedOnly || Prepared("armor")))
            yield return SpellCommand("armor","Mage Armor",FeatureArt.Armor,1,
            $"Gain the protection of steel plate for 6 colony hours. Stronger worn armor takes precedence.\n{MageArmor.Ratings}");
        if (showSpells && AvailablePage(4) && (!preparedOnly || Prepared("haste")))
            yield return SpellCommand("haste","Haste",FeatureArt.Haste,3,
                "RR_HasteCommand".Translate(HasteTicks/60).ToString());
        if (showSpells && AvailablePage(3) && (!preparedOnly || Prepared("ray")))
            foreach (int rank in RayRanks)
                yield return SpellCommand("ray",rank==2?"Scorching Ray":"Scorching Ray R"+rank,FeatureArt.Ray,rank,
                    "RR_RayCommand".Translate(rank+1,SpellBalance.Damage("ray",SpellDamage(true))).ToString());
        if(showSpells && PactLevel>=2)yield return CunningAction();
        if (showSpells && Wizard>=2)
            yield return new CombatAction {
                Id="recovery", Name="Arcane Recovery", Kind=TrayKind.Spells, Icon=FeatureArt.Recovery,
                Count=recovered?"0/1":"1/1", Disabled=!SpellReady?"Caster unavailable":recovered?ArcaneWait:Recoverable==0?"No eligible spent slot":null,
                Description=$"Restore one spent slot, highest eligible first, up to rank {Math.Min(5,(Wizard+1)/2)}. Once every 24 colony hours.",
                Policy="Recover at zero / half / any missing slots. Reserve last keeps this manual.",
                CanReserve=true, Use=Recover
            };
        if(tray is TrayKind.Spells or TrayKind.Martial || !AvailablePage(2) || preparedOnly && !Prepared("shield"))yield break;
        yield return new CombatAction {
            Id="shield", Name="Shield", Kind=TrayKind.Reactions, Icon=FeatureArt.Armor, CanReserve=true,
            Count=CastCost("shield",1)+" · V · S", Disabled=ShieldProblem(),
            Description=$"Instant. Absorb up to {ShieldCapacity} direct damage over 6s. 12s cooldown and 6s reaction lock. Manual use can spend the last slot.",
            Policy="Confirmed impact after wards: at least 24 / 16 / 12 damage. Blocks the triggering hit. Ignores damage over time.",
            Use=()=>RaiseShield()
        };
    }
}
