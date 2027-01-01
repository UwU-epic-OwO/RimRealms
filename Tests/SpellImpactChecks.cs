using System;
using C=RimDND.PathClass;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using RimWorld;
using Verse;
using UnityEngine;
namespace RimDND;

public sealed partial class OriginComp
{
    static Pawn impactTarget;
    static List<(int tick,string id,float damage)> observed;
    static partial void ObserveSpellImpact(Pawn target,string effect,float amount){
        if(target==impactTarget && observed!=null)observed.Add((PowerTick,effect,amount));
    }
    internal void CheckClassGifts(string dir){
        var rows=new List<string>{"class\tsubclass\tlevel\tspell\tprepared\tfree"};
        foreach(PathClass path in Enum.GetValues(typeof(PathClass)))
            foreach(var branch in ClassCatalog.Options(path)){
                var gifts=Enumerable.Range(0,Pages.Length).Where(i=>SpellLists.Always(path,branch,20,Pages[i].id) &&
                    !SpellLists.Always(path,"",20,Pages[i].id)).ToArray();
                var seen=new HashSet<int>();
                for(int level=3;level<=20 && seen.Count<gifts.Length;level++){
                    var ready=gifts.Where(i=>!seen.Contains(i) && SpellLists.Required(path,branch,i) is int n && n>0 && n<=level &&
                        SpellLists.Always(path,branch,level,Pages[i].id)).ToArray();
                    if(ready.Length==0)continue;
                    build=AdventurerDraft(path,level,false,Enumerable.Repeat(16,6).ToArray(),branch);
                    if(build==null || build.Subclass(path)!=branch)throw new Exception("Draft "+branch+" "+level);
                    unprepared=new(Pages.Select(p=>p.id));toLearn=new();
                    spells=new SpellState();Invalidate();ResetPreparation();
                    foreach(int i in ready){
                        string id=Pages[i].id;
                        rows.Add($"{path}\t{branch}\t{level}\t{id}\t{Prepared(id)}\t{AlwaysReady(i)}");
                        if(!AvailablePage(i))throw new Exception("Missing source "+branch+" "+id);
                        seen.Add(i);
                    }
                }
                foreach(int i in gifts.Except(seen))rows.Add($"{path}\t{branch}\t0\t{Pages[i].id}\tFalse\tFalse");
            }
        File.WriteAllLines(Path.Combine(dir,"grants.tsv"),rows);
        if(rows.Count!=306 || rows.Any(row=>row.Contains("\tFalse")))throw new Exception("Unavailable class grant "+rows.Count);
        CheckGiftChoices(dir);
    }
    internal static Progression GiftDraft(C path,string branch,int level,bool ranged=false)=>
        AdventurerDraft(path,level,ranged,Enumerable.Repeat(16,6).ToArray(),branch);
    void CheckGiftChoices(string dir){
        void Check(bool ok,string label){
            if(!ok)throw new Exception(label);
            File.AppendAllText(Path.Combine(dir,"choices.txt"),label+" OK\n");
        }
        void Load(C path,string sub,int level,bool ranged=false){
            build=GiftDraft(path,sub,level,ranged);
            Check(build!=null && Progression.Unpack(build.Pack()).Pack()==build.Pack(),sub+" round trip");
            unprepared=new(Pages.Select(p=>p.id));toLearn=new(unprepared);
            ResetPreparation();Invalidate();
        }
        bool Free(string id)=>AvailablePage(SpellLists.Index(id)) && AlwaysReady(SpellLists.Index(id)) && Prepared(id);
        foreach(bool land in new[]{true,false}){
            var path=land?C.Druid:C.Warlock;
            string key=land?Progression.LandKey:Progression.VestigeKey;
            Load(path,land?"Land":"Vestige",9);
            if(land)Check(CasterFinishActions().Any(a=>a.Id=="landChange") && ChangeTerrain("Polar") &&
                Free("frostRay") && !Free("fireball") && !ChangeTerrain("Arid"),"Terrain action and cooldown");
            foreach(string value in build.GrantOptions(key)){
                bool set=build.SetGrant(key,value);
                build=Progression.Unpack(build.Pack());
                var expected=SpellLists.Gifts(land?path:C.Cleric,value).Select(p=>p.Key).ToArray();
                Check(set && expected.Length==(land?6:10) && expected.All(Free) &&
                    Pages.Count(p=>SpellLists.Always(path,build.Subclass(path),9,p.id,build))==expected.Length,value);
                if(land)Check((GiftCast("fireball",3,false)=="Natural Recovery")==(value=="Arid"),value+" recovery");
            }
        }
        Load(C.Bard,"Lore",6);
        Check(Free("fireball") && Free("guiding") && ActiveRaidKit.Contains("fireball") &&
            !build.SetGrant("Magical Discoveries II","fireball") && !build.SetGrant("Magical Discoveries II","meteorSwarm"),"Lore");
        Load(C.Bard,"Lore",17);
        Check(build.SetGrant("Magical Discoveries I","meteorSwarm") && Progression.Unpack(build.Pack()).Pack()==build.Pack(),"Late Lore replacement");
        Load(C.Cleric,"Arcana",3);
        Check(Free("bolt") && Free("frostRay") && ActiveRaidKit.Contains("magicMissile"),"Arcana");
        Load(C.Bard,"College of the Moon",3);
        Check(Free(build.Grant("Primal Lore")),"Primal Lore");
        Load(C.Warlock,"Fiend",5,true);
        Check(Free("fireball") && ActiveRaidKit.Contains("fireball") && build.GrantKeys().Count(k=>k.StartsWith("Tome ") && Free(build.Grant(k)))==5,"Tome");
        Load(C.Cleric,"Light",5);
        Check(Free("fireball") && ActiveRaidKit.Contains("fireball"),"Light");
        Load(C.Druid,"Stars",3);
        Check(GiftCast("guiding",1,false)=="Star Map","Stars");
        Load(C.Bard,"College of Spirits",6);
        Check(GiftCast("spirits",3,true)=="Guiding Whispers" && GiftCast("spirits",3,false)==null,"Spirits");
        Load(C.Paladin,"Oath of Devotion",5);
        Check(Free("findSteed"),"Steed");
        foreach(var sub in ClassCatalog.Options(C.Wizard).Where(s=>Progression.SchoolOf(s)!=null)){
            Load(C.Wizard,sub,17);
            var picks=build.GrantKeys().Where(k=>k.StartsWith("School study ")).Select(build.Grant).Where(x=>x!="").ToArray();
            Check(picks.Length==9 && picks.Any(id=>!Prepared(id)) && picks.Distinct().Count()==picks.Length && picks.All(id=>Learned(SpellLists.Index(id)) &&
                Pages[SpellLists.Index(id)].school==Progression.SchoolOf(sub)),sub+" studies "+picks.Length);
        }
    }
    internal void CheckInnate(List<string> rows){
        string family=HeritageName??throw new Exception("No native family");
        foreach(string option in OptionsForFamily(family)){
            chosenFamily=family;chosenPath=option;
            foreach(int level in new[]{1,2,3,4,5,20}){
                build=AdventurerDraft(PathClass.Fighter,level,false,Enumerable.Repeat(16,6).ToArray());
                Invalidate();ResetPreparation();
                var grants=Pages.Where(p=>LineageSpell(p.id)).ToArray();
                foreach(var p in grants)
                    if(!Prepared(p.id) || !AlwaysReady(SpellLists.Index(p.id)) || !AvailablePage(SpellLists.Index(p.id)))
                        throw new Exception("Missing innate spell "+family+option+p.id);
                rows.Add($"{family}\t{option}\t{level}\t"+string.Join(" ",grants.Select(p=>p.id)));
            }
        }
    }
    internal void MeasureSpell(string id,int request,Pawn foe,Action<string> log,string mode=null,bool innateFirst=false){
        var path=id switch{"moonbeam"=>PathClass.Druid,"rebuke"=>PathClass.Warlock,_=>PathClass.Sorcerer};
        build=AdventurerDraft(path,20,false,Enumerable.Repeat(16,6).ToArray());
        unprepared=new(Pages.Select(p=>p.id));toLearn=new();
        spells=new SpellState();Invalidate();ResetPreparation();
        if(innateFirst){chosenFamily="Tiefling";chosenPath="Infernal";Invalidate();ResetPreparation();}
        int i=SpellLists.Index(id);
        if(!AlwaysReady(i))PlanFor(i).Fit(i,true);
        unprepared.Remove(id);
        var target=foe.GetComp<OriginComp>();
        target.GrantTemp(2000,"Probe",PowerTick+3000,visible:false);
        float before=target.TempHP;
        if(id=="rebuke")RecordRebuke(new DamageInfo(DamageDefOf.Blunt,3,0,-1,foe),3);
        if(!foe.HostileTo(Caster))throw new Exception("Non-hostile target");
        if(mode!=null){
            SetMode(id,AutoMode.Eager);
            log($"{mode} manual={ManualTarget(id,foe)} auto={AutoOffenseCandidate(id,foe)} state={foe.MentalStateDef?.defName}");
        }
        log($"hostile={foe.HostileTo(Caster)} {Caster.Faction?.def.defName} vs {foe.Faction?.def.defName} down={foe.Downed} spawned={foe.Spawned} visible={VisiblePawn(foe)} pos={Caster.Position}->{foe.Position} inRange={InCastPosition(id,foe)} now={PowerTick} reaction={reactionUntil} ready={RebukeReady}");
        int rank=PreviewSpellRank(id,request);
        int Left()=>path==PathClass.Warlock?PactLeft(request):SlotsLeft(request);
        int initial=Left();
        string label=DisplayText.Get(RankLabel(id,request));
        log($"{id} {request} -> {rank} | {label} | {Duration(id)} | {SpellRange(id)} | {CastProblem(id,request)}");
        observed=new();impactTarget=foe;
        try{
            bool ok=mode=="manual"?OrderCast(id,request,foe):mode=="auto"?TryAutoAttack(id,foe):id=="daggers"?BeginGround(id,request,foe.Position):BeginSpell(id,request,foe);
            if(!ok)throw new Exception("start "+CastProblem(id,request)+" prepared="+Prepared(id)+" valid="+DivineTarget(id,foe,false));
            Find.TickManager.DebugSetTicksGame(Math.Max(PowerTick,spells.release));
            int start=PowerTick;
            if(!ReleaseSpell())throw new Exception("release");
            int span=id=="daggers"?480:id=="moonbeam"?720:0;
            for(int tick=1;tick<=span+1;tick++){
                Find.TickManager.DebugSetTicksGame(start+tick);
                TickFields();TickStrikeSpells();
            }
            var hits=observed.ToArray();
            float total=hits.Sum(h=>h.damage);
            log(string.Join(", ",hits.Select(h=>$"{h.tick-start}t:{h.damage}"))+$" total={total} temp spent={before-target.TempHP} slots={initial}->{Left()}");
            int expected=id switch{"daggers"=>8,"moonbeam"=>4,"magicMissile"=>rank+2,_=>1};
            int interval=id=="daggers"?60:id=="moonbeam"?180:0;
            int raw=RankedPower(id,rank);
            int normal=SpellBalance.Damage(id,raw),half=SpellBalance.Damage(id,raw/2);
            if(hits.Length!=expected || initial-Left()!=(innateFirst?0:1) || (id=="rebuke" && rank!=(innateFirst?1:5)) ||
                hits.Where((h,n)=>h.tick!=start+n*interval || h.id!=id || h.damage!=normal &&
                    (!(id is "moonbeam" or "rebuke") || h.damage!=half)).Any() ||
                !label.Contains(normal.ToString()) || mode==null && Math.Abs(before-target.TempHP-total)>.01f)
                throw new Exception("impact mismatch");
        }finally{observed=null;impactTarget=null;}
    }
}
public sealed class SpellImpactChecks : GameComponent
{
    public SpellImpactChecks(Game game){}
    int frame;
    public override void GameComponentUpdate(){
        if(!GenCommandLine.CommandLineArgPassed("rrimpacts") || Current.ProgramState!=ProgramState.Playing || ++frame!=30)return;
        string dir=GenFilePaths.SaveDataFolderPath;
        void LogLine(string line)=>File.AppendAllText(Path.Combine(dir,"impacts.txt"),line+"\n");
        int start=Find.TickManager.TicksGame;
        try{
            Find.TickManager.Pause();
            var map=Find.CurrentMap;
            File.WriteAllLines(Path.Combine(dir,"catalog.tsv"),OriginComp.Pages.Select(p=>$"{p.id}\t{p.name}\t{p.rank}"));
            var anchor=map.mapPawns.FreeColonistsSpawned.First().Position;
            var cell=GenRadial.RadialCellsAround(anchor,20,true).First(c=>c.Standable(map)&&!c.Fogged(map)&&c.GetFirstPawn(map)==null&&(c+IntVec3.East*6).GetFirstPawn(map)==null&&
                (c+IntVec3.East*6).Standable(map)&&!(c+IntVec3.East*6).Fogged(map)&&GenSight.LineOfSight(c,c+IntVec3.East*6,map));
            var enemy=Faction.OfPirates??Find.FactionManager.AllFactions.First(f=>f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer));
            int fail=0;
            foreach(var (id,rank) in new[]{("magicMissile",1),("magicMissile",5),("daggers",2),("daggers",3),("moonbeam",2),("moonbeam",5),("rebuke",1)}){
                var user=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    forceGenerateNewPawn:true,mustBeCapableOfViolence:true,fixedBiologicalAge:25,forcedXenotype:XenotypeDefOf.Baseliner));
                var foe=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,enemy,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,mustBeCapableOfViolence:true,
                    fixedBiologicalAge:25,forcedXenotype:XenotypeDefOf.Baseliner));
                GenSpawn.Spawn(user,cell,map);GenSpawn.Spawn(foe,cell+IntVec3.East*6,map);
                try{
                    user.drafter.Drafted=true;
                    foe.apparel.DestroyAll();
                    user.GetComp<OriginComp>().MeasureSpell(id,rank,foe,LogLine);
                }catch(Exception ex){LogLine("FAIL "+id+" "+ex);fail++;}
                finally{user.Destroy();if(foe.Spawned)foe.Destroy();}
            }
            foreach(var job in new[]{GuildJob.Warg,GuildJob.Bounty}){
                var g=new GuildLedger(Current.Game){job=job,level=3};
                var cells=GenRadial.RadialCellsAround(cell+IntVec3.East*6,6,true).Where(c=>c.Standable(map)&&!c.Fogged(map)&&
                    c.GetFirstPawn(map)==null && GenSight.LineOfSight(cell,c,map)).Take(4).ToList();
                GuildEncounter.Populate(map,g,cells,BestiaryGuards.Outlaws??Faction.OfAncientsHostile);
                var leader=g.leader??throw new Exception("No leader "+job);
                foreach(string mode in new[]{"manual","auto"}){
                    var user=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                        tile:map.Tile,forceGenerateNewPawn:true,mustBeCapableOfViolence:true,fixedBiologicalAge:25,forcedXenotype:XenotypeDefOf.Baseliner));
                    GenSpawn.Spawn(user,cell,map);
                    user.drafter.Drafted=true;
                    try{
                        LogLine(job+" "+leader.kindDef.defName);
                        user.GetComp<OriginComp>().MeasureSpell("magicMissile",1,leader,LogLine,mode);
                    }catch(Exception ex){LogLine("FAIL "+job+" "+ex);fail++;}
                    finally{user.Destroy();}
                }
            }
            map.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().CheckClassGifts(dir);
            Current.Game.GetComponent<SetupControls>().nativeLineages=true;
            var records=new List<string>();
            foreach(var race in new[]{"Elf","Gnome","Tiefling","Aasimar"}){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,mustBeCapableOfViolence:true,fixedBiologicalAge:25,
                    forcedXenotype:DefDatabase<XenotypeDef>.GetNamed("RR_"+race)));
                GenSpawn.Spawn(p,cell,map);
                var comp=p.GetComp<OriginComp>();
                comp.CheckInnate(records);
                if(race=="Tiefling"){
                    p.drafter.Drafted=true;
                    var foe=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,enemy,
                        tile:map.Tile,forceGenerateNewPawn:true,fixedBiologicalAge:25,forcedXenotype:XenotypeDefOf.Baseliner));
                    GenSpawn.Spawn(foe,GenRadial.RadialCellsAround(cell,7,true).First(c=>c.Standable(map)&&
                        !c.Fogged(map)&&c.GetFirstPawn(map)==null&&GenSight.LineOfSight(cell,c,map)),map);
                    LogLine("Infernal free use then pact");
                    comp.MeasureSpell("rebuke",1,foe,LogLine,innateFirst:true);
                    Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame+420);
                    comp.MeasureSpell("rebuke",1,foe,LogLine);
                }
                p.Destroy();
            }
            File.WriteAllLines(Path.Combine(dir,"innate.tsv"),records);
            LogLine(fail==0?"PASS":"FAIL "+fail);
        }catch(Exception ex){LogLine("FAIL "+ex);}
        finally{Find.TickManager.DebugSetTicksGame(start);Application.Quit();}
    }
}
