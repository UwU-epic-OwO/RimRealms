using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void AdventurerChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var pirates=Faction.OfPirates;
        var snapshot=Path.Combine(GenFilePaths.SaveDataFolderPath,"adventurers.txt");
        if(!reload){
            check(DefDatabase<IncidentDef>.GetNamedSilentFail("RimRealms_SkywyrmArrival")==null,"Core has no skywyrm incident");
            check(Bestiary.Entries.Length==0 &&
                DefDatabase<IncidentDef>.GetNamedSilentFail("RimRealms_MonsterPassage")==null &&
                DefDatabase<IncidentDef>.GetNamedSilentFail("RimRealms_MonsterAmbush")==null &&
                DefDatabase<QuestScriptDef>.GetNamedSilentFail("RR_TheGuardedHoard")==null &&
                DefDatabase<QuestScriptDef>.GetNamedSilentFail("RR_TheLostVault")==null &&
                DefDatabase<PawnKindDef>.GetNamedSilentFail("RimRealms_Hydra")==null,
                "Core alone has no Bestiary wildlife, encounters or guarded quests");
            bool OrdinaryRaid(float points){
                var old=map.mapPawns.AllPawnsSpawned.Select(p=>p.thingIDNumber).ToHashSet();
                var incident=new IncidentParms{
                    target=map,faction=pirates,points=points,forced=true,
                    raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn
                };
                bool success=IncidentDefOf.RaidEnemy.Worker.TryExecute(incident);
                var added=map.mapPawns.SpawnedPawnsInFaction(pirates).Where(p=>!old.Contains(p.thingIDNumber)).ToList();
                log($"Requested {points} pirate raid. Generated {success} for {incident.points} points, {added.Count} arrivals.");
                return success && added.Count>0 && added.All(p=>p.GetComp<OriginComp>()?.Active!=true);
            }
            var rules=RimDndMod.Settings;
            int saved=rules.raiderFrequency;
            try{
                rules.raiderFrequency=3;
                check(OrdinaryRaid(175),"First small pirate raid stays ordinary at maximum frequency");
                rules.raiderFrequency=0;
                check(OrdinaryRaid(1250),"Off leaves a large pirate raid ordinary");
            }finally{rules.raiderFrequency=saved;}
            check(new RaidLevels(Array.Empty<int>()).leader==1 &&
                new RaidLevels(new[]{20,10,6,2,0}).party==12,"Unclassed baseline and strongest three");
            var oldBuild=build;
            build=AdventurerDraft(C.Fighter,16,true,null);
            var limits=RaidLevels.For(map);
            check(limits.leader==16,"Colony veteran sets the leader ceiling");
            var previous=map.mapPawns.AllPawnsSpawned.Select(p=>p.thingIDNumber).ToArray();
            var parms=new IncidentParms{
                target=map,faction=pirates,points=8500f,forced=true,
                raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn
            };
            check(IncidentDefOf.RaidEnemy.Worker.TryExecute(parms),"8500-point pirate raid walks in");
            build=oldBuild;
            var arrivals=map.mapPawns.AllPawnsSpawned.Where(p=>!previous.Contains(p.thingIDNumber)).ToList();
            check(arrivals.Count>0 && arrivals.All(p=>p.Faction==pirates && p.RaceProps.Humanlike && p is not SummonedPawn),
                "Ordinary pirate raid brings no monsters or summons");
            int specialists=arrivals.Count(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true);
            float spent=arrivals.Where(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true).Sum(p=>{
                int rank=p.GetComp<OriginComp>().Build.Level;
                float power=p.kindDef.combatPower;
                return Math.Max(10*rank,Experience.RaidCost(power,rank)-power);
            });
            check(spent>0 && spent<=limits.Reserve(parms.points,saved)+.01f,"Class upgrades fit the standard raid reserve");
            var crew=arrivals.Select(p=>p.GetComp<OriginComp>()).Where(p=>p?.HostileAdventurer==true).ToList();
            log("Roster · "+string.Join(", ",crew.Select(c=>c.ClassLabel)));
            check(Find.LetterStack.LettersListForReading.OfType<ChoiceLetter>().Any(l=>
                l.Text.ToString().Contains($"Adventurers ({crew.Count})")),"Vanilla raid letter includes the party");
            var novices=AdventurerParty.Plan(arrivals,5,new RaidLevels(new[]{0,0}),5000);
            check(novices.Count==5 && novices.All(n=>n.rank==1),"Wealth cannot overlevel an unclassed colony");
            var epic=AdventurerParty.Plan(arrivals,4,new RaidLevels(new[]{20,12,10,1}),5000);
            check(epic.Count==4 && epic.First().rank==20 && epic.Skip(1).All(n=>n.rank==14) &&
                epic.Select(n=>n.pawn).Distinct().Count()==4 && epic.Select(n=>n.path).Distinct().Count()==4,
                "Same raiders scale with the colony and fill distinct roles");
            check(AdventurerParty.Plan(arrivals,5,limits,9).Count==0,"Cannot overspend on a single elite");
            check(crew.Max(c=>c.Build.Level)==16 && crew.Count(c=>c.Build.Level>limits.party)<=1,
                "Veteran leader and allies respect local levels");
            check(crew.Select(c=>AdventurerParty.Role(c.Build.ClassAt(1))).Distinct().Count()>=3 &&
                crew.Any(c=>AdventurerParty.Role(c.Build.ClassAt(1))==1),"Large raid mixes roles and support");
            check(crew.Where(c=>AdventurerParty.Role(c.Build.ClassAt(1))==0)
                .All(c=>c.Caster.equipment?.Primary?.def.IsRangedWeapon!=true),"Frontline specialists suit their weapons");
            log($"Pirates · {specialists} specialists among {arrivals.Count} arrivals");
            check(specialists>0 && specialists<arrivals.Count,"Raid naturally mixes specialists with regular pirates");
        }
        var active=map.mapPawns.SpawnedPawnsInFaction(pirates).Select(p=>p.GetComp<OriginComp>())
            .Where(c=>c?.HostileAdventurer==true).OrderBy(c=>c.Caster.thingIDNumber).ToArray();
        check(active.Length>0 && active.All(c=>c.Build.Level is >=1 and <=20 && !c.Build.HasPending &&
            c.Build.Classes.Count()==1 && c.Build.UnclaimedBoon==0),
            "Living specialists have complete, bounded class builds");
        var records=active.Select(c=>c.Caster.thingIDNumber+" "+c.Build.Pack()).ToArray();
        if(!reload){
            File.WriteAllLines(snapshot,records);
            return;
        }
        check(File.ReadAllLines(snapshot).SequenceEqual(records),"Same hostile pawns retain classes, choices and XP on reload");
        var recruit=active.First(c=>!c.Caster.Downed && !c.CastingSpell);
        int level=recruit.Build.Level;
        recruit.Build.XP=17;
        check(!recruit.CanRebuildAdventurer,"Hostiles cannot be rebuilt");
        recruit.Caster.SetFaction(Faction.OfPlayer);
        check(!recruit.HostileAdventurer && recruit.CanRebuildAdventurer,"Recruitment ends hostile control and unlocks rebuilding");
        check(!recruit.CommitRecruit(new Progression()),"Wrong-level draft leaves the rebuild available");
        var path=recruit.Build.Fighter>0?C.Barbarian:C.Fighter;
        var draft=new Progression{XP=Experience.Total(level)};
        for(int n=1;n<=level;n++){
            string training=draft.NeedsTraining(path)?"Athletics":"";
            string style=n==1 && path==C.Fighter?"Defense":"";
            string sub=n==3?(path==C.Fighter?"Champion":"Berserker"):"";
            check(draft.Take(path,training,style,sub),"Recruit draft rank "+n);
        }
        check(!recruit.CommitRecruit(draft) && draft.SetGrant("Origin","Alert") && !draft.HasPending,
            "Recruit needs an origin before committing");
        check(recruit.CommitRecruit(draft) && recruit.Build.Rank(path)==level && recruit.Build.XP==17 &&
            recruit.Build.Origin=="Alert","Recruit changes class without losing levels or earned XP");
        check(!recruit.CanRebuildAdventurer && !recruit.CommitRecruit(draft),"Recruit can only rebuild once");
    }
}
