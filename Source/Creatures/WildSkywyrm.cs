using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using D=RimDND.DamageFamily;

namespace RimDND;

// Body rules shared by natural and conjured creatures. The caller owns orders,
// target policy, training, cooldowns and lifetime.
internal static class DragonBody
{
    internal static string Plumage(Pawn p,string wing){
        int gone=0,side=1;
        foreach(var part in p.RaceProps.body.AllParts){
            if(part.def.defName!=wing)continue;
            if(p.health.hediffSet.PartIsMissing(part))gone|=side;
            side<<=1;
        }
        return gone switch{1=>"_leftgone",2=>"_rightgone",3=>"_grounded",_=>""};
    }
    internal static bool SoundWings(Pawn p,string wing){
        if(p.health?.hediffSet is not HediffSet set)return false;
        int wings=0;
        foreach(var part in p.RaceProps.body.AllParts){
            if(part.def.defName!=wing)continue;
            if(set.PartIsMissing(part) || set.GetPartHealth(part)<part.def.GetMaxHealth(p)*.5f)return false;
            wings++;
        }
        return wings==2;
    }
    internal static bool Landing(Pawn p,IntVec3 c)=>p.Spawned && c.InBounds(p.Map) && c.InHorDistOf(p.Position,15) &&
        c.Standable(p.Map) && !c.Fogged(p.Map) && !c.Roofed(p.Map) && c.GetFirstPawn(p.Map)==null &&
        !c.ContainsStaticFire(p.Map) && GenSight.LineOfSight(p.Position,c,p.Map,true,cell=>!cell.Roofed(p.Map));
    internal static void Launch(Pawn p,IntVec3 c){
        var map=p.Map;
        p.pather.StopDead();
        CombatFeedback.Play(BattleCue.Dash,p.DrawPos,map);
        GenSpawn.Spawn(PawnFlyer.MakeFlyer(ThingDefOf.PawnFlyer,p,c,null,null),c,map);
    }
    internal static BattleCue Cue(D element)=>element switch{
        D.Cold=>BattleCue.Frost,D.Lightning=>BattleCue.Storm,D.Poison or D.Acid=>BattleCue.Venom,_=>BattleCue.Kindle
    };
    internal static bool InBreath(IntVec3 axis,IntVec3 to,D element)=>InBreath(axis,to,element==D.Lightning);
    internal static bool InBreath(IntVec3 axis,IntVec3 to,bool line){
        int dot=axis.x*to.x+axis.z*to.z;
        if(dot<=0)return false;
        int cross=axis.x*to.z-axis.z*to.x;
        // Storm travels straight through the target, within half a cell of its axis.
        return line ? 4L*cross*cross<=axis.LengthHorizontalSquared : System.Math.Abs(cross)<=dot*.58f;
    }
    internal static void Aim(Pawn owner,Pawn source,int range,bool line,System.Func<bool> ready,System.Action<IntVec3> use){
        var map=source.Map;
        var cells=new List<IntVec3>();
        bool Valid(IntVec3 cell)=>source.Spawned && source.Map==map && cell.InBounds(map) && cell!=source.Position && ready();
        var point=OriginComp.PointTargets();
        point.validator=t=>Valid(t.Cell);
        OriginComp.AimWithOwner(owner,point,t=>{
            if(Valid(t.Cell))use(t.Cell);
        },onUpdateAction:t=>{
            if(!source.Spawned || source.Map!=map || !ready()){Find.Targeter.StopTargeting();return;}
            var from=source.Position;
            var axis=UI.MouseCell()-from;
            GenDraw.DrawRadiusRing(from,range);
            cells.Clear();
            foreach(var c in GenRadial.RadialCellsAround(from,range,false))
                if(c.InBounds(map) && InBreath(axis,c-from,line) && GenSight.LineOfSight(from,c,map,true))cells.Add(c);
            if(cells.Count>0)GenDraw.DrawFieldEdges(cells,Safe(source,from+axis,range,line)?UnityEngine.Color.yellow:UnityEngine.Color.red);
        });
    }
    // Preview, automatic aim and impact share one footprint. Snapshot before damage changes map membership.
    static IEnumerable<Pawn> Targets(Pawn p,IntVec3 target,int range,bool line){
        var from=p.Position;
        var axis=target-from;
        var rider=DragonRiding.Rider(p);
        foreach(var other in p.Map.mapPawns.AllPawnsSpawned)
            if(other!=p && other!=rider && !other.Dead && other.Position.InHorDistOf(from,range) &&
                InBreath(axis,other.Position-from,line) && GenSight.LineOfSight(from,other.Position,p.Map,true))
                yield return other;
    }
    internal static bool Safe(Pawn p,IntVec3 target,int range,bool line)=>
        !Targets(p,target,range,line).Any(other=>!other.HostileTo(p));
    internal static void Exhale(Pawn p,IntVec3 target,int damage,D element=D.Fire,bool? line=null,
        System.Func<Pawn,int,int> resolveDamage=null,int reach=9){
        var map=p.Map;
        if(!line.HasValue){
            if(element==D.Fire)map.GetComponent<SpellBursts>().Breathe(p,target.ToVector3Shifted(),reach);
            else SpellBursts.BreathAt(p,target,element,element==D.Lightning,reach);
        }
        foreach(var foe in Targets(p,target,reach,line??(element==D.Lightning)).ToArray()){
            if(!foe.Spawned || foe.Map!=map || !p.Spawned || p.Dead)continue;
            CombatFeedback.Play(Cue(element),foe.DrawPos,map,false);
            // A racial breath resolves a separate save for each foe inside its actual footprint.
            int amount=resolveDamage?.Invoke(foe,damage)??damage;
            if(amount<=0)continue;
            if(element==D.Poison){
                if(!foe.RaceProps.IsFlesh)continue;
                float exposure=.01f*amount*UnityEngine.Mathf.Clamp01(1-foe.GetStatValue(StatDefOf.ToxicResistance))
                    *(foe.GetComp<OriginComp>()?.VenomFactor??1f);
                if(exposure>0)HealthUtility.AdjustSeverity(foe,HediffDefOf.ToxicBuildup,exposure);
                continue;
            }
            var wound=element switch{
                D.Acid=>DefDatabase<DamageDef>.GetNamed("AcidBurn"),
                D.Cold=>DefDatabase<DamageDef>.GetNamed("RR_FreezingBreath"),
                D.Lightning=>DefDatabase<DamageDef>.GetNamed("RR_StormBreath"),
                _=>DamageDefOf.Burn
            };
            // Only a conjured dragon's flame counts as a spell.
            string tag=p is SummonedPawn?"fireball":null;
            using(var scope=tag==null?null:TypedResistance.Spell(foe,p,wound,tag)){
                var hit=foe.TakeDamage(new DamageInfo(wound,amount,.35f,-1,p));
                if(element==D.Cold && hit.totalDamageDealt>0 && foe.Spawned && !foe.Dead)
                    foe.stances?.stagger.StaggerFor(120,.5f);
            }
        }
    }
}

public sealed class SkywyrmProperties : CompProperties
{
    public SkywyrmProperties(){compClass=typeof(SkywyrmComp);}
}

public sealed class SkywyrmComp : ThingComp
{
    internal const string Race="RimRealms_WildSkywyrm";
    internal const string Frost="RimRealms_FrostSkywyrm",Storm="RimRealms_StormSkywyrm",Venom="RimRealms_VenomSkywyrm";
    internal static bool IsNative(Pawn pawn)=>pawn.def.defName is Race or Frost or Storm or Venom;
    internal D Element=>ElementOf(Wyrm.def.defName);
    internal static D ElementOf(string id)=>id switch{Frost=>D.Cold,Storm=>D.Lightning,Venom=>D.Poison,_=>D.Fire};
    string BreathName=>Element switch{D.Cold=>"Frost breath",D.Lightning=>"Storm breath",D.Poison=>"Venom breath",_=>"Fire breath"};
    string Effect=>Element switch{
        D.Cold=>$"{Damage} cold damage and a 2-second slow on injury",
        D.Lightning=>$"{Damage} lightning damage",
        D.Poison=>$"up to {Damage}% toxic buildup in living flesh",
        _=>$"{Damage} fire damage"
    };
    string Shape=>Element==D.Lightning?"line":"cone";
    Pawn Wyrm=>(Pawn)parent;
    int Stage=>Wyrm.ageTracker.CurLifeStageIndex;
    internal static float PowerFactor(Pawn p)=>p.ageTracker.CurLifeStageIndex switch{0=>.25f,1=>.6f,_=>1f};
    int Range=>Element==D.Lightning?(Stage<2?8:12):(Stage<2?6:9);
    int Damage=>Stage<2?12:24;
    int flightDue,breathDue,scan;
    string lastWings;
    internal bool manualOnly;
    bool Tame=>Wyrm.Faction==Faction.OfPlayer;
    bool Trained(TrainableDef skill)=>Wyrm.training?.HasLearned(skill)==true;
    bool Busy=>!Wyrm.Spawned || Wyrm.Dead || Wyrm.Downed || !Wyrm.Awake() || Wyrm.stances.stunner.Stunned ||
        Wyrm.carryTracker?.CarriedThing!=null || Wyrm.GetComp<OriginComp>()?.HasForm==true;
    internal bool Wings=>DragonBody.SoundWings(Wyrm,"RR_DrakeWing");
    internal bool BreathOrgans{
        get{
            var set=Wyrm.health.hediffSet;
            int n=0;
            foreach(var part in Wyrm.RaceProps.body.AllParts){
                if(part.def.defName is not ("AnimalJaw" or "RR_FlameSac"))continue;
                if(set.PartIsMissing(part) || set.GetPartHealth(part)<part.def.GetMaxHealth(Wyrm)*.5f)return false;
                n++;
            }
            return n==2;
        }
    }
    static string Wait(int due)=>due<=GenTicks.TicksGame?null:"Ready in "+((due-GenTicks.TicksGame+59)/60)+"s";
    internal bool Airworthy=>!Busy && !Wyrm.InMentalState && Wings && Wyrm.health.capacities.CapableOf(PawnCapacityDefOf.Moving);
    string SaddleBlock(){
        if(!DragonRiding.Occupied(Wyrm))return null;
        var rider=DragonRiding.Rider(Wyrm);
        if(rider==null || rider.Position!=Wyrm.Position)return "Wait until mounted";
        if(!rider.Drafted)return "Draft your rider to fly";
        if(!rider.IsColonistPlayerControlled || rider.Downed || !rider.Awake() || rider.stances.stunner.Stunned ||
            rider.stances.FullBodyBusy || rider.carryTracker?.CarriedThing!=null)return "Rider is busy";
        return rider.jobs.curDriver is MountedFlight?"Already soaring":null;
    }
    internal string FlightBlock=>SaddleBlock()??(Stage<2?"Requires adulthood":!Wings?"Each wing needs at least half health":
        !Tame || !Trained(TrainableDefOf.Obedience)?"Requires Guard training":
        Busy || Wyrm.InMentalState || Wyrm.stances.FullBodyBusy || !Wyrm.health.capacities.CapableOf(PawnCapacityDefOf.Moving)?
        "Cannot fly now":Wyrm.Position.Roofed(Wyrm.Map)?"Move outdoors":Wait(flightDue));
    internal string BreathBlock=>DragonRiding.Rider(Wyrm)?.jobs.curDriver is MountedFlight?"Wait until landing":Stage==0?"Too young":!BreathOrgans?"Jaw and breath sac need at least half health":
        Tame && !Trained(TrainableDefOf.Release)?"Requires Attack training":
        Busy || Tame && Wyrm.InMentalState?"Cannot use breath now":Wait(breathDue);
    public override void PostExposeData(){
        Scribe_Values.Look(ref flightDue,"rrWyrmFlight");
        Scribe_Values.Look(ref breathDue,"rrWyrmBreath");
        Scribe_Values.Look(ref manualOnly,"rrWyrmManual");
    }
    internal IEnumerable<(string key,string value)> Details(){
        if(DragonRiding.Rider(Wyrm) is Pawn rider)yield return ("Rider",rider.LabelShortCap);
        foreach(var part in Wyrm.RaceProps.body.AllParts.Where(b=>b.def.defName is "RR_DrakeWing" or "AnimalJaw" or "RR_FlameSac")){
            var health=Wyrm.health.hediffSet;
            var max=part.def.GetMaxHealth(Wyrm);
            float hp=health.GetPartHealth(part);
            yield return (part.LabelCap,health.PartIsMissing(part)?"Missing":$"{hp:0.#}/{max:0.#}   ·   "+(hp>=max*.5f?"Functional":"Impaired"));
        }
        yield return ("Flight",FlightBlock??"Soar · 15 cells outdoors");
        yield return (BreathName,BreathBlock??(Effect+" · "+Range+"-cell "+Shape+" · "+(Tame && manualOnly?"Manual":"Combat")));
        yield return ("Maturity",Stage switch{0=>"Breath at age 1 · Flight at age 3",1=>"Full breath and flight at age 3",_=>"Adult"});
    }
    internal bool CanLand(IntVec3 c,Pawn requested){
        var rider=DragonRiding.Rider(Wyrm);
        if(requested!=null && requested!=rider)return false;
        return DragonBody.Landing(Wyrm,c) && !c.IsForbidden(Wyrm) &&
            (rider==null || !c.IsForbidden(rider) && DragonRiding.AllowsLanding(Wyrm.Map,c));
    }
    internal bool Fly(IntVec3 c,Pawn requested=null){
        if(FlightBlock!=null || !CanLand(c,requested))return false;
        if(DragonRiding.Rider(Wyrm) is Pawn rider){
            if(!MountedFlight.Order(rider,Wyrm,c))return false;
            flightDue=GenTicks.TicksGame+360;
            return true;
        }
        flightDue=GenTicks.TicksGame+360;
        DragonBody.Launch(Wyrm,c);
        return true;
    }
    internal bool CanDraft=>Tame && Wyrm.Spawned && !Wyrm.Dead && !Wyrm.Downed && !Wyrm.InMentalState &&
        Trained(TrainableDefOf.Obedience) && !DragonRiding.Occupied(Wyrm) && Wyrm.GetComp<OriginComp>()?.HasForm!=true;
    bool Valid(Pawn t)=>MonsterCombat.VisibleEnemy(Wyrm,t,Range) && t.Position!=Wyrm.Position &&
        (Element!=D.Poison || t.RaceProps.IsFlesh && t.GetStatValue(StatDefOf.ToxicResistance)<1f &&
            t.GetComp<OriginComp>()?.VenomFactor!=0);
    bool SafeAim(Pawn t)=>DragonBody.Safe(Wyrm,t.Position,Range,Element==D.Lightning);
    internal bool Fire(Pawn t)=>Valid(t) && SafeAim(t) && Fire(t.Position);
    internal bool Fire(IntVec3 cell){
        if(BreathBlock!=null || !cell.InBounds(Wyrm.Map) || cell==Wyrm.Position)return false;
        var combat=Wyrm.GetComp<MonsterCombat>();
        if(combat!=null){
            if(combat.InMotion || Wyrm.stances.curStance is Stance_Busy and not Stance_Cooldown)return false;
            combat.HoldPose(cell,Element==D.Fire?54:50);
            combat.breaths++;
        }
        // Toxic buildup persists across breaths. Keep its ordinary cadence at every rank.
        int delay=!Tame && Stage>=2 && Element!=D.Poison?combat?.rank switch{MonsterRank.Boss=>180,MonsterRank.Elite=>240,_=>360}:360;
        breathDue=GenTicks.TicksGame+delay;
        DragonBody.Exhale(Wyrm,cell,Damage,Element,reach:Range);
        return true;
    }
    public override void CompTickInterval(int delta){
        if(!Wyrm.Spawned || (scan-=delta)>0)return;
        scan=30;
        var now=DragonBody.Plumage(Wyrm,"RR_DrakeWing");
        if(lastWings!=now){
            lastWings=now;
            Wyrm.Drawer.renderer.SetAllGraphicsDirty();
        }
        if(Tame && Wyrm.Drafted && !CanDraft && !DragonRiding.Occupied(Wyrm))Wyrm.drafter.Drafted=false;
        if(BreathBlock!=null || Tame && manualOnly)return;
        var rider=DragonRiding.Rider(Wyrm);
        if(Tame && (Wyrm.InMentalState || rider==null && DragonRiding.Occupied(Wyrm) ||
            Find.Targeter.IsTargeting && Find.Selector.IsSelected(rider??Wyrm)))return;
        if(rider!=null && (Fire(MonsterCombat.AttackTarget(rider)) ||
            Fire(rider.GetComp<OriginComp>()?.DelegatedMountTarget)))return;
        if(!Tame && (Stage<2 || !Wyrm.HostileTo(Faction.OfPlayer))){
            Fire(MonsterCombat.AttackTarget(Wyrm));
            return;
        }
        if(Tame && Fire(MonsterCombat.AttackTarget(Wyrm)))return;
        var pool=Wyrm.Map.mapPawns.AllPawnsSpawned.Where(Valid).ToList();
        if(pool.Count==0)return;
        var best=pool.OrderByDescending(p=>pool.Count(q=>DragonBody.InBreath(p.Position-Wyrm.Position,
            q.Position-Wyrm.Position,Element))).ThenByDescending(p=>p.Position.DistanceToSquared(Wyrm.Position)).FirstOrDefault(SafeAim);
        if(best!=null)Fire(best.Position);
    }
    public override IEnumerable<Gizmo> CompGetGizmosExtra(){
        if(!Tame || !Wyrm.Spawned || Wyrm.GetComp<OriginComp>()?.HasForm==true)yield break;
        if(DragonRiding.Occupied(Wyrm))yield break;
        if(CanDraft){
            yield return new Command_Toggle{
                defaultLabel=DisplayText.Get(Wyrm.Drafted?"Undraft":"Draft"),defaultDesc="RR_DragonDraft".Translate(),
                icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Attack),
                hotKey=KeyBindingDefOf.Command_ColonistDraft,isActive=()=>Wyrm.Drafted,
                toggleAction=()=>{
                    if(!CanDraft)return;
                    Wyrm.drafter??=new Pawn_DraftController(Wyrm);
                    Wyrm.drafter.Drafted=!Wyrm.Drafted;
                }
            };
            if(Wyrm.Drafted)foreach(var command in PawnAttackGizmoUtility.GetAttackGizmos(Wyrm))yield return command;
        }
        yield return FlightCommand(null);
        foreach(var command in BreathCommands())yield return command;
    }
    internal Command_Action FlightCommand(Pawn rider){
        var flight=new Command_Action{
            defaultLabel=DisplayText.Get("Soar"),defaultDesc=DisplayText.Get("Direct an adult skywyrm with Guard training to fly up to 15 cells outdoors. Each wing needs at least half health. Draft a mounted rider to fly together. Recharges in 6 seconds."),
            icon=DivineArt.Icon(67),groupable=false,
            action=()=>OriginComp.AimWithOwner(rider??Wyrm,OriginComp.PointTargets(),t=>Fly(t.Cell,rider),
                onUpdateAction:t=>{if(Wyrm.Spawned)GenDraw.DrawRadiusRing(Wyrm.Position,15);})
        };
        if(FlightBlock is string f)flight.Disable(f);
        return flight;
    }
    internal IEnumerable<Gizmo> BreathCommands(Pawn rider=null){
        bool Linked()=>rider==null || !rider.Downed && DragonRiding.Rider(Wyrm)==rider;
        if(!Tame || !Wyrm.Spawned || Wyrm.GetComp<OriginComp>()?.HasForm==true || !Linked())yield break;
        var breath=new Command_Action{
            defaultLabel=DisplayText.Get(BreathName),defaultDesc=DisplayText.Get($"Aim in any direction, including empty ground. All visible creatures, including allies, in a {Range}-cell {Shape} take {Effect}. Requires Attack training, a working jaw and a breath sac. Recharges in 6 seconds."),
            icon=DivineArt.BreathIcon(Element),groupable=false,
            action=()=>DragonBody.Aim(rider??Wyrm,Wyrm,Range,Element==D.Lightning,
                ()=>Tame && Linked() && BreathBlock==null,cell=>Fire(cell))
        };
        if(BreathBlock is string b)breath.Disable(b);
        yield return breath;
        if(Stage>0 && Trained(TrainableDefOf.Release))yield return new Command_Toggle{
            defaultLabel=DisplayText.Get("Auto breath"),defaultDesc=DisplayText.Get("Favor the rider’s target. Avoid allies and neutral creatures. Turn off for manual breath only."),
            icon=DivineArt.BreathIcon(Element,true),isActive=()=>!manualOnly,toggleAction=()=>{if(Linked())manualOnly=!manualOnly;}
        };
    }
}
