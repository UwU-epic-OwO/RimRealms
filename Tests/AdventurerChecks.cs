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
            bool OrdinaryRaid(float points){
                var old=map.mapPawns.AllPawnsSpawned.Select(p=>p.thingIDNumber).ToHashSet();
                var incident=new IncidentParms{
                    target=map,faction=pirates,points=points,forced=true,
                    raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn
                };
                if(!IncidentDefOf.RaidEnemy.Worker.TryExecute(incident))return false;
                var added=map.mapPawns.SpawnedPawnsInFaction(pirates).Where(p=>!old.Contains(p.thingIDNumber)).ToList();
                return added.Count>0 && added.All(p=>p.GetComp<OriginComp>()?.Active!=true);
            }
            var rules=RimDndMod.Settings;
            int saved=rules.raiderFrequency;
            try{
                rules.raiderFrequency=3;
                check(OrdinaryRaid(175),"First small pirate raid stays ordinary at maximum frequency");
                rules.raiderFrequency=0;
                check(OrdinaryRaid(1250),"Off leaves a large pirate raid ordinary");
            }finally{rules.raiderFrequency=saved;}
            var previous=map.mapPawns.AllPawnsSpawned.Select(p=>p.thingIDNumber).ToArray();
            var parms=new IncidentParms{
                target=map,faction=pirates,points=2400f,forced=true,
                raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn
            };
            check(IncidentDefOf.RaidEnemy.Worker.TryExecute(parms),"2400-point pirate raid walks in");
            var arrivals=map.mapPawns.AllPawnsSpawned.Where(p=>!previous.Contains(p.thingIDNumber)).ToList();
            check(arrivals.Count>0 && arrivals.All(p=>p.Faction==pirates && p.RaceProps.Humanlike && p is not SummonedPawn),
                "Ordinary pirate raid brings no monsters or summons");
            int specialists=arrivals.Count(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true);
            float spent=arrivals.Where(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true).Sum(p=>{
                int rank=p.GetComp<OriginComp>().Build.Level;
                float power=p.kindDef.combatPower;
                return Math.Max(10*rank,Experience.RaidCost(power,rank)-power);
            });
            check(spent>0 && spent<=parms.points*.12f+.01f,"Class upgrades fit the standard raid reserve");
            log($"Pirates · {specialists} specialists among {arrivals.Count} arrivals");
            check(specialists>0 && specialists<arrivals.Count,"Raid naturally mixes specialists with regular pirates");
        }
        var active=map.mapPawns.SpawnedPawnsInFaction(pirates).Select(p=>p.GetComp<OriginComp>())
            .Where(c=>c?.HostileAdventurer==true).OrderBy(c=>c.Caster.thingIDNumber).ToArray();
        check(active.Length>0 && active.All(c=>c.Build.Level is >=1 and <=6 && !c.Build.HasPending &&
            c.Build.Classes.Single() is C.Fighter or C.Barbarian or C.Wizard or C.Cleric),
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
