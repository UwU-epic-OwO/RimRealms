using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

// Smoke-only. The pawns aim, shoot and resolve their own projectiles. No direct
// damage, forced accuracy, warmup skips or manual impact calls in this probe.
internal static class GuildFirefight
{
    sealed class Group {
        internal string name,effect;
        internal int invalid,melee,burst,pellets,contacts,impacts,stopped,lethal,extras;
        internal float physical,eligible,budget,bonus,dealt;
        internal HashSet<Thing> shots=new();
    }
    static Dictionary<Pawn,Group> teams;
    static void Launch(Thing __0,Thing __1,Thing __2){
        if(__1 is Pawn p && __2!=null && teams.TryGetValue(p,out var g))g.shots.Add(__0);
    }
    // Rifle butt strikes can occur after a charge. Keep their entire nested
    // damage call separate from ranged totals, including the magical wound.
    static bool ranged;
    static void StartContact(Pawn __0,Pawn __1,DamageInfo __2,float __4,float __6,out bool __state){
        __state=ranged;
        ranged=__2.Def.isRanged;
        if(!teams.TryGetValue(__0,out var g))return;
        if(!ranged){g.melee++;return;}
        float rate=g.burst>1 ? .2f : .4f;
        if(__4!=rate)g.invalid++;
        if(g.effect=="DragonSlayer" && __1.def.defName!="RimRealms_WildSkywyrm")return;
        var (percent,cap)=g.effect switch{
            "DragonSlayer"=>(50,30),"FrostBrand"=>(15,10),"Wounding"=>(10,8),_=>(20,12)
        };
        g.eligible+=__6;
        g.contacts++;
        g.budget+=Math.Min(cap,__6*percent*(g.burst>1?1:2)/100f);
    }
    static void EndContact(bool __state)=>ranged=__state;
    static void Wound(Thing __instance,DamageInfo __0,DamageWorker.DamageResult __result){
        if(__instance is not Pawn || __0.Instigator is not Pawn p || !teams.TryGetValue(p,out var g) || __result==null)return;
        if(g.effect=="DragonSlayer" && __instance.def.defName!="RimRealms_WildSkywyrm"){
            if(__0.Def.defName=="RR_RiderForce")g.invalid++;
            return;
        }
        if(__0.Def.defName is "RR_RiderForce" or "RR_RiderFire" or "RR_RiderCold" or "RR_Wounding"){
            if(!ranged)return;
            g.extras++;g.bonus+=__0.Amount;g.dealt+=__result.totalDamageDealt;
        }else if(__0.Def.isRanged && __0.Weapon!=null){
            g.impacts++;g.physical+=__result.totalDamageDealt;
            if(__result.deflected || __result.totalDamageDealt<=0)g.stopped++;
            else if(__instance is Pawn { Dead:true } || !__instance.Spawned)g.lethal++;
        }
    }
    static void CheckSuppression(Map map,Pawn pawn,Action<bool,string> check){
        var utility=AccessTools.TypeByName("CombatExtended.SuppressionUtility");
        var help=AccessTools.DeclaredMethod(utility,"TryRequestHelp");
        var cover=AccessTools.DeclaredMethod(utility,"GetCoverPositionFrom");
        check(ExtendedSuppressionGuards.HasRegion(map,pawn.Position),"Valid cover search cell");
        var rock=map.listerThings.AllThings.First(t=>t.def.defName=="MineableComponentsIndustrial");
        check(!ExtendedSuppressionGuards.HasRegion(map,rock.Position),"Solid rock has no passable region");
        // Remove a real fighter only after the measurements. A stale CE callback
        // must not search for smoke or cover using its former map position.
        var prior=pawn.Position;
        pawn.DeSpawn();
        check(!(bool)help.Invoke(null,new object[]{pawn}),"Off-map smoke request declined");
        var args=new object[]{pawn,prior,10f,prior};
        check(!(bool)cover.Invoke(null,args) && (IntVec3)args[3]==IntVec3.Invalid,"Off-map cover request declined");
    }

    internal static void Run(Map map,Action<bool,string> check,Action<string> log){
        bool ce=ModsConfig.IsActive("CETeam.CombatExtended");
        bool hunt=GenCommandLine.CommandLineArgPassed("rrdragon");
        var dragons=new List<Pawn>();
        bool single=GenCommandLine.CommandLineArgPassed("rrsingle");
        bool minigun=GenCommandLine.CommandLineArgPassed("rrminigun");
        bool rapid=minigun || GenCommandLine.CommandLineArgPassed("rrrapid");
        bool control=GenCommandLine.CommandLineArgPassed("rrplain");
        bool usas=GenCommandLine.CommandLineArgPassed("rrusas") || control;
        if(usas && !ce)throw new InvalidOperationException("USAS requires CE Guns");
        var h=new Harmony("rimrealms.test.guildfirefight");
        // The three-argument CenteredOn takes full dimensions. Include every
        // firing position and the cover, then recheck after the settling ticks.
        const int offset=5, rows=12;
        static CellRect Field(IntVec3 c)=>CellRect.CenteredOn(c,2*offset+1,rows);
        static bool Clear(IntVec3 c,Map map)=>c.InBounds(map) && !c.Fogged(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && c.GetEdifice(map)==null;
        var center=GenRadial.RadialCellsAround(map.mapPawns.FreeColonistsSpawned.First().Position,76,false)
            .First(c=>(!usas || c.DistanceToSquared(map.mapPawns.FreeColonistsSpawned.First().Position)>1600) &&
                c.x>14 && c.x<map.Size.x-14 && c.z>14 && c.z<map.Size.z-14 &&
                Field(c).All(t=>Clear(t,map)));
        teams=new();
        var groups=new Dictionary<string,Group>();
        var magazines=new List<(Group group,int loaded,Func<int> remaining)>();
        var hooks=new List<System.Reflection.MethodInfo>();
        void Observe(Type t,string name,string handler){
            var m=AccessTools.DeclaredMethod(t,name);
            hooks.Add(m);
            h.Patch(m,postfix:new HarmonyMethod(typeof(GuildFirefight),handler));
        }
        Rand.PushState(83702);
        try{
            Observe(typeof(GuildWeaponHit),"Capture",nameof(Launch));
            var contact=AccessTools.DeclaredMethod(typeof(GuildWeapons),"Contact");
            hooks.Add(contact);
            h.Patch(contact,prefix:new HarmonyMethod(typeof(GuildFirefight),nameof(StartContact)),
                finalizer:new HarmonyMethod(typeof(GuildFirefight),nameof(EndContact)));
            Observe(typeof(Thing),"TakeDamage",nameof(Wound));
            foreach(var cell in Field(center))
                foreach(var plant in cell.GetThingList(map).OfType<Plant>().ToList())plant.Destroy();
            // Give both squads cover and allow the map to refresh regions after setup.
            // Run the automatic-shotgun stress case in open ground.
            if(!hunt && !usas && !single && !minigun)foreach(int x in new[]{-4,4})for(int z=-6;z<6;z++){
                // Leave open lanes between sections of cover for the slug shooters.
                if(ce && !rapid && (z+6)%3==2)continue;
                GenSpawn.Spawn(ThingMaker.MakeThing(ThingDef.Named("Barricade"),ThingDefOf.Steel),center+new IntVec3(x,0,z),map);
            }
            for(int tick=0;tick<120;tick++)Find.TickManager.DoSingleTick();
            for(int side=0;side<2;side++)for(int row=0;row<rows;row++){
                var spot=center+new IntVec3(side==0?-offset:offset,0,row-rows/2);
                if(!Field(center).Contains(spot) || !Clear(spot,map) || spot.GetRegion(map,RegionType.Set_Passable)==null)
                    throw new InvalidOperationException("Invalid firing position "+spot);
                if(hunt && side==1){
                    var dragon=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("RimRealms_WildSkywyrm"),
                        tile:map.Tile,forceGenerateNewPawn:true,fixedBiologicalAge:12));
                    GenSpawn.Spawn(dragon,spot,map);
                    dragons.Add(dragon);
                    continue;
                }
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(side==0?PawnKindDefOf.Colonist:PawnKindDefOf.Pirate,
                    side==0?Faction.OfPlayer:Faction.OfPirates,tile:map.Tile,forceGenerateNewPawn:true,forceNoGear:true,
                    canGeneratePawnRelations:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                GenSpawn.Spawn(p,spot,map);
                if(side==0)p.drafter.Drafted=true;
                p.skills.GetSkill(SkillDefOf.Shooting).Level=17;
                bool rifle=hunt || single || minigun || !usas && row%3==0;
                string gun=single || hunt && row%2==0?"Gun_BoltActionRifle":rifle?(rapid?"Gun_Minigun":ce?"CE_Gun_AKM":"Gun_AssaultRifle"):
                    usas?"CE_Gun_USASTwelve":rapid?"Gun_ChainShotgun":"Gun_PumpShotgun";
                string name=rifle || !ce?gun:usas || row%3==1?"Buck":"Slug";
                var w=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(gun));
                p.equipment.AddEquipment(w);
                string effect=hunt?"DragonSlayer":rapid?(rifle?"FrostBrand":"Wounding"):"FlameTongue";
                if(!control)w.TryGetComp<GuildEnchantment>().effect=effect;
                var armor=ThingDef.Named("TA_LamellarArmor");
                var a=(Apparel)ThingMaker.MakeThing(armor,armor.MadeFromStuff?GenStuff.DefaultStuffFor(armor):null);
                if(!control)a.TryGetComp<GuildEnchantment>().level=2;
                p.apparel.Wear(a,true);
                var v=p.equipment.PrimaryEq.PrimaryVerb;
                if(!groups.TryGetValue(name,out var g))groups[name]=g=new Group{effect=effect,name=rifle || !ce?gun:gun+"_"+name,burst=v.verbProps.burstShotCount,pellets=name=="Buck"?9:1};
                teams[p]=g;
                if(ce){
                    var comp=AccessTools.Property(v.GetType(),"CompAmmo").GetValue(v);
                    var ammo=ThingDef.Named(gun=="Gun_BoltActionRifle"?"Ammo_303British_FMJ":rifle?(rapid?"Ammo_762x51mmNATO_FMJ":"Ammo_762x39mmSoviet_FMJ"):"Ammo_12Gauge_"+name);
                    AccessTools.Method(comp.GetType(),"ResetAmmoCount").Invoke(comp,new object[]{ammo});
                    int Left()=>(int)AccessTools.Property(comp.GetType(),"CurMagCount").GetValue(comp);
                    magazines.Add((g,Left(),Left));
                    if(ExtendedCombat.Ammunition(v).defName!=ammo.defName.Replace("Ammo_","Bullet_"))
                        throw new InvalidOperationException("Wrong CE load for "+ammo.defName);
                }
            }
            if(hunt)check(dragons.Count==rows && dragons.All(d=>d is not SummonedPawn && d.GetComp<SkywyrmComp>()!=null &&
                Creatures.Of(d).Is(CreatureType.Dragon)),"Twelve actual adult wild fire skywyrms");
            check(teams.Count+dragons.Count==2*rows && teams.Keys.Concat(dragons).All(p=>p.Spawned && p.Position.Walkable(map) &&
                p.Position.GetRegion(map,RegionType.Set_Passable)!=null),"All shooters spawned on passable ground "+Field(center));
            if(!hunt)LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,
                teams.Keys.Where(p=>p.Faction==Faction.OfPirates).ToList());
            bool Up(Pawn p)=>p.Spawned && !p.Downed && !p.Dead;
            int reserved=0;
            int start=GenTicks.TicksGame;
            for(int n=0;n<18;n++){
                foreach(var p in teams.Keys){
                    if(!Up(p) || p.stances.FullBodyBusy || p.equipment.PrimaryEq?.PrimaryVerb is not Verb v ||
                       !ExtendedCombat.Loaded(v) || p.CurJobDef==JobDefOf.AttackStatic && p.CurJob.targetA.Thing is Pawn prior && Up(prior))continue;
                    // Forced retargeting must respect CE hunkering and cover jobs.
                    if(p.CurJobDef?.playerInterruptible==false || ce && p.CurJobDef?.defName=="OpportunisticAttack"){
                        reserved++;
                        continue;
                    }
                    var target=(hunt?dragons.Where(Up):teams.Keys.Where(q=>Up(q) && p.HostileTo(q))).OrderBy(q=>p.Position.DistanceToSquared(q.Position)).FirstOrDefault();
                    if(target==null)continue;
                    var job=JobMaker.MakeJob(JobDefOf.AttackStatic,target);
                    job.verbToUse=v;
                    job.maxNumStaticAttacks=10;
                    p.jobs.StartJob(job,JobCondition.InterruptForced);
                }
                for(int tick=0;tick<60;tick++)Find.TickManager.DoSingleTick();
            }
            log($"Live CE={ce} USAS={usas} control={control} rapid={rapid} ticks={GenTicks.TicksGame-start} standing={teams.Keys.Count(Up)} deferred={reserved}");
            foreach(var g in groups.Values){
                int spent=magazines.Where(x=>x.group==g).Sum(x=>x.loaded-x.remaining());
                log($"{g.name} rune={g.effect} burst={g.burst} pellets={g.pellets} spent={spent} launches={g.shots.Count} impacts={g.impacts} stopped={g.stopped} lethal={g.lethal} contacts={g.contacts} melee={g.melee} invalid={g.invalid} riders={g.extras} physical={g.physical:F2} eligible={g.eligible:F2} expected={g.budget:F2} applied={g.bonus:F2} dealt={g.dealt:F2} increase={100*g.dealt/g.physical:F2}%");
            }
            foreach(var g in groups.Values){
                check(g.shots.Count>=2*g.pellets && g.impacts>0,"Live rounds connected "+g.name);
                if(control)check(g.contacts==0 && g.extras==0,"Unenchanted firearm has no bonus damage");
                else check(g.invalid==0 && g.contacts>0 && g.extras==g.contacts && g.physical>0 &&
                    (!single || g.burst==1) && (!minigun || g.burst>1) &&
                    g.contacts<=g.shots.Count && Math.Abs(g.bonus-g.budget)<.01f,"Live enchantment "+g.name);
                if(usas)check(g.burst*g.pellets==27,"USAS combines three shells with nine pellets each");
                if(ce)check(magazines.Where(x=>x.group==g).Sum(x=>x.loaded-x.remaining())*g.pellets==g.shots.Count,"Magazine matches launches "+g.name);
            }
            if(control)CheckSuppression(map,teams.Keys.First(Up),check);
        }finally{
            foreach(var m in hooks)h.Unpatch(m,HarmonyPatchType.All,h.Id);
            Rand.PopState();
            teams=null;
        }
    }
}
