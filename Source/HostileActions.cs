using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int nextAdventurerDecision;

    // Explicit lists only. Unlocking a page, including through an ancestry or
    // Magical Secrets, never grants the combat AI permission to use it.
    static readonly string[] mageKit={"iceStorm","shatter","mirror","falseLife","bladeWard","shockGrasp","drain","mindWhip","frostRay","enfeeble","blight","acidArrow","magicMissile","tollDead","bolt"};
    static readonly string[] priestKit={"massWord","heal","word","holyAura","bless","mirror","weapon","faithShield","aid","flare","inflict","guiding","tollDead","sacred"};
    static readonly string[] bardKit={"shatter","massWord","heal","word","mirror","heroism","aid","blindness","mockery","starryWisp"};
    static readonly string[] druidKit={"iceStorm","heal","word","barkskin","aid","guiding","sacred","thornWhip","blight","starryWisp"};
    static readonly string[] sorceryKit={"iceStorm","shatter","mirror","falseLife","shockGrasp","mindWhip","guiding","blindness","blight","mindSpike","frostRay","magicMissile","bolt","mindSliver"};
    static readonly string[] pactKit={"cure","mirror","falseLife","hex","drain","inflict","guiding","enfeeble","blight","mindSpike","mindSliver","eldritch"};
    static readonly string[] knightKit={"cure","deathWard","bless","faithShield","weapon","guiding","inflict"};
    static readonly string[] rangerKit={"cure","mirror","barkskin","aid"};
    static readonly string[] thirdKit={"shatter","mirror","falseLife","shockGrasp","frostRay","magicMissile","acidArrow","bolt"};
    static string[] RaidKit(C path)=>path switch{
        C.Wizard=>mageKit,C.Cleric=>priestKit,C.Bard=>bardKit,C.Druid=>druidKit,
        C.Sorcerer=>sorceryKit,C.Warlock=>pactKit,C.Paladin=>knightKit,C.Ranger=>rangerKit,C.Fighter or C.Rogue=>thirdKit,
        _=>Array.Empty<string>()
    };
    internal void PrepareAdventurer(C path){
        var kit=RaidKit(path);
        if(kit.Length==0 || kit==thirdKit && ArcaneFighter+ArcaneRogue==0)return;
        UnlockPages(new int[Pages.Length]);
        // Set the loadout once at generation, in tactical priority order.
        for(int i=0;i<Pages.Length;i++)
            if(Pages[i].rank>0 && AvailablePage(i))(unprepared??=new()).Add(Pages[i].id);
        foreach(string id in kit){
            int i=SpellLists.Index(id);
            if(!AvailablePage(i))continue;
            toLearn?.Remove(id);
            if(!AlwaysReady(i) && Preparation.Fit(i,true))unprepared.Remove(id);
        }
    }

    bool AdventurerFoe(Pawn p)=>p?.Faction==Faction.OfPlayer && !p.IsPrisoner &&
        p.HostileTo(Caster) && !p.Downed && !p.Dead && !p.IsPsychologicallyInvisible() &&
        p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)!=true &&
        (p.RaceProps.Humanlike || p.RaceProps.IsMechanoid || p.mindState?.enemyTarget!=null || p.Drafted || p is SummonedPawn);

    static bool RaidHealing(string id)=>id is "heal" or "word" or "cure" or "massWord";
    static bool RaidGuard(string id)=>id is "falseLife" or "mirror" or "weapon" or "faithShield" or "heroism" or "barkskin" or "bladeWard";
    static bool RaidBuff(string id)=>RaidGuard(id) || id is "holyAura" or "bless" or "deathWard" or "aid";
    static int RaidRadius(string id)=>id=="aid"?BoonRadius(id):Radius(id);
    static bool RaidDebuff(string id)=>id is "enfeeble" or "blindness" or "mockery";
    // A healer already committing to a mass spell reserves nearby patients too.
    bool RaidReserved(Pawn p,string id){
        foreach(var ally in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(ally==Caster || ally.GetComp<OriginComp>()?.spells is not {adventurerCast:true,target:{Spawned:true}} s)continue;
            if(s.cast!=id && !(RaidHealing(id) && RaidHealing(s.cast)) && !(RaidDebuff(id) && RaidDebuff(s.cast)))continue;
            if(s.target==p || RaidRadius(s.cast)>0 && InSight(s.target,p,RaidRadius(s.cast)))return true;
        }
        return false;
    }

    // Revalidate allegiance, spell access, and safety at the end of warmup.
    bool AdventurerCastValid(string id,Pawn target){
        if(!HostileAdventurer ||
            !RaidKit(build.ClassAt(1)).Contains(id) || !Prepared(id) || !AvailablePage(SpellLists.Index(id)) ||
            Caster.CurJobDef==JobDefOf.Flee || Controlled(Condition.Fleeing))return false;
        if(Blast(id))return spells?.cast==id && SafeRaidBlast(id,spells.destination);
        if(target?.Spawned!=true || target.Map!=Caster.Map || target.Dead)return false;
        if(RaidHealing(id) || RaidBuff(id))return Friendly(target) && !target.IsPrisoner &&
            DivineTarget(id,target,false) && (!RaidHealing(id) || WorstWound(target)!=null);
        if(!AdventurerFoe(target))return false;
        if(id=="flare"){
            var group=PrayerEnemies(target,3);
            if(group.Length<2 || group.Any(p=>!AdventurerFoe(p)))return false;
        }
        if(id=="mindWhip" && target.GetComp<OriginComp>()?.reactionUntil>PowerTick)return false;
        if(id=="bolt")return SafeShot(target,false);
        if(!DivineTarget(id,target,false))return false;
        var foe=target.GetComp<OriginComp>();
        if(RaidDebuff(id) && (foe==null || foe.blindEnd>PowerTick || foe.enfeebleEnd>PowerTick || foe.mockeryEnd>PowerTick))return false;
        return id!="guiding" || foe?.guideEnd<=PowerTick;
    }

    bool RaidCast(string id,Pawn p){
        int index=SpellLists.Index(id);
        if(!AvailablePage(index) || (BoonConcentration(id) || ControlConcentration(id)) && !FocusFree)return false;
        int rank=Pages[index].rank;
        return AdventurerCastValid(id,p) && BeginSpell(id,rank,p,adventurer:true);
    }

    bool RaidTriage(string[] kit){
        bool touch=kit.Contains("cure");
        string basic=touch?"cure":"word";
        if(!kit.Contains(basic) || !AvailablePage(SpellLists.Index(basic)))return false;
        var allies=Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction);
        Pawn patient=null;
        int highest=0;
        bool pending=false;
        foreach(var p in allies){
            if(!p.Position.InHorDistOf(Caster.Position,touch?1.5f:18f) || !Friendly(p) || p.IsPrisoner ||
                WorstWound(p) is not Hediff_Injury wound || !DivineTarget(basic,p,false))continue;
            if(!p.Downed && wound.Severity<4 && !BleedingPatient(p))continue;
            int priority=100*MendPriority(p)+(int)Math.Min(90,wound.Severity);
            if(priority<=highest)continue;
            if(RaidReserved(p,basic)){pending=true;continue;}
            highest=priority;
            patient=p;
        }
        if(patient==null)return pending;
        if(kit.Contains("massWord") && AvailablePage(SpellLists.Index("massWord")) &&
            allies.Any(p=>p!=patient && Friendly(p) && !p.IsPrisoner && InSight(patient,p,6) &&
                WorstWound(p)?.Severity>=4 && !RaidReserved(p,basic)) && RaidCast("massWord",patient))return true;
        if(kit.Contains("heal") && (patient.Downed || WorstWound(patient).Severity>=16) && RaidCast("heal",patient))return true;
        return RaidCast(basic,patient);
    }

    bool RaidOffense(string[] kit,Pawn target){
        bool ranged=target.equipment?.Primary?.def.IsRangedWeapon==true;
        bool wounded=target.health.summaryHealth.SummaryHealthPercent<.8f;
        bool closing=!ranged && target.pather?.Moving==true;
        var path=Build.ClassAt(1);
        string sub=Build.Subclass(path);
        if(sub=="Great Old One" && RaidCast("mindSliver",target))return true;
        foreach(string id in kit){
            if(RaidHealing(id) || RaidBuff(id) || Blast(id))continue;
            if(id=="blindness" && (!ranged || ControlFocused) || id=="enfeeble" && ranged ||
                id=="thornWhip" && !ranged || id=="blight" && target.health.summaryHealth.SummaryHealthPercent<.6f)continue;
            if(id=="drain" && WorstWound(Caster)==null || id=="tollDead" && !wounded ||
                id=="magicMissile" && (Build.Level<3 || !wounded && kit!=thirdKit) ||
                id=="guiding" && path==C.Druid && sub!="Stars" ||
                id=="sacred" && path==C.Druid && sub!="Moon" ||
                id=="frostRay" && !closing || id=="mindWhip" && (!closing && sub!="Aberrant" || RaidReserved(target,id)) ||
                id=="hex" && (Caster.equipment?.Primary==null || sub=="Great Old One") ||
                id=="mindSliver" && sub!="Aberrant")continue;
            if((RaidDebuff(id) || id=="guiding") && RaidReserved(target,id))continue;
            if(RaidCast(id,target))return true;
        }
        return false;
    }

    internal void TickHostileAdventurer(int delta){
        if(!HostileAdventurer){
            if(spells?.adventurerCast==true)CancelCast();
            return;
        }
        if(!Ready || CastingSpell || PowerTick<nextAdventurerDecision || Caster.stances.stunner.Stunned)return;
        nextAdventurerDecision=PowerTick+20+Caster.thingIDNumber%11;
        if(Caster.Position.Fogged(Caster.Map) || Caster.CurJobDef==JobDefOf.Flee || Controlled(Condition.Fleeing))return;
        var foes=Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        Pawn closest=null;
        int best=24*24+1;
        foreach(var p in foes){
            int d=p.Position.DistanceToSquared(Caster.Position);
            if(d>=best || !AdventurerFoe(p) || !ValidSpellTarget(p))continue;
            closest=p;best=d;
        }
        if(closest==null || AutoBulwark() || AdventurerTactics(closest,best))return;
        TryRaidSpell(closest);
    }

    // Check exactly the cells ReleaseBlast will hit. Do not rely on Evocation
    // sculpting or make exceptions for neutrals, noncombatants or prisoners.
    bool SafeRaidBlast(string id,IntVec3 aim){
        if(id is not ("iceStorm" or "shatter") || !aim.IsValid || !GroundTarget(id,aim))return false;
        int count=0;
        foreach(var cell in BlastCells(id,aim)){
            if(id=="shatter" && cell.GetEdifice(Caster.Map) is Building b && b.def.useHitPoints &&
                (!b.HostileTo(Caster) || b.def.GetCompProperties<CompProperties_Explosive>()!=null))return false;
            foreach(var thing in cell.GetThingList(Caster.Map)){
                if(thing is not Pawn p)continue;
                if(!AdventurerFoe(p) || !ValidSpellTarget(p))return false;
                count++;
            }
        }
        return count>=2;
    }

    bool RaidArea(string[] kit){
        if(Caster.stances.FullBodyBusy && !WeaponRecovery)return false;
        var foes=Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        if(foes.Count<2)return false;
        foreach(string id in kit){
            if(!Blast(id))continue;
            int i=SpellLists.Index(id);
            int rank=Pages[i].rank;
            if(!AvailablePage(i) || CastProblem(id,rank,automatic:true)!=null)continue;
            foreach(var p in foes){
                if(!AdventurerFoe(p) || !ValidSpellTarget(p))continue;
                var aim=p.Position;
                if(!foes.Any(q=>q!=p && q.Position.InHorDistOf(aim,FieldRadius(id)) && AdventurerFoe(q)))continue;
                if(!SafeRaidBlast(id,aim) || !BeginGround(id,rank,aim,adventurer:true))continue;
                return true;
            }
        }
        return false;
    }

    // A visible enemy maintaining Hold Person is a better target than the
    // nearest fighter. Real damage prompts the usual concentration saves.
    bool ChallengeHold(string[] kit){
        if(kit==knightKit || kit==rangerKit)return false;
        foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)){
            var enemy=p.GetComp<OriginComp>();
            if(enemy==null || enemy.held==null && enemy.twinHeld==null)continue;
            if(!AdventurerFoe(p) || !ValidSpellTarget(p) ||
                !Friendly(enemy.held) && !Friendly(enemy.twinHeld))continue;
            if(kit.Contains("magicMissile") && RaidCast("magicMissile",p) ||
                kit.Contains("guiding") && !RaidReserved(p,"guiding") && RaidCast("guiding",p) ||
                RaidOffense(kit,p))return true;
        }
        return false;
    }

    void TryRaidSpell(Pawn closest){
        if(Caster.pather.Moving || !SpellReady || Caster.stances.FullBodyBusy && !WeaponRecovery ||
            spells?.nextRaidCast>PowerTick)return;
        var kit=RaidKit(build.ClassAt(1));
        if(kit.Length==0 || kit==thirdKit && ArcaneFighter+ArcaneRogue==0 || RaidTriage(kit) || ChallengeHold(kit))return;
        string branch=Build.Subclass(Build.ClassAt(1));
        int distance=closest.Position.DistanceToSquared(Caster.Position);
        bool threatened=distance<=36 || recentCombat>=0 && PowerTick-recentCombat<=300;
        bool hurt=Caster.health.summaryHealth.SummaryHealthPercent<.8f;
        bool partyWard=branch is "Glamour" or "Life" or "Stars" or "Fey Wanderer";
        if((branch is "Illusion" or "Trickery" or "Arcane Trickster" || threatened && branch is "Archfey" or "Dance" or "Gloom Stalker") &&
            RaidCast("mirror",Caster))return;
        if((branch=="Abjuration" || hurt && TempHP<8) && kit.Contains("falseLife") && RaidCast("falseLife",Caster))return;
        if(distance<=64 && kit.Contains("weapon") && RaidCast("weapon",Caster))return;
        if(threatened && (hurt || branch is "Moon" or "Dance" or "Oath of Devotion" or "Abjuration")){
            foreach(string protection in kit)
                if(RaidGuard(protection) && protection is not ("weapon" or "falseLife") && RaidCast(protection,Caster))return;
        }
        foreach(string id in kit){
            if(!RaidBuff(id) || RaidGuard(id) || !AvailablePage(SpellLists.Index(id)))continue;
            bool Needs(Pawn p)=>id=="aid"?BoonTarget(id,p):Eligible(id,p);
            if(id=="aid" && !partyWard && !hurt || !Needs(Caster))continue;
            if(id!="deathWard" && !Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)
                .Any(p=>p!=Caster && Friendly(p) && InSight(Caster,p,RaidRadius(id)) && Needs(p)))continue;
            if(!RaidReserved(Caster,id) && RaidCast(id,Caster))return;
        }
        if(kit==rangerKit || RaidArea(kit))return;
        var foes=Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        var preferred=Caster.mindState?.enemyTarget as Pawn;
        if(preferred!=closest && AdventurerFoe(preferred) && ValidSpellTarget(preferred) && RaidOffense(kit,preferred))return;
        if(RaidOffense(kit,closest))return;
        foreach(var p in foes)
            if(p!=preferred && p!=closest && AdventurerFoe(p) && ValidSpellTarget(p) && RaidOffense(kit,p))return;
    }
}
