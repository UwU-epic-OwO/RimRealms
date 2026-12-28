using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void AdventurerBuildChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        int[] scores={12,14,11,13,10,12};
        int tested=0;
        foreach(C path in Enum.GetValues(typeof(C))){
            var branches=ClassCatalog.Options(path).Where(s=>s!="Beast Master").ToArray();
            check(branches.SequenceEqual(Enumerable.Range(0,branches.Length).Select(i=>RaidSubclass(path,i))) &&
                branches.Contains(RaidSubclass(path,int.MinValue)),path+" seeded subclass rotation");
            foreach(var branch in branches)
            for(int rank=1;rank<=20;rank++){
                foreach(bool ranged in new[]{false,true}){
                    var draft=AdventurerDraft(path,rank,ranged,scores,branch);
                    string id=$"{path} {rank} · {branch} · {(ranged?"ranged":"melee")}";
                    if(draft==null || draft.Level!=rank || draft.Rank(path)!=rank || draft.XP!=0 ||
                        draft.HasPending || draft.UnclaimedBoon!=0 || draft.Points!=0 ||
                        rank>=3 && draft.Subclass(path)!=branch ||
                        rank<3 && !string.IsNullOrEmpty(draft.Subclass(path)) ||
                        Enumerable.Range(0,6).Any(i=>scores[i]+draft.Spent(i)>20) ||
                        Progression.Unpack(draft.Pack()).Pack()!=draft.Pack())
                        throw new InvalidOperationException("Invalid adventurer draft · "+id);
                    tested++;
                }
            }
            check(true,path+" melee and ranged choices survive serialization from 1 to 20");

            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            try{
                var c=p.GetComp<OriginComp>();
                string sub=path==C.Fighter?"Battle Master":null;
                check(c.MakeAdventurer(path,20,sub) && c.HostileAdventurer && c.Build.Rank(path)==20 &&
                    !c.MakeAdventurer(path,10) && Progression.Unpack(c.Build.Pack()).Pack()==c.Build.Pack(),
                    "Off-map "+path+" generated once with a valid epic boon");
                if(path==C.Fighter)check(c.ManeuversToLearn==0 && Enumerable.Range(0,4).All(c.Knows),
                    "Veteran Battle Master knows every maneuver");
                if(path==C.Artificer)check(c.Build.Subclass(path)=="Alchemist" && AdventurerParty.Role(path)<0,
                    "An explicit Artificer defaults to Alchemist without joining raid rotation");
                if(path!=C.Barbarian)continue;
                GenSpawn.Spawn(p,Arrivals(Caster.Position,15,false).First(cell=>cell.GetFirstPawn(map)==null),map);
                p.SetFaction(Faction.OfPlayer);
                var before=c.Read().Scores.ToArray();
                var replacement=AdventurerDraft(C.Monk,20,false,null);
                var preview=Enumerable.Range(0,6).Select(i=>c.ChoiceScore(replacement,i)).ToArray();
                check(c.CanRebuildAdventurer && c.CommitRecruit(replacement) && !c.HasRecruitRebuild &&
                    c.Build.Rank(C.Monk)==20 && c.Build.UnclaimedBoon==0,"Rebuild an epic Barbarian as a Monk");
                var data=c.Read();
                var after=data.Scores.ToArray();
                c.ApplySpent(data);
                check(after.SequenceEqual(data.Scores) && !before.SequenceEqual(after) && preview.SequenceEqual(after),
                    "Rebuild recalculates the new capstone once");
            }finally{
                if(!p.Destroyed)p.Destroy();
            }
        }
        check(AdventurerDraft(C.Ranger,20,false,scores,"Beast Master")==null &&
            AdventurerDraft(C.Fighter,20,false,scores,"Evocation")==null,"Unsupported raid branches rejected");
        log($"Checked {tested} hostile builds and {Enum.GetValues(typeof(C)).Length} capstones");
    }
}
