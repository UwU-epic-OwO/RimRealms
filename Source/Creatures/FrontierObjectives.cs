using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

internal sealed partial class FrontierRun
{
    Pawn competitor,chief;
    List<Thing> traps=new();
    bool warned,defended,defeated,collapsed;
    int holdTicks;
    bool Partner=>partner!=null && !partner.defeated && !partner.def.permanentEnemy;
    internal string HoldStatus=>!defended?"RR_FrontierHold".Translate(Math.Max(0,600-holdTicks).ToStringTicksToPeriod()).ToString():
        defeated || Done("Truce")?"RR_FrontierSecure".Translate().ToString():
        Partner?(HostilePartner!=null?"RR_FrontierTalk":"RR_FrontierMediator").Translate(partner.Name).ToString():"RR_FrontierDuel".Translate().ToString();
    void ExposeObjectives(){
        Scribe_References.Look(ref competitor,"rival");
        Scribe_References.Look(ref chief,"chief");
        Scribe_Collections.Look(ref traps,"traps",LookMode.Reference);
        Scribe_Values.Look(ref collapsed,"collapsed");
        Scribe_Values.Look(ref warned,"warned");
        Scribe_Values.Look(ref defended,"defended");
        Scribe_Values.Look(ref defeated,"defeated");
        Scribe_Values.Look(ref holdTicks,"holdTicks");
    }
    static bool Fighting(Pawn p,Map map)=>p?.Map==map && p.Spawned && !p.Dead && !p.Downed &&
        p.HostileTo(Faction.OfPlayer) && !p.IsPrisoner;

    void StartMine(Map map){
        Post(map,"Survey",-14,2);
        Post(map,"Refuge",14,14);
        if(peaceful)return;
        Post(map,"Switch",0,-12);
        foreach(int x in new[]{-14,14})
            foreach(int z in new[]{-4,4}){
                var trap=ThingMaker.MakeThing(ThingDef.Named("TrapSpike"),ThingDefOf.WoodLog);
                trap.SetFactionDirect(Faction.OfAncientsHostile);
                traps.Add(GenSpawn.Spawn(trap,At(map,x,z),map));
            }
        for(int i=0;i<count;i++)Guard(map,i%2==0?-14:14,i<2?i==0?0:11:i<4?2:12+i-4,
            i%2==0?PathClass.Rogue:PathClass.Ranger,i==3);
        if(job==GuildJob.MineCollapse)limit=GuildLedger.Now+10800;
    }
    bool MineWon(Map map){
        if(limit>0 && !warned && GuildLedger.Now>=limit-3600){
            warned=true;
            Messages.Message("RR_FrontierFall".Translate(),new TargetInfo(At(map,0,6),map),MessageTypeDefOf.ThreatBig);
        }
        // Only the central gallery falls. The parallel escape routes stay open.
        if(warned && GuildLedger.Now>=limit-3000 && !collapsed){
            collapsed=true;
            for(int x=-1;x<=1;x++){
                var cell=At(map,x,6);
                if(cell.GetThingList(map).Count==0)GenSpawn.Spawn(ThingDef.Named("Granite"),cell,map);
            }
        }
        return Done("Survey") && Done("Refuge");
    }

    void StartHold(Map map){
        Post(map,"Village",0,-9);
        Post(map,"Standard",0,16);
        Post(map,"Challenge",-14,0);
        if(Partner)Post(map,"Truce",14,0);
        chief=Guard(map,0,13,PathClass.Barbarian);
        for(int i=1;i<count;i++){
            var role=i switch{2=>PathClass.Cleric,3=>PathClass.Wizard,_=>PathClass.Fighter};
            Guard(map,i==1?0:i%2==0?-3:3,i==1?1:10+i,role);
        }
    }
    static void Attack(Pawn pawn){
        pawn.GetLord()?.RemovePawn(pawn);
        LordMaker.MakeNewLord(pawn.Faction,new LordJob_AssaultColony(pawn.Faction,canKidnap:false,
            canTimeoutOrFlee:false,canSteal:false),pawn.Map,new[]{pawn});
    }
    bool HoldWon(GuildLedger g,Map map){
        if(chief==null || chief.Dead || chief.Downed || chief.IsPrisoner || chief.Faction==Faction.OfPlayer)defeated=true;
        if(!defended && Done("Village")){
            if(!warned){
                warned=true;
                var attacker=guards.Skip(1).FirstOrDefault(p=>Fighting(p,map));
                if(attacker!=null)Attack(attacker);
                Messages.Message("RR_FrontierStand".Translate(),posts[1],MessageTypeDefOf.ThreatSmall);
            }
            bool present=g.party.Any(p=>p?.Map==map && !p.Downed && p.Position.InHorDistOf(At(map,0,-9),5));
            if(!present)holdTicks=0;
            else if(++holdTicks>=600 && !guards.Any(p=>Fighting(p,map) && p.Position.InHorDistOf(At(map,0,-9),7))){
                defended=true;
                Messages.Message(HoldStatus,posts[1],MessageTypeDefOf.PositiveEvent);
            }
        }
        return defended && Done("Standard") && (defeated || Done("Truce"));
    }
}
