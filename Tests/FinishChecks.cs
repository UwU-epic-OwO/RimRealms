using System;
using System.Linq;
using Verse;
using RimWorld;
namespace RimDND;
public sealed partial class OriginComp
{
    internal void FinishMount(Action<bool,string> check){
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,20,false).First(c=>SafeCell(c) && c.DistanceToSquared(Caster.Position)>25);
        Pawn Generate(PawnKindDef kind,float age)=>PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:age,
            forcedXenotype:kind==PawnKindDefOf.Colonist?XenotypeDefOf.Baseliner:null));
        var ally=Generate(PawnKindDefOf.Colonist,27);
        GenSpawn.Spawn(ally,cell,map);
        ally.health.Reset();
        var parts=ally.RaceProps.body.AllParts;
        var arm=ally.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicArm"),parts.First(x=>x.def==BodyPartDefOf.Arm));
        var heart=ally.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicHeart"),parts.First(x=>x.def.defName=="Heart"));
        ally.Kill(null);
        check(ally.Dead && RebirthOptions(ally).Any(),"Eligible corpse offers an ancestry change");
        var next=RebirthOptions(ally).First();
        check(ReturnPlan(ally,true,out var partsToRestore) && RebuildBody(ally,partsToRestore),"Rebuild implanted corpse");
        ally.GetComp<OriginComp>().Rebirth(next);
        check(!ally.Dead && ally.genes.Xenotype==next && ally.health.hediffSet.hediffs.Contains(arm) &&
            ally.health.hediffSet.hediffs.Contains(heart),"Reincarnated ally retains bionic arm and heart");
        var rider=Generate(PawnKindDefOf.Colonist,26);
        var horse=Generate(PawnKindDef.Named("Horse"),6);
        var place=GenRadial.RadialCellsAround(Caster.Position,18,false).First(c=>SafeCell(c) && c.DistanceToSquared(Caster.Position)>25);
        GenSpawn.Spawn(rider,place,map);
        GenSpawn.Spawn(horse,place,map);
        horse.training.Train(TrainableDefOf.Tameness,Caster,true);
        rider.drafter.Drafted=true;
        var c=rider.GetComp<OriginComp>();
        c.build=AdventurerDraft(PathClass.Fighter,4,false,null,"Champion");
        check(c.build.RetrainFeat(4,"Mounted Combatant"),"Rider learns Mounted Combatant");
        float Strike(){
            var hit=new DamageInfo(DamageDefOf.Cut,20,weapon:ThingDef.Named("MeleeWeapon_LongSword"));
            c.ExtraFeatHit(ally,ref hit,true);
            return hit.Amount;
        }
        check(DragonRiding.Available && Strike()==20,"Standing beside a horse grants no mounted bonus");
        DragonRiding.TryMount(rider,horse);
        for(int i=0;i<10;i++)Find.TickManager.DoSingleTick();
        check(DragonRiding.Rider(horse)==rider && Strike()==25,"Giddy-Up rider receives weapon bonus");
        var dmg=new DamageInfo(DamageDefOf.Cut,20);
        horse.GetComp<OriginComp>().PostPreApplyDamage(ref dmg,out _);
        check(dmg.Amount==15,"Ridden horse receives combat protection · "+dmg.Amount);
    }

    internal void FinishProbe(OriginComp reserved,OriginComp scout,bool load,bool last,Action<bool,string> check){
        const string future="5|0|1||,,,,,,,,,,,|,,,,,,,,,,,||0,0,0,0,0,0||Future=Unknown";
        if(!load){
            reserved.RestoreClassRecord(future);
            reserved.spells=new SpellState();
            reserved.spells.Spend(2,PowerTick+60000);
            reserved.unprepared=new(){"haste"};
            build=AdventurerDraft(PathClass.Wizard,20,false,null,"Evocation");
            spells=new SpellState();
            ResetPreparation();
            ProbeLoadout("wish");
            check(RequestWish(3,ThingDefOf.Steel,count:17),"Begin item Wish before saving");
            scout.build=AdventurerDraft(PathClass.Wizard,18,false,null,"Conjurer");
            scout.build.XP=Experience.Total(20)-Experience.Total(18);
            check(scout.Advance(PathClass.Fighter,"","Defense") && scout.Advance(PathClass.Fighter,"",""),"Multiclass at levels 19 and 20");
            var prior=scout.Build.Pack();
            var edit=Progression.Unpack(prior);
            check(edit.ChangeStyle(19,"Archery") && scout.ApplyChoices(edit,prior,true),"Retrain a mixed build");
            scout.CastBoon("greaterInvis",scout.Caster,4);
        }
        check(reserved.ClassRecord==future && !reserved.CanAdvance && reserved.spells.Used(2)==1 &&
            reserved.unprepared.Contains("haste"),"Unrecognized build, slot debt and preparation preserved");
        check(Wizard==20 && spells.cast=="wish" && wishCount==17 && wishItem=="Steel" && spells.Used(9)==0,"Pending Wish and unspent slot");
        check(scout.HasBoon("greaterInvis") && scout.BoonFocused,"Greater Invisibility concentration");
        check(scout.Fighter==2 && scout.Wizard==18 && scout.Build.HasStyle("Archery"),"Retrained multiclass retained");
        if(!last)return;
        int Steel()=>Caster.Map.listerThings.ThingsOfDef(ThingDefOf.Steel).Sum(t=>t.stackCount);
        int before=Steel();
        check(ReleaseSpell() && Steel()==before+17 && spells.Used(9)==1 && !ReleaseSpell(),"Wish resolves exactly once");
        reserved.RestoreClassRecord(ClassRecord);
        check(reserved.Wizard==20 && reserved.spells.Used(2)==1,"Readable record restores class");
        scout.EndBoonFocus();
        scout.CastBoon("ethereal",scout.Caster,7);
        var to=GenRadial.RadialCellsAround(scout.Caster.Position,8,false).First(scout.CanPhaseTo);
        scout.PhaseTo(to);
        check(scout.Caster.Position==to && !scout.CanPhaseTo(to),"Ethereal step moves and revalidates");
        scout.boons=null;
        scout.Caster.drafter.Drafted=true;
        scout.EndConcentration();
        var failures=new System.Collections.Generic.List<string>();
        void Run(Action<Action<bool,string>> test){
            try{test(check);}catch(Exception e){failures.Add(e.ToString());}
        }
        Run(scout.ProbeAutoSpells);
        Run(scout.ProbeTalents);
        Run(scout.ProbeFeatTriggers);
        scout.Caster.drafter.Drafted=false;
        Run(scout.ProbeUtility);
        Run(scout.ProbeAnimals);
        Run(scout.ProbeCasterFinish);
        var recruit=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfAncientsHostile,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,mustBeCapableOfViolence:true));
        var hero=recruit.GetComp<OriginComp>();
        check(hero.MakeAdventurer(PathClass.Fighter,20,"Champion"),"Generate level 20 specialist");
        GenSpawn.Spawn(recruit,GenRadial.RadialCellsAround(Caster.Position,12,false).First(SafeCell),Caster.Map);
        recruit.SetFaction(Faction.OfPlayer);
        check(hero.CommitRecruit(AdventurerDraft(PathClass.Wizard,20,false,null,"Evocation")) &&
            hero.Wizard==20 && !hero.CanRebuildAdventurer,"Recruit keeps level and rebuilds once");
        if(Heritage.NativeEnabled){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,forcedXenotype:XenotypeDefOf.Baseliner));
            var c=p.GetComp<OriginComp>();
            var next=RebirthOptions(p).First();
            c.Rebirth(next);
            check(p.genes.Xenotype==next && next.genes.All(d=>p.genes.HasEndogene(d)),"Rebirth installs native ancestry");
            c.Rebirth(XenotypeDefOf.Baseliner);
            check(p.genes.Xenotype==XenotypeDefOf.Baseliner,"Rebirth restores Baseliner");
            p.genes.AddGene(next.genes.First(),true);
            check(!RebirthOptions(p).Any(),"Modified genome excluded");
        }
        if(failures.Count>0)throw new Exception(string.Join("\n",failures));
    }
}
