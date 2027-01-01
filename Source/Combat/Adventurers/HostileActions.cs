using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int nextAdventurerDecision,preparedRaidCap=-1;
    // A new kit must also reach already spawned hostile specialists after load.
    // Rebuild after load, allegiance changes and policy edits even at the same rank.
    System.Collections.Generic.HashSet<string> preparedBans;
    int RaidKitCap=>GuildAlly?9:EnemyTuning.SpellCap;
    System.Collections.Generic.HashSet<string> RaidBans=>GuildAlly?null:RimDndMod.Settings.bannedSpells;

    // Explicit lists only. Unlocking a page, including through an ancestry or
    // Magical Secrets, never grants the combat AI permission to use it.
    static readonly string[] mageKit={"armor","shield","magicMissile","misty","pwk","mirror","fireball","hold","haste","magicalSilence","acidArrow","falseLife","fear","greaterInvis","disintegrate","meteorSwarm","stopTime","ethereal","blur","slow","lightningBolt","iceStorm","shatter","bladeWard","drain","mindWhip","enfeeble","blight","bolt","shockGrasp","frostRay","tollDead","holdMonster","hypnoticPattern","synapticStatic","confusion","colorSpray","sleep","laughter","mindSliver","chromaticOrb","sicknessRay"};
    static readonly string[] priestKit={"word","revivify","shield","sun","strike","harm","massWord","heal","holyAura","bless","hold","mirror","weapon","faithShield","aid","flare","inflict","guiding","tollDead","sacred"};
    static readonly string[] bardKit={"word","shield","pwk","hold","shatter","massWord","heal","mirror","fear","slow","heroism","aid","blindness","mockery","starryWisp","hypnoticPattern","synapticStatic","confusion","sleep","laughter","whispers","holdMonster"};
    static readonly string[] druidKit={"word","revivify","sun","fireStorm","iceStorm","heal","barkskin","entangle","aid","guiding","blight","sacred","thornWhip","starryWisp","confusion"};
    static readonly string[] sorceryKit={"armor","shield","magicMissile","misty","pwk","mirror","fireball","hold","haste","magicalSilence","fear","greaterInvis","meteorSwarm","stopTime","blur","slow","lightningBolt","iceStorm","shatter","falseLife","mindWhip","guiding","blindness","blight","mindSpike","shockGrasp","frostRay","bolt","mindSliver","holdMonster","hypnoticPattern","synapticStatic","confusion","colorSpray","sleep","chromaticOrb","sicknessRay"};
    static readonly string[] pactKit={"rebuke","misty","pwk","hold","mirror","magicalSilence","fear","cure","falseLife","hex","drain","inflict","guiding","enfeeble","blight","mindSpike","mindSliver","eldritch","holdMonster","hypnoticPattern","synapticStatic"};
    static readonly string[] knightKit={"shield","cure","deathWard","bless","faithShield","weapon","guiding","inflict"};
    static readonly string[] rangerKit={"armor","cure","hold","mirror","barkskin","aid"};
    static readonly string[] thirdKit={"shield","armor","magicMissile","shatter","mirror","falseLife","acidArrow","shockGrasp","frostRay","bolt"};
    static string[] RaidKit(C path)=>path switch{
        C.Wizard=>mageKit,C.Cleric=>priestKit,C.Bard=>bardKit,C.Druid=>druidKit,
        C.Sorcerer=>sorceryKit,C.Warlock=>pactKit,C.Paladin=>knightKit,C.Ranger=>rangerKit,C.Fighter or C.Rogue=>thirdKit,
        _=>Array.Empty<string>()
    };
    internal static bool RaidFireball(C path,int level){
        if(!RaidKit(path).Contains("fireball"))return false;
        int i=SpellLists.Index("fireball");
        return i>=0 && level>=2*Pages[i].rank-1 && RaidSpellAllowed(i);
    }
    // Reuse only actions with an existing hostile targeting and release handler.
    static class RaidActions{
        internal static readonly string[] Supported=AdventurerParty.Paths.SelectMany(RaidKit).Distinct().ToArray();
    }
    internal static bool InRaidKit(string id)=>RaidActions.Supported.Contains(id);
    int[] kitSources;
    string[] raidActions;
    string[] ActiveRaidKit{
        get{
            var mask=SpellSources;
            if(kitSources==mask)return raidActions;
            kitSources=mask;
            C path=build.ClassAt(1);
            var usual=RaidKit(path);
            var extra=RaidActions.Supported.Where(id=>!usual.Contains(id) &&
                SpellLists.Always(path,build.Subclass(path),build.Rank(path),id,build)).ToArray();
            // Same tactical tier and safe targets: give the subclass opener a turn
            // before the class fallback (e.g. a Lore Fireball before Shatter).
            return raidActions=extra.Length==0?usual:extra.Where(Blast).Concat(usual).Concat(extra.Where(id=>!Blast(id))).ToArray();
        }
    }
    internal void PrepareAdventurer(C path){
        preparedRaidCap=RaidKitCap;
        preparedBans=RaidBans;
        var kit=ActiveRaidKit;
        if(kit.Length==0 || kit==thirdKit && ArcaneFighter+ArcaneRogue==0)return;
        UnlockPages(new int[Pages.Length]);
        // Prepare in priority order at generation and when the raid kit revision changes.
        for(int i=0;i<Pages.Length;i++)
            if(SpellSources[i]!=0)(unprepared??=new()).Add(Pages[i].id);
        ResetPreparation();
        foreach(string id in kit){
            int i=SpellLists.Index(id);
            if(!EnemySpellAllowed(id) || !AvailablePage(i))continue;
            toLearn?.Remove(id);
            if(!AlwaysReady(i) && PlanFor(i).Fit(i,true))unprepared.Remove(id);
        }
    }

    bool GuildAlly=>GuildCompany.Member(Caster.Faction) && !Caster.HostileTo(Faction.OfPlayer);
    System.Collections.Generic.IReadOnlyList<Pawn> RaidTargets()=>GuildAlly?
        Caster.Map.mapPawns.AllPawnsSpawned:Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);

    bool AdventurerFoe(Pawn p)=>p!=null && (GuildAlly?p.HostileTo(Faction.OfPlayer):p.Faction==Faction.OfPlayer) && !p.IsPrisoner &&
        p.HostileTo(Caster) && !p.Downed && !p.Dead && CanPerceive(p) &&
        p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)!=true &&
        (p.RaceProps.Humanlike || p.RaceProps.IsMechanoid || p.mindState?.enemyTarget!=null || p.Drafted || p is SummonedPawn);

    static bool RaidHealing(string id)=>id is "heal" or "word" or "cure" or "massWord";
    static bool RaidGuard(string id)=>id is "blur" or "armor" or "falseLife" or "mirror" or "weapon" or "faithShield" or "heroism" or "barkskin" or "bladeWard";
    static bool RaidBuff(string id)=>RaidGuard(id) || id is "holyAura" or "bless" or "deathWard" or "aid";
    static int RaidRadius(string id)=>id=="aid"?BoonRadius(id):Radius(id);
    static bool RaidDebuff(string id)=>id is "enfeeble" or "blindness" or "mockery";
    // A healer already committing to a mass spell reserves nearby patients too.
    bool RaidReserved(Pawn p,string id){
        foreach(var ally in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
            if(ally==Caster || ally.GetComp<OriginComp>()?.spells is not {cast:not null} s)continue;
            if(id=="magicalSilence" && s.counterTarget==p)return true;
            if(s.target?.Spawned!=true)continue;
            if(!s.adventurerCast && !s.automatic && s.cast!="haste" && !RaidHealing(s.cast))continue;
            if(s.cast!=id && !(RaidHealing(id) && RaidHealing(s.cast)) && !(RaidDebuff(id) && RaidDebuff(s.cast)))continue;
            if(s.target==p)return true;
            int radius=RaidRadius(s.cast);
            if(radius>0 && InSight(s.target,p,radius))return true;
        }
        return false;
    }

    // Revalidate allegiance, spell access, and safety at the end of warmup.
    bool AdventurerCastValid(string id,Pawn target){
        if(!HostileAdventurer || !EnemySpellAllowed(id) ||
            !ActiveRaidKit.Contains(id) || !Prepared(id) || !AvailablePage(SpellLists.Index(id)) ||
            Caster.CurJobDef==JobDefOf.Flee || Controlled(Condition.Fleeing))return false;
        if(id=="revivify")return RaidBody(spells?.body);
        if(id=="armor")return target==Caster && ValidBuffRecipient(id,target,false);
        if(RaidField(id))return target==null && SafeRaidControl(id,spells.destination);
        if(id=="misty")return SafeRaidStep(spells.destination);
        if(id=="meteorSwarm")return SafeMeteor(spells.destination);
        if(id=="disintegrate" && target==null)return SiegeTarget(spells.handItem as Building);
        if(spells?.aimedAtObject==true)return TurretShot(id,spells.objectTarget as Building_Turret);
        if(id=="haste")return target!=null && target!=Caster && ValidBuffRecipient(id,target,false);
        if(RaidSelf(id))return target==Caster && DivineTarget(id,Caster,false);
        if(Blast(id))return spells?.cast==id && SafeRaidBlast(id,spells.destination);
        if(target?.Spawned!=true || target.Map!=Caster.Map || target.Dead)return false;
        if(RaidHealing(id) || RaidBuff(id))return Friendly(target) && !target.IsPrisoner &&
            DivineTarget(id,target,false) && (!RaidHealing(id) || WorstWound(target)!=null);
        if(!AdventurerFoe(target))return false;
        if(id=="pwk" && spells?.adventurerCast==true && (!RaidEscalated || !FinisherTarget(target)))return false;
        if(id=="flare"){
            var group=PrayerEnemies(target,PrayerRadius(id));
            if(group.Length<2)return false;
            foreach(var member in group)if(!AdventurerFoe(member))return false;
        }
        if(id=="mindWhip" && target.GetComp<OriginComp>()?.reactionUntil>PowerTick)return false;
        if(id is "hold" or "holdMonster" or "laughter" && !CanDisable(target))return false;
        if(id=="bolt")return SafeShot(target,false);
        if(!DivineTarget(id,target,false))return false;
        if(id=="fireStorm"){
            var center=target.Position;
            using var scratch=SpellGeometry.Preview();
            foreach(var cell in SpellGeometry.Disc(Caster.Map,center,AreaRule.FireStorm.Radius,buffer:scratch.Cells)){
                if(!SafeFireCell(cell))return false;
                foreach(var thing in cell.GetThingList(Caster.Map))
                    if(thing is Pawn nearby && !AdventurerFoe(nearby))return false;
            }
        }
        var foe=target.GetComp<OriginComp>();
        if(RaidDebuff(id) && (foe==null || foe.blindEnd>PowerTick || foe.enfeebleEnd>PowerTick || foe.mockeryEnd>PowerTick))return false;
        return id!="guiding" || foe?.guideEnd<=PowerTick;
    }

    bool RaidCast(string id,Pawn p){
        int index=SpellLists.Index(id);
        if(!EnemySpellAllowed(id) || !AvailablePage(index) || (id=="hold" || BoonConcentration(id) || ControlConcentration(id)) && !FocusFree)return false;
        int rank=Pages[index].rank;
        return AdventurerCastValid(id,p) && BeginSpell(id,rank,p,adventurer:true);
    }

    bool RaidTriage(string[] kit){
        bool touch=!kit.Contains("word") || !Prepared("word");
        string basic=touch?"cure":"word";
        if(!kit.Contains(basic) || !Prepared(basic) || !AvailablePage(SpellLists.Index(basic)))return false;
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
            SecondPatient(patient,false) && RaidCast("massWord",patient))return true;
        if(kit.Contains("heal") && (patient.Downed || WorstWound(patient).Severity>=16) && RaidCast("heal",patient))return true;
        return RaidCast(basic,patient) || !touch && kit.Contains("cure") && RaidCast("cure",patient);
    }

    bool FinisherTarget(Pawn p)=>p.GetComp<OriginComp>() is {CurrentVitality:<=100} &&
        (p.Drafted || FightingUs(p));
    // The kit grants access. Reactions, rescue, area and self spells have
    // their own decision paths and must never fall through to direct fire.
    static bool DirectRaidSpell(string id)=>!RaidField(id) && !RaidHealing(id) && !RaidBuff(id) &&
        !Blast(id) && !RaidSelf(id) && id is not ("revivify" or "shield" or "magicalSilence" or "rebuke" or "hold" or "misty" or "haste" or "meteorSwarm");

    bool RaidOffense(string[] kit,Pawn target)=>RankedOffense(kit,target,raid:true);

    bool TryRaidAttack(string id,Pawn target){
        if(id=="pwk" && (!RaidEscalated || !FinisherTarget(target) || RaidReserved(target,id)))return false;
        if(id=="hex" && Caster.equipment?.Primary==null)return false;
        if((RaidDebuff(id) || id=="guiding") && RaidReserved(target,id))return false;
        return RaidCast(id,target);
    }

    internal void TickHostileAdventurer(int delta){
        if(!HostileAdventurer){
            if(spells?.adventurerCast==true)CancelCast();
            return;
        }
        if(!CastingSpell && (preparedRaidCap!=RaidKitCap || preparedBans!=RaidBans) && build.Classes.Count()==1)
            PrepareAdventurer(build.ClassAt(1));
        if(raidArmorPending && Caster.Spawned)PrepareRaidArmor();
        if(Drinking || CastingSpell || PowerTick<nextAdventurerDecision || !Ready || Caster.stances.stunner.Stunned)return;
        nextAdventurerDecision=PowerTick+RaidDecisionDelay();
        if(Caster.Position.Fogged(Caster.Map) || Caster.CurJobDef==JobDefOf.Flee || Controlled(Condition.Fleeing))return;
        if(RaidCounterIncoming())return;
        var foes=RaidTargets();
        Pawn closest=null;
        int best=24*24+1;
        foreach(var p in foes){
            int d=p.Position.DistanceToSquared(Caster.Position);
            if(d>=best || !VisibleRaidFoe(p))continue;
            closest=p;best=d;
        }
        if(TryDrink(closest!=null))return;
        if(VanillaLineages.For(HeritageName) is {} gift && TryXenotype(gift,true,closest))return;
        if(RaidMedicine())return;
        if(MageDecision(closest,best))return;
        if(closest==null || AutoBulwark() || AdventurerTactics(closest,best))return;
        TryRaidSpell(closest);
    }

    // Check exactly the cells ReleaseBlast will hit. Do not rely on Evocation
    // sculpting or make exceptions for neutrals, noncombatants or prisoners.
    bool SafeFireCell(IntVec3 cell){
        if(cell.Roofed(Caster.Map))return false;
        foreach(var t in cell.GetThingList(Caster.Map)){
            if(t.def.category==ThingCategory.Item || t.def.GetCompProperties<CompProperties_Explosive>()!=null)return false;
            if(t is Building b && !b.HostileTo(Caster))return false;
        }
        return true;
    }
    bool SafeRaidBlast(string id,IntVec3 aim)=>EnemySpellAllowed(id) && SafeTeamBlast(id,aim,false);
    bool SafeTeamBlast(string id,IntVec3 aim,bool player){
        if(!Blast(id) || !aim.IsValid || !GroundTarget(id,aim))return false;
        int count=0;
        // The safety check is synchronous. Release resolves fresh cover and
        // occupants, and never retains this scratch list.
        using var scratch=SpellGeometry.Preview();
        var map=Caster.Map;
        if(id=="fireball" && aim.Roofed(map))return false;
        bool ignite=player && SpellBalance.IgnitesGroundCell(id);
        var cells=!player && id is ("fireball" or "iceStorm" or "shatter")
            ? SpellGeometry.OccupiedDisc(map,aim,FieldRadius(id),scratch.Cells)
            : BlastCells(id,aim,scratch.Cells);
        foreach(var cell in cells){
            if(ignite && (cell.Roofed(map) || map.areaManager.Home[cell] || cell.GetZone(map) is Zone_Stockpile))return false;
            foreach(var thing in cell.GetThingList(map)){
                if(player && (thing.def.category==ThingCategory.Item || thing is Blueprint or Frame))return false;
                if(thing is Pawn p){
                    if(!TeamAreaFoe(p,player))return false;
                    count++;
                }else if(id=="fireball" && cell.Roofed(map) && (thing is Building || thing.def.category==ThingCategory.Item) ||
                    thing is Building b && b.def.useHitPoints && !b.HostileTo(Caster) ||
                    thing.def.GetCompProperties<CompProperties_Explosive>()!=null)return false;
            }
        }
        return count>=TeamAreaMinimum(id,player);
    }

    enum RaidCandidate : byte { Unknown, NotFoe, Foe, BadAim, ValidAim }
    bool UnderPressure(int squaredDistance)=>squaredDistance<=49 || recentCombat>=0 && PowerTick-recentCombat<180;

    // A shared search over legal aim cells. The two controllers retain
    // separate spending limits, targeting orders and collateral checks.
    bool TryTeamBlast(string[] kit,Pawn preferred=null){
        if(Caster.stances.FullBodyBusy && !WeaponRecovery)return false;
        bool player=preferred!=null;
        var foes=player?Caster.Map.mapPawns.AllPawnsSpawned:RaidTargets();
        if(foes.Count<2)return false;
        // Only cache within one synchronous decision. Multiple blast choices
        // share the same observer and target requirements. Secondary foes need
        // not be legal aim points. SafeRaidBlast still checks every occupant.
        Span<RaidCandidate> candidates=foes.Count<=256?stackalloc RaidCandidate[foes.Count]:new RaidCandidate[foes.Count];
        candidates.Clear();
        foreach(string id in kit){
            if(!Blast(id))continue;
            int i=SpellLists.Index(id);
            int rank=Pages[i].rank;
            if(player?!Auto(id,1,LastCastUse(id,rank)):!EnemySpellAllowed(id))continue;
            if(!AvailablePage(i) || CastProblem(id,rank,automatic:true)!=null)continue;
            if(player && TryPlayerArea(id,rank,preferred))return true;
            if(player && spellOrder!=null)continue;
            float radius=FieldRadius(id);
            int range=GroundRange(id);
            for(int n=0;n<foes.Count;n++){
                var p=foes[n];
                if(p==preferred)continue;
                var aim=p.Position;
                if(!Caster.Position.InHorDistOf(aim,range))continue;
                if(candidates[n]==RaidCandidate.Unknown)
                    candidates[n]=(player?DelegateEnemy(p):AdventurerFoe(p))?RaidCandidate.Foe:RaidCandidate.NotFoe;
                if(candidates[n]==RaidCandidate.Foe)
                    candidates[n]=player || InRaidSight(p)?RaidCandidate.ValidAim:RaidCandidate.BadAim;
                if(candidates[n]!=RaidCandidate.ValidAim)continue;
                if(id!="lightningBolt"){
                    bool pair=false;
                    for(int j=0;j<foes.Count;j++){
                        var q=foes[j];
                        if(q==p || !q.Position.InHorDistOf(aim,radius))continue;
                        if(candidates[j]==RaidCandidate.Unknown)
                            candidates[j]=(player?DelegateEnemy(q):AdventurerFoe(q))?RaidCandidate.Foe:RaidCandidate.NotFoe;
                        if(candidates[j]!=RaidCandidate.NotFoe){pair=true;break;}
                    }
                    if(!pair)continue;
                }
                if(!SafeTeamBlast(id,aim,player) || !BeginGround(id,rank,aim,adventurer:!player,automatic:player))continue;
                return true;
            }
        }
        return false;
    }

    // A visible enemy maintaining Hold Person is a better target than the
    // nearest fighter. Real damage prompts the usual concentration saves.
    bool ChallengeHold(string[] kit){
        if(kit==knightKit || kit==rangerKit)return false;
        foreach(var p in RaidTargets()){
            var enemy=p.GetComp<OriginComp>();
            if(enemy==null || enemy.held==null && enemy.twinHeld==null)continue;
            if(!AdventurerFoe(p) || !ValidSpellTarget(p) ||
                !Friendly(enemy.held) && !Friendly(enemy.twinHeld))continue;
            if(!enemy.Shielded && kit.Contains("magicMissile") && RaidCast("magicMissile",p) ||
                kit.Contains("guiding") && !RaidReserved(p,"guiding") && RaidCast("guiding",p) ||
                RaidOffense(kit,p))return true;
        }
        return false;
    }

    void TryRaidSpell(Pawn closest){
        if(!SpellReady || Caster.stances.FullBodyBusy && !WeaponRecovery ||
            spells?.nextRaidCast>PowerTick)return;
        var kit=ActiveRaidKit;
        if(kit.Length==0 || kit==thirdKit && ArcaneFighter+ArcaneRogue==0 || ChallengeHold(kit))return;
        string branch=Build.Subclass(Build.ClassAt(1));
        int distance=closest.Position.DistanceToSquared(Caster.Position);
        bool threatened=distance<=36 || recentCombat>=0 && PowerTick-recentCombat<=300;
        bool hurt=Caster.health.summaryHealth.SummaryHealthPercent<.8f;
        bool partyWard=branch is "Glamour" or "Life" or "Stars" or "Fey Wanderer";
        if(!ShelteredByMagic && (branch is "Illusion" or "Arcane Trickster" || threatened && branch is "Archfey" or "Dance" or "Gloom Stalker") &&
            RaidCast("mirror",Caster))return;
        if(TempHP==0 && (branch=="Abjuration" || hurt) && kit.Contains("falseLife") && RaidCast("falseLife",Caster))return;
        if(distance<=64 && kit.Contains("weapon") && RaidCast("weapon",Caster))return;
        if(threatened && !ShelteredByMagic && (hurt || branch is "Moon" or "Dance" or "Oath of Devotion" or "Abjuration")){
            foreach(string protection in kit)
                if(RaidGuard(protection) && protection is not ("weapon" or "falseLife") && RaidCast(protection,Caster))return;
        }
        foreach(string id in kit){
            if(!RaidBuff(id) || RaidGuard(id) || !AvailablePage(SpellLists.Index(id)))continue;
            bool Needs(Pawn p)=>id=="aid"?BoonTarget(id,p):Eligible(id,p);
            if(id=="aid" && !partyWard && !hurt || !Needs(Caster))continue;
            if(id!="deathWard"){
                int radius=RaidRadius(id);
                bool other=false;
                foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)){
                    if(p==Caster || !Friendly(p) || !InSight(Caster,p,radius) || !Needs(p))continue;
                    other=true;
                    break;
                }
                if(!other)continue;
            }
            if(!RaidReserved(Caster,id) && RaidCast(id,Caster))return;
        }
        if(kit==rangerKit){RaidDisrupt(closest,distance);return;}
        // Favor blasts against an exposed group. Under pressure, create space first.
        bool disruptFirst=UnderPressure(distance) || branch is "Enchantment" or "Illusion";
        if(disruptFirst && RaidDisrupt(closest,distance) || TryTeamBlast(kit) ||
            !disruptFirst && RaidDisrupt(closest,distance))return;
        var foes=RaidTargets();
        var preferred=Caster.mindState?.enemyTarget as Pawn;
        if(preferred!=closest && AdventurerFoe(preferred) && ValidSpellTarget(preferred) && RaidOffense(kit,preferred))return;
        if(RaidOffense(kit,closest))return;
        foreach(var p in foes)
            if(p!=preferred && p!=closest && AdventurerFoe(p) && ValidSpellTarget(p) && RaidOffense(kit,p))return;
    }
}
