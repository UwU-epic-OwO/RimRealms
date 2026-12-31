using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class GuildLedger
{
    // Missing on 0.6.2 offers. Change the contract only when posting the next board.
    internal bool fieldOrders;
    internal bool Field(GuildJob key)=>fieldOrders && (key==GuildJob.Rescue || NewJob(key));
    internal static bool Retired(GuildJob key)=>key is GuildJob.Watch or GuildJob.Crossing or GuildJob.Fold;
    bool Quiet(GuildJob key)=>FrontierRun.Is(key) && (frontier?.peaceful??!Find.Storyteller.difficulty.allowViolentQuests);
    bool Escort=>job==GuildJob.Rescue && !fieldOrders || job==GuildJob.Warrens && frontier?.peaceful==true;
    internal bool Demolition=>job==GuildJob.Sabotage || fieldOrders && job is (GuildJob.Siege or GuildJob.Roadblock or GuildJob.Seal);
    internal bool CombatOrder=>frontier!=null?!frontier.peaceful:Field(job);
    internal List<Pawn> targets=new();
    internal string TargetProgress=>Demolition?"RR_FieldBroken".Translate(job==GuildJob.Roadblock && storesBroken!=0?1:(storesBroken&1)+(storesBroken>>1),job==GuildJob.Siege?2:1).ToString():
        targets.Count==1 && targets[0]!=null?"RR_FieldMark".Translate(targets[0].LabelShortCap).ToString():"RR_FieldCount".Translate(targets.Count).ToString();
    internal void MarkTargets(List<Pawn> guards,bool all){
        targets=all?guards.ToList():guards.Take(1).ToList();
        stage=GuildStage.Assault;
        Find.LetterStack.ReceiveLetter(Title,Terms+"\n"+TargetProgress,LetterDefOf.ThreatSmall,new LookTargets(targets.Cast<Thing>()));
    }
    bool TargetLost(Map map){
        if(Demolition){
            bool first=(storesBroken&1)==0 && storeA?.Map!=map;
            bool second=(storesBroken&2)==0 && storeB?.Map!=map;
            return job switch{GuildJob.Roadblock=>first && second,GuildJob.Seal=>first,_=>first || second};
        }
        return targets==null || targets.Count==0 || targets.Any(p=>p==null || !p.Dead && p.MapHeld!=map);
    }
    bool TargetsDefeated(){
        if(Demolition)return job==GuildJob.Siege?storesBroken==3:storesBroken!=0;
        targets.RemoveAll(p=>p.Dead || p.Downed || p.IsPrisoner || p.Faction==Faction.OfPlayer);
        return targets.Count==0;
    }
    internal void StartField(Map map,Faction faction){
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);
        int wing=Alternate?17:-17;
        var guards=new List<Pawn>();
        bool Guard(PathClass role,int x,int z){
            var cell=GenRadial.RadialCellsAround(At(x,z),4,true).FirstOrDefault(c=>c.InBounds(map) &&
                c.Standable(map) && c.GetFirstPawn(map)==null && c.GetEdifice(map)==null);
            if(cell==default)return false;
            var pawn=GuildCompany.Spawn(map,cell,faction,role,level,false);
            if(pawn==null)return false;
            guards.Add(pawn);
            LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(cell,5f,12f),map,new[]{pawn});
            return true;
        }
        bool placed=job switch{
            GuildJob.Survey=>Guard(PathClass.Ranger,wing,2),
            GuildJob.Roadblock=>Guard(PathClass.Fighter,wing,2),
            GuildJob.Dispatch=>Guard(PathClass.Rogue,0,17),
            GuildJob.Stores=>Guard(PathClass.Rogue,wing,0) && Guard(PathClass.Sorcerer,0,17),
            GuildJob.Seal=>Guard(PathClass.Warlock,wing,2) && Guard(PathClass.Fighter,0,-2),
            _=>Guard(PathClass.Fighter,wing,0) && Guard(PathClass.Ranger,-wing,0)
        };
        if(!placed){Close(false);return;}
        if(!Demolition){
            if(job==GuildJob.Rescue)GuildEncounter.SpawnCaptive(map,this,faction,At(17,17));
            if(job is GuildJob.Stores or GuildJob.Salvage){
                var goods=ThingMaker.MakeThing(job==GuildJob.Stores?ThingDefOf.MealSurvivalPack:ThingDefOf.Steel);
                goods.stackCount=job==GuildJob.Stores?5:35;
                GenPlace.TryPlaceThing(goods,At(0,17),map,ThingPlaceMode.Near);
            }
            MarkTargets(guards,true);
            return;
        }
        Thing Place(int side){
            var cell=job switch{GuildJob.Roadblock=>At(side,8),GuildJob.Seal=>At(0,17),_=>At(side,0)};
            if(job==GuildJob.Roadblock && cell.GetEdifice(map) is Building_Door door)door.Destroy();
            if(!cell.Standable(map) || cell.GetEdifice(map)!=null)return null;
            var t=ThingMaker.MakeThing(ThingDef.Named("RR_Field"+job));
            t.SetFactionDirect(faction);
            return GenSpawn.Spawn(t,cell,map);
        }
        storeA=Place(-17);
        if(job!=GuildJob.Seal)storeB=Place(17);
        if(storeA==null || job!=GuildJob.Seal && storeB==null){Close(false);return;}
        stage=GuildStage.Assault;
        Find.LetterStack.ReceiveLetter(Title,Terms,LetterDefOf.ThreatSmall,new LookTargets(new[]{storeA,storeB}.Where(t=>t!=null)));
    }
}
