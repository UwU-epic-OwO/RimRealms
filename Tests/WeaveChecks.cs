using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ShowStatusSamples(){
        int i=0;
        foreach(var p in Caster.Map.mapPawns.FreeColonistsSpawned.ToList()){
            if(p.Dead || p.Downed)continue;
            var c=p.GetComp<OriginComp>();
            p.drafter.Drafted=true;
            c.build=new Progression{XP=20000};
            c.build.Take(PathClass.Wizard,"Scholarship","");
            c.spells=new SpellState();
            c.armorUntil=c.guidedUntil=0;
            if(i==0){c.armorUntil=PowerTick+500;}
            if(i==1){c.spells.shieldUntil=PowerTick+360;c.spells.shield=ShieldCapacity;}
            if(i==2){c.spells.hasteUntil=PowerTick+500;c.spells.grantedHasteUntil=PowerTick+500;c.spells.hasteSource=c.Caster;}
            i++;
        }
    }
    internal void WardDemo(){
        armorUntil=PowerTick+1000;
        spells.shield=ShieldCapacity;spells.shieldUntil=PowerTick+360;
        spells.hasteUntil=PowerTick+500;spells.grantedHasteUntil=PowerTick+500;spells.hasteSource=Caster;
        guidedUntil=PowerTick+500;
    }
    internal void ClearDemo(){
        armorUntil=guidedUntil=0;spells=new SpellState();
    }

    internal void StartRanged(Action<bool,string> check)
    {
        Caster.jobs.StopAll();
        Caster.pather.StopDead();
        Caster.drafter.Drafted=true;
        Caster.equipment.DropAllEquipment(Caster.Position,false);
        var gun=(ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_AssaultRifle"));
        Caster.equipment.AddEquipment(gun);
        build=new Progression();build.Take(PathClass.Wizard,"Scholarship","");
        spells=new SpellState();pausedAutomation=false;policies=null;nextSpellCheck=0;
        Caster.stances.SetStance(new Stance_Mobile());
        var beast=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"),null,Caster.Map.Tile);
        var map=Caster.Map;
        foreach(var cell in GenRadial.RadialCellsAround(Caster.Position,14,false).Reverse()){
            if(!SafeCell(cell) || cell.Fogged(map) || !GenSight.LineOfSight(Caster.Position,cell,map,true))continue;
            GenSpawn.Spawn(beast,cell,map);
            var job=JobMaker.MakeJob(JobDefOf.AttackStatic,beast);
            job.verbToUse=Caster.equipment.PrimaryEq.PrimaryVerb;
            Caster.jobs.TryTakeOrderedJob(job,requestQueueing:false);
            if(SafeShot(beast,false)){
                beast.stances.stunner.StunFor(900,Caster);
                SetMode("bolt",AutoMode.Eager);
                nextSpellCheck=PowerTick+15;
                check(OrderedTarget()==beast,"Live assault rifle order");
                return;
            }
            Caster.jobs.StopAll();beast.DeSpawn();
        }
        check(false,"Find clear range for rifle test");
    }
    internal string WeaveStatus=>$"Rifle: {Caster.CurJobDef} / {Caster.stances.curStance.GetType().Name} · {AutoHint(new CombatAction{Id="bolt"})} · {OrderedTarget()?.LabelShort} · {spells.cast} · {Caster.Drafted}";
    internal bool Woven=>CastingSpell && spells.weaving;
    internal bool Released=>spells?.boltReady>0;
    internal bool RifleBurst=>Caster.equipment?.PrimaryEq?.PrimaryVerb?.Bursting==true;

    // Last test on the disposable colony. Issue a real melee order and fast-forward only the cast.
    internal void ProbeWeave(Action<bool,string> check)
    {
        var map = Caster.Map;
        foreach (var pawn in map.mapPawns.FreeColonistsSpawned.ToList())
        {
            if (pawn.GetComp<OriginComp>() is not OriginComp comp || !comp.CanAdvance || pawn.Downed ||
                !pawn.Awake() || pawn.InMentalState || pawn.WorkTagIsDisabled(WorkTags.Violent)) continue;
            foreach (var cell in GenAdj.CellsAdjacent8Way(pawn))
            {
                if (!comp.SafeCell(cell) || !GenSight.LineOfSight(pawn.Position,cell,map,true) ||
                    GenRadial.RadialCellsAround(cell,1.5f,true).Any(c => c.InBounds(map) &&
                        c.GetThingList(map).Any(t => t != pawn && (t is Pawn || t is Building)))) continue;
                comp.WeaveOnAnimal(cell,check);
                return;
            }
        }
        check(false,"Weave probe requires a combatant with clear adjacent ground");
    }

    void WeaveOnAnimal(IntVec3 cell,Action<bool,string> check)
    {
        var old = (build,spells,policies,pausedAutomation,nextSpellCheck);
        bool drafted = Caster.Drafted;
        var animal = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"),null,Caster.Map.Tile);
        try
        {
            build = new Progression();
            check(build.Take(PathClass.Wizard,"Scholarship",""),"Weave wizard setup");
            spells = new SpellState();
            policies = null;
            pausedAutomation = false;
            Invalidate();
            SetMode("bolt",AutoMode.Eager);
            Caster.drafter.Drafted = true;
            Caster.jobs.StopAll();
            Caster.pather.StopDead();
            Caster.stances.SetStance(new Stance_Mobile());
            GenSpawn.Spawn(animal,cell,Caster.Map);
            check(!AutoTarget(animal),"Eager ignores unordered wildlife");
            Caster.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,animal),requestQueueing:false);
            check(OrderedTarget()==animal,"Explicit wildlife melee order");
            Caster.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackStatic,animal),requestQueueing:false);
            check(OrderedTarget()==animal && AutoTarget(animal),"Explicit wildlife ranged order");
            Caster.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,animal),requestQueueing:false);
            var recovery = new Stance_Cooldown(120,animal,Caster.meleeVerbs.TryGetMeleeVerb(animal));
            Caster.stances.SetStance(recovery);
            int remaining = recovery.ticksLeft;
            nextSpellCheck = 0;
            TickSpells(1);
            check(spells.cast=="bolt" && spells.target==animal && spells.weaving,"Eager Fire Bolt during melee recovery");
            if (!CastingSpell) return;
            spells.release = PowerTick;
            TickSpells(1);
            check(!CastingSpell && spells.boltReady==PowerTick+180 && Caster.stances.curStance==recovery &&
                recovery.ticksLeft==remaining && OrderedTarget()==animal,"Bolt preserves weapon cooldown and order");
            build.XP=355000;
            check(build.Take(PathClass.Cleric,"",""),"Add cleric to wizard");
            SetMode("sacred",AutoMode.Eager);
            check(AutoDivine() && spells.cast=="sacred","Auto Sacred Flame on ordered wildlife");
            int wounds=animal.health.hediffSet.hediffs.Count;
            WithDie(20,()=>check(ReleaseSpell() && Caster.stances.curStance==recovery && !animal.Dead &&
                animal.health.hediffSet.hediffs.Count==wounds && divineReady["sacred"]==PowerTick+180,"Successful Dexterity save avoids Sacred Flame"));
            divineReady.Remove("sacred");
            check(BeginSpell("sacred",0,animal,true),"Retry Sacred Flame during recovery");
            WithDie(1,()=>check(ReleaseSpell() && Caster.stances.curStance==recovery &&
                (animal.Dead || animal.health.hediffSet.hediffs.Any(h=>h.def==RadiantDamage.hediff || h is Hediff_MissingPart)),
                "Failed Dexterity save takes radiant damage"));
        }
        finally
        {
            Caster.jobs.StopAll();
            Caster.stances.SetStance(new Stance_Mobile());
            if (animal.Spawned) animal.DeSpawn();
            Caster.drafter.Drafted = drafted;
            (build,spells,policies,pausedAutomation,nextSpellCheck) = old;
            Invalidate();
        }
    }
}
