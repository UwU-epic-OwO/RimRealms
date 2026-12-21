using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed class BestiaryPowerProperties : CompProperties
{
    public BestiaryPowerProperties(){compClass=typeof(BestiaryPowerComp);}
}

// Only our races opt in. External providers keep their own combat controllers.
public sealed class BestiaryPowerComp : ThingComp
{
    Pawn Beast=>(Pawn)parent;
    bool Wolf=>parent.def.defName=="RimRealms_WinterWolf";
    bool Lizard=>parent.def.defName=="RimRealms_Basilisk";
    int readyAt,scan;
    internal string PowerName=>Wolf?"Frost breath":Lizard?"Petrifying gaze":"Crushing embrace";
    internal string Status=>Block??(Wolf?"7-cell cone · 14 cold damage":Lizard?"9 cells · DC 14 CON · restrain for 4s":"Melee · DC 14 STR · grapple for 3s");

    public override void PostExposeData()=>Scribe_Values.Look(ref readyAt,"rrMonsterReady");

    static bool Sight(Pawn p)=>p.health.capacities.CapableOf(PawnCapacityDefOf.Sight);
    bool HasPart(string group){
        var set=Beast.health.hediffSet;
        foreach(var part in Beast.RaceProps.body.AllParts)
            if(part.groups?.Any(g=>g.defName==group)==true && !set.PartIsMissing(part) && set.GetPartHealth(part)>0)return true;
        return false;
    }
    string Block{
        get{
            var p=Beast;
            if(!p.Spawned || p.Dead || p.Downed || !p.Awake() || p.stances.stunner.Stunned ||
                p.GetComp<OriginComp>()?.HasForm==true)return "Unavailable";
            if(!p.ageTracker.Adult)return "Available at age 1";
            if(p.Faction==Faction.OfPlayer && p.training?.HasLearned(TrainableDefOf.Release)!=true)return "Requires Attack training";
            if(Wolf && !HasPart("Teeth"))return "Requires a jaw";
            if(Lizard && !Sight(p))return "Requires sight";
            if(!Wolf && !Lizard && (!HasPart("FrontLeftPaw") || !HasPart("FrontRightPaw")))return "Requires both front paws";
            int remaining=readyAt-GenTicks.TicksGame;
            return remaining>0?$"Ready in {(remaining+59)/60}s":null;
        }
    }

    bool Enemy(Pawn t){
        var p=Beast;
        if(t==null || t==p || !t.Spawned || t.Map!=p.Map || t.Downed || t.Dead || t.IsPrisoner ||
            !p.HostileTo(t) || t.IsPsychologicallyInvisible() || t.GetComp<OriginComp>()?.Controlled(Condition.Veiled)==true)return false;
        if(Wolf || Lizard)return t.Position!=p.Position && p.Position.InHorDistOf(t.Position,Wolf?7:9) &&
            GenSight.LineOfSight(p.Position,t.Position,p.Map,true);
        return p.Position.AdjacentTo8WayOrInside(t.Position);
    }

    internal bool UsePower(Pawn target){
        if(readyAt>GenTicks.TicksGame || Block!=null || !Enemy(target))return false;
        var p=Beast;
        if(Wolf){
            readyAt=GenTicks.TicksGame+480;
            var foes=GenRadial.RadialDistinctThingsAround(p.Position,p.Map,7,false).OfType<Pawn>().Where(Enemy).ToArray();
            CombatFeedback.Play(BattleCue.Frost,p.DrawPos,p.Map);
            DragonBody.Exhale(p,target,foes,14,DamageFamily.Cold);
            return true;
        }
        var victim=target.GetComp<OriginComp>();
        if(victim==null || victim.Controlled(Condition.Restrained|Condition.Grappled))return false;
        if(Lizard && (!Sight(target) || !victim.Creature.LivingBody || !target.Awake() || p.IsPsychologicallyInvisible()))return false;
        readyAt=GenTicks.TicksGame+(Lizard?600:360);
        CombatFeedback.Play(Lizard?BattleCue.Focus:BattleCue.Fury,p.DrawPos,p.Map);
        victim.BestiarySave(p,PowerName,Lizard);
        return true;
    }

    public override void CompTickInterval(int delta){
        if(!Beast.Spawned || readyAt>GenTicks.TicksGame || (scan-=delta)>0)return;
        scan=25;
        // Only join fights the animal has already chosen. Never provoke nearby wildlife.
        var foe=Beast.CurJobDef==JobDefOf.AttackMelee?Beast.CurJob.targetA.Thing as Pawn:null;
        foe??=Beast.mindState?.enemyTarget as Pawn;
        if(foe!=null)UsePower(foe);
    }
}

public sealed partial class OriginComp
{
    internal void BestiarySave(Pawn source,string effect,bool gaze){
        if(RollSave(source.thingIDNumber,source.LabelShort,gaze?Ability.CON:Ability.STR,14,effect))return;
        ApplyControl(gaze?Condition.Restrained:Condition.Grappled,gaze?240:180,source);
        CombatFeedback.Play(gaze?BattleCue.Block:BattleCue.Impact,Caster.DrawPos,Caster.Map,false);
    }
}
