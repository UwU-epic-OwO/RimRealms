using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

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
                    (!load || p.GetComp<OriginComp>().Active)).GetComp<OriginComp>();
                actor.CheckDelegate(load,Check);
            }
            if(frames==23)ScreenCapture.CaptureScreenshot(Path.Combine(dir,"Delegate.png"));
            if(frames==28){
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
    internal void CheckDelegate(bool load,Action<bool,string> check){
        if(load){
            check(Delegated && delegateLevel==2 && StoredMode("bolt")==AutoMode.Off &&
                StoredMode("armor")==AutoMode.Cautious && !StoredReserve("armor"),"Reload restores budget and separate personal settings");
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
        AutoPaused=true;
        TickSpells(1);
        check(!CastingSpell,"Pause stops automation");
        SetDelegate(1);
        var start=p.Position;
        for(int t=0;t<600 && !Released;t++)Find.TickManager.DoSingleTick();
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
        check(Mode("armor")==AutoMode.Cautious && !Reserve("armor") && Mode("bolt")==AutoMode.Off,"Off restores personal rules");
        SetDelegate(2);
        p.drafter.Drafted=false;
        check(!Delegated && Mode("bolt")==AutoMode.Off,"Undraft suspends");
        p.drafter.Drafted=true;
        Find.Selector.ClearSelection();
        Find.Selector.Select(p);
        var other=map.mapPawns.FreeColonistsSpawned.First(q=>q!=p && q.Awake() && !q.Downed && q.drafter!=null);
        var buddy=other.GetComp<OriginComp>();
        buddy.build=AdventurerDraft(PathClass.Fighter,2,false,Enumerable.Repeat(10,6).ToArray());
        buddy.Invalidate();
        other.drafter.Drafted=true;
        Find.Selector.Select(other);
        check(DelegateActors().Length==2 && DelegateButton().defaultLabel.Contains("RR_DelegateMixed".Translate().ToString()),"Mixed selection");
        foreach(var actor in DelegateActors())actor.SetDelegate(2);
        check(buddy.Delegated && buddy.delegateLevel==2,"Group budget applies to both defenders");
        buddy.SetDelegate(0);
        other.drafter.Drafted=false;
        Find.Selector.ClearSelection();
        Find.Selector.Select(p);
        var button=DelegateButton();
        check(button.defaultLabel.Contains(DelegateLabel(2)) && !button.defaultLabel.Contains("RR_"),button.defaultLabel);
        button.action();
    }
}
