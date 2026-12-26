using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

internal static partial class CombatFeedback
{
    internal static Action<string> trace;
    static partial void TraceCue(BattleCue cue,float volume,float pitch){
        trace?.Invoke(FormattableString.Invariant($"{GenTicks.TicksGame} {Style(cue).sound} {volume} {pitch}"));
    }
}

public sealed partial class GameProbe
{
    static readonly string[] statusScenes={"plate","shield","life","ward","haste","bless","hold","slow","bane","song","hands","wind","words","surge","step","shift","psi","flare",
        "aid","chorus","retry","shadow","intercept","nim","elder","legend","marid","vengeance","dawnBurst","burst"};
    Pawn statusAlly;
    int statusIndex,statusFrame;

    void StatusFrame(Action<bool,string> check,Action<string> report,Action<string> shot){
        Find.TickManager.Pause();
        if(++frames<15)return;
        bool duel=GenCommandLine.CommandLineArgPassed("rrduel");
        bool clip=GenCommandLine.CommandLineArgPassed("rrclip");
        var map=Find.CurrentMap;
        Find.ScreenshotModeHandler.Active=true;
        foreach(var w in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())Find.WindowStack.TryRemove(w,false);
        if(frames==15){
            if(duel && ModsConfig.IsActive(AppearanceCompatibility.Hands))InitializeTestHands();
            if(!duel && GenCommandLine.CommandLineArgPassed("rrsignatures"))statusIndex=Array.IndexOf(statusScenes,"surge");
            Find.Selector.ClearSelection();
            map.weatherManager.TransitionTo(WeatherDefOf.Clear);
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame+(int)((1.42f-GenLocalDate.DayPercent(map))*60000)%60000);
            pilotSite=GenRadial.RadialCellsAround(map.Center,65,true).First(p=>
                GenRadial.RadialCellsAround(p,5,true).All(c=>c.InBounds(map) && c.Standable(map) &&
                !c.Fogged(map) && c.GetEdifice(map)==null && !c.Roofed(map) && c.GetFirstPawn(map)==null));
            foreach(var cell in GenRadial.RadialCellsAround(pilotSite,5,true)){
                if(cell.GetPlant(map) is Plant tree && tree.def.plant.IsTree)tree.Destroy();
                foreach(var item in cell.GetThingList(map).Where(x=>x.def.category==ThingCategory.Item).ToArray())item.Destroy();
            }
            foreach(var cue in new[]{BattleCue.Inspire,BattleCue.Discord,BattleCue.Flare,BattleCue.Recover,
                BattleCue.Raise,BattleCue.Block,BattleCue.Break,BattleCue.Haste,BattleCue.Heal,BattleCue.Grace,
                BattleCue.Curse,BattleCue.Drag,BattleCue.Shackle,BattleCue.Sever})
                check(DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(cue).sound)!=null,"Sound "+cue);
            report("Mods "+string.Join(" ",LoadedModManager.RunningMods.Select(m=>m.PackageId)));
        }
        if(frames<25)return;
        if(statusIndex>=(duel?1:statusScenes.Length)){
            CombatFeedback.trace=null;
            if(statusFrame++==0)report("Status complete");
            if(statusFrame>=6)UnityEngine.Application.Quit();
            return;
        }
        string id=duel?"duel":statusScenes[statusIndex];
        int n=statusFrame, duration=duel?150:statusIndex<4?75:statusIndex<9?95:68;
        void Log(string line)=>File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath,"sound.txt"),line+"\n");
        if(n==0){
            CombatFeedback.trace=null;
            foreach(var old in new[]{pilotCaster,sparring,statusAlly})if(old?.Spawned==true)old.DeSpawn();
            statusAlly=null;
            bool close=duel || id=="hands";
            bool running=id is "step" or "shift" or "surge";
            bool trio=id is "words" or "flare" or "intercept";
            bool friendly=id is "haste" or "bless" or "song" or "hands" or "psi" or "aid" or "chorus" or "retry" or "nim" or "elder" or "legend" or "marid" or "vengeance" || running;
            Pawn Place(bool player,int delta){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(player?PawnKindDefOf.Colonist:PawnKindDefOf.Pirate,
                    player?Faction.OfPlayer:Faction.OfPirates,tile:map.Tile,forceGenerateNewPawn:true,
                    canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                GenSpawn.Spawn(p,pilotSite+IntVec3.East*delta,map);
                p.health.Reset();
                p.equipment.DestroyAllEquipment();
                foreach(var item in p.apparel.WornApparel.ToArray())
                    if(item.def.apparel.LastLayer==ApparelLayerDefOf.Shell || item.def.apparel.LastLayer==ApparelLayerDefOf.Middle
                        || item.def.apparel.LastLayer==ApparelLayerDefOf.Belt)p.apparel.Remove(item);
                if(player){p.drafter.Drafted=true;p.drafter.FireAtWill=false;}
                if(duel || close || trio)p.Name=new NameTriple("",player?delta==0?"Al":"Vi":"Ry","");
                if(!player || duel)p.stances.SetStance(new Stance_Cooldown(2400,LocalTargetInfo.Invalid,null));
                if(duel){
                    p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel));
                    p.skills.GetSkill(SkillDefOf.Melee).Level=player?5:20;
                }
                p.Rotation=player?Rot4.East:Rot4.West;
                return p;
            }
            Rand.PushState(712+statusIndex);
            try{
                pilotCaster=Place(true,close?0:id=="intercept"?-1:trio?-2:running?-3:-1);
                sparring=Place(friendly,close?1:running?5:2);
                if(trio)statusAlly=Place(true,0);
            }finally{Rand.PopState();}
            var center=(pilotCaster.DrawPos+sparring.DrawPos)*.5f;
            if(running){center=pilotSite.ToVector3Shifted();sparring.DeSpawn();}
            Find.CameraDriver.SetRootPosAndSize(center,5f);
            Log($"scene {id} {GenTicks.TicksGame}");
            CombatFeedback.trace=Log;
        }
        if(n>0)for(int t=0;t<3;t++)Find.TickManager.DoSingleTick();
        var actor=pilotCaster.GetComp<OriginComp>();
        if(duel && GenCommandLine.CommandLineArgPassed("rrcontact"))actor.ContactScene(sparring,n,check,report);
        else if(duel)actor.DuelScene(sparring,n,check,report);
        else if(statusIndex<4)actor.DefenseScene(id,sparring,n,check);
        else if(statusIndex<9)actor.ConditionScene(id,sparring,n,check);
        else actor.SignatureScene(id,sparring,statusAlly,n,check,report);
        if(clip || n%8==0)shot(id+n.ToString("D3"));
        if(++statusFrame>=duration){statusFrame=0;statusIndex++;}
    }
}

public sealed partial class OriginComp
{
    void SceneTrain(C path,string sub,int rank=11,string style="Defense"){
        build=new Progression{XP=355000};
        for(int i=1;i<=rank;i++)
            if(!build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path).First():"",
                i==1 && path==C.Fighter?style:"",i==3?sub:"",i==3 && sub=="Battle Master"?"Parry":null))
                throw new Exception("Scene training "+sub+i);
        reactionUntil=0;
        usedCharges=null;
        pausedAutomation=true;
        Invalidate();
    }

    internal void SignatureScene(string id,Pawn other,Pawn ally,int frame,Action<bool,string> check,Action<string> report){
        var fx=Caster.Map.GetComponent<SpellBursts>();
        if(frame==0){
            switch(id){
                case "song":case "words":SceneTrain(C.Bard,"Lore");break;
                case "hands":SceneTrain(C.Paladin,"Oath of Devotion");break;
                case "step":SceneTrain(C.Monk,"Warrior of the Open Hand");break;
                case "psi":SceneTrain(C.Fighter,"Psi Warrior");break;
                case "dawnBurst":case "flare":SceneTrain(C.Cleric,"Light");break;
                case "burst":SceneTrain(C.Monk,"Warrior of the Elements");break;
                case "aid":SceneTrain(C.Sorcerer,"Clockwork");break;
                case "chorus":SceneTrain(C.Bard,"Valor");break;
                case "retry":SceneTrain(C.Fighter,"Champion");break;
                case "shadow":SceneTrain(C.Ranger,"Gloom Stalker",15);break;
                case "intercept":
                    SceneTrain(C.Fighter,"Champion",11,"Interception");
                    Caster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel));
                    break;
                case "nim":SceneTrain(C.Paladin,DevotionOath,20);break;
                case "elder":SceneTrain(C.Paladin,AncientsOath,20);break;
                case "legend":SceneTrain(C.Paladin,GloryOath,20);break;
                case "marid":SceneTrain(C.Paladin,GenieOath,20);break;
                case "vengeance":SceneTrain(C.Paladin,VengeanceOath,20);break;
                default:SceneTrain(C.Fighter,"Champion");break;
            }
            if(id=="song")other.GetComp<OriginComp>().SceneTrain(C.Fighter,"Champion");
            if(id=="psi")EnsurePsylink();
            if(id is "wind" or "hands"){
                var victim=id=="hands"?other:Caster;
                var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,victim,victim.RaceProps.body.corePart);
                wound.Severity=4;
                victim.health.AddHediff(wound);
            }
        }
        if(frame==8){
            int before=CombatFeedback.SoundSequence;
            switch(id){
                case "song":
                    check(TryHero(C.Bard,other) && !TryHero(C.Bard,other) &&
                        fx.Shows(Signature.Song,other) && other.GetComp<OriginComp>().inspiredUntil>PowerTick,"Inspiration belongs to ally");
                    break;
                case "words":
                    int songs=SongLeft;
                    cuttingUntil=PowerTick+180;
                    var hit=new DamageInfo(DamageDefOf.Cut,20,.1f,-1,other);
                    bool absorbed=false;
                    ally.GetComp<OriginComp>().ProtectWithWords(ref hit,ref absorbed);
                    check(hit.Amount==8 && !absorbed && SongLeft==songs-1 && reactionUntil>PowerTick &&
                        fx.Shows(Signature.Words,ally) && !fx.AnyDefense(Caster),"Cutting Words protects the victim without shattering a ward");
                    break;
                case "hands":
                    check(TryHero(C.Paladin,other) && fx.Shows(Signature.Hands,other) && WorstWound(other)==null,"Healing belongs to patient");
                    break;
                case "wind":
                    check(TryHero(C.Fighter) && !TryHero(C.Fighter) && fx.Shows(Signature.Wind,Caster) && WorstWound(Caster)==null,"One actual Second Wind");
                    break;
                case "psi":
                    fieldUntil=PowerTick+180;
                    var shot=new DamageInfo(DamageDefOf.Bullet,18,.1f,-1,Caster);
                    check(TryField(other,ref shot) && shot.Amount==0 && reactionUntil>PowerTick &&
                        fx.Shows(Signature.Mind,other),"Protective Field shelters only the target");
                    break;
                case "flare":
                    flareAlly=ally;flareReadyEnd=PowerTick+180;
                    var incoming=new DamageInfo(DamageDefOf.Bullet,42,.1f,-1,other);
                    bool blocked=false;
                    ally.GetComp<OriginComp>().DivineIntervene(ref incoming,ref blocked);
                    check(incoming.Amount<=21 && reactionUntil>PowerTick && fx.Shows(Signature.Flash,ally),
                        "Warding Flare lights the defended ally");
                    break;
                case "aid":case "chorus":{
                    var failed=new SaveRoll{die=3,dc=10,ability=Ability.WIS};
                    var kind=id=="aid"?Signature.Aid:Signature.CounterSong;
                    check(!TrySaveAid(failed,false,10,other) && !fx.Shows(kind,other),"Paused save aid stays quiet "+id);
                    pausedAutomation=false;
                    check(TrySaveAid(failed,false,10,other) && !TrySaveAid(failed,false,10,other) &&
                        fx.Shows(kind,other) && !fx.Shows(kind,Caster) && (id=="aid"?failed.die==10:failed.die>=3),
                        "Single visible aid on the recipient "+id);
                    pausedAutomation=true;
                    break;
                }
                case "retry":
                    indomitableUntil=PowerTick+180;
                    check(!fx.Shows(Signature.Indomitable,Caster) && TryIndomitable(2) && !TryIndomitable(2) &&
                        fx.Shows(Signature.Indomitable,Caster),"Indomitable only at the retry");
                    break;
                case "shadow":{
                    var weak=new DamageInfo(DamageDefOf.Cut,11,.2f,-1,other);
                    ReviewDefense(ref weak);
                    check(weak.Amount==11 && fx.LiveExchanges==0,"No Shadowy Dodge below threshold");
                    var heavy=new DamageInfo(DamageDefOf.Cut,24,.2f,-1,other);
                    ReviewDefense(ref heavy);
                    ReviewDefense(ref heavy);
                    check(heavy.Amount==12 && fx.LiveExchanges==1,"Shadowy Dodge halves once");
                    break;
                }
                case "intercept":{
                    var attack=new DamageInfo(DamageDefOf.Cut,34,.2f,-1,other);
                    pausedAutomation=false;
                    ally.GetComp<OriginComp>().StyleGuard(ref attack);
                    check(attack.Amount==34-10-Proficiency && fx.Shows(Signature.Intercede,ally) &&
                        fx.LiveExchanges==1 && reactionUntil>PowerTick,"Interception braces the guard and marks the ally");
                    pausedAutomation=true;
                    break;
                }
                case "nim":case "elder":case "legend":case "marid":case "vengeance":{
                    var style=id switch{"nim"=>Signature.Nimbus,"elder"=>Signature.Elder,"legend"=>Signature.Legend,
                        "marid"=>Signature.Marid,_=>Signature.Vengeance};
                    var action=OathAction();
                    action.Use();action.Use();
                    check(oathEnd>PowerTick && fx.Shows(style,Caster) && Charges("oathPower",1)==0,"Single oath activation "+id);
                    break;
                }
                case "dawnBurst":check(ReviewUse(id) && !ReviewUse(id),"One Radiance of the Dawn");break;
                case "burst":
                    var epicenter=other.Position;
                    check(BurstAt(other) && !BurstAt(other),"One Elemental Burst");
                    check(fx.BurstVisible(epicenter),"Elemental Burst keeps its center and visible outer sparks");
                    break;
                case "step":case "shift":case "surge":
                    if(id=="surge")check(Immediate("surge") && fx.Shows(Signature.Surge,Caster) && Surging,"Action Surge without a false strike");
                    else check(StartTechnique(id=="step"?Step:Shift) && fx.Shows(id=="step"?Signature.Step:Signature.Shift,Caster),"Launch "+id);
                    Caster.stances.curStance=new Stance_Mobile();
                    var goal=Caster.Position+IntVec3.East*6;
                    var order=JobMaker.MakeJob(JobDefOf.Goto,goal);
                    order.locomotionUrgency=LocomotionUrgency.Sprint;
                    check(Caster.jobs.TryTakeOrderedJob(order,requestQueueing:false),"Native movement "+id);
                    break;
            }
            check(CombatFeedback.SoundSequence==before+1,"One cue for "+id);
        }
        if(id is "step" or "shift" or "surge"){
            // DoSingleTick advances the pawn's path but a paused renderer
            // freezes its tweener. Sample the real path root for the next frame.
            Caster.Drawer.tweener.ResetTweenedPosToRoot();
            scenePeakTrail=Math.Max(scenePeakTrail,trailCount);
            if(frame==50){
                report($"{id} {Caster.Position} {Caster.CurJobDef} peak trail {scenePeakTrail}");
                check(scenePeakTrail>=2,"Movement leaves real afterimages "+id);
            }
        }
        if(frame==57)check(fx.AccentsGone,"Signature retired "+id);
    }

    int scenePeakTrail;
    int duelAttacks;
    // Optional real-verb review. A miss is legitimate, so record the exact
    // triggering frames separately from the repeatable staged assertions.
    internal void ContactScene(Pawn foe,int frame,Action<bool,string> check,Action<string> report){
        if(frame==0){
            SceneTrain(C.Fighter,"Battle Master");
            check(Ready && Knows(1) && DefensiveDice>0,"Equipped Battle Master ready for live Parry");
            Caster.skills.GetSkill(SkillDefOf.Melee).Level=0;
            parryUntil=PowerTick+195;
        }
        if(frame==68){
            SceneTrain(C.Monk,"Warrior of the Open Hand");
            Caster.skills.GetSkill(SkillDefOf.Melee).Level=20;
            foe.skills.GetSkill(SkillDefOf.Melee).Level=0;
            heroUntil=new(){{C.Monk,PowerTick+320}};
            check(Ready && Running(C.Monk),"Equipped Monk ready for live Flurry");
            foe.stances.SetStance(new Stance_Cooldown(300,LocalTargetInfo.Invalid,null));
        }
        if(frame is 12 or 44 or 82 or 118){
            var attacker=frame<68?foe:Caster;
            var defender=attacker==Caster?foe:Caster;
            attacker.stances.curStance=new Stance_Mobile();
            Rand.PushState(9213+frame);
            try{
                if(attacker.meleeVerbs.TryMeleeAttack(defender)){
                    duelAttacks++;
                    report($"Swing {frame} {attacker.equipment.Primary?.def.defName} at {PowerTick}");
                }
            }finally{Rand.PopState();}
        }
        if(gesture!=null && PowerTick-gesture.Start<3)
            report($"Contact frame {frame} {gesture.Kind}, hands {gesture.Hands.Ready}, weapon {Caster.equipment.Primary?.def.defName}");
        if(frame==149)check(duelAttacks>0,"Native melee contact review complete");
    }

    internal void DuelScene(Pawn foe,int frame,Action<bool,string> check,Action<string> report){
        var opponent=foe.GetComp<OriginComp>();
        if(frame==0){
            SceneTrain(C.Fighter,"Battle Master");
            opponent.SceneTrain(C.Fighter,"Battle Master");
            check(Caster.equipment.Primary.def.IsMeleeWeapon && foe.equipment.Primary.def.IsMeleeWeapon,"Equipped opposing melee weapons");
        }
        if(frame is 17 or 57 or 97){
            var attacker=frame==57?Caster:foe;
            var defender=attacker==Caster?foe:Caster;
            var guard=defender==Caster?this:opponent;
            guard.parryUntil=PowerTick+180;
            attacker.stances.curStance=new Stance_Mobile();
            Rand.PushState(230+frame);
            try{
                if(attacker.meleeVerbs.TryMeleeAttack(defender)){
                    duelAttacks++;
                    report($"Swing {frame} {attacker.equipment.Primary?.def.defName} guard until {guard.reactionUntil} now {PowerTick}");
                }
            }finally{Rand.PopState();}
        }
        if(frame==149)check(duelAttacks==3 && !Caster.Dead && !foe.Dead,"Three native melee verbs and both actors present");
    }
}

public sealed partial class SpellBursts
{
    internal bool Shows(Signature kind,Pawn pawn)=>accents.Any(a=>a.Kind==kind && a.Subject==pawn);
    internal bool AccentsGone=>accents.Count==0;
    internal bool BurstVisible(IntVec3 center)=>parts.Any(p=>p.Type==Kind.Cinder && p.Point.ToIntVec3()==center) &&
        parts.Any(p=>p.Type==Kind.Cinder && !p.Point.ToIntVec3().InHorDistOf(center,1));
}
