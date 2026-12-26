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
            check(GuildWeapons.RangedBonus(100,.4f)==12 && GuildWeapons.RangedBonus(100,.2f)==12 &&
                GuildWeapons.RangedBonus(1,.2f)==.2f,"Projectile ceiling and fractional damage");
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
                check(wound!=null && !wound.CanHealNaturally() && wound.TendableNow(),
                    "Wounding resists natural healing and accepts ordinary care");
                wound?.Tended(.7f,1,0);
                check(wound!=null && wound.CanHealNaturally(),"One treatment breaks the curse");
                Strike("LifeStealing",patient,crit:true);
                check(Pool(attacker)>0 && patient.health.hediffSet.hediffs.Any(h=>h.def.defName=="RimRealms_Withering"),
                    "Critical Life Stealing drains a living enemy and grants temporary HP");
            }finally{ if(!patient.Destroyed)patient.Destroy(); }
        }finally{
            foreach(var p in new Pawn[]{foe,second,dragon,fiend})if(!p.Destroyed)p.Destroy();
        }
    }
}
