using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal float RunePool(bool shield=false){
        if(shield)GrantTemp(200,"Guild probe",PowerTick+1200,visible:false);
        return TempHP;
    }
}

internal static class GuildWeaponChecks
{
    internal static void Run(Map home,Pawn attacker,Action<bool,string> check){
        IntVec3 Cell()=>CellFinder.RandomClosewalkCellNear(attacker.Position,home,8);
        Pawn Enemy(){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
                tile:home.Tile,forceGenerateNewPawn:true,forceNoGear:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(p,Cell(),home);
            return p;
        }
        var foe=Enemy();
        var second=Enemy();
        var dragon=SummonedPawn.BindSpirit(attacker,"dragon",Cell());
        var fiend=SummonedPawn.BindSpirit(attacker,"fiend",Cell());
        var gear=new GuildEnchantment();
        float Pool(Pawn p,bool shield=false)=>p.GetComp<OriginComp>().RunePool(shield);
        void Strike(string effect,Pawn target,float rate=0,bool crit=false){
            gear.effect=effect;
            var hit=new DamageInfo(DamageDefOf.Cut,1,0,-1,attacker,target.RaceProps.body.corePart);
            GuildWeapons.Contact(attacker,target,hit,gear,rate,crit,15);
        }
        try{
            var now=GenTicks.TicksGame;
            var gun=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle"));
            var rune=gun.TryGetComp<GuildEnchantment>();
            rune.effect="FlameTongue";
            rune.level=2;
            var req=StatRequest.For(gun);
            var damage=gun.def.SpecialDisplayStats(req).FirstOrDefault(s=>s.LabelCap=="Damage".Translate().ToString().CapitalizeFirst());
            if(damage!=null){
                string report=damage.GetExplanationText(req);
                check(report.Contains("RR_RuneShotDamage".Translate(20,12).ToString()) && report.Contains("+10%") &&
                    report.Contains("RR_Gear_FlameTongue".Translate().ToString()),"Native Damage explanation includes enhancement and conditional rune");
            }else check(ModsConfig.IsActive("CETeam.CombatExtended"),"An unloaded CE weapon may omit projectile damage");
            var card=gun.SpecialDisplayStats().Select(stat=>stat.ValueString).ToArray();
            check(card.Contains("+10%") && card.Contains("RR_RuneShotDamage".Translate(20,12).ToString()),
                "Assault rifle info card shows both the enhancement and the per-projectile Flame Tongue limit");
            rune.effect=null;
            rune.level=0;
            check(!gun.SpecialDisplayStats().Any(stat=>stat.ValueString=="RR_RuneShotDamage".Translate(20,12).ToString()),
                "Removing a rune clears its weapon stat");
            gun.Destroy();

            // A seeded Fire Bolt roll finds a flammable impact. Clear the first
            // fire and replay the same roll to exercise the pellet cooldown.
            var tile=GenRadial.RadialCellsAround(attacker.Position,20,true).First(c=>c.InBounds(home) &&
                !c.Fogged(home) && c.Standable(home) && c.GetThingList(home).Count==0);
            var wood=GenSpawn.Spawn(ThingDefOf.WoodLog,tile,home);
            void ClearFire(){
                foreach(var fire in tile.GetThingList(home).Where(t=>t.def==ThingDefOf.Fire).ToArray())fire.Destroy();
            }
            try{
                float chance=FireUtility.ChanceToStartFireIn(tile,home)*SpellBalance.IgnitionChance("bolt");
                check(chance>0,"Flame Tongue probe has flammable wood");
                int seed=Enumerable.Range(1,10000).First(i=>{
                    Rand.PushState(i);
                    try{return Rand.Chance(chance);}finally{Rand.PopState();}
                });
                void Impact(){
                    Rand.PushState(seed);
                    try{GuildWeapons.Scorch(home,tile,attacker);}finally{Rand.PopState();}
                }
                Impact();
                check(tile.ContainsStaticFire(home),"Flame Tongue kindles wood at the impact cell");
                ClearFire();
                Impact();
                check(!tile.ContainsStaticFire(home),"Another pellet cannot repeat the roll in the same tick");
            }finally{
                ClearFire();
                if(!wood.Destroyed)wood.Destroy();
            }

            var queue=new IncidentQueue();
            queue.Add(IncidentDefOf.TraderCaravanArrival,now+500,new IncidentParms{target=home},0);
            queue.Add(IncidentDefOf.RaidEnemy,now+7501,new IncidentParms{target=home},0);
            check(GuildWeaponWarning.Next(home,queue,now)==0,"Warning ignores traders and distant raids");
            queue.Add(IncidentDefOf.RaidEnemy,now+7500,new IncidentParms{target=home},0);
            check(GuildWeaponWarning.Next(home,queue,now)==now+7500 && queue.Count==3,"Warning reads imminent raids without consuming them");

            var sleeper=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:home.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,mustBeCapableOfViolence:true,
                fixedBiologicalAge:25,forceNoGear:true));
            try{
                GenSpawn.Spawn(sleeper,Cell(),home);
                sleeper.health.Reset();
                var mace=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Mace"),ThingDefOf.Steel);
                mace.TryGetComp<GuildEnchantment>().effect="Warning";
                sleeper.equipment.AddEquipment(mace);
                sleeper.jobs.StartJob(JobMaker.MakeJob(JobDefOf.LayDown,sleeper.Position),JobCondition.InterruptForced);
                sleeper.jobs.curDriver.asleep=true;
                var raid=new IncidentParms{target=home};
                GuildWeapons.Alarm(raid,false);
                check(!sleeper.Awake(),"An aborted raid leaves a sleeping Warning bearer alone");
                GuildWeapons.Alarm(raid,true);
                check(sleeper.Awake(),"A successful enemy raid wakes the sleeping Warning bearer");
            }finally{ if(!sleeper.Destroyed)sleeper.Destroy(); }

            // Check actual typed impacts before a second armor roll can hide
            // them. This shield consumes damage but cannot cause a wound.
            float before=Pool(foe,true);
            Strike("DragonSlayer",foe);
            Strike("Disruption",foe);
            Strike("LifeStealing",foe);
            check(Pool(foe)==before,"Specialized runes skip ordinary targets and non-crits");
            foreach(var (id,auto,single,cap) in new[]{
                ("FlameTongue",20,40,12),("FrostBrand",15,30,10),("DragonSlayer",50,100,30),
                ("Disruption",30,60,20),("LifeStealing",40,80,20),("Wounding",10,20,8),("Oathbow",30,60,18)}){
                check(GuildWeapons.RangedBonus(id,1,.2f)==auto/100f && GuildWeapons.RangedBonus(id,1,.4f)==single/100f &&
                    GuildWeapons.RangedBonus(id,500,.2f)==cap && GuildWeapons.RangedBonus(id,500,.4f)==cap,"Ranged profile "+id);
            }
            Strike("DragonSlayer",foe,.4f);
            Strike("DragonSlayer",foe,.2f);
            check(Pool(foe)==before,"Ranged Dragon Slayer ignores ordinary humans");
            Strike("FlameTongue",foe,.2f);
            check(Pool(foe)==before-3,"A 15 damage burst hit adds 3 fire damage");
            before=Pool(foe);
            Strike("FrostBrand",foe);
            check(Pool(foe)==before-4,"Frost Brand deals cold damage");
            before=Pool(dragon,true);
            Strike("DragonSlayer",dragon);
            check(Pool(dragon)==before-15,"Dragon Slayer recognizes a summoned skywyrm");
            before=Pool(fiend,true);
            Strike("Disruption",fiend);
            check(Pool(fiend)==before-10,"Disruption recognizes a summoned fiend");
            before=Pool(foe);
            Strike("Oathbow",foe);
            check(Pool(foe)==before-8 && gear.quarry==foe.ThingID && gear.quarryUntil==now+1800,
                "Oathbow automatically binds a hostile target");
            before=Pool(second,true);
            Strike("Oathbow",second);
            check(gear.quarry==foe.ThingID && Pool(second)==before,
                "Oathbow cannot switch to a second enemy during the oath");
            foe.DeSpawn();
            Strike("Oathbow",second);
            check(gear.quarry==second.ThingID,"Oathbow releases an enemy who left the map");

            var patient=Enemy();
            try{
                Strike("Wounding",patient);
                var wound=patient.health.hediffSet.hediffs.OfType<GuildWound>().FirstOrDefault();
                check(wound!=null && wound.CanHealNaturally() && wound.TendableNow() && wound.BleedRate>0 && wound.def.injuryProps.bleedRate==.12f,
                    "Wounding bleeds at 0.12 per severity and can heal naturally");
                var cut=(Hediff_Injury)HediffMaker.MakeHediff(HediffDef.Named("Cut"),patient,wound.Part);
                cut.Severity=wound.Severity;
                patient.health.AddHediff(cut);
                float normal=cut.BleedRate;
                check(normal>0 && Math.Abs(wound.BleedRate-2*normal)<.0001f,
                    $"Same part and severity, bleed rate {wound.BleedRate} vs ordinary cut {normal}");
                wound.Tended(.7f,1,0);
                check(wound.BleedRate==0 && cut.BleedRate==normal,"Tending stops only Wounding blood loss");
                Strike("LifeStealing",patient,crit:true);
                check(Pool(attacker)>0 && patient.health.hediffSet.hediffs.Any(h=>h.def.defName=="RimRealms_Withering"),
                    "Critical Life Stealing drains a living enemy and grants temporary HP");
            }finally{ if(!patient.Destroyed)patient.Destroy(); }
        }finally{
            foreach(var p in new Pawn[]{foe,second,dragon,fiend})if(!p.Destroyed)p.Destroy();
        }
    }
}
