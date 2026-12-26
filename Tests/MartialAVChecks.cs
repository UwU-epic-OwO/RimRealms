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
    Pawn sparring;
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
            pilotCaster.drafter.Drafted=true;
            pilotCaster.drafter.FireAtWill=false;
            pilotCaster.stances.SetStance(new Stance_Cooldown(1200,LocalTargetInfo.Invalid,null));
            pilotCaster.Rotation=Rot4.East;
            sparring=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(sparring,pilotSite+IntVec3.East,map);
            sparring.Rotation=Rot4.West;
            sparring.stances.stunner.StunFor(1200,pilotCaster,false);
            Find.Selector.ClearSelection();
            Find.CameraDriver.SetRootPosAndSize(pilotSite.ToVector3Shifted(),7f);
            foreach(var cue in new[]{BattleCue.Slip,BattleCue.Bind,BattleCue.Turn,BattleCue.Ambush,BattleCue.Hammer,BattleCue.Roar,BattleCue.Flurry})
                check(DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(cue).sound)!=null,"Sound "+cue);
        }
        if(frames<26)return;
        int index=(frames-26)/26, frame=(frames-26)%26;
        if(index>=exchanges.Length){
            if(frame==1){
                check(map.GetComponent<SpellBursts>().LiveExchanges==0,"No retained exchanges");
                report("Martial audiovisual complete");
            }
            if(frame==4)UnityEngine.Application.Quit();
            return;
        }
        var id=exchanges[index];
        if(frame==0)pilotCaster.GetComp<OriginComp>().Spar(id,sparring,check);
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
            int level=id=="Palm"?17:11;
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
                pausedAutomation=true;
                DodgeHit(ref hit);
                pausedAutomation=false;
                var small=new DamageInfo(DamageDefOf.Cut,8,.1f,-1,foe);
                DodgeHit(ref small);
                check(fx.LiveExchanges==0 && reactionUntil==0 && CombatFeedback.SoundSequence==sounds,"No dodge on pause or light hit");
                DodgeHit(ref hit);
                DodgeHit(ref hit);
                check(hit.Amount==12 && Caster.Position==cell && reactionUntil==PowerTick+360,"Half damage with one shared reaction and no teleport");
                break;
            case "Bind":
                Train(C.Fighter,"Battle Master");
                parryUntil=PowerTick+180;
                int dice=DiceLeft;
                check(TryParry(ref hit) && !TryParry(ref hit) && hit.Amount<24 && DiceLeft==dice-1,"One parry die");
                break;
            case "Turn":
                Train(C.Monk,"Warrior of the Open Hand");
                deflectUntil=PowerTick+180;
                check(Deflect(ref hit) && hit.Amount==0,"Deflected");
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
        }
        check(fx.LiveExchanges==1 && CombatFeedback.SoundSequence==sounds+1,"One motion and sound for "+id);
    }
}
