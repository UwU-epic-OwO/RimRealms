using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

// Disposable staging only. Drive real ability methods with controlled hit packets.
// Keeps combat rolls and presentation verifications separate.
public sealed partial class GameProbe
{
    internal static void InitializeTestHands(){
        // Autostart skips SMYH's one-time main menu hook, including its
        // race defaults, grip definitions and weapon tracking patches.
        var menu=HarmonyLib.AccessTools.TypeByName("ShowMeYourHands.RimWorld_MainMenuDrawer_MainMenuOnGUI");
        HarmonyLib.AccessTools.DeclaredMethod(menu,"Postfix").Invoke(null,null);
    }
    Pawn sparring;
    Stance unstaged;
    float maxPoseDistance;
    readonly string[] exchanges={"Slip","Bind","Turn","Ambush","Flurry","Palm","Hammer","Roar","Guard","Frenzy","Radiant"};
    void MartialFrames(Action<bool,string> check,Action<string> report,Action<string> shot){
        var map=Find.CurrentMap;
        Find.TickManager.Pause();
        if(++frames<14)return;
        Find.ScreenshotModeHandler.Active=true;
        foreach(var w in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())Find.WindowStack.TryRemove(w,false);
        if(frames==14){
            pilotSite=GenRadial.RadialCellsAround(map.Center,65,true).First(p=>
                GenRadial.RadialCellsAround(p,3,true).All(c=>c.InBounds(map) && c.Standable(map) &&
                !c.Fogged(map) && c.GetEdifice(map)==null && !c.Roofed(map) && c.GetFirstPawn(map)==null));
            foreach(var c in GenRadial.RadialCellsAround(pilotSite,3,true))
                if(c.GetPlant(map) is Plant tree && tree.def.plant.IsTree)tree.Destroy();
            pilotCaster=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(pilotCaster,pilotSite,map);
            pilotCaster.health.Reset();
            pilotCaster.equipment.DestroyAllEquipment();
            pilotCaster.drafter.Drafted=true;
            pilotCaster.drafter.FireAtWill=false;
            unstaged=pilotCaster.stances.curStance;
            pilotCaster.stances.SetStance(new Stance_Cooldown(1200,LocalTargetInfo.Invalid,null));
            pilotCaster.Rotation=Rot4.East;
            sparring=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(sparring,pilotSite+IntVec3.East,map);
            sparring.Rotation=Rot4.West;
            // Hold still without an opaque STUN label over the contact.
            sparring.stances.SetStance(new Stance_Cooldown(1200,LocalTargetInfo.Invalid,null));
            bool melee=ModsConfig.IsActive(MeleeAppearance.Package),hands=ModsConfig.IsActive(AppearanceCompatibility.Hands);
            bool squishy=ModsConfig.IsActive(MeleeAppearance.Squishy),recoil=ModsConfig.IsActive(MeleeAppearance.Recoil);
            report($"Melee Animation {melee}, Show Me Your Hands {hands}, Squishy Melee {squishy}, Squishy Ranged {recoil}");
            check(MeleeAppearance.Installed==melee && MeleeAppearance.Captures==melee,
                "Animation capture and hand guards follow Melee Animation availability");
            check(MeleeAppearance.SquishyPose==(squishy && recoil) && MeleeAppearance.Holsters==recoil &&
                MeleeAppearance.InlineHands==(recoil && hands),"Squishy pose, holster and inline hand adapters");
            if(hands)InitializeTestHands();
            check(MartialAnimator.Ready==melee,"Idle grip hook matches Melee Animation availability");
            var hand=pilotCaster.AllComps.FirstOrDefault(c=>c.GetType().FullName=="ShowMeYourHands.HandDrawer");
            check((hand!=null)==hands && (hand==null || AppearanceCompatibility.HandsVisible(hand)) &&
                MeleeAppearance.AllowEquipment(pilotCaster),"Ordinary hands and equipment remain visible");
            Find.Selector.ClearSelection();
            Find.CameraDriver.SetRootPosAndSize(pilotSite.ToVector3Shifted(),7f);
            foreach(var cue in new[]{BattleCue.Slip,BattleCue.Bind,BattleCue.Turn,BattleCue.Ambush,BattleCue.Hammer,BattleCue.Roar,BattleCue.Flurry})
                check(DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(cue).sound)!=null,"Sound "+cue);
        }
        if(frames<26)return;
        int index=(frames-26)/26, frame=(frames-26)%26;
        if(index>=exchanges.Length && index<exchanges.Length+2 && !CombatConversions.CEFlight){
            // Keep native weapon checks separate from the eleven controlled
            // showcase clips. CE supplies its own combat harness.
            bool counter=index>exchanges.Length;
            // Give weapon renderers a full second to see the equipped sword
            // before the counter. The controlled Monk cases remain unarmed.
            if(!counter && frame==2){
                pilotCaster.equipment.DestroyAllEquipment();
                pilotCaster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(
                    ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel));
            }
            if(frame==0){
                var actor=pilotCaster.GetComp<OriginComp>();
                // A native weapon cooldown survives CancelBusyStanceHard.
                // Unwind our artificial freeze, not an actual pawn's attack.
                if(counter){
                    pilotCaster.stances.curStance=unstaged;
                    check(pilotCaster.equipment.Primary?.def.defName=="MeleeWeapon_LongSword","Armed for the native counter");
                }
                actor.Spar(counter?"Counter":"Round",sparring,check);
            }
            if(counter && (GenCommandLine.CommandLineArgPassed("rrclip") || frame is 0 or 1 or 3 or 6 or 10 or 17))
                shot("Counter"+frame.ToString("D3"));
            if(counter){
                if(frame==0){
                    var recovery=pilotCaster.stances.curStance as Stance_Cooldown;
                    report("Counter verb equipment "+(recovery?.verb?.EquipmentSource?.def.defName??"unreported"));
                    check(map.GetComponent<SpellBursts>().CounterCompact(pilotCaster)==
                        (ModsConfig.IsActive(MeleeAppearance.Squishy) || ModsConfig.IsActive(MeleeAppearance.Package)),
                        "Animated longswords keep the counter cue behind the attacker");
                }
                maxPoseDistance=Math.Max(maxPoseDistance,MeleeAppearance.BodyOffset(pilotCaster).magnitude);
                if(frame==25){
                    report($"Largest counter pose offset {maxPoseDistance:0.000} cells");
                    check(maxPoseDistance<=1.2f && MeleeAppearance.SquishyPose==
                        (ModsConfig.IsActive(MeleeAppearance.Squishy) && ModsConfig.IsActive(MeleeAppearance.Recoil)),
                        "Counter pose remains local and adapter remains available");
                }
            }
            for(int i=0;i<3;i++)Find.TickManager.DoSingleTick();
            return;
        }
        if(index>=exchanges.Length){
            // A real swing can connect near the end of the recorded clip.
            // End the sparring only after filming. A drafted pawn may swing
            // again in melee even with Fire at Will off. Leave every cue
            // intact and allow a full 49-tick lifetime plus an update.
            var fx=map.GetComponent<SpellBursts>();
            if(frame==0){
                report("Counter tail "+fx.ExchangeAges());
                check(!fx.HasStaleExchange(),"No expired exchanges retained at the end of the counter");
                if(pilotCaster.Spawned && !pilotCaster.Downed)
                    pilotCaster.stances.SetStance(new Stance_Cooldown(120,LocalTargetInfo.Invalid,null));
            }
            if(frame<20){
                for(int i=0;i<3;i++)Find.TickManager.DoSingleTick();
                return;
            }
            if(frame==21){
                check(fx.LiveExchanges==0,"No retained exchanges after counter recovery "+fx.ExchangeAges());
                new SpellBursts(map).CheckExchangeLimits(pilotCaster,sparring,check);
                report("Martial audiovisual complete");
            }
            if(frame==24)UnityEngine.Application.Quit();
            return;
        }
        var id=exchanges[index];
        if(frame==0){
            pilotCaster.GetComp<OriginComp>().Spar(id,sparring,check);
            check(pilotCaster.GetComp<OriginComp>().gesture!=null,"Actor pose for "+id);
        }
        if(frame==14)
            check(!MartialPose.Read(pilotCaster,out _) && MeleeAppearance.AllowEquipment(pilotCaster),"Pose ended and normal equipment restored after "+id);
        if(frame==17 && id is "Slip" or "Flurry"){
            pilotCaster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(
                ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel));
        }
        if(frame==21 && id is "Bind" or "Palm")pilotCaster.equipment.DestroyAllEquipment();
        if(frame==3){
            bool posed=MartialPose.Read(pilotCaster,out var motion);
            var g=pilotCaster.GetComp<OriginComp>().gesture;
            check(posed && g!=null && motion.Tilt!=0 && motion.Offset.sqrMagnitude>0 &&
                pilotCaster.Position==pilotSite && pilotCaster.Rotation==Rot4.East,"Render-only motion for "+id);
            if(id is "Flurry" or "Palm" or "Turn" or "Guard"){
                bool enabled=ModsConfig.IsActive(AppearanceCompatibility.Hands);
                check(motion.Empty==enabled && (g.Hands.Off!=null)==enabled &&
                    MeleeAppearance.AllowEquipment(pilotCaster)!=enabled,"Native hand pair without duplicate grip for "+id);
                if(id=="Flurry"){
                    var center=pilotCaster.Position.ToVector3Shifted();
                    var capped=motion.Root(center+motion.Forward*.58f);
                    check((capped-center).MagnitudeHorizontal()<.21f,"Existing melee lunge shares reach with the fist pose");
                    var first=MartialPose.Sample(g,4);
                    var second=MartialPose.Sample(g,11);
                    var last=MartialPose.Sample(g,18);
                    check(first.Right>first.Left && second.Left>second.Right && last.Right>last.Left &&
                        first.Tilt*second.Tilt<0,"Three alternating fist extensions and shoulder turns");
                }
            }
            if(id is "Bind" or "Palm")
                check(pilotCaster.equipment.Primary?.def.defName=="MeleeWeapon_LongSword" &&
                    (id=="Bind"?motion.Lift>.7f:motion.Lift==0),"Longsword equipped throughout "+id);
            report($"{id} pose {posed} offset {motion.Offset} tilt {motion.Tilt} lift {motion.Lift} fists {motion.Empty}");
        }
        if(GenCommandLine.CommandLineArgPassed("rrclip") || frame is 1 or 3 or 6 or 10 or 17)
            shot(id+frame.ToString("D3"));
        for(int i=0;i<3;i++)Find.TickManager.DoSingleTick();
    }
}

public sealed partial class OriginComp
{
    internal void Spar(string id,Pawn foe,Action<bool,string> check){
        var fx=Caster.Map.GetComponent<SpellBursts>();
        check(fx.LiveExchanges==0,"Last motion expired before "+id);
        void Train(C path,string sub){
            build=new Progression{XP=355000};
            int level=id=="Palm"?17:id=="Counter"?15:11;
            for(int i=1;i<=level;i++)
                if(!build.Take(path,i==1?Progression.Trainings(path)[0]:"",i==1 && path==C.Fighter?"Defense":"",
                    i==3?sub:"",i==3 && path==C.Fighter?"Parry":null))throw new Exception("Training "+path+i);
            heroUntil=heroReady=null;
            usedCharges=null;
            reactionUntil=0;
            Invalidate();
        }
        var cell=Caster.Position;
        var hit=new DamageInfo(DamageDefOf.Cut,24,.1f,-1,foe);
        var sounds=CombatFeedback.SoundSequence;
        switch(id){
            case "Slip":
                Train(C.Rogue,"Thief");
                var oldBoon=(boons,boonFocus,boonDeadline);
                try{
                    boonFocus="blur";boonDeadline=PowerTick+60;
                    boons=new(){new Benefit{id=boonFocus,end=boonDeadline,author=Caster,attack=Caster.LastAttackTargetTick}};
                    check(!MeleeAppearance.AllowEquipment(Caster),"Composite portraits suppress detached equipment");
                }finally{(boons,boonFocus,boonDeadline)=oldBoon;}
                cloakEnd=PowerTick+60;
                Respond(Motion.Slip,foe);
                check(fx.LiveExchanges==0 && CombatFeedback.SoundSequence==sounds,"No silhouette or sound on a concealed pawn");
                cloakEnd=0;
                dodgeOn=false;
                DodgeHit(ref hit);
                dodgeOn=true;
                pausedAutomation=true;
                DodgeHit(ref hit);
                pausedAutomation=false;
                var small=new DamageInfo(DamageDefOf.Cut,8,.1f,-1,foe);
                DodgeHit(ref small);
                check(fx.LiveExchanges==0 && reactionUntil==0 && hit.Amount==24 && CombatFeedback.SoundSequence==sounds,
                    "Disabled, paused and light hits consume no dodge or feedback");
                var attacker=foe.GetComp<OriginComp>();
                var state=(attacker.build,attacker.cloakEnd,attacker.phaseEnd,blindEnd,utilityEffects);
                try{
                    attacker.build=build;
                    attacker.cloakEnd=PowerTick+60;
                    DodgeHit(ref hit);
                    check(attacker.HiddenFromSearch && hit.Amount==24 && reactionUntil==0,"Hidden foe does not trigger a dodge");
                    utilityEffects=new(){{"seeInvisible",PowerTick+60}};
                    check(CanReadBlow(foe),"See Invisibility reveals a cloaked foe");
                    blindEnd=PowerTick+60;
                    DodgeHit(ref hit);
                    check(!CanReadBlow(foe) && reactionUntil==0 && fx.LiveExchanges==0,"Blindness prevents ordinary visual reactions");
                    utilityEffects=new(){{"trueSeeing",PowerTick+60}};
                    check(CanReadBlow(foe),"Truesight detects a cloaked adjacent attacker");
                    utilityEffects=null;
                    check(build.Take(C.Fighter,"","Blind Fighting") && CanReadBlow(foe),"Blind Fighting senses an adjacent attacker");
                    attacker.phaseEnd=PowerTick+60;
                    check(!CanReadBlow(foe),"An absent attacker remains beyond blind fighting");
                }finally{
                    (attacker.build,attacker.cloakEnd,attacker.phaseEnd,blindEnd,utilityEffects)=state;
                    Train(C.Rogue,"Thief");
                }
                DodgeHit(ref hit);
                DodgeHit(ref hit);
                check(hit.Amount==12 && Caster.Position==cell && reactionUntil==PowerTick+360,"Half damage with one shared reaction and no teleport");
                break;
            case "Bind":
                Train(C.Fighter,"Battle Master");
                int dice=DiceLeft;
                SetMode("parry",AutoMode.Off);
                parryUntil=PowerTick;
                check(!TryParry(ref hit) && DiceLeft==dice && reactionUntil==0,"An expired guard spends no die");
                parryUntil=PowerTick+180;
                var shot=new DamageInfo(DamageDefOf.Bullet,24,.1f,-1,foe);
                check(!TryParry(ref shot) && Guarding && DiceLeft==dice && fx.LiveExchanges==0 &&
                    CombatFeedback.SoundSequence==sounds,"An incoming bullet never shows a melee parry");
                hit.SetAmount(ParryPower+7);
                check(TryParry(ref hit) && !TryParry(ref hit) && hit.Amount<24 && DiceLeft==dice-1,"One parry die");
                check(hit.Amount==7 && fx.OnlyMotion(Motion.Bind,true),"Parry shows a glancing blow when damage gets through");
                break;
            case "Turn":
                Train(C.Monk,"Warrior of the Open Hand");
                SetMode("deflect",AutoMode.Off);
                deflectUntil=PowerTick;
                check(!Deflect(ref hit) && reactionUntil==0 && fx.LiveExchanges==0 && CombatFeedback.SoundSequence==sounds,
                    "Expired Deflect does not announce a block");
                deflectUntil=PowerTick+180;
                hit.SetAmount(DeflectPower);
                check(Deflect(ref hit) && hit.Amount==0 && fx.OnlyMotion(Motion.Turn,false),"Full deflection shows a complete stop");
                var shotAfterTurn=new DamageInfo(DamageDefOf.Bullet,24,.1f,-1,foe);
                check(!Deflect(ref shotAfterTurn) && reactionUntil==PowerTick+360,"Immediate follow-up cannot deflect twice");
                break;
            case "Ambush":
                Train(C.Rogue,"Thief");
                sneakReady=0;
                foe.GetComp<OriginComp>().haltEnd=PowerTick+60;
                check(!foe.Downed && Ready && SneakOpening(foe),"Eligible sneak attack target");
                OpeningStrike(foe,ref hit,true,false);
                check(hit.Amount>24 && sneakReady>PowerTick,"Sneak Attack bonus");
                break;
            case "Flurry":
                Train(C.Monk,"Warrior of the Open Hand");
                heroUntil=new(){{C.Monk,PowerTick+60}};
                DisciplineHit(foe);
                break;
            case "Palm":
                Train(C.Monk,"Warrior of the Open Hand");
                palmArmed=PowerTick+180;
                DisciplineHit(foe);
                check(palmVictim==foe,"Palm marked on contact");
                palmVictim=null;palmEnds=0;
                break;
            case "Hammer":
                Train(C.Barbarian,"Berserker");
                reckless=true;
                mastery="Off";
                StrikeEffects(foe,ref hit,true);
                check(hit.Amount>24,"Brutal Strike bonus");
                break;
            case "Roar":
                Train(C.Barbarian,"Berserker");
                check(TryHero(C.Barbarian) && Raging,"Entered rage");
                break;
            case "Guard":
                Train(C.Monk,"Warrior of the Open Hand");
                check(StartTechnique(Defense),"Patient Defense");
                break;
            case "Frenzy":
                Train(C.Barbarian,"Berserker");
                heroUntil=new(){{C.Barbarian,PowerTick+60}};
                frenzyReady=0;
                OpeningStrike(foe,ref hit,true,false);
                float bonus=hit.Amount;
                OpeningStrike(foe,ref hit,true,false);
                check(bonus>24 && hit.Amount==bonus && frenzyReady==PowerTick+360,"Frenzy only accents the eligible hit");
                break;
            case "Radiant":
                // Feed resolved damage into the rider, without injuring the staged pawn.
                RadiantContact(foe,0);
                check(fx.LiveExchanges==0,"No radiant contact on full absorption");
                RadiantContact(foe,8);
                break;
            case "Counter":
                // Use the same visible adjacent attacker as the shot. Remove
                // the staging cooldown before asking for a real melee verb.
                Train(C.Paladin,VengeanceOath);
                Caster.drafter.Drafted=true;
                pausedAutomation=false;
                StartVow(foe);
                pledgeEnd=PowerTick+1800;
                check(CanCounterVow(foe),$"Counter ready (automation={CanAutomate}, busy={Caster.stances.FullBodyBusy}, enemy={MartialEnemy(foe,2)}, invisible={foe.IsPsychologicallyInvisible()}, violent={!Caster.WorkTagIsDisabled(WorkTags.Violent)}, sight={Caster.health.capacities.CapableOf(PawnCapacityDefOf.Sight)})");
                AlertAvengers(foe);
                check(counterWindow>PowerTick,"Adjacent marked attack queues a counter");
                TickVengeance(1);
                check(reactionUntil==PowerTick+360 && fx.CounterSeen(Caster),
                    "Native melee counter spends the reaction and shows a launch cue on the avenger");
                // Keep the actual melee recovery stance for the animation.
                return;
            case "Round":
                Train(C.Monk,"Warrior of the Open Hand");
                deflectReady=deflectUntil=0;
                SetMode("deflect",AutoMode.Eager);
                var settings=RimDndMod.Settings;
                var saved=(settings.evasion,settings.criticals);
                temporary=null;
                var round=(Projectile)GenSpawn.Spawn(ThingDef.Named("Bullet_ChargeRifle"),foe.Position,Caster.Map);
                try{
                    // Isolate the flight and damage pipeline from the independent
                    // critical/evasion rolls. Restore both settings in this frame.
                    settings.evasion=settings.criticals=CombatScope.Off;
                    round.Launch(foe,foe.DrawPos,Caster,Caster,ProjectileHitFlags.All,false,null,null);
                    for(int n=0;n<24 && round.Spawned;n++)round.DoTick();
                    check(!round.Spawned && fx.OnlyMotion(Motion.Turn,false) && reactionUntil==PowerTick+360 &&
                        !Caster.health.hediffSet.hediffs.OfType<Hediff_Injury>().Any(),
                        "Native rifle projectile automatically deflected before injury");
                }finally{
                    (settings.evasion,settings.criticals)=saved;
                    if(!round.Destroyed)round.Destroy();
                }
                break;
        }
        check(fx.LiveExchanges==1 && CombatFeedback.SoundSequence==sounds+1,"One motion and sound for "+id);
    }
}

public sealed partial class SpellBursts
{
    internal bool HasStaleExchange()=>exchanges.Any(e=>GenTicks.TicksGame-e.Tick>e.Life+3);
    internal string ExchangeAges()=>exchanges.Count==0?"clear":string.Join(", ",exchanges.Select(e=>
        $"{e.Kind} {GenTicks.TicksGame-e.Tick}/{e.Life} ticks"));
    internal bool CounterSeen(Pawn pawn)=>exchanges.Any(e=>e.Kind==Motion.Counter && e.Pawn==pawn);
    internal bool CounterCompact(Pawn pawn)=>exchanges.Any(e=>e.Kind==Motion.Counter && e.Pawn==pawn && e.Compact);
    internal bool OnlyMotion(Motion kind,bool glancing)=>
        exchanges.Count==1 && exchanges[0].Kind==kind && exchanges[0].Glancing==glancing;

    internal void CheckExchangeLimits(Pawn subject,Pawn other,Action<bool,string> check){
        const int now=120;
        var rows=new UnityEngine.Rect[4];
        var start=new UnityEngine.Rect(200,200,126,20);
        for(int i=0;i<4;i++){
            var next=start;
            check(PlaceCaption(rows,i,ref next) && next.y==200-21*i,"Combat label occupies distinct row "+i);
        }
        check(!PlaceCaption(rows,4,ref start),"Crowded captions cannot cover another label");
        Caption(subject,"Parry");
        Caption(subject,"Parry");
        check(notes.Count==1,"Duplicate martial labels coalesce");
        for(int i=0;i<30;i++)Caption(subject,i.ToString());
        check(notes.Count==CaptionLimit && notes[0].Text=="6","Combat label history bounded");
        notes.Clear();
        Caption(subject,"Concentration",priority:true);
        for(int i=0;i<30;i++)Caption(subject,i.ToString());
        check(notes.Count==CaptionLimit && notes[0].Priority,"Important feedback survives a flurry of hit riders");
        notes.Clear();
        var cluster=new Anchor[]{new(1,new(30,30)),new(2,new(36,38))};
        check(!RoomForCaption(cluster,1,1,new(30,30),false) && RoomForCaption(cluster,1,1,new(30,30),true),
            "Reserve a second line for a priority outcome on one pawn");
        check(!RoomForCaption(cluster,2,3,new(48,45),false) && RoomForCaption(cluster,2,3,new(48,45),true) &&
            RoomForCaption(cluster,2,3,new(220,45),false),"Competing hit labels thin out only within one cluster");
        var localMix=new CombatMix();
        var at=subject.Position;
        localMix.Shot(at,now);
        localMix.Shot(at,now+6);
        check(localMix.Gain(BattleCue.Focus,at,now+7)<1 && localMix.Gain(BattleCue.Volley,at,now+7)>1 &&
              localMix.Gain(BattleCue.Sever,at,now+7)>1.22f,"Gunfire prioritizes releases and broken concentration over warmup");
        check(localMix.Gain(BattleCue.Sever,at,now+8)<1 && localMix.Gain(BattleCue.ClockTick,at,now+8)==1 &&
              localMix.Gain(BattleCue.MeteorShard,at,now+8)==1,"Repeated cues ease back while clock and impacts keep their level");
        check(localMix.Gain(BattleCue.Raise,at+new IntVec3(50,0,0),now+8)==1 &&
              localMix.Gain(BattleCue.Raise,at,now+31)==1,"Distant and expired gunfire leave normal volume");
        notes.Add(new(subject,subject.DrawPos,"Expired",GenTicks.TicksGame-CaptionTicks));
        DrawExchanges(false);
        check(notes.Count==0,"Old combat labels retire off camera");
        foreach(var offset in GenAdj.AdjacentCells){
            var direction=offset.ToVector3().normalized;
            check((Facing(direction.AngleFlat())-direction).sqrMagnitude<.0001f,
                "Guard faces the incoming attack from "+offset);
        }
        bool audible=true;
        exchanges.Add(new(Motion.Flurry,subject,subject.DrawPos,0,now,23,true,false));
        check(!AcceptExchange(Motion.Flurry,subject,now+6,ref audible),"A repeated cue is coalesced");
        check(AcceptExchange(Motion.Radiant,subject,now,ref audible) && !audible,
            "Two different riders retain their shapes and share one accent");
        exchanges.Clear();
        for(int i=0;i<2;i++)exchanges.Add(new(Motion.Frenzy,other,other.DrawPos,0,now,16,true,false));
        audible=true;
        check(AcceptExchange(Motion.Hammer,subject,now,ref audible) && !audible,"Crowded melee caps attack noise");
        audible=true;
        check(AcceptExchange(Motion.Bind,subject,now,ref audible) && audible,"Crowd leaves room for a defensive response");
        exchanges.Add(new(Motion.Bind,other,other.DrawPos,0,now,29,true,false));
        check(AcceptExchange(Motion.Slip,subject,now,ref audible) && !audible,"Crowded reactions still have visible motion");
        audible=true;
        check(AcceptExchange(Motion.Fury,subject,now+9,ref audible) && audible,"Audio budget reopens after the short impact window");
    }
}
