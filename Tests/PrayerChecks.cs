using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CheckSilenceArea(bool reload,Action<bool,string> check){
        var map=Caster.Map;
        IntVec3 center;
        if(reload){
            var owner=map.mapPawns.AllPawnsSpawned.Select(p=>p.GetComp<OriginComp>())
                .First(c=>c?.SilenceArea(map)!=null);
            center=owner.focusField.center;
            check(map.mapPawns.AllPawnsSpawned.Any(p=>p.Position==center && p.GetComp<OriginComp>().Silenced),"Sphere restored");
        }else{
            center=PrepareCombatField(map);
            map.weatherManager.TransitionTo(WeatherDefOf.Clear);
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame+(int)((1.48f-GenLocalDate.DayPercent(map))*60000)%60000);
            OriginComp Spawn(int x,int z,PathClass path,bool friendly){
                var p=GuildCompany.Spawn(map,center+new IntVec3(x,0,z),friendly?GuildCompany.Register():Faction.OfAncientsHostile,path,9,false);
                if(friendly)p.SetFaction(Faction.OfPlayer);
                p.Rotation=Rot4.South;
                return p.GetComp<OriginComp>();
            }
            var source=Spawn(-7,0,PathClass.Cleric,true);
            var second=Spawn(-6,3,PathClass.Cleric,true);
            var ally=Spawn(-2,1,PathClass.Ranger,true);
            var target=Spawn(0,0,PathClass.Wizard,false);
            var outside=Spawn(6,1,PathClass.Warlock,false);
            Spawn(2,-2,PathClass.Fighter,false);
            target.spells=new SpellState{cast="ray",target=source.Caster};
            source.StartSilence(center);
            check(!target.CastingSpell && target.Silenced && ally.Silenced && !outside.Silenced &&
                !source.Silenced && !source.FocusFree,"Interrupt and both factions");
            check(target.ComponentProblem("bolt")!=null && target.ComponentProblem("iceKnife")==null &&
                (target.Protection().immune&DamageFamily.Thunder)!=0,"Speech and thunder");
            var origin=target.Caster.Position;
            target.Caster.Position=center+new IntVec3(5,0,0);
            check(!target.Silenced && target.ComponentProblem("bolt")==null,"Walk out");
            target.Caster.Position=center+new IntVec3(4,0,0);
            check(target.Silenced,"Re-enter radius");
            target.Caster.Position=origin;
            second.StartSilence(center);
            source.EndConcentration();
            check(target.Silenced,"Overlapping fields");
            second.EndConcentration();
            check(!target.Silenced && !ally.Silenced,"Drop focus");
            source.StartSilence(center);
            source.focusField.end=PowerTick;
            check(!target.Silenced,"Expire");
            source.StartSilence(center);
            GameDataSaveLoader.SaveGame("Quiet");
        }
        Find.Selector.ClearSelection();
        Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted()+new UnityEngine.Vector3(2,0,-1),7f);
    }
    internal void ProbePrayers(Action<bool,string> check)
    {
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        var victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        try {
            GenSpawn.Spawn(victim,cell,map);
            var foe=victim.GetComp<OriginComp>();
            foe.spells=new SpellState{cast="ray",target=Caster};
            check(ResolveCombatPrayer("silence",victim) && foe.Silenced && !foe.CastingSpell && Silenced,
                "Silence interrupts enemies and covers the nearby caster");
            EndConcentration();
            check(!Silenced && !foe.Silenced,"Silence ends with concentration");
            foreach(var id in new[]{"guiding","inflict","strike","sun","flare"})
                check(CombatPrayerTarget(id,victim) && !CombatPrayerTarget(id,Caster),"Hostile targeting "+id);
            foe.guideEnd=PowerTick+600;
            bool absorbed=false;
            var hit=new DamageInfo(DamageDefOf.Bullet,10);
            foe.PrayerDamage(ref hit,ref absorbed);
            foe.PrayerDamage(ref hit,ref absorbed);
            check(!absorbed && hit.Amount==15,"Guidance consumed once");
            check(foe.ResolveCombatPrayer("mirror",victim),"Mirror Image cast");
            for(int i=0;i<4;i++){
                absorbed=false;
                hit=new DamageInfo(DamageDefOf.Bullet,10);
                foe.PrayerDamage(ref hit,ref absorbed);
                check(absorbed==(i<3),"Mirror Image hit "+(i+1));
            }
            check(ResolveCombatPrayer("inflict",victim),"Touch attack");
        }finally{
            if(victim.Spawned)victim.DeSpawn();
            if(victim.Corpse?.Spawned==true)victim.Corpse.DeSpawn();
        }
        var ally=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,map.Tile);
        try {
            GenSpawn.Spawn(ally,cell,map);
            var c=ally.GetComp<OriginComp>();
            var wound=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"),ally,ally.RaceProps.body.corePart);
            wound.Severity=3;
            ally.health.AddHediff(wound);
            check(ResolveCombatPrayer("lifePrayer",ally) && WorstWound(ally)==null,"Prayer heals ally");
            foreach(var id in new[]{"weapon","blade","spirits"}){
                check(c.ResolveCombatPrayer(id,ally) && !c.CombatPrayerTarget(id,ally),"Active "+id);
                for(int tick=0;tick<600;tick++)c.TickPrayers(1);
                check(c.CombatPrayerTarget(id,ally),"Expired "+id);
            }
        }finally{
            if(ally.Spawned)ally.DeSpawn();
        }
    }
}
