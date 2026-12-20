using System;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeTransmute(Action<bool,string> check){
        var old=(boons,boonFocus,boonDeadline,boonRecipients,sizePick,enhancePick,breathPick,breathUntil,breathRank,breathDC,breathReady,breathType,deafUntil);
        try{
            boons=null;boonFocus=null;boonRecipients=null;
            enhancePick=(int)Ability.INT;
            CastBoon("enhance",Caster,2);
            check(BoonFactor("ResearchSpeed")==1.5 && BoonFactor("CarryingCapacity")==1 && EnhancedSave(Ability.INT) &&
                !EnhancedSave(Ability.STR),"Enhance Ability grants only the chosen ability");
            sizePick=1;
            CastBoon("enlarge",Caster,2);
            check(MagicScale<1 && BoonFactor("MoveSpeed")==1.4 && BoonFactor("CarryingCapacity")==.5,"Reduce grants agility at a cost");
            EndBoonFocus();
            check(MagicScale==1 && BoonFactor("MoveSpeed")==1,"Size changes end with concentration");
            var map=Caster.Map;
            var aim=GenRadial.RadialCellsAround(Caster.Position,24,false).First(c=>GroundTarget("prismWall",c));
            zoneCenter=aim;zoneEnd=PowerTick+1200;
            try{
                BuildPrism();
                var center=prismPanels[2];
                check(prismPanels.Count==5 && !aim.Walkable(map) && Layer(center)==0,"Prismatic Wall creates five physical panels");
                center.HitPoints=120;
                check(Layer(center)==3,"Damaging a prism opens the acid layer");
            }finally{FadePrism();}
            check(aim.Walkable(map),"Dismissing prismatic panels restores walkability");
            breathPick=3;
            CastStrike("dragonBreath",Caster,2);
            check(breathType==3 && breathUntil==PowerTick+1800 && !StrikeTarget("dragonBreath",Caster),"Dragon breath keeps the chosen element and prevents stacking");
            RenewDeafness(PowerTick+120);
            check(Caster.health.capacities.GetLevel(PawnCapacityDefOf.Hearing)==0 && ControlFactor("MeleeDodgeChance")==.5,"Deafness suppresses hearing and evasion");
            deafUntil=PowerTick;CheckHearing();
            check(!Deafened,"Deafness expires");
            var origin=Caster.Position;
            bool draft=Caster.Drafted;
            var cooldown=leapReady;
            var clock=map.GetComponent<StillTime>();
            var other=map.mapPawns.FreeColonistsSpawned.First(p=>p!=Caster);
            try{
                Caster.drafter.Drafted=true;
                Caster.stances.CancelBusyStanceHard();
                if(origin.Roofed(map))Transport(Caster,Arrivals(origin,20,false).First(c=>!c.Roofed(map)));
                CastBoon("flight",Caster,3);
                var dest=Arrivals(Caster.Position,10,false).First(c=>LeapSite("flight",18,c));
                Leap("flight",18,dest);
                var flyer=dest.GetThingList(map).OfType<PawnFlyer>().First(f=>f.FlyingPawn==Caster);
                clock.Start(other);
                for(int k=0;k<240 && flyer.Spawned;k++)flyer.DoTick();
                check(!Caster.Spawned && flyer.Spawned,"Time Stop freezes an actual flying pawn in transit");
                clock.Interrupt(other);
                for(int k=0;k<240 && flyer.Spawned;k++)flyer.DoTick();
                check(Caster.Spawned && Caster.Position==dest && HasBoon("flight") && boonFocus=="flight",
                    "Self-cast Fly lands and retains concentration");
            }finally{
                clock.Interrupt(other);
                EndConcentration();
                leapReady=cooldown;
                if(Caster.Spawned){Transport(Caster,origin);Caster.drafter.Drafted=draft;}
            }
        }finally{
            (boons,boonFocus,boonDeadline,boonRecipients,sizePick,enhancePick,breathPick,breathUntil,breathRank,breathDC,breathReady,breathType,deafUntil)=old;
            Caster.health.capacities.Notify_CapacityLevelsDirty();
            Invalidate();
        }
    }
}
