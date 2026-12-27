using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class WorkTune
{
    // Snapshot through the final projectile and cooldown, including a save during a burst.
    internal Adjustment volley;
    internal Adjustment WeaponMode=>volley!=Adjustment.None?volley:Works?mode:Adjustment.None;
    internal float Physical=>WeaponMode switch{
        Adjustment.Heavy or Adjustment.Weighted=>.10f,Adjustment.Quick=>-.05f,_=>0
    };
    internal static bool Garment(Adjustment m)=>m is Adjustment.Heat or Adjustment.Cold or Adjustment.Seams
        or Adjustment.Joints or Adjustment.Sharp or Adjustment.Blunt;
    internal static bool GunMode(Adjustment m)=>m is Adjustment.Housing or Adjustment.Overpressure or Adjustment.Barrel
        or Adjustment.Sights or Adjustment.Cycle or Adjustment.Standby;
    internal static bool Machining(RecipeDef r)=>r?.products?.Count==1 && r.products[0].count==1 &&
        r.workSkill==SkillDefOf.Crafting && r.workSpeedStat!=null && r.ingredients?.Count>0 &&
        !r.defName.Contains("Disassemble") && !r.defName.Contains("Smelt") && !r.defName.Contains("Recycle") &&
        (r.products[0].thingDef.IsWeapon || r.products[0].thingDef.IsApparel || Component(r));
    static bool Component(RecipeDef r)=>r?.products?.Count==1 && (r.products[0].thingDef.defName is
        "ComponentIndustrial" or "ComponentSpacer" || r.products[0].thingDef.thingCategories?.Any(c=>
            c.defName is "BodyPartsBionic" or "BodyPartsArchotech" or "BodyPartsSimple" or "BodyPartsUltra" or "BodyPartsProsthetic")==true);
    internal bool InstalledGun=>parent.def.defName is "Turret_MiniTurret" or "Turret_Autocannon" or "Turret_Sniper";
    internal bool Clothing=>parent is Apparel && !Disposable && parent.def.useHitPoints &&
        !parent.def.apparel.layers.Any(l=>l.defName=="Belt");
    internal float MovePenalty=>Math.Min(0,parent.def.equippedStatOffsets?.FirstOrDefault(s=>s.stat==StatDefOf.MoveSpeed)?.value??0);
    internal static bool Hauling(Pawn p)=>p.CurJobDef==JobDefOf.HaulToCell || p.CurJobDef==JobDefOf.HaulToContainer ||
        p.CurJobDef==JobDefOf.HaulToTransporter;
    internal static bool Productive(Pawn p)=>ActiveTunes.Working(p) && p.CurJobDef!=JobDefOf.MechCharge &&
        (p.CurJob?.workGiverDef!=null || p.CurJobDef is { } d && (d==JobDefOf.DoBill || d==JobDefOf.Mine ||
            d==JobDefOf.Sow || d==JobDefOf.Harvest || d==JobDefOf.Repair || Hauling(p)));
    internal bool IdleGun=>parent is Building_TurretGun g && g.Spawned && g.Active && !g.CurrentTarget.IsValid &&
        g.AttackVerb?.Bursting!=true;
    internal bool Charging=>parent is Building_MechCharger charger && charger.Spawned && charger.IsPowered &&
        charger.CurrentlyChargingMech is Pawn p && p.CurJobDef==JobDefOf.MechCharge && p.CurJob.targetA.Thing==charger && Controlled(p) &&
        p.needs?.energy is Need_MechEnergy need && need.CurLevel<need.MaxLevel;
    bool Special(Pawn worker,Adjustment next,RecipeDef bill,bool renew){
        var c=worker.GetComp<OriginComp>();
        int n=renew?20:c.ArtificerRank;
        bool Expert(string path,int level)=>renew || n>=level && c.Discipline==path;
        var id=parent.def.defName;
        if(Garment(next)){
            if(!Clothing || !Expert("Armorer",3))return false;
            return next switch{
                Adjustment.Heat=>parent.GetStatValue(StatDefOf.Insulation_Heat)>0,
                Adjustment.Cold=>parent.GetStatValue(StatDefOf.Insulation_Cold)>0,
                Adjustment.Seams=>n>=9,
                Adjustment.Joints=>n>=9 && MovePenalty<0,
                Adjustment.Sharp=>n>=5 && parent.GetStatValue(StatDefOf.ArmorRating_Sharp)>0,
                _=>n>=5 && parent.GetStatValue(StatDefOf.ArmorRating_Blunt)>0
            };
        }
        if(GunMode(next) || next==Adjustment.PackLife){
            bool pack=id=="Apparel_PackTurret" && ModsConfig.AnomalyActive && !ExtendedCombat.Enabled;
            if(!(pack || InstalledGun) || !Expert("Artillerist",3))return false;
            return next switch{
                Adjustment.Barrel=>!ExtendedCombat.Enabled && InstalledGun && parent.GetComp<CompRefuelable>()!=null,
                Adjustment.Housing=>true,
                Adjustment.Standby=>InstalledGun && n>=9 && parent.GetComp<CompPowerTrader>()!=null,
                Adjustment.PackLife=>pack && n>=5,
                Adjustment.Cycle=>!ExtendedCombat.Enabled && n>=9,
                _=>!ExtendedCombat.Enabled && n>=5
            };
        }
        if(parent is Pawn mech && Expert("Battle Smith",3)){
            bool combat=mech.RaceProps.IsMechanoid && !mech.RaceProps.IsWorkMech;
            return next switch{
                Adjustment.Endurance=>true,
                Adjustment.Cargo=>n>=5 && id=="Mech_Lifter",
                Adjustment.Bracing=>n>=5 && combat,
                Adjustment.Overdrive=>n>=9 && !combat,
                _=>false
            };
        }
        if(parent.def.IsWeapon){
            if(ExtendedCombat.Enabled)return n>=10 && next==Adjustment.Reload && ArtificerReload.Magazine(parent)!=null;
            var v=parent.GetComp<CompEquippable>()?.PrimaryVerb;
            bool ranged=parent.def.IsRangedWeapon && ExtendedCombat.FiresProjectile(v);
            return next switch{
                Adjustment.Edge=>n>=10 && parent.def.IsMeleeWeapon && parent.GetComp<CompEquippable>().AllVerbs
                    .Any(a=>a.verbProps.meleeDamageDef?.armorCategory?.defName=="Sharp"),
                Adjustment.Grip=>parent.def.IsMeleeWeapon,
                Adjustment.Quick or Adjustment.Weighted or Adjustment.Guard=>parent.def.IsMeleeWeapon &&
                    (next==Adjustment.Quick || n>=6),
                Adjustment.Shoulder=>ranged && v.verbProps.warmupTime>0,
                Adjustment.Heavy=>ranged && n>=6 && !ExtendedCombat.Enabled &&
                    v.verbProps.defaultProjectile?.projectile?.explosionRadius==0 &&
                    typeof(Bullet).IsAssignableFrom(v.verbProps.defaultProjectile.thingClass),
                Adjustment.Align=>ranged && !ExtendedCombat.Enabled,
                Adjustment.Smooth=>ranged && n>=6 && !ExtendedCombat.Enabled,
                _=>false
            };
        }
        return next switch{
            Adjustment.Ferment=>id=="FermentingBarrel" && Expert("Alchemist",5),
            Adjustment.Instruments=>id is "SimpleResearchBench" or "HiTechResearchBench",
            Adjustment.Economy=>n>=6 && parent is Building_WorkTable && parent.GetComp<CompPowerTrader>()!=null,
            Adjustment.Production=>n>=6 && id=="TableMachining",
            Adjustment.Precision=>n>=10 && id=="FabricationBench" && Component(bill),
            Adjustment.Door=>n>=6 && parent is Building_Door,
            Adjustment.Sterile or Adjustment.Surgical=>n>=10 && id=="HospitalBed",
            Adjustment.Access=>n>=6 && id=="HydroponicsBasin",
            Adjustment.Compression=>n>=6 && id=="Cooler",
            Adjustment.Emergency=>n>=10 && id=="HydroponicsBasin",
            Adjustment.Reserve=>n>=10 && id=="Battery",
            Adjustment.Deep or Adjustment.Leakage=>n>=6 && id=="Battery",
            Adjustment.FastCharge=>parent is Building_MechCharger && Expert("Battle Smith",9),
            _=>false
        };
    }
}
