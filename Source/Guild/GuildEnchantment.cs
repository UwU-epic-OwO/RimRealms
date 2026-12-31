using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Shared definitions never hold the state of an individual enchanted item.
public sealed class GuildEnchantment : ThingComp
{
    internal string effect,quarry;
    internal int level,readyAt,quarryUntil;
    internal Apparel glamourModel;
    internal bool ember=>effect=="Ember";

    public override void PostExposeData(){
        Scribe_Values.Look(ref effect,"rrEnchant");
        Scribe_Values.Look(ref level,"rrEnhancement");
        Scribe_Values.Look(ref readyAt,"rrEnchantReady");
        Scribe_Values.Look(ref quarry,"rrQuarry");
        Scribe_Values.Look(ref quarryUntil,"rrQuarryUntil");
        Scribe_References.Look(ref glamourModel,"rrGlamourModel");
        if(Scribe.mode==LoadSaveMode.LoadingVars && effect==null){
            bool old=false;
            Scribe_Values.Look(ref old,"rrEmber");
            if(old)effect="Ember";
        }
    }

    internal const string Scroll="RR_Disenchant";
    static ThingDef[] runes;
    internal static IEnumerable<ThingDef> Runes=>runes??=DefDatabase<ThingDef>.AllDefsListForReading.Where(d=>d.thingClass==typeof(GuildRune)).ToArray();
    internal static bool Eligible(ThingDef d)=>d.category==ThingCategory.Item && d.stackLimit==1 && !d.destroyOnDrop &&
        !d.HasModExtension<GuildReward>() && d.thingClass!=null && typeof(ThingWithComps).IsAssignableFrom(d.thingClass) &&
        (d.IsApparel?d.apparel.bodyPartGroups?.Count>0 && typeof(Apparel).IsAssignableFrom(d.thingClass):
            d.IsWeapon && d.thingCategories?.Any(c=>c.defName=="Grenades")!=true &&
            !d.Verbs.Any(v=>v.verbClass?.Name.Contains("OneUse")==true));

    internal static string Id(ThingDef def)=>def.defName=="RR_EmberRune"?"Ember":
        def.defName.StartsWith("RR_Rune",StringComparison.Ordinal)?def.defName.Substring(7):null;
    internal static int Bonus(string id)=>id switch{"PlusOne"=>1,"PlusTwo"=>2,"PlusThree"=>3,_=>0};
    static ThingDef Rune(string id)=>id==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(id=="Ember"?"RR_EmberRune":"RR_Rune"+id);
    internal ThingDef Recover(bool bonus)=>Rune(bonus?(level switch{1=>"PlusOne",2=>"PlusTwo",3=>"PlusThree",_=>null}):effect);
    internal static string Block(Thing gear,ThingDef rune){
        if(gear?.TryGetComp<GuildEnchantment>() is not GuildEnchantment c || gear.Destroyed || gear.stackCount!=1)
            return "Unsupported";
        if(rune.defName==Scroll)return c.Recover(true)==null && c.Recover(false)==null?"Empty":null;
        var id=Id(rune);
        if(id==null)return "Unsupported";
        if(gear is Building && (gear.def.defName!="PassiveCooler" || id!="Rime"))return "Unsupported";
        bool bonus=Bonus(id)>0;
        if(bonus?c.level!=0:c.effect!=null)return "Slot";
        if(!bonus){
            bool armor=id is "Lamplight" or "Lifeline" or "Adamantine" or "Resistance" or "ResistanceCold" or "ResistanceLightning" or
                "DeathWard" or "Glamoured" or "SelfRepair" or "CastOff" or "FeatherFall" or "Freedom";
            if(armor!=(gear is Apparel))return armor?"Apparel":"Weapon";
            if(id=="Lamplight" && !gear.def.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.UpperHead) &&
                !gear.def.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.FullHead))return "Unsupported";
            if(id=="Lifeline" && !gear.def.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.Torso))return "Unsupported";
            if(id=="SelfRepair" && !gear.def.useHitPoints)return "Unsupported";
            if(id=="Glamoured" && string.IsNullOrEmpty(((Apparel)gear).WornGraphicPath))return "Graphic";
            if(id is "Oathbow" or "Snaring" && !gear.def.IsRangedWeapon)return "Ranged";
            if(id is "Ember" or "Rime" or "Quarry" or "SureGrip" && gear is not Building && !gear.def.IsMeleeWeapon)return "Melee";
        }
        if(gear is not Apparel && gear.def.IsRangedWeapon && id!="Warning"){
            var verb=gear.TryGetComp<CompEquippable>()?.PrimaryVerb;
            if(verb==null || !ExtendedCombat.FiresProjectile(verb) || verb.verbProps.defaultProjectile?.projectile?.explosionRadius>0)
                return "Unsupported";
        }
        return null;
    }

    public override string TransformLabel(string label){
        if(effect!=null)label=ember?"RR_EmberLabel".Translate(label).ToString():
            "RR_Gear_Label".Translate(label,("RR_Gear_"+effect).Translate()).ToString();
        return level>0?"+"+level+" "+label:label;
    }
    int DamagePoints=>WeaponBonuses.Enhancement(parent.def,level);
    string Details(){
        if(level==0 && effect==null)return null;
        bool weapon=parent.def.IsWeapon;
        var lines=new List<string>();
        if(level>0)lines.Add((weapon?"RR_Gear_BonusDamage":"RR_Gear_BonusDefense").Translate(weapon?DamagePoints:level*5));
        if(ember)lines.Add("RR_EmberEffect".Translate());
        else if(Recover(false) is ThingDef rune)lines.Add(rune.description);
        if(weapon)lines.Add("RR_Gear_Magic".Translate());
        if(parent.def.IsRangedWeapon && effect!=null){
            var (percent,cap)=GuildWeapons.Profile(effect,GuildWeaponHit.Rate(parent));
            if(percent>0)lines.Add("RR_Gear_Burst".Translate(percent,cap));
        }
        if(readyAt>0 && readyAt>GuildLedger.Now)lines.Add("RR_Gear_Cooldown".Translate((readyAt-GuildLedger.Now).ToStringTicksToPeriod()));
        return string.Join("\n",lines);
    }
    // The native final value is the projectile's own damage. A rider depends
    // on the actual wound and cannot be folded into that number unconditionally.
    internal string DamageExplanation(string projectile,bool detailed=false){
        var lines=new List<string>();
        bool numeric=float.TryParse(projectile,out float amount) && amount>0;
        if(!detailed && level>0){
            amount+=DamagePoints*WeaponBonuses.ProjectileFactor(parent as ThingWithComps);
            lines.Add("RR_Gear_BonusDamage".Translate(DamagePoints)+(numeric?" → "+amount.ToString("0.##"):""));
        }
        if(!detailed && parent?.TryGetComp<WorkTune>() is WorkTune t && t.Physical!=0){
            amount*=1+t.Physical;
            lines.Add(WorkTune.Name(t.mode)+"  "+t.Physical.ToString("+0%;-0%")+(numeric?" → "+amount.ToString("0.##"):""));
        }
        if(effect!=null){
            string name=(ember?"RR_RuneEmberDamage":"RR_Gear_"+effect).Translate();
            if(parent.def.IsRangedWeapon){
                float rate=GuildWeaponHit.Rate((ThingWithComps)parent);
                var (percent,cap)=GuildWeapons.Profile(effect,rate);
                if(percent>0){
                    lines.Add(name+"  "+"RR_RuneShotDamage".Translate(percent,cap));
                    if(numeric)lines.Add("RR_RuneShotExample".Translate(amount.ToString("0.##"),
                        GuildWeapons.RangedBonus(effect,amount,rate).ToString("0.##")));
                }
            }else if(GuildWeapons.MeleeBonus(effect)>0)
                lines.Add("RR_RuneStrike".Translate(name,GuildWeapons.MeleeBonus(effect)));
            if(ember)lines.Add("RR_EmberEffect".Translate());
            else if(Recover(false) is ThingDef rune)lines.Add(rune.description);
        }
        return lines.Count==0?"":"\n\n"+string.Join("\n",lines);
    }
    public override IEnumerable<StatDrawEntry> SpecialDisplayStats(){
        if(parent is Apparel || (level<=0 && effect==null))yield break;
        var report=Details();
        if(level>0)yield return new StatDrawEntry(StatCategoryDefOf.BasicsImportant,
            "RR_RunePhysicalDamage".Translate(),"+"+DamagePoints,report,1102);
        string value;
        if(parent.def.IsRangedWeapon){
            var (percent,cap)=GuildWeapons.Profile(effect,GuildWeaponHit.Rate(parent));
            if(percent<=0)yield break;
            value="RR_RuneShotDamage".Translate(percent,cap);
        }else{
            int flat=GuildWeapons.MeleeBonus(effect);
            if(flat<=0)yield break;
            value="+"+flat;
        }
        yield return new StatDrawEntry(StatCategoryDefOf.BasicsImportant,
            (ember?"RR_RuneEmberDamage":"RR_Gear_"+effect).Translate(),value,report,1101);
    }
    public override string GetDescriptionPart()=>Details();
    public override string CompInspectStringExtra()=>Details();
    public override IEnumerable<Gizmo> CompGetGizmosExtra()=>GuildRuneOrders.Commands(parent)
        .Concat(Discoveries.Commands(parent)).Concat(WorkshopRunes.Erase(this));

    internal static bool Equipped(Pawn worker,Thing gear)=>worker.equipment?.Primary==gear ||
        gear is Apparel a && a.Wearer==worker;
    static bool Near(Pawn p,Thing t)=>t?.Spawned==true && t.Map==p.Map && !t.IsForbidden(p) &&
        !t.IsBurning() && p.Position.AdjacentTo8WayOrInside(t.Position);
    static bool CanFinish(Pawn p,Thing rune,Thing gear)=>p?.Spawned==true && !p.Dead && !p.Downed &&
        p.Faction==Faction.OfPlayer && rune is GuildRune && !rune.Destroyed &&
        (Near(p,rune) || p.carryTracker?.CarriedThing==rune) && (Near(p,gear) || Equipped(p,gear)) &&
        Block(gear,rune.def)==null;

    internal static bool Bind(Pawn worker,Thing rune,Thing gear){
        if(!CanFinish(worker,rune,gear) || rune.def.defName==Scroll)return false;
        var c=gear.TryGetComp<GuildEnchantment>();
        var id=Id(rune.def);
        if(Bonus(id)>0)c.level=Bonus(id);
        else{
            c.effect=id;
            c.readyAt=((GuildRune)rune).readyAt;
        }
        rune.SplitOff(1).Destroy();
        Messages.Message("RR_Bound".Translate(gear.LabelCap),worker,MessageTypeDefOf.PositiveEvent);
        return true;
    }
    internal static bool Extract(Pawn worker,Thing scroll,Thing gear,bool bonus){
        if(!CanFinish(worker,scroll,gear) || scroll.def.defName!=Scroll)return false;
        var c=gear.TryGetComp<GuildEnchantment>();
        var def=c.Recover(bonus);
        if(def==null)return false;
        var result=(GuildRune)ThingMaker.MakeThing(def);
        // Rebinding cannot refresh a spent daily ward.
        if(!bonus)result.readyAt=c.readyAt;
        if(!GenPlace.TryPlaceThing(result,worker.Position,worker.Map,ThingPlaceMode.Near)){
            result.Destroy();
            return false;
        }
        if(bonus)c.level=0;
        else{
            c.effect=c.quarry=null;
            c.readyAt=c.quarryUntil=0;
            c.glamourModel=null;
            GuildArmor.Refresh(gear as Apparel);
        }
        scroll.SplitOff(1).Destroy();
        Messages.Message("RR_Gear_Recovered".Translate(result.LabelCap,gear.LabelCap),result,MessageTypeDefOf.PositiveEvent);
        return true;
    }
}

public sealed class GuildRune : ThingWithComps
{
    internal int readyAt;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref readyAt,"rrRuneReady");
    }
    public override string GetInspectString(){
        var text=base.GetInspectString();
        if(readyAt<=0 || readyAt<=GuildLedger.Now)return text;
        return (text+"\n"+"RR_Gear_Cooldown".Translate((readyAt-GuildLedger.Now).ToStringTicksToPeriod())).Trim();
    }
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var g in base.GetGizmos())yield return g;
        if(Spawned)yield return GuildRuneOrders.Target(this);
    }
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        foreach(var option in base.GetFloatMenuOptions(pawn))yield return option;
        if(!pawn.IsColonistPlayerControlled)yield break;
        foreach(var option in GuildRuneOrders.Worn(pawn,this))yield return option;
    }
}

// Keep the chosen rune definition on the job. If another action changed that
// slot while the worker was walking, the scroll remains unspent.
public sealed class GuildEngraveDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        pawn.Reserve(job.targetA,job,1,1,null,errorOnFailed) &&
        (GuildEnchantment.Equipped(pawn,job.targetB.Thing) || pawn.Reserve(job.targetB,job,1,-1,null,errorOnFailed));

    protected override IEnumerable<Toil> MakeNewToils(){
        bool worn=GuildEnchantment.Equipped(pawn,job.targetB.Thing);
        if(worn)this.FailOn(()=>!GuildEnchantment.Equipped(pawn,job.targetB.Thing));
        else this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.A);
        var work=worn?TargetIndex.A:TargetIndex.B;
        if(!worn){
            yield return Toils_Haul.StartCarryThing(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.Touch);
        }
        yield return Toils_General.Wait(180).FailOnCannotTouch(work,PathEndMode.Touch).WithProgressBarToilDelay(work);
        yield return Toils_General.Do(()=>{
            var reagent=job.targetA.Thing;
            var gear=job.targetB.Thing;
            if(!worn && pawn.carryTracker.CarriedThing!=reagent){EndJobWith(JobCondition.Incompletable);return;}
            if(job.def.defName=="RR_GuildExtract"){
                bool bonus=job.thingDefToCarry!=null && GuildEnchantment.Bonus(GuildEnchantment.Id(job.thingDefToCarry))>0;
                if(job.thingDefToCarry==null || gear?.TryGetComp<GuildEnchantment>()?.Recover(bonus)!=job.thingDefToCarry ||
                    !GuildEnchantment.Extract(pawn,reagent,gear,bonus))EndJobWith(JobCondition.Incompletable);
            }else if(!GuildEnchantment.Bind(pawn,reagent,gear))EndJobWith(JobCondition.Incompletable);
        });
    }
}

public sealed class GuildUseDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(180).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            var target=job.targetA.Thing;
            if(target is GuildChest chest)chest.Open(pawn);
            else if(target.TryGetComp<BestiaryTrickComp>() is { } trap){
                if(!trap.Open(pawn))EndJobWith(JobCondition.Incompletable);
            }
            else if(!GuildEnchantment.Bind(pawn,target,job.targetB.Thing))EndJobWith(JobCondition.Incompletable);
        });
    }
}

[StaticConstructorOnStartup]
internal static class HoldingCapacity
{
    static HoldingCapacity(){
        // CE supplies its own inventory capacity. Its offsets live in the optional XML patch.
        var h=new Harmony("rimrealms.holding");
        h.Patch(AccessTools.Method(typeof(MassUtility),nameof(MassUtility.Capacity)),
            postfix:new HarmonyMethod(typeof(HoldingCapacity),nameof(Add)));
    }
    static void Add(Pawn __0,StringBuilder __1,ref float __result){
        if(__result<=0 || __0.apparel==null)return;
        foreach(var item in __0.apparel.WornApparel){
            if(item.def.defName!="RR_Holding")continue;
            __result+=35;
            __1?.AppendLine().Append("  + ").Append(item.LabelCap).Append(" +35 kg");
            break;
        }
    }
}
