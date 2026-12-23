using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    // Keep the inventory as the sole owner. Never duplicate equipment or pull it back
    // from a caravan, storage or a corpse when its owner changes.
    ThingWithComps foldedWeapon;
    List<(Verb verb, Tool tool, ManeuverDef maneuver, VerbProperties props)> birthAttacks;

    public override bool CompAllowVerbCast(Verb verb){
        if(IsMist)return false;
        if(NeedsFormLimits && verb!=null && (!verb.IsMeleeAttack || verb.EquipmentSource!=null))return false;
        return base.CompAllowVerbCast(verb);
    }

    void ExposeFormCombat(){
        Scribe_References.Look(ref foldedWeapon,"rrFoldedWeapon");
    }

    void TickFormCombat(){
        var p=Caster;
        if(!NeedsFormLimits || p.Dead)return;
        if(foldedWeapon!=null && (foldedWeapon.Destroyed || p.inventory?.Contains(foldedWeapon)!=true))
            foldedWeapon=null;
        var job=p.CurJobDef;
        if(p.Spawned && job!=null && (job==JobDefOf.Equip || job==JobDefOf.AttackStatic ||
           job==JobDefOf.Hunt || IsMist && (job==JobDefOf.AttackMelee || job==JobDefOf.PredatorHunt)))
            p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        if(p.equipment?.Primary is not ThingWithComps weapon || p.inventory==null)return;
        if(p.equipment.PrimaryEq is CompEquippable held)
            foreach(var verb in held.AllVerbs)verb.Reset();
        if(p.equipment.TryTransferEquipmentToContainer(weapon,p.inventory.innerContainer))
            foldedWeapon??=weapon;
    }

    // Copy only the combat profile. Body part groups (e.g. front paws) do not exist
    // on the original anatomy. Never change a race's shared Tool or ManeuverDef.
    // Preserve provider subclasses such as ToolCE and its armor penetration
    // fields. Only unlink the borrowed limb. Shared nested definitions are read-only.
    static readonly System.Reflection.MethodInfo copyTool=typeof(object).GetMethod("MemberwiseClone",
        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    static Tool FormTool(Tool original,bool mist){
        var tool=(Tool)copyTool.Invoke(original,null);
        tool.linkedBodyPartsGroup=null;
        if(mist){
            tool.label=tool.labelNoLocation="mist";
            tool.power=0;
            tool.surpriseAttack=null;
            tool.extraMeleeDamages=null;
        }
        return tool;
    }

    void RefreshFormCombat(){
        var p=Caster;
        if(birthAttacks!=null){
            foreach(var (v,tool,maneuver,props) in birthAttacks){
                v.tool=tool;v.maneuver=maneuver;v.verbProps=props;
            }
            birthAttacks=null;
        }
        if(!NeedsFormLimits && foldedWeapon!=null){
            var item=foldedWeapon;
            foldedWeapon=null;
            if(!p.DeadOrDowned && !item.Destroyed && p.equipment!=null && p.equipment.Primary==null &&
               p.inventory?.Contains(item)==true && EquipmentUtility.CanEquip(item,p) &&
               p.inventory.innerContainer.Remove(item))p.equipment.AddEquipment(item);
        }
        if(!HasForm || p.Dead || p.verbTracker==null)return;
        if(NeedsFormLimits){
            if(p.stances?.curStance is Stance_Warmup)p.stances.CancelBusyStanceHard();
            TickFormCombat();
        }
        // Preserve the native attack instances and their load IDs. Vanilla restores
        // their original definitions on load, then we reapply the current profile.
        var tools=IsMist?p.def.tools:FormRace?.tools;
        if(tools==null)return;
        var maneuvers=tools.Where(Forms.Usable).SelectMany(t=>t.Maneuvers.Where(m=>Forms.NaturalVerb(m?.verb?.verbClass))
            .Select(m=>(tool:FormTool(t,IsMist),maneuver:m))).OrderByDescending(pair=>pair.tool.power).ToArray();
        if(maneuvers.Length==0)return;
        birthAttacks=new();
        foreach(var v in p.verbTracker.AllVerbs){
            if(v.tool==null || !Forms.NaturalVerb(v.GetType()))continue;
            var profile=maneuvers[birthAttacks.Count % maneuvers.Length];
            birthAttacks.Add((v,v.tool,v.maneuver,v.verbProps));
            v.tool=profile.tool;
            v.maneuver=profile.maneuver;
            v.verbProps=profile.maneuver.verb;
        }
    }
}
