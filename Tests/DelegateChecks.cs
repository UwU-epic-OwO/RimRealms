using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class GameProbe
{
    void CheckDelegation(){
        if(!GenCommandLine.CommandLineArgPassed("rrdelegate") || Current.ProgramState!=ProgramState.Playing)return;
        Find.TickManager.Pause();
        string dir=GenFilePaths.SaveDataFolderPath;
        void Report(string line)=>File.AppendAllText(Path.Combine(dir,"delegate.txt"),line+"\n");
        void Check(bool ok,string line){if(!ok)throw new Exception(line);Report("OK "+line);}
        try{
            if(++frames==12){
                var pawns=Find.CurrentMap.mapPawns.FreeColonistsSpawned;
                bool load=GenCommandLine.CommandLineArgPassed("rrdelegateload");
                var actor=pawns.First(p=>p.drafter!=null && p.Awake() && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent) &&
                    (!load || p.GetComp<OriginComp>() is OriginComp a && a.Active && a.Build.Rank(PathClass.Wizard)>0)).GetComp<OriginComp>();
                Check("RR_Delegate1".Translate().ToString()==(GenCommandLine.CommandLineArgPassed("rrchinese")?"保守":"Conservative"),"Selected language");
                actor.CheckDelegate(load,Check);
            }
            if(frames==23)ScreenCapture.CaptureScreenshot(Path.Combine(dir,"Delegate.png"));
            if(frames==27 || frames==37){
                Find.WindowStack.WindowOfType<ChoiceMenu>()?.Close(false);
                OriginComp.ShowDelegateOptions(frames==27);
            }
            if(frames==33 || frames==43)ScreenCapture.CaptureScreenshot(Path.Combine(dir,frames==33?"Movement.png":"Priority.png"));
            if(frames==48){
                if(!GenCommandLine.CommandLineArgPassed("rrdelegateload"))GameDataSaveLoader.SaveGame("DelegateSave");
                foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error))Report("Engine error "+msg.text);
                Report("PASS");
                Application.Quit();
            }
        }catch(Exception e){Report("FAIL "+e);Application.Quit();}
    }
}

public sealed partial class OriginComp
{
    internal static void ShowDelegateOptions(bool movement)=>DelegateOptions(DelegateActors(),movement);
    internal void CheckDelegate(bool load,Action<bool,string> check){
        if(load){
            if(GenCommandLine.CommandLineArgPassed("rrstep")){
                check(Delegated && delegateMovement==4 && delegatePriority==1 && OwnStep &&
                    delegateMap==Caster.Map.uniqueID && InsidePost(Caster.CurJob.targetA.Cell),"Reload in-flight step and post");
                PersonalPaused=true;
                check(OwnStep && !AutoPaused,"Personal pause leaves the restored step intact");
                SetDelegate(0);
                check(!OwnStep && Caster.CurJobDef!=JobDefOf.Goto,"Off cancels the restored step");
                SetDelegate(2);
                Find.Selector.ClearSelection();
                Find.Selector.Select(Caster);
                DelegateButton().action();
                return;
            }
            if(!GenCommandLine.CommandLineArgPassed("rrlegacydelegate"))
                check(PersonalPaused && !AutoPaused,"Personal pause survives reload without pausing Delegate");
            check(Delegated && delegateLevel==2 && StoredMode("bolt")==AutoMode.Off &&
                StoredMode("armor")==AutoMode.Cautious && !StoredReserve("armor"),"Reload restores budget and separate personal settings");
            bool legacy=GenCommandLine.CommandLineArgPassed("rrlegacydelegate");
            check(delegateMovement==(legacy?0:8) && delegatePriority==(legacy?0:3),"Reload independent movement and target choices");
            Find.Selector.ClearSelection();
            Find.Selector.Select(Caster);
            DelegateButton().action();
            return;
        }
        var p=Caster;
        p.jobs.StopAll();
        p.pather.StopDead();
        p.drafter.Drafted=true;
        p.stances.SetStance(new Stance_Mobile());
        p.equipment.DropAllEquipment(p.Position,false);
        build=new Progression();
        check(build.Take(PathClass.Wizard,"Scholarship",""),"Create a wizard");
        spells=new SpellState();
        policies=null;
        Invalidate();
        check(!Delegated && Mode("bolt")==AutoMode.Off,"Opt in only");
        SetDelegate(1);
        check(Mode("bolt")==AutoMode.Eager && Mode("armor")==AutoMode.Off,"Conservative permits free spell only");
        SetDelegate(2);
        check(!Auto("armor",1,true) && Auto("armor",1,false),"Neutral saves last use");
        SetDelegate(3);
        check(Auto("armor",1,true) && Mode("ray9")==AutoMode.Off && Mode("bless")==AutoMode.Off,"Aggressive permits last use without buying components or upcasting");
        SetDelegate(1);
        var map=p.Map;
        var cell=GenRadial.RadialCellsAround(p.Position,9,false).Reverse().First(c=>SafeCell(c) &&
            c.GetFirstPawn(map)==null && GenSight.LineOfSight(p.Position,c,map,true));
        var animal=PawnGenerator.GeneratePawn(PawnKindDef.Named("Muffalo"),null,map.Tile);
        GenSpawn.Spawn(animal,cell,map);
        check(!DelegateEnemy(animal),"Leave peaceful wildlife alone");
        animal.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Manhunter,forceWake:true);
        check(DelegateEnemy(animal),"Recognize hostile animal");
        animal.DeSpawn();
        var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(foe,cell,map);
        foe.stances.stunner.StunFor(600,p);
        var gun=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle"));
        p.equipment.AddEquipment(gun);
        if(ArtificerReload.Magazine(gun) is object mag){
            var type=mag.GetType();
            type.GetProperty("CurMagCount").SetValue(mag,type.GetProperty("MagSize").GetValue(mag));
        }
        foe.GetComp<OriginComp>().GrantTemp(500,"Range",PowerTick+900);
        nextDelegateScan=0;
        check(DelegateTarget()==foe && SafeShot(foe,false),"Acquire visible raider without prior attack");
        PersonalPaused=true;
        check(PersonalPaused && !AutoPaused && CanAutomate,"Delegate ignores personal pause");
        SetDelegate(0);
        TickSpells(1);
        check(!CastingSpell && AutoPaused,"Personal pause still stops ordinary Auto");
        SetDelegate(1);
        check(PersonalPaused && !AutoPaused,"Starting Delegate preserves pause");
        var start=p.Position;
        bool changed=false;
        for(int t=0;t<600 && !Released;t++){
            Find.TickManager.DoSingleTick();
            if(changed || !CastingSpell)continue;
            changed=true;
            PersonalPaused=false;
            PersonalPaused=true;
            SetMode(spells.cast,AutoMode.Off);
            check(CastingSpell && !AutoPaused,"Auto edits leave delegated warmup intact");
        }
        check(changed,"Observed delegated warmup");
        check(Released && p.Position==start && policies==null,"Fire at raider without any policy and hold position "+WeaveStatus);
        // A live projectile and combat log still refer to the target at save time.
        foe.Position=GenRadial.RadialCellsAround(p.Position,32,false).Reverse()
            .First(c=>c.DistanceToSquared(p.Position)>625 && c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map)==null);
        foe.Notify_Teleported();
        check(DelegateTarget()==null,"Drop lost enemy");
        SetMode("armor",AutoMode.Cautious);
        SetReserve("armor",false);
        SetDelegate(2);
        check(Mode("armor")==AutoMode.Balanced && Reserve("armor"),"Temporary settings override personal preferences");
        SetDelegate(0);
        check(AutoPaused && Mode("armor")==AutoMode.Cautious && !Reserve("armor") && Mode("bolt")==AutoMode.Off,"Off restores personal rules");
        SetDelegate(2);
        p.drafter.Drafted=false;
        check(!Delegated && Mode("bolt")==AutoMode.Off,"Undraft suspends");
        p.drafter.Drafted=true;
        Find.Selector.ClearSelection();
        Find.Selector.Select(p);
        var other=map.mapPawns.FreeColonistsSpawned.First(q=>q!=p && q.Awake() && !q.Downed && q.drafter!=null && !q.WorkTagIsDisabled(WorkTags.Violent));
        var buddy=other.GetComp<OriginComp>();
        buddy.build=AdventurerDraft(PathClass.Fighter,2,false,Enumerable.Repeat(10,6).ToArray());
        buddy.Invalidate();
        other.drafter.Drafted=true;
        Find.Selector.Select(other);
        check(DelegateActors().Length==2 && DelegateButton().defaultLabel.Contains("RR_DelegateMixed".Translate().ToString()),"Mixed selection");
        foreach(var actor in DelegateActors())actor.SetDelegate(2);
        check(buddy.Delegated && buddy.delegateLevel==2,"Group budget applies to both defenders");
        check(delegateMovement==0 && delegatePriority==0,"Existing delegation holds by default");
        if(GenCommandLine.CommandLineArgPassed("rrtactics"))buddy.CheckMovement(foe,this,check);
        buddy.SetDelegate(0);
        other.drafter.Drafted=false;
        SetMovement(8);
        SetPriority(3);
        Find.Selector.ClearSelection();
        Find.Selector.Select(p);
        var button=DelegateButton();
        check(button.defaultLabel.Contains(DelegateLabel(2)) && !button.defaultLabel.Contains("RR_"),button.defaultLabel);
        button.action();
    }

    void CheckMovement(Pawn foe,OriginComp wizard,Action<bool,string> check){
        var p=Caster;
        var map=p.Map;
        p.equipment.DropAllEquipment(p.Position,false);
        var east=IntVec3.East;
        var post=GenRadial.RadialCellsAround(p.Position,50,true).First(c=>
            Enumerable.Range(-3,16).All(i=>SafeCell(c+east*i) && SafeCell(c+east*i+IntVec3.North) && SafeCell(c+east*i+IntVec3.South)));
        void Place(Pawn who,IntVec3 cell){
            who.jobs.StopAll();
            who.Position=cell;
            who.Notify_Teleported();
            who.stances.SetStance(new Stance_Mobile());
        }
        void Run(int ticks){
            for(int t=0;t<ticks;t++){
                Find.TickManager.DoSingleTick();
                if(delegateMovement==4 && !p.Position.InHorDistOf(post,4))throw new Exception("Escaped post "+p.Position);
            }
        }
        Place(p,post);
        wizard.SetDelegate(0);
        wizard.PersonalPaused=true;
        wizard.Caster.drafter.FireAtWill=false;
        Place(foe,post+east*10);
        foe.stances.stunner.StunFor(2000,p);
        var near=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(near,post+east*3,map);
        // No ticks until despawn. A stun here would leave a battle log reference in the save.
        SetPriority(1);
        check(DelegateTarget()==near,"Nearest threat");
        var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,foe,foe.RaceProps.body.corePart);
        wound.Severity=8;
        foe.health.AddHediff(wound);
        SetPriority(3);
        check(DelegateTarget()==foe,"Choose a wounded target over the nearer one");
        SetPriority(2);
        check(DelegateTarget()==near,"Close threat over a wounded bystander");
        near.DeSpawn();
        SetPriority(0);
        SetMovement(4);
        Run(180);
        check(p.Position==post+east*4,"Close to the four-cell boundary "+p.Position+" from "+post+" job "+p.CurJobDef);
        Place(foe,GenRadial.RadialCellsAround(post,34,false).Reverse().First(c=>c.DistanceToSquared(post)>900 && SafeCell(c)));
        Run(200);
        check(p.Position==post,"Return when contact ends");
        Place(foe,post+east*10);
        SetMovement(-1);
        SetPriority(1);
        for(int t=0;t<60 && !OwnStep;t++)Run(1);
        check(OwnStep,"Free engagement starts a native move");
        PersonalPaused=true;
        check(OwnStep && !AutoPaused,"Personal pause cannot interrupt delegated movement");
        SetDelegate(0);
        check(!OwnStep && p.CurJobDef!=JobDefOf.Goto,"Off cancels only the delegate step");
        SetDelegate(2);
        for(int t=0;t<60 && !OwnStep;t++)Run(1);
        check(OwnStep,"Resume moving");
        var manual=JobMaker.MakeJob(JobDefOf.Goto,post-east*2);
        check(p.jobs.TryTakeOrderedJob(manual,requestQueueing:false),"Player can take over");
        PersonalPaused=true;
        check(p.CurJob==manual,"Pause preserves player move");
        PersonalPaused=false;
        Run(80);
        check(p.Position==post-east*2 || delegatePost==post-east*2,"Player move resets post");
        Run(280);
        string Status()=>p.Position+" vs "+foe.Position+" job="+p.CurJobDef+" step="+OwnStep+
            " target="+(DelegateTarget()==foe)+" valid="+DelegateEnemy(foe)+" health="+foe.health.summaryHealth.SummaryHealthPercent+
            " moving="+p.pather.Moving+" drafted="+p.Drafted+" safe="+SafeCell(p.Position+east);
        if(!p.Position.AdjacentTo8WayOrInside(foe.Position)){
            check(OwnStep && p.pather.Moving && DelegateTarget()==foe,"Still pursuing after 280 ticks "+Status());
            for(int t=0;t<300 && !p.Position.AdjacentTo8WayOrInside(foe.Position);t++)Run(1);
        }
        check(p.Position.AdjacentTo8WayOrInside(foe.Position),"Pursue to melee reach "+Status());
        SetDelegate(0);
        Place(p,post-east*2);
        Place(foe,post+east*3);
        Place(wizard.Caster,post);
        wizard.SetMovement(4);
        wizard.SetDelegate(1);
        wizard.SetPriority(1);
        check(wizard.PreferShot(foe,wizard.Caster.equipment.PrimaryEq.PrimaryVerb),"Prefer the clear rifle shot");
        wizard.Caster.drafter.FireAtWill=true;
        wizard.Caster.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait_Combat),JobCondition.InterruptForced);
        wizard.TickDelegate();
        check(wizard.OwnStep && wizard.Caster.CurJob.targetA.Cell.DistanceTo(foe.Position)>3,"Retreat from a close enemy");
        if(GenCommandLine.CommandLineArgPassed("rrstep"))GameDataSaveLoader.SaveGame("DelegateStep");
        wizard.SetMovement(0);
        check(!wizard.OwnStep,"Hold cancels movement");
        wizard.SetDelegate(0);
        wizard.PersonalPaused=true;
        wizard.Caster.drafter.FireAtWill=false;
        Place(wizard.Caster,foe.Position+IntVec3.North);
        Place(p,post);
        void Role(PathClass role){
            build=AdventurerDraft(role,3,false,Enumerable.Repeat(12,6).ToArray());
            spells=new SpellState();
            Invalidate();
            SetDelegate(3);
            SetMovement(8);
            SetPriority(1);
            p.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait_Combat),JobCondition.InterruptForced);
        }
        Place(wizard.Caster,post+east);
        Role(PathClass.Fighter);
        TickDelegate();
        check(OwnStep && p.CurJob.targetA.Cell.DistanceTo(foe.Position)>post.DistanceTo(foe.Position),
            "Melee can step away to pass a blocking ally");
        for(int i=0;i<180 && !p.Position.AdjacentTo8WayOrInside(foe.Position);i++)Run(1);
        check(p.Position.AdjacentTo8WayOrInside(foe.Position),"Melee reached an open attack cell");
        SetDelegate(0);
        Place(p,post);
        Place(wizard.Caster,foe.Position+IntVec3.North);
        Role(PathClass.Rogue);
        TickDelegate();
        check(OwnStep && p.CurJob.targetA.Cell==post+east+IntVec3.South,"Rogue approaches the opposite flank");
        SetDelegate(0);
        Place(p,post);
        Place(wizard.Caster,post+east*7);
        Place(foe,GenRadial.RadialCellsAround(post,34,false).Reverse().First(c=>c.DistanceToSquared(post)>900 && SafeCell(c)));
        Role(PathClass.Cleric);
        check(DelegatePatient(true,out var follow)==wizard.Caster && follow==5,"Cleric follows a drafted ally");
        var bruise=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"),wizard.Caster,wizard.Caster.RaceProps.body.corePart);
        bruise.Severity=6;
        wizard.Caster.health.AddHediff(bruise);
        check(DelegatePatient(false,out follow)==wizard.Caster && follow==Reach("cure"),"Cleric can approach an eligible patient");
        for(int t=0;t<420 && wizard.Caster.health.hediffSet.hediffs.Contains(bruise);t++)Run(1);
        check(!wizard.Caster.health.hediffSet.hediffs.Contains(bruise),"Heal the ally through normal casting");
        SetDelegate(0);
        wizard.Caster.drafter.FireAtWill=true;
        wizard.SetDelegate(2);
    }
}
