using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // -rrspellorder. Reload AimedSpell in a fresh process with -rimdndreload.
    internal static void ProbeSpellOrder(bool reload,Action<bool,string> check,Action<string> report){
        var map=Find.CurrentMap;
        bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
        check(LanguageDatabase.activeLanguage.folderName.StartsWith(zh?"ChineseSimplified":"English"),"Language "+LanguageDatabase.activeLanguage.folderName);
        Pawn mage,target;
        OriginComp c;
        if(reload){
            mage=map.mapPawns.FreeColonistsSpawned.Single(p=>p.GetComp<OriginComp>()?.spellOrder!=null);
            c=mage.GetComp<OriginComp>();
            target=c.spellOrder;
            check(c.DirectedCast && c.spells.cast=="magicMissile" && c.spells.target==target && mage.Drafted,"Designation and pending spell share the same saved enemy");
            int remaining=c.SlotsLeft(1);
            check(c.ReleaseSpell() && c.SlotsLeft(1)==remaining && !c.CastingSpell,"Reserved missile paid once");
            if(!target.Spawned || target.Downed){
                c.CheckSpellOrder();
                check(c.spellOrder==null,"Incapacitation clears order");
                return;
            }
        }else{
            var center=GenRadial.RadialCellsAround(map.mapPawns.FreeColonistsSpawned.First().Position,65,true).First(cell=>
                CellRect.CenteredOn(cell,21,13).All(t=>t.InBounds(map) && !t.Fogged(map) && !t.Roofed(map) &&
                    !map.areaManager.Home[t] && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null &&
                    !t.GetThingList(map).Any(v=>v.def.category==ThingCategory.Item)) &&
                CellRect.CenteredOn(cell+IntVec3.West*2,11,5).All(t=>t.Standable(map)));
            Pawn Spawn(int x,int z,bool hostile){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(hostile?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                    hostile?Faction.OfAncientsHostile:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                    canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                p.equipment.DestroyAllEquipment();
                p.apparel.DestroyAll();
                GenSpawn.Spawn(p,center+new IntVec3(x,0,z),map);
                return p;
            }
            mage=Spawn(-5,0,false);
            target=Spawn(2,0,true);
            var other=GenCommandLine.CommandLineArgPassed("rrspelllines")?Spawn(3,2,true):Spawn(2,1,true);
            var ally=Spawn(-6,2,false);
            c=mage.GetComp<OriginComp>();
            c.build=AdventurerDraft(PathClass.Wizard,12,true,Enumerable.Repeat(10,6).ToArray(),"Evocation");
            c.Invalidate();
            c.ProbeLoadout("magicMissile","fireball","bolt","ray","frostRay");
            mage.drafter.Drafted=true;
            mage.drafter.FireAtWill=false;
            mage.mindState.enemyTarget=other;
            var original=mage.CurJob;
            int slots=c.SlotsLeft(1);
            void Poll(){c.nextSpellCheck=0;c.TickSpells(1);}
            FloatMenuOption Option(Pawn p,bool clear=false){
                var options=FloatMenuMakerMap.GetOptions(new(){mage},p.DrawPos,out _);
                var label=(clear?"RR_ClearSpellTarget":"RR_SetSpellTarget").Translate(p.LabelShortCap).ToString();
                return options.SingleOrDefault(o=>o.Label==label);
            }
            check(Option(ally)==null && Option(target)!=null,"Real right-click menu offers only hostile spell targets");
            var partner=ally.GetComp<OriginComp>();
            partner.build=AdventurerDraft(PathClass.Wizard,12,true,Enumerable.Repeat(10,6).ToArray(),"Evocation");
            partner.Invalidate();
            ally.drafter.Drafted=true;
            var group=FloatMenuMakerMap.GetOptions(new(){mage,ally},target.DrawPos,out _);
            group.Single(o=>o.Label=="RR_SetSpellTarget".Translate(target.LabelShortCap).ToString()).action();
            check(c.spellOrder==target && partner.spellOrder==target,"One right-click directs both selected casters");
            if(GenCommandLine.CommandLineArgPassed("rrspelllines")){
                Find.Selector.ClearSelection();
                Find.Selector.Select(mage);
                Find.CameraDriver.SetRootPosAndSize((mage.DrawPos+target.DrawPos)*.5f,9f);
                ProbeSpellLines=(frame,shot)=>{
                    switch(frame){
                        case 21:shot("OneCaster");break;
                        case 23:
                            Find.Selector.Select(ally);
                            check(Find.Selector.IsSelected(ally) && Find.Selector.IsSelected(mage),"Both casters selected");
                            break;
                        case 30:shot("SharedTarget");break;
                        case 32:
                            partner.OrderSpells(other);
                            check(c.spellOrder==target && partner.spellOrder==other,"Independent spell targets");
                            break;
                        case 39:shot("SplitTargets");break;
                        case 42:
                            mage.drafter.Drafted=false;
                            check(c.spellOrder==null && partner.spellOrder==other,"Only the drafted partner keeps the order");
                            break;
                        case 53:shot("OneUndrafted");break;
                        case 56:partner.OrderSpells(null);break;
                        case 65:shot("NoOrders");break;
                        case 68:
                            mage.drafter.Drafted=true;
                            c.OrderSpells(target);
                            partner.OrderSpells(other);
                            Find.CameraDriver.SetRootSize(19f);
                            break;
                        case 85:shot("DistantTargets");break;
                    }
                };
                return;
            }
            ally.drafter.Drafted=false;
            check(partner.spellOrder==null && c.spellOrder==target,"Independent orders after group selection");
            c.OrderSpells(null);
            Option(target).action();
            check(c.spellOrder==target && c.EngagedTarget()==other && mage.CurJob==original && !mage.drafter.FireAtWill,"Weapon engagement and job unchanged");
            Poll();
            check(c.DirectedCast && c.spells.rank==0 && c.spells.target==target && c.Mode(c.spells.cast)==AutoMode.Off,
                "Order alone can start a prepared attack cantrip without changing policies");
            c.PersonalPaused=true;
            Poll();
            check(!c.CastingSpell && c.spellOrder==target,"Pause holds fire and preserves target");
            c.PersonalPaused=false;
            foreach(var id in new[]{"bolt","ray","magicMissile","fireball"}){
                c.SetMode(id,AutoMode.Eager);
                Poll();
                check(c.CastingSpell && c.spells.cast==id && (id=="fireball"?c.spells.destination==target.Position:c.spells.target==target),
                    "Directed "+id+" actual "+c.spells?.cast);
                if(id=="fireball"){
                    ally.Position=target.Position+IntVec3.West;
                    check(!c.ReleaseSpell(),"Friendly entering the blast vetoes directed fire");
                    ally.Position=center+new IntVec3(-6,0,2);
                }
                c.SetMode(id,AutoMode.Off);
            }
            c.SetMode("magicMissile",AutoMode.Eager);
            Poll();
            var stale=c.TrayGizmos().OfType<FollowUpCommand>().Single(g=>g.id=="clearSpellTarget");
            Option(other).action();
            stale.action();
            check(c.spellOrder==other && !c.CastingSpell && c.SlotsLeft(1)==slots,"Retarget refunds warmup and rejects stale clear");
            Option(other,true).action();
            check(c.spellOrder==null && c.Mode("magicMissile")==AutoMode.Eager,"Context menu releases only the order");
            Option(target).action();
            mage.drafter.Drafted=false;
            check(c.spellOrder==null && Option(target)==null,"Undraft clears immediately");
            mage.drafter.Drafted=true;
            Option(target).action();
            Poll();
            check(c.spells.cast=="magicMissile" && c.spells.target==target && c.SlotsLeft(1)==slots-1,"Saving a reserved cast");
            GameDataSaveLoader.SaveGame("AimedSpell");
        }
        Find.Selector.ClearSelection();
        Find.Selector.Select(mage);
        Find.CameraDriver.SetRootPosAndSize(target.DrawPos,9f);
        var menu=FloatMenuMakerMap.GetOptions(new(){mage},target.DrawPos,out _);
        report(string.Join(" | ",menu.Select(o=>o.Label)));
        check(menu.Any(o=>o.Label.Contains(zh?"停止对":"Stop targeting")),"Translated order removal");
        ShowOrderMenu(menu);
    }

    internal static Action<int,Action<string>> ProbeSpellLines;
    static void ShowOrderMenu(System.Collections.Generic.List<FloatMenuOption> options){
        Find.WindowStack.WindowOfType<FloatMenu>()?.Close(false);
        var window=new FloatMenu(options){vanishIfMouseDistant=false};
        Find.WindowStack.Add(window);
        window.windowRect.position=new UnityEngine.Vector2(UI.screenWidth*.54f,UI.screenHeight*.32f);
    }

    internal static void ProbeSecondOrder(Action<bool,string> check){
        var mage=(Pawn)Find.Selector.SingleSelectedThing;
        var second=mage.mindState.enemyTarget as Pawn;
        var options=FloatMenuMakerMap.GetOptions(new(){mage},second.DrawPos,out _);
        check(options.Any(o=>o.Label=="RR_SetSpellTarget".Translate(second.LabelShortCap).ToString()),"Can redirect to a second enemy");
        ShowOrderMenu(options);
    }

    internal static void ProbeFreeOrder(Action<bool,string> check){
        var mage=(Pawn)Find.Selector.SingleSelectedThing;
        var c=mage.GetComp<OriginComp>();
        var enemy=c.spellOrder;
        c.SetMode("magicMissile",AutoMode.Off);
        int slots=c.SlotsLeft(1);
        c.nextSpellCheck=0;
        c.TickSpells(1);
        string id=c.spells.cast;
        check(c.DirectedCast && c.spells.target==enemy && c.spells.rank==0 && c.Mode(id)==AutoMode.Off &&
            c.ReleaseSpell() && c.SlotsLeft(1)==slots && c.Mode(id)==AutoMode.Off,"Free cantrip releases once without slot or policy changes "+id);
        if(enemy.Spawned)enemy.DeSpawn();
        c.TickSpells(1);
        check(c.spellOrder==null && !c.CastingSpell,"Lost target ends temporary cantrip permission");
    }

    void ProbeRaidReactions(Action<bool,string> check,Func<int,int,bool,Pawn> spawn){
        var settings=RimDndMod.Settings;
        int oldActivity=settings.enemyAbilityActivity,oldCap=settings.enemySpellCap;
        try{
            settings.enemyAbilityActivity=1;
            settings.enemySpellCap=9;
            var enemy=spawn(0,0,true).GetComp<OriginComp>();
            var attacker=spawn(4,0,false);
            var player=attacker.GetComp<OriginComp>();
            check(enemy.MakeAdventurer(PathClass.Wizard,12,"Evocation") && enemy.Prepared("shield") &&
                enemy.Prepared("magicalSilence") && !enemy.CanAutomate,"Undrafted raider has both reactions without player automation");
            int slots=enemy.SlotsLeft(1);
            bool blocked=false;
            var graze=new DamageInfo(DamageDefOf.Bullet,4,0,-1,attacker);
            enemy.ShieldHit(ref graze,ref blocked,true);
            check(!blocked && enemy.SlotsLeft(1)==slots,"Raider ignores a glancing hit");
            var heavy=new DamageInfo(DamageDefOf.Bullet,26,0,-1,attacker);
            settings.enemySpellCap=0;
            enemy.ShieldHit(ref heavy,ref blocked,true);
            check(!blocked && !enemy.Shielded,"Cantrip-only cap blocks even immediate Shield");
            settings.enemySpellCap=9;
            enemy.Ledger.hasteUntil=PowerTick+300;
            enemy.ShieldHit(ref heavy,ref blocked,true);
            check(blocked && enemy.Shielded && enemy.SlotsLeft(1)==slots-1 &&
                enemy.Ledger.shield==ShieldCapacity-26 && enemy.HasteConcentrationActive,
                "Enemy Shield pays once, blocks the triggering shot and preserves concentration");
            player.spells=new SpellState{cast="ray",target=enemy.Caster,rank=2,release=PowerTick+90};
            check(!enemy.RaidCounterIncoming(),"Shield locks the shared reaction against Counterspell");
            enemy.reactionUntil=0;
            enemy.spells.shieldUntil=0;
            enemy.spells.nextRaidCast=PowerTick+240;
            int counter=enemy.SlotsLeft(3);
            check(enemy.RaidCounterIncoming() && enemy.spells.adventurerCast && enemy.ReleaseSpell() &&
                enemy.SlotsLeft(3)==counter-1 && enemy.reactionUntil==PowerTick+360 &&
                enemy.spells.nextRaidCast==PowerTick+240 && enemy.HasteConcentrationActive,
                "Counterspell leaves the attack timer and concentration intact, even on a save");
            check(enemy.Mode("shield")==AutoMode.Off && enemy.Mode("magicalSilence")==AutoMode.Off,
                "Hostile spell reactions leave recruitable player settings untouched");
            enemy.reactionUntil=0;
            enemy.divineReady.Remove("magicalSilence");
            player.spells=new SpellState{cast="fireball",rank=3,release=PowerTick+90};
            enemy.spells.cast="fireball";
            enemy.spells.rank=3;
            enemy.spells.release=PowerTick+100;
            enemy.spells.adventurerCast=true;
            enemy.nextCounterScan=0;
            int left=enemy.SlotsLeft(3);
            enemy.TickCastingCounter();
            check(enemy.spells.counterTarget==attacker,"Hostile counter during own Fireball");
            enemy.spells.counterDue=PowerTick;
            settings.enemySpellCap=2;
            enemy.TickCastingCounter();
            check(enemy.spells.counterTarget==null && enemy.SlotsLeft(3)==left && player.CastingSpell,"Recheck hostile counter cap");
            settings.enemySpellCap=9;
            enemy.nextCounterScan=0;
            enemy.TickCastingCounter();
            enemy.spells.counterDue=PowerTick;
            enemy.TickCastingCounter();
            check(enemy.SlotsLeft(3)==left-1 && enemy.spells.cast=="fireball" &&
                enemy.spells.release==PowerTick+100 && enemy.reactionUntil==PowerTick+360,"Hostile counter preserves own cast");
            enemy.CancelCast();
            player.CancelCast();
            var warlock=spawn(0,2,true).GetComp<OriginComp>();
            check(warlock.MakeAdventurer(PathClass.Warlock,11,"Fiend") && warlock.Prepared("rebuke"),"Warlock has Hellish Rebuke");
            var wound=new DamageInfo(DamageDefOf.Bullet,22,0,-1,attacker);
            int pact=warlock.PactUsed;
            warlock.RecordRebuke(wound,22);
            check(warlock.spells?.cast=="rebuke" && warlock.spells.target==attacker && warlock.ReleaseSpell() &&
                warlock.PactUsed==pact+1 && warlock.reactionUntil==PowerTick+360,
                "Raider returns fire with the original attacker as target, spending one Pact slot and reaction");
        }finally{
            settings.enemyAbilityActivity=oldActivity;
            settings.enemySpellCap=oldCap;
        }
    }

    void ProbeCastingCounter(Action<bool,string> check,Pawn enemy,OriginComp foe){
        var saved=(spells,divineReady,reactionUntil,nextCounterScan,delegateLevel,foe.spells);
        var stance=Caster.stances.curStance;
        try{
            const string id="magicalSilence";
            foe.spells=new SpellState{cast="ray",target=Caster,rank=2,release=PowerTick+180};
            spells=new SpellState{cast="fireball",rank=3,target=enemy,release=PowerTick+90,origin=Caster.Position};
            check(!CounterIncoming(),"Ordinary Auto cannot overlap a cast");
            delegateLevel=3;
            check(Delegated && CounterIncoming() && spells.counterTarget==enemy,"Delegate can counter during a cast");
            int due=spells.release;
            spells.counterDue=PowerTick;
            reactionUntil=PowerTick+360;
            TickCastingCounter();
            check(spells.Used(3)==0 && spells.counterTarget==null,"Lost reaction cancels only the counter");
            reactionUntil=0;
            check(CounterIncoming(),"Counter rearmed");
            spells.counterDue=PowerTick;
            foe.spells.release++;
            TickCastingCounter();
            check(spells.Used(3)==0 && spells.counterTarget==null,"Do not redirect to a replacement spell");
            check(CounterIncoming(),"Track the new spell");
            spells.counterDue=PowerTick;
            TickCastingCounter();
            check(spells.Used(3)==1 && reactionUntil==PowerTick+360 && divineReady[id]==reactionUntil &&
                spells.release==due && spells.cast=="fireball" && spells.target==enemy && spells.rank==3 &&
                Caster.stances.curStance==stance,"Counter pays once and preserves original cast");
            reactionUntil=0;divineReady=null;
            foe.spells=new SpellState{cast="ray",target=Caster,rank=2,release=PowerTick+180};
            while(SlotsLeft(3)>0)spells.Spend(3,PowerTick+360);
            check(!CounterIncoming() && spells.Used(3)==Capacity(3)-1,"Protect the main spell slot");
        }finally{
            (spells,divineReady,reactionUntil,nextCounterScan,delegateLevel,foe.spells)=saved;
        }
    }

    void ProbeSharedReaction(Action<bool,string> check,Pawn enemy,OriginComp foe){
        var saved=(build,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation,featDisabled);
        var stance=Caster.stances.curStance;
        bool fire=Caster.drafter.FireAtWill,drafted=Caster.Drafted;
        try{
            // The focused cooldown probe starts with a civilian. Player automation
            // requires a drafted caster, even for reactions while holding fire.
            Caster.drafter.Drafted=true;
            Caster.drafter.FireAtWill=false;
            build=new Progression{XP=355000};
            const PathClass path=PathClass.Wizard;
            for(int n=1;n<=8;n++)
                if(!build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path).First():"","",
                    n==3?"Evocation":"",null,n==4?"War Caster":n==8?"Spell Sniper":""))
                    throw new Exception("Reaction probe wizard "+n);
            const string counter="magicalSilence";
            spells=new SpellState();
            policies=new();
            divineReady=null;
            toLearn=null;
            featDisabled=null;
            pausedAutomation=false;
            unprepared=new(Pages.Where(p=>p.id!=counter && p.id!="shield" && p.id!="shockGrasp").Select(p=>p.id));
            ResetPreparation();
            reactionUntil=0;
            Caster.stances.SetStance(new Stance_Mobile());
            check(ManualRange("bolt")==36 && ManualRange("frostRay")==24 && ManualRange("shockGrasp")==1.5f &&
                ManualRange("cure")==1.5f && ManualRange("hold")==BaseSpellRange("hold"),"Spell Sniper changes only single ranged attacks");
            SetMode("bolt",AutoMode.Eager);
            check(AutoReach("bolt")==36 && !NeedsVoice(counter) && NeedsHands(counter),"Sniper eager range and somatic counter");
            SetMode("bolt",AutoMode.Off);
            SetMode(counter,AutoMode.Balanced);
            foe.spells=new SpellState{cast="ray",target=Caster,rank=2,release=PowerTick+180};
            check(CanAutomate && Prepared(counter) && Prepared("shockGrasp"),
                "Drafted reaction caster has Counterspell and Shocking Grasp ready");
            ProbeCastingCounter(check,enemy,foe);
            check(CounterIncoming(),"Counterspell starts automatically against an incoming spell");
            check(RaiseShield() && !ReleaseSpell() && spells.Used(3)==0 && foe.CastingSpell,
                "Shield during Counterspell consumes the reaction without losing the counter slot");
            check(!CounterIncoming() && !BeginSpell(counter,3,enemy),"Both Counterspell controls respect the spent reaction");
            reactionUntil=0;
            spells=new SpellState();
            check(!CastingSpell,"Counterspell lost to Shield leaves no spell in progress");
            // Advance to the next idle reaction window without ticking the entire map.
            Caster.stances.SetStance(new Stance_Mobile());
            var problem=CastProblem(counter,3)+" / "+Caster.stances.curStance.GetType().Name;
            bool started=BeginSpell(counter,3,enemy);
            bool released=started && ReleaseSpell();
            check(released && reactionUntil==PowerTick+360 && spells.Used(3)==1 &&
                !RaiseShield(),$"Manual Counterspell (start {started}, release {released}, reason {problem}, reaction {reactionUntil-PowerTick}, slots {spells.Used(3)}, foe casting {foe.CastingSpell})");
            SetMode("shockGrasp",AutoMode.Eager);
            check(!TryWarCantrip(enemy),"War Caster cannot reuse a spent reaction");
            reactionUntil=0;
            pausedAutomation=true;
            check(!TryWarCantrip(enemy),"Pausing automation stops War Caster");
            pausedAutomation=false;
            Caster.stances.SetStance(new Stance_Mobile());
            check(TryWarCantrip(enemy) && !CastingSpell && reactionUntil==PowerTick+360 &&
                divineReady["shockGrasp"]==PowerTick+180 && spells.Used(3)==1,"War Caster releases an enabled cantrip immediately and respects its cooldown");
        }finally{
            (build,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation,featDisabled)=saved;
            Caster.drafter.Drafted=drafted;
            Caster.drafter.FireAtWill=fire;
            Caster.stances.SetStance(stance);
            ResetPreparation();
        }
    }

    internal void ProbeTargetingRules(Action<bool,string> check){
        var saved=(build,usedCharges,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation);
        var stance=Caster.stances.curStance;
        var spawned=new System.Collections.Generic.List<Pawn>();
        Thing wall=null;
        try{
            build=OriginComp.AdventurerDraft(PathClass.Wizard,20,false,Enumerable.Repeat(10,6).ToArray());
            if(build==null)throw new Exception("Targeting probe Wizard draft");
            usedCharges=null;spells=new SpellState();divineReady=null;toLearn=null;policies=new();reactionUntil=0;pausedAutomation=false;
            unprepared=new(Pages.Select(p=>p.id));ResetPreparation();
            foreach(string id in new[]{"haste","armor","bolt","ray"}){
                int index=SpellLists.Index(id);
                if(PlanFor(index).Fit(index,true))unprepared.Remove(id);
                check(Prepared(id),"Targeting probe prepared "+id);
            }
            Invalidate();Caster.stances.SetStance(new Stance_Mobile());
            Pawn Spawn(PawnKindDef kind,Faction faction,int offset){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:Caster.Map.Tile,
                    forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                var cell=Caster.Position+new IntVec3(offset,0,0);
                if(!cell.Standable(Caster.Map) || cell.GetFirstPawn(Caster.Map)!=null || cell.Fogged(Caster.Map))throw new Exception("Targeting probe cell unavailable");
                GenSpawn.Spawn(p,cell,Caster.Map);spawned.Add(p);return p;
            }
            var enemy=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,2);
            var ally=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,3);
            var allyComp=ally.GetComp<OriginComp>();
            allyComp.build=OriginComp.AdventurerDraft(PathClass.Fighter,5,false,Enumerable.Repeat(10,6).ToArray());
            allyComp.Invalidate();
            var foe=enemy.GetComp<OriginComp>();
            enemy.health.AddHediff(HediffDefOf.Anesthetic);
            ally.health.AddHediff(HediffDefOf.Anesthetic);
            check(enemy.Downed && ally.Downed,"Targeting probe enemies and allies are actually downed");
            check(ManualTarget("magicMissile",enemy) && !AutoOffenseCandidate("magicMissile",enemy),
                "Manual Magic Missile accepts a downed enemy while auto target search still skips them");
            check(ManualTarget("guiding",enemy),"Manual Guiding Bolt accepts a downed enemy");
            check(ManualTarget("bless",ally),"Manual Bless accepts a downed willing ally");
            check(HasteTarget(ally) && ManualTarget("haste",ally) && !ManualTarget("haste",enemy),
                "Haste targets a willing downed ally and rejects an enemy");
            var map=Caster.Map;
            var near=ally.Position;
            var effect=SpellBursts.PrayerAt(ally);
            check(effect.Map==map && effect.Position==ally.DrawPos,"Prayer impact snapshots the beneficiary’s visible position");
            int sounds=CombatFeedback.SoundSequence;
            effect.Play("sacred",applied:false);
            effect.Play("sacred",audible:false);
            check(CombatFeedback.SoundSequence==sounds+1,"A blocked prayer and a silent twin emit one release sound");
            allyComp.cloakEnd=PowerTick+60;
            check(SpellBursts.PrayerAt(ally).Map==null,"A concealed recipient leaves no impact marker");
            allyComp.cloakEnd=0;
            var far=GenRadial.RadialCellsAround(Caster.Position,30,false).First(c=>c.InBounds(map) && !c.Fogged(map) &&
                c.Standable(map) && c.GetFirstPawn(map)==null && !c.InHorDistOf(Caster.Position,ManualRange("haste")));
            foreach(var (id,rank) in new[]{("haste",3),("armor",1)}){
                int available=CastSlots(id,rank);
                var command=SpellActions(true,TrayKind.Spells).Single(a=>a.Id==id);
                check(command.Description.Contains(SpellRange(id)) && SpellRange(id).Contains(ManualRange(id).ToString()) &&
                    !command.Description.Contains("RR_FireRange".Translate(ManualRange("bolt")).ToString()),
                    "Beneficial spell range and tray agree without a fire warning "+id);
                check(BeginSpell(id,rank,ally),"Begin ally buff "+id);
                ally.Position=far;
                ally.Notify_Teleported();
                check(!ReleaseSpell() && !CastingSpell && CastSlots(id,rank)==available && Cooldown(id)==0 &&
                    !allyComp.Armored && !allyComp.Hasted && !BeginSpell(id,rank,ally),
                    "Out-of-range ally refunds "+id+" and cannot start another cast");
                ally.Position=near;
                ally.Notify_Teleported();
                check(BeginSpell(id,rank,ally),"Retry ally buff "+id);
                spells.target=null; // missing reference on load
                check(!ReleaseSpell() && !CastingSpell && CastSlots(id,rank)==available && Cooldown(id)==0 &&
                    !Armored && !Hasted && !HasteConcentrationActive,"Lost recipient never redirects "+id+" to caster");
            }
            float before=enemy.health.summaryHealth.SummaryHealthPercent;
            CastStrike("magicMissile",enemy,1,true);
            check(enemy.Dead || enemy.health.summaryHealth.SummaryHealthPercent<before,
                "Manual spell damage resolves against a downed enemy");
            bool hasteStarted=BeginSpell("haste",3,ally,false),hasteReleased=hasteStarted && ReleaseSpell();
            check(hasteReleased && !CastingSpell && allyComp.Hasted && !Hasted &&
                Math.Abs(allyComp.PowerFactor("MoveSpeed")-2f)<.001f && allyComp.spells.hasteSource==Caster,
                "Casting Haste grants the ally, not the caster, the self-haste stat profile");
            check(!FocusFree && FocusName=="Haste" && allyComp.FocusFree && allyComp.FocusName==null &&
                CastProblem("hold",2,automatic:true)=="RR_KeepFocus".Translate().ToString() &&
                spells.hasteUntil-PowerTick==HasteTicks && Duration("haste")=="20 seconds",
                "Haste on an ally blocks automatic replacement and marks concentration only on the caster");
            allyComp.CheckConcentration(24);
            check(allyComp.Hasted && !FocusFree,"Damage to a beneficiary cannot break the caster’s Haste");
            check(!HasteTarget(ally) && !BeginSpell("haste",3,ally,false),"Haste cannot stack on an already hasted ally");
            EndConcentration();
            check(!allyComp.Hasted && Math.Abs(allyComp.PowerFactor("MoveSpeed")-1f)<.001f,
                "Ending the caster’s concentration ends Haste on the ally");
            spells.hasteUntil=PowerTick+HasteTicks+360;
            check(!allyComp.Hasted,"A later concentration deadline cannot revive a stale Haste grant");
            EndConcentration();
            check(FormCandidate("poly",ally) && ManualTarget("poly",ally),
                "Polymorph accepts a downed willing ally as a valid body");
            allyComp.build=null;allyComp.Invalidate();
            check(ArmorTarget(ally) && BeginSpell("armor",1,ally,false) && ReleaseSpell() && allyComp.Armored && !Armored,
                "Mage Armor protects a willing non-classed ally, not only the caster");
            allyComp.build=OriginComp.AdventurerDraft(PathClass.Fighter,5,false,Enumerable.Repeat(10,6).ToArray());allyComp.Invalidate();

            var wallDef=ThingDef.Named("Wall");
            wall=ThingMaker.MakeThing(wallDef,ThingDefOf.Steel);
            GenSpawn.Spawn(wall,Caster.Position+new IntVec3(0,0,2),Caster.Map);
            wall.SetFaction(Faction.OfPlayer);
            check(GroundTarget("shatter",wall.Position) && GroundTarget("fireball",wall.Position) && SpecialSite("disintegrate","breach",wall.Position),
                "Shatter and Fireball can aim directly at a wall and Disintegrate can breach it");
            check(ManualTarget("bolt",wall),"Fire Bolt accepts a visible building as an object target");
            check(ManualTarget("ray",wall),"Scorching Ray accepts a visible building as an object target");
            Caster.stances.SetStance(new Stance_Mobile());spells.boltReady=0;
            int availableRays=CastSlots("ray",2);
            check(BeginSpell("ray",2,objectTarget:wall,aimCell:wall.Position),"Aim Scorching Ray at the wall");
            spells.objectTarget=null; // lost cross-reference on load, original preview cell remains
            check(!ReleaseSpell() && !CastingSpell && Cooldown("ray")==0 && CastSlots("ray",2)==availableRays,
                "A lost object target cannot turn into a paid ground shot");
            string boltProblem=CastProblem("bolt",0);
            bool boltStarted=BeginSpell("bolt",0,objectTarget:wall);
            check(boltStarted && spells.objectTarget==wall,"Fire Bolt persists the building target through warmup · started "+boltStarted+" object "+(spells?.objectTarget?.LabelCap??"null")+" problem "+boltProblem);
            CancelCast();
            check(FriendlyBuildingWarning("shatter",wall)==null && FriendlyBuildingWarning("disintegrate",wall)==null &&
                FriendlyBuildingWarning("fireball",wall)==null && FriendlyBuildingWarning("ray",wall)==null,
                "Friendly claimed buildings no longer block or warn manual spell fire");
            int wallHp=wall.HitPoints;
            ReleaseBlast("lightningBolt",3,wall.Position);
            check(!wall.Destroyed && wall.HitPoints<wallHp,"Area damage spells actually damage structures in the blast");
            Pawn enemy2=null;
            for(int attempt=0;attempt<8 && enemy2==null;attempt++){
                var candidate=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,4);
                if(candidate.GetStatValue(StatDefOf.PsychicSensitivity)>0 && candidate.GetComp<OriginComp>()!=null)enemy2=candidate;
                else candidate.Destroy();
            }
            if(enemy2==null)throw new Exception("Targeting probe could not generate a psychically sensitive pirate");
            enemy2.health.AddHediff(HediffDefOf.Anesthetic);
            check(!ManualTarget("holdMonster",enemy2),"Physical hold rejects a downed target");
            check(ManualTarget("command",enemy2),"Command can reach a downed target");
            check(ManualTarget("charmPerson",enemy2),"Charm Person can reach a downed target");
            check(ManualTarget("mockery",enemy2),"Damaging control can still execute a downed target");
            check(SpellBalance.Ignites("fireball") && SpellBalance.Ignites("fireStorm") && SpellBalance.Ignites("meteorSwarm") &&
                SpellBalance.Ignites("burningHands") && SpellBalance.Ignites("scorchingSmite") &&
                SpellBalance.Ignites("chainLightning") && SpellBalance.Ignites("callLightning") &&
                SpellBalance.Ignites("lightningBolt") && SpellBalance.Ignites("stormVengeance"),
                "Fire bursts, Searing Smite target and strong lightning remain registered for ignition");
            check(!SpellBalance.Ignites("heatMetal") && !SpellBalance.Ignites("flameBlade") && !SpellBalance.Ignites("shockGrasp") &&
                !SpellBalance.Ignites("lightningArrow") && !SpellBalance.Ignites("produceFlame"),
                "Heat Metal, weak lightning and non-flaming fire magic do not ignite via the spell-hit blanket");
            check(SpellBalance.IgnitesGroundCell("fireball") && SpellBalance.IgnitesGroundCell("lightningBolt") &&
                !SpellBalance.IgnitesGroundCell("scorchingSmite") && !SpellBalance.IgnitesGroundCell("heatMetal"),
                "Searing Smite ignites its target only while actual bursts and strong lightning may seed ground fires");
            wall.SetFaction(Faction.OfPirates);
            check(FriendlyBuildingWarning("mending",ThingMaker.MakeThing(wallDef,ThingDefOf.Steel))==null,
                "Mending remains comfort-build safe with no damage warning");
            int priorArmor=armorUntil;
            bool drafted=Caster.Drafted;
            try{
                Caster.drafter.Drafted=true;
                SetMode("haste",AutoMode.Eager);
                SetMode("armor",AutoMode.Eager);
                foreach(bool automatic in new[]{false,true}){
                    armorUntil=0;
                    spells=new SpellState();
                    Caster.stances.SetStance(new Stance_Mobile());
                    check(BeginSpell("haste",3,automatic:automatic) && spells.target==Caster && ReleaseSpell() && Hasted,
                        "Haste preserves explicit self recipient, automatic="+automatic);
                    EndConcentration();
                    check(BeginSpell("armor",1,automatic:automatic) && spells.target==Caster && ReleaseSpell() && Armored,
                        "Mage Armor preserves explicit self recipient, automatic="+automatic);
                }
            }finally{armorUntil=priorArmor;Caster.drafter.Drafted=drafted;}
        }finally{
            (build,usedCharges,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation)=saved;
            if(wall!=null && !wall.Destroyed)wall.Destroy();
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
            Caster.stances.SetStance(stance);
            ResetPreparation();Invalidate();
        }
    }

    internal void ProbeDuplicateAuto(Action<bool,string> check){
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfAncientsHostile,map.Tile);
        var saved=policies;int previousMark=markUntil;
        try{
            GenSpawn.Spawn(enemy,cell,map);
            policies=new();markUntil=0;
            SetMode("parry",AutoMode.Balanced);
            SetMode("magicalSilence",AutoMode.Eager);
            check(AutoAttackChoices()==(false,false,false),"Martial and counter toggles require no offensive target scan");
            for(int rank=2;rank<=9;rank++){
                var id=CastId("ray",rank);
                SetMode(id,AutoMode.Eager);
                check(id==(rank==2?"ray":"ray"+rank) && AutoAttackChoices()==(false,false,true),"Ray autocast policy "+rank);
                policies.Remove(id);
            }
            SetMode("armor",AutoMode.Eager);
            SetMode("mirror",AutoMode.Cautious);
            check(AutoAttackChoices()==(true,true,false),"Basic and defensive policies share a target");
            policies.Clear();
            SetMode("hold",AutoMode.Eager);SetMode("chill",AutoMode.Eager);
            check(AutoAttackChoices()==(true,false,false),"Offense policies update immediately");
            foreach(string id in new[]{"flare","sun"}){
                int radius=PrayerRadius(id);
                check(EnoughPrayerEnemies(enemy,radius,2)==(PrayerEnemies(enemy,radius).Length>=2),
                    "Autocast target count matches full prayer area "+id);
            }
            check(AutoOffenseCandidate("hold",enemy),"Hold Person eligible for autocast on a free humanoid");
            enemy.stances.stunner.StunFor(300,Caster);
            check(!AutoOffenseCandidate("hold",enemy),"Auto skips Hold Person on an already incapacitated target");
            var foe=enemy.GetComp<OriginComp>();
            foe.chillEnd=0;
            check(AutoOffenseCandidate("chill",enemy),"Chill Touch eligible for autocast when healing block is inactive");
            foe.chillEnd=PowerTick+300;
            check(!AutoOffenseCandidate("chill",enemy),"Auto skips Chill Touch while its healing block is already active");
            foe.chillEnd=0;
            if(LanguageDatabase.activeLanguage.folderName.StartsWith("ChineseSimplified")){
                check(DisplayText.Get("Extra Attack")=="额外攻击" && DisplayText.Get("Extra Attack ×2")=="额外攻击 ×2" &&
                    DisplayText.Get("Extra Attack ×3")=="额外攻击 ×3" && DisplayText.Get("Extra Attack ×4")=="额外攻击 ×4",
                    "All Extra Attack progression labels are Simplified Chinese");
                check(DisplayText.Get("Gain self haste for 6 seconds: move and work twice as fast, aim faster and recover from melee and ranged attacks twice as fast. Does not interrupt an action already in progress.").StartsWith("获得持续6秒的自身加速"),
                    "New Action Surge description is Simplified Chinese");
                check(DisplayText.Get("Engaged hostile in combat. Use whenever available.")=="交战中存在敌对目标时，可用即自动使用。",
                    "New Action Surge auto policy is Simplified Chinese");
            }
        }finally{
            policies=saved;markUntil=previousMark;
            if(enemy.Spawned)enemy.DeSpawn();
        }
    }

    // A separate skirmish avoids borrowing class state or nearby patients from the other
    // probes. Drive the production decision tick, then interleave orders before release.
    void ProbePlayerTactics(Action<bool,string> check){
        var map=Caster.Map;
        var actors=new System.Collections.Generic.List<Pawn>();
        static CellRect Field(IntVec3 c)=>CellRect.CenteredOn(c,25,15);
        var center=GenRadial.RadialCellsAround(Caster.Position,65,false).First(c=>
            c.DistanceToSquared(Caster.Position)>900 && Field(c).All(t=>
                t.InBounds(map) && !t.Fogged(map) && !t.Roofed(map) && !map.areaManager.Home[t] &&
                t.GetFirstPawn(map)==null && t.GetEdifice(map)==null && t.GetZone(map)==null &&
                !t.GetThingList(map).Any(v=>v.def.category==ThingCategory.Item ||
                    v.def.GetCompProperties<CompProperties_Explosive>()!=null)) &&
                CellRect.CenteredOn(c,11,3).All(t=>t.Standable(map)));
        IntVec3 Cell(int x,int z=0)=>center+new IntVec3(x-3,0,z);
        void ClearTestHome(){
            foreach(var t in Field(center))map.areaManager.Home[t]=false;
        }
        Pawn Spawn(int x,int z,bool hostile=false){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(hostile?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                hostile?Faction.OfAncientsHostile:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            p.equipment.DestroyAllEquipment();
            p.apparel.DestroyAll();
            GenSpawn.Spawn(p,Cell(x,z),map);
            actors.Add(p);
            return p;
        }
        OriginComp Draft(Pawn pawn,PathClass path,string branch){
            var hero=pawn.GetComp<OriginComp>();
            hero.build=AdventurerDraft(path,12,path==PathClass.Wizard,Enumerable.Repeat(10,6).ToArray(),branch);
            if(hero.build==null)throw new Exception("Player tactics draft failed "+path);
            hero.Invalidate();
            pawn.drafter.Drafted=true;
            pawn.drafter.FireAtWill=true;
            return hero;
        }
        bool homeBefore=Find.PlaySettings.autoHomeArea;
        Find.PlaySettings.autoHomeArea=false;
        Rand.PushState(8271);
        try{
            var wizard=Spawn(0,0);
            var c=Draft(wizard,PathClass.Wizard,"Evocation");
            var fighter=Spawn(-2,0);
            var ally=Draft(fighter,PathClass.Fighter,"Psi Warrior");
            Pawn FearTarget(int z){
                // Pirate generation can roll Psychically Deaf or an immune xenotype.
                for(int i=0;i<8;i++){
                    var p=Spawn(7,z,true);
                    if(p.GetComp<OriginComp>().CanInfluence(true))return p;
                    p.DeSpawn();
                }
                throw new Exception("No eligible Fear target generated");
            }
            var enemy=FearTarget(0);
            FearTarget(1);
            string[] ids={"armor","haste","mirror","blur","greaterInvis","magicMissile","fireball","fear","hypnoticPattern","laughter","fireShield"};
            c.ProbeLoadout(ids);
            var available=c.Actions().Where(a=>a.CanAuto).Select(a=>a.Id).ToList();
            foreach(string id in ids)check(c.Prepared(id) && available.Contains(id),"Prepared with auto controls "+id);
            bool Poll(string id,AutoMode mode=AutoMode.Eager){
                // No world ticks elapse between these independent decisions.
                c.nextSpellCheck=c.nextPlayerGuard=0;
                c.SetMode(id,mode);
                c.TickSpells(1);
                if(!c.CastingSpell)return false;
                if(c.spells.cast!=id || !c.spells.automatic || c.spells.adventurerCast)
                    throw new Exception("Unexpected automatic decision "+c.spells.cast+" expected "+id);
                return true;
            }
            string AreaDiagnostic(string id){
                var aim=enemy.Position;
                var cells=Blast(id)?c.BlastCells(id,aim):c.ControlCells(id,aim,map);
                var things=cells.SelectMany(cell=>cell.GetThingList(map)).Where(t=>t is not Plant)
                    .Select(t=>t.def.defName+(t is Pawn p?" foe="+c.TeamAreaFoe(p,true):""));
                return $"aim={aim}, slot={c.SlotsLeft(3)}, focus={c.FocusFree}, engaged={c.EngagedTarget()==enemy}, "+
                    $"problem={c.CastProblem(id,3,automatic:true)}, safe={c.SafeAutoArea(id,aim)}, "+
                    $"roof={cells.Count(t=>t.Roofed(map))}, home={cells.Count(t=>map.areaManager.Home[t])}, "+
                    $"stockpile={cells.Count(t=>t.GetZone(map) is Zone_Stockpile)}, occupants={string.Join(",",things)}";
            }
            check(!Poll("magicMissile"),"A nearby hostile alone does not engage a player caster");
            wizard.mindState.enemyTarget=enemy;
            int first=c.SlotsLeft(1);
            check(Poll("laughter") && c.spells.target==enemy,"Auto chooses control against an engaged enemy");
            c.SetMode("laughter",AutoMode.Off);
            check(Poll("fireShield") && c.spells.target==wizard,"Auto protects self against an engaged enemy");
            c.SetMode("fireShield",AutoMode.Off);
            check(Poll("magicMissile") && c.spells.target==enemy && c.SlotsLeft(1)==first-1,
                "Single-target auto follows the engaged enemy and reserves a slot during warmup");
            c.PersonalPaused=true;
            check(!c.CastingSpell && c.SlotsLeft(1)==first && c.Mode("magicMissile")==AutoMode.Eager,
                "Pause interrupts auto, keeps policy and returns the pending slot");
            c.PersonalPaused=false;
            check(Poll("magicMissile"),"Unpausing restores the automatic attack");
            c.SetMode("magicMissile",AutoMode.Off);
            check(!c.CastingSpell && c.SlotsLeft(1)==first,"Turning off a pending attack cancels it without payment");
            check(Poll("armor") && c.spells.target==wizard && c.ReleaseSpell() && c.Armored && c.SlotsLeft(1)==first-1,
                "Player auto Mage Armor spends one slot on self");
            c.Ledger.armorReady=0;
            check(!Poll("armor"),"Mage Armor does not renew an intact ward after cooldown");
            c.SetMode("armor",AutoMode.Off);
            int third=c.SlotsLeft(3);
            foreach(string id in new[]{"fireball","fear","hypnoticPattern"}){
                check(!Poll(id,AutoMode.Balanced),"Balanced declines a two-person group "+id);
                bool began=Poll(id);
                check(began,"Eager accepts a safe two-person group "+id+(began?"":" "+AreaDiagnostic(id)));
                // The new occupant enters both the cone and the blast *after* selection.
                fighter.Position=Cell(6);
                check(!c.ReleaseSpell() && !c.CastingSpell && c.SlotsLeft(3)==third,
                    "Friendly entering the impact area cancels without cost "+id);
                check(!Poll(id),"Do not start with a friendly in the area "+id);
                fighter.Position=Cell(-2);
                c.SetMode(id,AutoMode.Off);
            }
            var neutral=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"),null,map.Tile);
            GenSpawn.Spawn(neutral,Cell(6),map);
            actors.Add(neutral);
            check(!neutral.HostileTo(wizard) && !Poll("fireball"),"Neutral animals also prevent automated area fire");
            neutral.DeSpawn();
            var goods=GenSpawn.Spawn(ThingDefOf.Steel,Cell(6),map);
            try{check(!Poll("fireball"),"Player area magic protects loose items");}
            finally{if(goods.Spawned)goods.Destroy();}
            map.areaManager.Home[Cell(6)]=true;
            try{check(!Poll("fireball"),"Ignition veto protects a home tile even without an item");}
            finally{map.areaManager.Home[Cell(6)]=false;}
            var stock=new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,map.zoneManager);
            map.zoneManager.RegisterZone(stock);
            try{
                stock.AddCell(Cell(6));
                // Stockpiles mark surrounding cells as Home too. Clear the test
                // area (empty on entry) so this check isolates the zone itself.
                ClearTestHome();
                check(Cell(6).GetZone(map)==stock && !c.BlastCells("fireball",enemy.Position).Any(t=>map.areaManager.Home[t]) &&
                    !Poll("fireball"),"An empty stockpile outside Home also blocks Fireball");
            }finally{stock.Delete();ClearTestHome();}
            c.SetMode("fireball",AutoMode.Off);
            for(int i=1;i<third;i++)c.PaySlot(3);
            c.SetReserve("haste",true);
            check(c.SlotsLeft(3)==1 && !Poll("haste"),"Keep the final Haste slot in reserve");
            c.SetReserve("haste",false);
            check(Poll("haste") && c.spells.target==fighter,"Reserve released for a martial partner");
            fighter.drafter.Drafted=false;
            check(!c.ReleaseSpell() && !c.CastingSpell && c.SlotsLeft(3)==1 && !ally.Hasted && !c.Hasted,
                "Undrafting Haste's recipient cancels the warmup without spending or redirecting");
            fighter.drafter.Drafted=true;
            check(Poll("haste") && c.spells.target==fighter && c.ReleaseSpell() &&
                ally.Hasted && c.HasteConcentrationActive,"Haste prefers the drafted martial ally and starts concentration");
            c.SetMode("haste",AutoMode.Off);
            foreach(string id in new[]{"blur","greaterInvis"}){
                check(!Poll(id) && ally.Hasted,"Auto protects existing concentration from "+id);
                c.SetMode(id,AutoMode.Off);
            }
            check(Poll("mirror") && c.ReleaseSpell() && c.images>0 && ally.Hasted,
                "Mirror Image can defend without breaking allied Haste");
            c.SetMode("mirror",AutoMode.Off);
            c.EndConcentration();
            check(!Poll("blur"),"Blur waits while Mirror Image is still active");
            c.images=0;
            foreach(string id in new[]{"blur","greaterInvis"}){
                check(Poll(id) && c.spells.target==wizard,"Auto cover eligible without images or concentration "+id);
                c.SetMode(id,AutoMode.Off);
            }
            var cleric=Spawn(0,1);
            var support=Draft(cleric,PathClass.Cleric,"Life");
            support.ProbeLoadout("bless","massWord");
            cleric.mindState.enemyTarget=enemy;
            wizard.drafter.Drafted=false;
            var focus=StockTestMetal(ThingDefOf.Silver,SilverCost("bless"));
            var storage=focus.Position.GetZone(map);
            try{support.ProbePartySpells(check,ally,c);}
            finally{
                if(focus.Spawned)focus.Destroy();
                storage?.Delete();
                ClearTestHome();
            }
            cleric.DeSpawn();
            wizard.drafter.Drafted=true;
            wizard.mindState.enemyTarget=enemy;
            // A clean release should still be possible when nobody crosses the cone.
            c.spells=new SpellState();
            check(Poll("fear") && c.ReleaseSpell() && c.SlotsLeft(3)==third-1,
                "Safe Fear cone releases and charges one slot regardless of saves");
            c.EndConcentration();
            ClearTestHome();
            bool ready=Poll("fireball");
            check(ready,"Fireball is eligible after clearing protected cells"+(ready?"":" "+AreaDiagnostic("fireball")));
            check(c.ReleaseSpell() && c.SlotsLeft(3)==third-2,"Safe Fireball releases and charges one slot");
        }finally{
            Find.PlaySettings.autoHomeArea=homeBefore;
            foreach(var p in actors){
                if(p.Spawned)p.DeSpawn();
                else if(p.Corpse?.Spawned==true)p.Corpse.Destroy();
            }
            Rand.PopState();
        }
    }

    void ProbePartySpells(Action<bool,string> check,OriginComp fighter,OriginComp wizard){
        bool Poll(){
            nextTriage=nextSpellCheck=nextPlayerGuard=0;
            TickSpells(1);
            return CastingSpell;
        }
        static void Bruise(Pawn p){
            var hit=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"),p,p.RaceProps.body.corePart);
            hit.Severity=4;
            p.health.AddHediff(hit);
        }
        foreach(var id in new[]{"bless","massWord"})
            check(Prepared(id) && Mode(id)==AutoMode.Off && Actions().Any(a=>a.Id==id && a.CanAuto),
                "Cleric can opt in to "+id);
        check(MaterialProblem("bless")==null && !Poll(),"Bless remains manual by default with a reachable focus");
        int first=SlotsLeft(1);
        SetMode("bless",AutoMode.Eager);
        check(Poll() && spells.automatic && spells.cast=="bless" && spells.target==Caster,"Auto Bless centers on the engaged Cleric");
        fighter.Caster.drafter.Drafted=false;
        check(!ReleaseSpell() && SlotsLeft(1)==first && BlessBonus==0 && !Poll(),
            "Undrafting the only partner cancels Bless without payment or retry");
        fighter.Caster.drafter.Drafted=true;
        check(Poll() && spells.cast=="bless" && ReleaseSpell() && BlessBonus>0 && fighter.BlessBonus>0 && SlotsLeft(1)==first-1,
            "Bless applies to the party for one slot");
        SetMode("bless",AutoMode.Off);
        wizard.Caster.drafter.Drafted=true;
        Bruise(fighter.Caster);
        int third=SlotsLeft(3);
        SetMode("massWord",AutoMode.Eager);
        check(!Poll() && SlotsLeft(3)==third,"Mass Healing Word saves its slot for a group");
        SetMode("massWord",AutoMode.Off);
        Bruise(wizard.Caster);
        check(!Poll() && SlotsLeft(3)==third,"Two injured allies do not trigger disabled Mass Healing Word");
        SetMode("massWord",AutoMode.Eager);
        check(Poll() && spells.automatic && spells.cast=="massWord","Eager starts a group heal");
        var other=spells.target==fighter.Caster?wizard.Caster:fighter.Caster;
        other.health.RemoveHediff(WorstWound(other));
        check(!ReleaseSpell() && SlotsLeft(3)==third,"Healing the second patient during warmup preserves the group slot");
        Bruise(other);
        check(Poll() && spells.automatic && spells.cast=="massWord" && ReleaseSpell() &&
            SlotsLeft(3)==third-1 && WorstWound(fighter.Caster)==null && WorstWound(wizard.Caster)==null,
            "Auto Mass Healing Word heals both nearby patients for one slot");
    }

    internal void ProbeAutoSpells(Action<bool,string> check)
    {
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfAncientsHostile,map.Tile);
        var saved=policies;
        int previousMark=markUntil;
        try{
            policies=new();
            GenSpawn.Spawn(enemy,cell,map);
            foreach(string id in OffensiveOrder){
                check(DivineIndex(id)>=0 && AutomaticPrayer(id),"Auto spell entry "+id);
                check(!DivineTarget(id,enemy,true),"No default auto "+id);
                SetMode(id,AutoMode.Eager);
                check(!DivineTarget(id,Caster,true),"Reject self "+id);
            }
            check(!AutomaticPrayer("food") && !AutomaticPrayer("cloudkill") && !AutomaticPrayer("strike"),
                "Utility and hazardous areas stay manual");
            check(DivineTarget("hold",enemy,true),$"Hold Person targets hostile humanoid (offense {OffensiveCandidate(enemy)}, person {enemy.GetComp<OriginComp>()?.IsPerson}, focus {FocusFree}, stunned {enemy.stances.stunner.Stunned}, range {InCastPosition("hold",enemy)}, mode {Mode("hold")}, hostile {enemy.HostileTo(Caster)}, factions {enemy.Faction?.Name}/{Caster.Faction?.Name}, down {enemy.Downed}, hidden {enemy.IsPsychologicallyInvisible()}/{Caster.IsPsychologicallyInvisible()})");
            markUntil=PowerTick+600;
            check(!DivineTarget("hold",enemy,true) && DivineTarget("hold",enemy,false),"Auto preserves concentration");
            check(!DivineTarget("silence",enemy,true),"Skip idle enemy");
            var foe=enemy.GetComp<OriginComp>();
            foe.CastBoon("greaterInvis",enemy,4);
            check(!AutoTarget(enemy) && !ManualTarget("bolt",enemy) && !OffensiveCandidate(enemy),"Concealment blocks direct spells");
            (utilityEffects??=new())["trueSeeing"]=PowerTick+600;
            check(AutoTarget(enemy) && ManualTarget("bolt",enemy),"Truesight overrides concealment");
            utilityEffects.Remove("trueSeeing");
            foe.EndBoonFocus();
            foe.spells=new SpellState{cast="ray",target=Caster};
            check(!DivineTarget("silence",enemy,true),"Preserve focus before Silence");
            markUntil=0;
            check(DivineTarget("silence",enemy,true)==!InSilence(Caster.Map,enemy.Position,Caster.Position),"Silence verbal casting from outside the sphere");
            foe.guideEnd=PowerTick+600;
            check(!DivineTarget("guiding",enemy,true),"Preserve unconsumed guiding mark");
            foe.guideEnd=0;
            foe.spells=new SpellState();
            markUntil=0;
            enemy.stances.stunner.StunFor(300,Caster);
            check(foe.Controlled(Condition.Incapacitated) && !enemy.Downed,"Stunned enemy remains a standing spell target");
            check(!DivineTarget("hold",enemy,true) && DivineTarget("hold",enemy,false),
                "Auto skips Hold Person on an already incapacitated target; manual refresh remains available");
            enemy.stances.stunner.StopStun();
            foe.chillEnd=0;
            check(DivineTarget("chill",enemy,true),"Chill Touch eligible when its healing block is inactive");
            foe.chillEnd=PowerTick+300;
            check(!AutoOffenseCandidate("chill",enemy) && DivineTarget("chill",enemy,false),
                "Auto skips Chill Touch while healing block is active; manual refresh remains available");
            foe.chillEnd=0;
            // War Caster actually hits the target. A lethal or disabling hit
            // must not change any of the standing-target eligibility checks.
            ProbeSharedReaction(check,enemy,foe);
        }finally{
            policies=saved;
            markUntil=previousMark;
            if(enemy.Spawned)enemy.DeSpawn();
            else if(enemy.Corpse?.Spawned==true)enemy.Corpse.Destroy();
        }
        if(GenCommandLine.CommandLineArgPassed("rrcooldowns"))ProbePlayerTactics(check);
    }
}
