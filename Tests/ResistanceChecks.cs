using System;
using System.Linq;
using RimWorld;
using Verse;
using C = RimDND.PathClass;
using D = RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeResistance(Action<bool,string> check)
    {
        var old=(build,heroUntil,poisonWardEnd);
        void Add(C path,string sub,int ranks)
        {
            for(int i=1;i<=ranks;i++){
                build.XP=build.Cost;
                string training=build.NeedsTraining(path)?build.AvailableTrainings(path).First():"";
                if(!build.Take(path,training,"",i==3?sub:""))
                    throw new InvalidOperationException($"Resistance setup failed for {path} {i}");
            }
        }
        float Hit(DamageDef def,string spell=null)
        {
            var hit=new DamageInfo(def,20);
            bool absorbed=false;
            using(spell==null?null:TypedResistance.Spell(Caster,null,def,spell))
                TypedDamage(ref hit,ref absorbed);
            return absorbed?0:hit.Amount;
        }
        try{
            build=new Progression();
            heroUntil=new();
            poisonWardEnd=0;
            if(ModsConfig.BiotechActive){
                var genes=new[]{"fiend","celestial","aberration"}.Select(id=>Caster.genes.AddGene(
                    DefDatabase<GeneDef>.GetNamed("RimRealms_"+id+"Blood"),true)).ToArray();
                try{
                    check(Hit(DamageDefOf.Burn)==10 && Hit(RadiantDamage,"spirits")==10 &&
                        Hit(NecroticDamage)==10 && Hit(DamageDefOf.Blunt,"mindLash")==10 &&
                        Hit(DamageDefOf.Bullet)==20,"Biotech ancestry resistances");
                    Add(C.Sorcerer,"Draconic",6);
                    check(Hit(DamageDefOf.Burn)==10,"Ancestry and class halve once");
                    build=new Progression();
                }finally{foreach(var gene in genes)Caster.genes.RemoveGene(gene);}
            }
            Add(C.Barbarian,"Wild Heart",3);
            check(Hit(DamageDefOf.Bullet)==20,"Inactive Bear has no protection");
            heroUntil[C.Barbarian]=PowerTick+60;
            check(Hit(DamageDefOf.Bullet)==10 && Hit(DamageDefOf.Burn)==10 &&
                Hit(DamageDefOf.Cut,"steel")==20,"Bear, bullets and force wounds");
            var custom=new DamageDef{defName="TestAcid",modExtensions=new(){new DamageFamilyExtension{family=D.Acid}}};
            check(TypedResistance.Family(custom)==D.Acid && Hit(RadiantDamage)==20,"Extension mapping and unmapped beam");
            Add(C.Sorcerer,"Draconic",6);
            build=Progression.Unpack(build.Pack());
            check(Hit(DamageDefOf.Burn,"bolt")==10 && Hit(DamageDefOf.Burn,"strike")==15,
                "Multiclass resistance after reload and mixed Flame Strike");
            heroUntil.Clear();
            build=new Progression();
            Add(C.Wizard,"Abjuration",14);
            check(Hit(RadiantDamage,"spirits")==10 && Hit(RadiantDamage)==20 &&
                Hit(DamageDefOf.Burn,"ray")==10 && Hit(DamageDefOf.Burn)==20,
                "Source-less pulse and projectile tags do not leak into vanilla hits");
            poisonWardEnd=PowerTick+60;
            check(CloudkillFactor==1,"Toxic stat already includes poison ward");
            build=new Progression();
            Add(C.Druid,"Land",10);
            check(CloudkillFactor==0 && Protection().Factor(D.Poison)==0,
                "Poison immunity overrides resistance");
        }finally{
            (build,heroUntil,poisonWardEnd)=old;
        }
    }

    internal void ProbeBalance(Action<bool,string> check){
        var settings=RimDndMod.Settings;
        int oldPercent=settings.enemyLevelPercent,oldActivity=settings.enemyAbilityActivity,oldCap=settings.enemySpellCap;
        Pawn test=null;
        try{
            settings.enemyLevelPercent=100;settings.enemyAbilityActivity=1;settings.enemySpellCap=9;
            check(SpellBalance.Percent(0)==100 && SpellBalance.Convert(3,34)==68 && SpellBalance.Convert(9,160)==200 &&
                SpellBalance.Convert(1,18)==50,"Spell conversion table matches documented rank examples");
            check(RaidLevels.ScaledLevel(10,75)==8 && RaidLevels.ScaledLevel(10,100)==10 &&
                RaidLevels.ScaledLevel(10,125)==13 && RaidLevels.ScaledLevel(10,150)==15 &&
                RaidLevels.ScaledLevel(20,150)==20 && RaidLevels.ScaledLevel(1,75)==1,
                "Enemy level scaling rounds and clamps to 1–20");
            settings.enemyAbilityActivity=0;int measured=RaidCastDelay(true);
            settings.enemyAbilityActivity=1;int standard=RaidCastDelay(true);
            settings.enemyAbilityActivity=2;int aggressive=RaidCastDelay(true);
            check(measured==540 && standard==180 && aggressive==60 && measured>standard && standard>aggressive,
                "Hostile cast pauses follow activity tier");
            settings.enemySpellCap=3;
            check(EnemySpellAllowed("hold") && EnemySpellAllowed("fireball") && !EnemySpellAllowed("pwk") &&
                !EnemySpellAllowed("disintegrate"),"Ranks 1–3 allow low magic and block high magic");
            settings.enemySpellCap=6;
            check(EnemySpellAllowed("disintegrate") && !EnemySpellAllowed("pwk"),
                "Ranks 1–6 allow mid magic but still block Power Word Kill");
            settings.enemySpellCap=9;
            check(EnemySpellAllowed("pwk"),"All ranks enable hostile Power Word Kill validation");

            int[] tens=Enumerable.Repeat(10,6).ToArray();
            foreach(C path in Enum.GetValues(typeof(C))){
                var draft=OriginComp.AdventurerDraft(path,20,path==C.Ranger||path==C.Rogue,tens);
                check(draft!=null && draft.Level==20 && draft.Points==0 && !draft.HasPending && draft.UnclaimedBoon==0,
                    "Complete level 20 "+path+" build spends all ASI and choices");
            }
            var fighter=OriginComp.AdventurerDraft(C.Fighter,20,false,tens);
            check(fighter.Spent((int)Ability.STR)>0 && fighter.Spent((int)Ability.DEX)>0 && fighter.Spent((int)Ability.CON)>0,
                "Level 20 melee Fighter ASIs raise STR, DEX and CON");
            var wizard=OriginComp.AdventurerDraft(C.Wizard,20,false,tens);
            check(wizard.Spent((int)Ability.INT)>0 && wizard.Spent((int)Ability.CON)>0 &&
                wizard.HasFeat("Boon of Energy Resistance"),"Level 20 Wizard raises INT and CON and completes its boon");

            test=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(test,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,8),Caster.Map);
            var tc=test.GetComp<OriginComp>();
            float before=test.MarketValue;
            Caster.Map.wealthWatcher.ForceRecount();
            float wealthBefore=Caster.Map.wealthWatcher.WealthPawns;
            tc.build=OriginComp.AdventurerDraft(C.Fighter,20,false,tens);
            tc.Invalidate();
            Caster.Map.wealthWatcher.ForceRecount();
            float after=test.MarketValue;
            float wealthAfter=Caster.Map.wealthWatcher.WealthPawns;
            check(Math.Abs(after-before*2f)<Math.Max(1f,before*.01f),
                "Level 20 friendly Fighter doubles pawn market value");
            check(wealthAfter>wealthBefore && Math.Abs((wealthAfter-wealthBefore)-before)<Math.Max(2f,before*.02f),
                "Class wealth reaches vanilla colony wealth used for raid points");
            check(tc.InternalVitality>50 && tc.UnifiedIncomingDamageFactor<1,
                "Unified vitality includes class hit points for a friendly pawn");
        }finally{
            settings.enemyLevelPercent=oldPercent;settings.enemyAbilityActivity=oldActivity;settings.enemySpellCap=oldCap;
            if(test!=null){
                if(test.Spawned)test.Destroy();
                try{Find.CurrentMap?.wealthWatcher.ForceRecount();}catch{}
            }
        }
    }
}
