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
        if(ArtificerReload.Magazine(gun) is object ammo){
            var type=ammo.GetType();
            type.GetProperty("CurMagCount").SetValue(ammo,type.GetProperty("MagSize").GetValue(ammo));
        }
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
    internal void ProbePriority(Action<bool,string> check){
        StartRanged(check);
        policies=null;
        var target=OrderedTarget();
        var tm=Find.TickManager;
        for(int i=0;i<600 && Caster.stances.curStance is not Stance_Warmup;i++)tm.DoSingleTick();
        check(Caster.stances.curStance is Stance_Warmup && !BeginSpell("bolt",0,Caster) &&
            Caster.stances.curStance is Stance_Warmup,"Invalid spell leaves rifle aim intact "+WeaveStatus);
        check(BeginSpell("bolt",0,target) && Caster.stances.curStance is SpellWarmup,"Manual cast replaces live rifle aim");
        CancelCast();
        for(int i=0;i<600 && !RifleBurst;i++)tm.DoSingleTick();
        check(RifleBurst && !BeginSpell("bolt",0,target,true) && RifleBurst,"Automation leaves live burst intact "+WeaveStatus);
        check(RifleBurst && BeginSpell("bolt",0,target) && !RifleBurst,"Manual cast interrupts live burst");
        for(int i=0;i<180 && CastingSpell;i++)tm.DoSingleTick();
        check(Released && !CastingSpell && OrderedTarget()==target,"Fire Bolt releases and keeps rifle order");

        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>SafeCell(c) && c.GetFirstPawn(Caster.Map)==null);
        var attacker=PawnGenerator.GeneratePawn(PawnKindDef.Named("Rat"),null,Caster.Map.Tile);
        GenSpawn.Spawn(attacker,cell,Caster.Map);
        var attack=JobMaker.MakeJob(JobDefOf.AttackMelee,Caster);
        attacker.jobs.StartJob(attack,JobCondition.InterruptForced);
        for(int i=0;i<120 && attacker.stances.curStance is not Stance_Cooldown;i++)tm.DoSingleTick();
        check(attacker.CurJob==attack && attacker.stances.curStance is Stance_Cooldown &&
            Caster.equipment.Primary.def==ThingDef.Named("Gun_AssaultRifle"),"Melee attacker swings at rifle wielder");
        spells.boltReady=0;
        check(OrderCast("bolt",0,attacker),"Order Fire Bolt against adjacent attacker");
        for(int i=0;i<180 && CastingSpell;i++)tm.DoSingleTick();
        check(Released && !CastingSpell,"Rifle wielder releases spell under melee attack");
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
            Caster.equipment.DropAllEquipment(Caster.Position,false);
            Caster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle")));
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
            check(OrderCast("bolt",0,animal) && Woven && Caster.stances.curStance==recovery,
                "Manual Fire Bolt in melee without War Magic");
            CancelCast();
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
            check(BeginSpell("sacred",0,animal) && Woven && Caster.stances.curStance==recovery,
                "Manual Sacred Flame in melee preserves recovery");
            CancelCast();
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

// Use real weapon and pawn ticks, including the transition from recovery back to aiming.
public sealed partial class OriginComp
{
    internal void ProbeRifleVoice(Action<bool,string> check){
        StartRanged(check);
        var target=OrderedTarget();
        bool ray=GenCommandLine.CommandLineArgPassed("rrlongweave");
        if(ray){
            build=AdventurerDraft(PathClass.Wizard,5,false,Enumerable.Repeat(10,6).ToArray());
            unprepared=new(Pages.Select(p=>p.id));ResetPreparation();
            foreach(string id in new[]{"bolt","ray"}){
                int index=SpellLists.Index(id);
                if(PlanFor(index).Fit(index,true))unprepared.Remove(id);
            }
            Invalidate();
            SetMode("bolt",AutoMode.Off);
            SetMode("ray",AutoMode.Eager);
            check(CastProblem("ray",2,automatic:true)==null && SafeShot(target,true),"Scorching Ray is prepared with a safe target");
        }
        bool Done()=>ray?spells.rayReady>0:Released;
        // Keep the target alive through CE's opening burst so recovery is observable.
        target.GetComp<OriginComp>().GrantTemp(500,"Range",PowerTick+900);
        bool burst=false,woven=false;
        int tick=0;
        for(;tick<600 && !Done();tick++){
            Find.TickManager.DoSingleTick();
            burst|=RifleBurst;
            woven|=Woven && spells.automatic && spells.target==target;
            if(CastingSpell && RifleBurst)throw new Exception("Spell interrupted an active rifle burst");
        }
        check(burst && woven && Done() && OrderedTarget()==target,"Eager "+(ray?"Scorching Ray":"Fire Bolt")+" released in rifle recovery after "+
            tick+" ticks, burst="+burst+" woven="+woven+" released="+Done()+" "+WeaveStatus);

        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,6,false).Reverse()
            .First(c=>SafeCell(c) && c.GetFirstPawn(map)==null && GenSight.LineOfSight(Caster.Position,c,map,true));
        var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(enemy,cell,map);
        var source=enemy.GetComp<OriginComp>();
        spells.boltReady=0;
        check(BeginSpell("bolt",0,enemy),"Verbal spell starts outside Silence");
        check(source.ResolvePrayerArea("silence",Caster.Position) && !source.Silenced && Silenced &&
            !CastingSpell && !Released && SilenceUntil==PowerTick+720,"Ground Silence interrupts the enemy without cooldown");
        check(!BeginSpell("bolt",0,enemy) && !BeginSpell("bolt",0,enemy,true) && !OrderCast("bolt",0,enemy) &&
            ComponentProblem("word")!=null && ComponentProblem("fireball")!=null && ComponentProblem("shield")!=null,
            "Silence blocks manual, automatic and ordered verbal spells, ground spells and Shield");
        check(ComponentProblem("iceKnife")==null && ComponentProblem("magicalSilence")==null,
            "Silence permits somatic-only spells");
        source.focusField.end=PowerTick;
        check(BeginSpell("bolt",0,enemy),"Casting resumes at expiry");
        check(source.ResolveCombatPrayer("silence",Caster) && !CastingSpell && Silenced && !Released,
            "Targeted Silence interrupts the enemy without cooldown");
        ApplySilence(360);
        check(SilenceUntil==PowerTick+720,"A shorter second silence keeps the longer duration");
        source.EndConcentration();
        check(Silenced && SilenceUntil==PowerTick+360,"Independent timed silence remains");
        silenceEnd=0;
        var near=GenAdj.CellsAdjacent8Way(Caster).First(c=>CallAim("simulacrum",c) && GenSight.LineOfSight(c,cell,map,true));
        CastCall("simulacrum",near,7);
        var copy=Spirit("simulacrum");
        copy.drafter.Drafted=true;
        var echo=copy.GetComp<OriginComp>();
        check(echo.StartEcho("bolt",enemy),"Echo begins a verbal spell");
        source.ResolvePrayerArea("silence",near);
        check(echo.Silenced && !echo.EchoBusy && echo.echoPool==6 && copy.stances.curStance is Stance_Mobile,
            "Area Silence immediately cancels a verbal echo without spending its pool");
    }
}
