using System;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;
using HarmonyLib;
using C=RimDND.PathClass;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeBubble(bool reload,Action<bool,string> check){
        if(!reload){
            build=new Progression{XP=355000};
            build.Take(C.Wizard,"Scholarship","");
            GrantTemp(16,"False Life",PowerTick+1800,visible:false);
            arcaneWard=7;
            var hit=new DamageInfo(DamageDefOf.Bullet,12);
            PostPreApplyDamage(ref hit,out bool stopped);
            check(stopped && arcaneWard==0 && TempHP==11,"Damage passes from an independent ward to temporary HP");
        }
        check(TempHP==11 && temporary.maximum==16 && temporary.source=="False Life" && temporary.end>PowerTick,
            reload?"Temporary HP survives reload":"Temporary HP ready to save");
    }
    internal void CheckPlate(Action<bool,string> check,Action<string> report){
        build=new Progression{XP=1000};
        build.Take(C.Wizard,"Scholarship","");
        Caster.apparel.DropAll(Caster.Position);
        var torso=Caster.RaceProps.body.corePart;
        var head=Caster.health.hediffSet.GetBrain().parent;
        Apparel Plate(ThingDef stuff){
            var suit=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),stuff);
            suit.GetComp<CompQuality>().SetQuality(QualityCategory.Normal,ArtGenerationContext.Colony);
            return suit;
        }
        var steel=Plate(ThingDefOf.Steel);
        report(MageArmor.Ratings);
        foreach(var stat in new[]{StatDefOf.ArmorRating_Sharp,StatDefOf.ArmorRating_Blunt,StatDefOf.ArmorRating_Heat})
            check(Math.Abs(steel.GetStatValue(stat)-MageArmor.Rating(stat))<.0001f,"Normal steel matches "+stat.defName);
        var belt=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_ShieldBelt"));
        Caster.apparel.Wear(belt);
        spells=new SpellState();
        Caster.drafter.Drafted=true;
        Caster.jobs.StopAll();
        Caster.stances.SetStance(new Stance_Mobile());
        int before=SlotsLeft(1);
        check(HasShield && TryArmor() && ReleaseSpell() && Armored && armorUntil==PowerTick+15000 &&
            SlotsLeft(1)==before-1,"Cast Mage Armor with a shield belt for six colony hours");
        Caster.apparel.Remove(belt);
        check(MageArmor.UsePlate(Caster,torso,StatDefOf.ArmorRating_Sharp,out _) &&
            !MageArmor.UsePlate(Caster,head,StatDefOf.ArmorRating_Sharp,out _),"Steel plate coverage excludes head");
        int[] Sample(DamageDef def,float pen){
            Rand.PushState(54321);
            try{
                return Enumerable.Range(0,160).Select(i=>{
                    var hit=def;
                    float amount=ArmorUtility.GetPostArmorDamage(Caster,12,pen,torso,ref hit,out bool blocked,out bool reduced);
                    if(blocked && amount!=0 || reduced && amount!=6)throw new Exception("Metal feedback mismatch");
                    return (int)amount;
                }).ToArray();
            }finally{Rand.PopState();}
        }
        var bare=Sample(DamageDefOf.Bullet,0);
        check(bare.Contains(0) && bare.Contains(6) && bare.Contains(12) && Armored,"Native deflection, reduction and penetration without depletion");
        check(Sample(DamageDefOf.Blunt,0).Contains(0) && Sample(DamageDefOf.Bullet,5).All(v=>v==12),"Blunt armor and high penetration");
        var wood=Plate(ThingDefOf.WoodLog);
        Caster.apparel.Wear(wood);
        int hp=wood.HitPoints;
        check(bare.SequenceEqual(Sample(DamageDefOf.Bullet,0)) && wood.HitPoints==hp,"Weaker armor adds no roll and suffers no wear");
        Caster.apparel.Remove(wood);
        var strong=Plate(ThingDefOf.Plasteel);
        Caster.apparel.Wear(strong);
        check(!MageArmor.UsePlate(Caster,torso,StatDefOf.ArmorRating_Sharp,out _),"Stronger armor wins");
        var bullet=DamageDefOf.Bullet;
        ArmorUtility.GetPostArmorDamage(Caster,12,0,torso,ref bullet,out _,out _);
        check(strong.HitPoints<strong.MaxHitPoints,"Winning equipment takes normal wear");
        Caster.apparel.Remove(strong);
        Caster.apparel.Wear(steel);
        check(!MageArmor.UsePlate(Caster,torso,StatDefOf.ArmorRating_Sharp,out _),"Equal steel uses worn armor only");
        Caster.apparel.Remove(steel);
        armorUntil=PowerTick;
        check(Sample(DamageDefOf.Bullet,0).All(v=>v==12),"Expired Mage Armor leaves no protection");
    }

    internal void CheckHooks(Action<bool,string> check,Action<string> report){
        var map=Caster.Map;
        void Train(C path,string sub,int rank){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path)[0]:"",
                    path==C.Fighter && i==1?Progression.Styles[0]:"",i==3?sub:"",null,path==C.Fighter && i==4?"Polearm Master":path==C.Fighter && i==6?"Sentinel":""))throw new Exception("Train "+i);
        }
        Caster.equipment.DropAllEquipment(Caster.Position,false);
        Train(C.Wizard,"Abjuration",3);
        temporary=null;
        check(GrantTemp(16,"False Life",PowerTick+1800) && !GrantTemp(8,"Steps of the Fey",PowerTick+3600) &&
            !GrantTemp(16,"Inspiring Leader",PowerTick+3000) && temporary.end==PowerTick+1800,"Weaker and equal grants cannot extend temporary HP");
        arcaneWard=10;
        bastion=5;
        var strike=new DamageInfo(DamageDefOf.Bullet,20);
        bool caught=false;
        WardImpact(ref strike,ref caught);
        check(arcaneWard==0 && bastion==0 && strike.Amount==5 && TempHP==16,"Arcane Ward and Bastion absorb independently before temporary HP");
        SpendTemp(ref strike,ref caught);
        check(caught && TempHP==11 && GrantTemp(12,"Celestial Resilience",PowerTick+900) && TempHP==12,
            "Replacement compares remaining points, without adding");
        strike=new DamageInfo(DamageDefOf.Bullet,18);
        caught=false;
        SpendTemp(ref strike,ref caught);
        check(!caught && strike.Amount==6 && temporary==null,"Broken pool never reveals the replaced grant");
        Train(C.Wizard,"Abjuration",3);
        check(build.Take(C.Wizard,"","","",null,"Shield Master"),"Shield Master trained");
        float Explosion(){
            var hit=new DamageInfo(DamageDefOf.Bomb,20);
            FeatDefense(ref hit);
            return hit.Amount;
        }
        var gear=Caster.apparel.WornApparel.First();
        var belt=new CompShield{parent=gear};
        gear.AllComps.Add(belt);
        check(HasShield && !PhysicalShield && Explosion()==20,"Vanilla shield belt cannot qualify for Shield Master");
        gear.AllComps.Remove(belt);
        if(OptionalShields.Physical!=null){
        var bubble=(ThingComp)Activator.CreateInstance(OptionalShields.Bubble);
        bubble.parent=gear;
        gear.AllComps.Add(bubble);
        check(HasShield && !PhysicalShield && Explosion()==20,"VEF energy shield cannot qualify for Shield Master");
        gear.AllComps.Remove(bubble);
        var offhand=(ThingComp)Activator.CreateInstance(OptionalShields.Physical);
        offhand.parent=gear;
        OptionalShields.Equipped.SetValue(offhand,true);
        gear.AllComps.Add(offhand);
        check(!HasShield && PhysicalShield && Explosion()==10,"VEF off-hand shield qualifies for Shield Master");
        OptionalShields.Equipped.SetValue(offhand,false);
        check(!PhysicalShield && Explosion()==20,"Stowed shields give no bonus");
        gear.AllComps.Remove(offhand);
        }

        var dir=GenAdj.CardinalDirections.First(d=>SafeCell(Caster.Position+d) && SafeCell(Caster.Position+d+d));
        var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(p,Caster.Position+dir,map);
        var v=p.GetComp<OriginComp>();
        var brain=p.health.hediffSet.GetBrain();
        DamageWorker.DamageResult Fatal(){
            var hit=new DamageInfo(DamageDefOf.Cut,200,5,-1,Caster,brain);
            hit.SetAllowDamagePropagation(false);
            hit.SetIgnoreInstantKillProtection(true);
            return p.TakeDamage(hit);
        }
        Train(C.Paladin,"Oath of the Ancients",15);
        v.build=build;
        v.deathEnd=PowerTick+600;
        var result=Fatal();
        check(!p.Dead && v.deathEnd==0 && result.totalDamageDealt==0,"Death Ward prevents fatal brain injury without phantom damage");
        check(v.Charges("undying",1)==1,"Death Ward takes priority over Undying Sentinel");
        Fatal();
        check(!p.Dead && v.Charges("undying",1)==0,"Undying Sentinel stops the next fatal wound");
        Train(C.Barbarian,"Zealot",14);
        v.build=build;
        v.heroUntil=new(){{C.Barbarian,PowerTick+600}};
        v.divineGuard=true;
        Fatal();
        check(!p.Dead && v.zealReady==PowerTick+SlotDay,"Rage of the Gods averts lethal damage once");
        v.heroUntil=null;
        v.build=null;
        Train(C.Fighter,"Champion",3);
        Caster.drafter.Drafted=true;
        var next=p.Position+dir;
        p.pather.StartPath(next,PathEndMode.OnCell);
        p.pather.nextCell=next;
        AutoPaused=true;
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Paused reactions preserve cooldown");
        AutoPaused=false;
        Caster.stances.SetStance(new Stance_Cooldown(60,p,null));
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Busy defender preserves existing stance");
        Caster.jobs.StopAll();
        Caster.stances.stunner.StopStun();
        Caster.stances.SetStance(new Stance_Mobile());
        report($"Free {Caster.stances.curStance} {Caster.CurJobDef} {Caster.stances.FullBodyBusy} {CanAutomate}");
        check(!Caster.stances.FullBodyBusy && CanAutomate,"Free defender ready");
        v.withdrawUntil=PowerTick+100;
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Withdraw avoids an opportunity attack");
        v.withdrawUntil=0;
        AccessTools.Method(typeof(Pawn_PathFollower),"TryEnterNextPathCell").Invoke(p.pather,null);
        report($"Step {p.Position} expected {next} reaction {reactionUntil} tick {PowerTick}");
        check(reactionUntil==PowerTick+360,"Departing enemy provokes native melee attack");
        if(!p.Dead){Fatal();check(p.Dead,"No protection after Death Ward expires");}

        Train(C.Fighter,"Champion",6);
        var sword=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
        Caster.equipment.AddEquipment(sword);
        check(FeatOn("Polearm Master") && FeatOn("Sentinel"),"Reach feats ready");
        bool halted=false;
        for(int i=0;i<10 && !halted;i++){
            var raider=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(raider,next,map);
            raider.apparel.DropAll(raider.Position);
            Caster.jobs.StopAll();
            Caster.stances.SetStance(new Stance_Mobile());
            reactionUntil=0;
            var entry=Caster.Position+dir;
            raider.pather.StartPath(entry,PathEndMode.OnCell);
            raider.pather.nextCell=entry;
            AccessTools.Method(typeof(Pawn_PathFollower),"TryEnterNextPathCell").Invoke(raider.pather,null);
            check(reactionUntil==PowerTick+360,"Polearm Master reacts on entry");
            var foe=raider.GetComp<OriginComp>();
            halted=foe.Controlled(Condition.Halted) && raider.pather.debugDisabled && foe.ControlPenalty==0;
            if(halted){
                foe.haltEnd=PowerTick;
                foe.TickConditions();
                check(!raider.pather.debugDisabled,"Sentinel releases path after expiry");
            }
            if(raider.Spawned)raider.DeSpawn();
        }
        check(halted,"Sentinel halts on damage without a Dexterity penalty");
        Train(C.Warlock,"Celestial",14);
        var ally=map.mapPawns.FreeColonistsSpawned.First(x=>x!=Caster && InSight(Caster,x,12) && !x.Downed);
        var a=ally.GetComp<OriginComp>();
        var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,ally,ally.RaceProps.body.corePart);
        wound.Severity=8;
        ally.health.AddHediff(wound);
        AccessTools.Method(typeof(Pawn_HealthTracker),"MakeDowned").Invoke(ally.health,new object[]{new DamageInfo(DamageDefOf.Cut,8),wound});
        check(a.rescuePending && ally.Downed,"Downing queues rescue outside health callback");
        a.ResolveRescue();
        check(!a.rescuePending && Charges("searing",1)==0 && WorstWound(ally)==null && !ally.Downed,"One Celestial charge revives wounded ally");
    }
}
