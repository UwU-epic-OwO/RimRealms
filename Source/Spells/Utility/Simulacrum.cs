using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    // Only snapshot combat techniques. Never copy identity, progression or slot timers.
    List<string> echoPages;
    int echoLevel,echoPool,echoBolt,echoRay,echoDC,echoSneak,echoReady,echoRelease;
    bool echoRadiant,echoRiders=true;
    string echoCast;
    Pawn echoTarget;
    IntVec3 echoOrigin;
    int EchoLevel=>echoLevel>0?echoLevel:Build.Level;
    internal bool EchoBusy=>echoCast!=null || echoReady>PowerTick;
    void ExposeEcho(){
        if(parent is not SummonedPawn {SpiritId:"simulacrum"})return;
        Scribe_Collections.Look(ref echoPages,"rrEchoPages",LookMode.Value);
        Scribe_Values.Look(ref echoLevel,"rrEchoLevel");
        Scribe_Values.Look(ref echoPool,"rrEchoPool");
        Scribe_Values.Look(ref echoBolt,"rrEchoBolt");
        Scribe_Values.Look(ref echoRay,"rrEchoRay");
        Scribe_Values.Look(ref echoDC,"rrEchoDC");
        Scribe_Values.Look(ref echoSneak,"rrEchoSneak");
        Scribe_Values.Look(ref echoRadiant,"rrEchoRadiant");
        Scribe_Values.Look(ref echoRiders,"rrEchoRiders",true);
        Scribe_Values.Look(ref echoReady,"rrEchoReady");
        Scribe_Values.Look(ref echoRelease,"rrEchoRelease");
        Scribe_Values.Look(ref echoCast,"rrEchoCast");
        Scribe_Values.Look(ref echoOrigin,"rrEchoOrigin");
        Scribe_References.Look(ref echoTarget,"rrEchoTarget");
    }
    internal void Imprint(OriginComp maker){
        if(echoPages!=null)return;
        echoLevel=Math.Max(1,maker.Build.Level);
        echoBolt=maker.SpellDamage(false);
        echoRay=maker.SpellDamage(true);
        echoDC=maker.SpellDC("magicMissile");
        echoPool=6;
        int rogue=maker.Build.Rank(PathClass.Rogue);
        echoSneak=maker.sneakAttack && rogue>0?3+(rogue+1)/2:0;
        echoRadiant=maker.RadiantStrikeEnabled;
        echoPages=Pages.Where((p,i)=>p.rank<=3 && (p.id is "bolt" or "ray" || p.id!="elementalism" && StrikeSingle(p.id)) &&
            SilverCost(p.id)==0 && maker.AvailablePage(i) && maker.Prepared(p.id)).OrderBy(p=>p.rank).Select(p=>p.id).ToList();
    }
    void EchoHit(Pawn p,bool melee){
        if(!echoRiders || !Caster.Spawned || !p.Spawned || p.Downed || !p.HostileTo(Caster))return;
        if(echoSneak>0 && sneakReady<=PowerTick && SneakOpening(p)){
            sneakReady=PowerTick+360;
            SpellHit(p,"sneakAttack",new DamageInfo(DamageDefOf.Stab,echoSneak,0,-1,Caster));
        }
        if(melee && echoRadiant && p.Spawned && !p.Downed)
            SpellHit(p,"radiantStrike",new DamageInfo(RadiantDamage,8,.5f,-1,Caster));
    }
    bool EchoAim(string id,Pawn p)=>Caster.Spawned && Caster.Drafted && !Caster.Downed && !Caster.InMentalState &&
        !Caster.stances.stunner.Stunned && !InAntimagic && ComponentProblem(id)==null &&
        p?.Spawned==true && p.Map==Caster.Map && (StrikeSpell(id)?StrikeTarget(id,p):OffensiveCandidate(p)) &&
        InSight(Caster,p,ManualRange(id));
    bool StartEcho(string id,Pawn p){
        if(EchoBusy || echoPages?.Contains(id)!=true || !EchoAim(id,p) || Caster.stances.FullBodyBusy)return false;
        int rank=Pages[SpellLists.Index(id)].rank;
        if(rank>echoPool)return false;
        echoCast=id;
        echoOrigin=Caster.Position;
        echoTarget=p;
        int ticks=Warmup(id,rank);
        echoRelease=PowerTick+ticks;
        Caster.stances.SetStance(new SpellWarmup(ticks,p));
        return true;
    }
    void CancelEcho(){
        echoCast=null;
        echoTarget=null;
        if(Caster.stances.curStance is SpellWarmup)Caster.stances.SetStance(new Stance_Mobile());
    }
    internal void TickEcho(){
        if(echoCast==null)return;
        var p=echoTarget;
        string id=echoCast;
        int index=SpellLists.Index(id);
        bool valid=index>=0 && echoPages?.Contains(id)==true && echoOrigin==Caster.Position &&
            Caster.stances.curStance is SpellWarmup && EchoAim(id,p);
        if(valid && PowerTick<echoRelease)return;
        CancelEcho();
        if(!valid)return;
        int rank=Pages[index].rank;
        if(rank>echoPool)return;
        echoPool-=rank;
        echoReady=PowerTick+360;
        if(StolenBy(p,rank))return;
        if(id is "bolt" or "ray")LaunchSpell(p,rank);
        else StrikePulse(id,p,rank,echoDC,0);
    }
    internal IEnumerable<Gizmo> EchoCommands(){
        if(!Caster.Spawned || Caster.Faction!=Faction.OfPlayer)yield break;
        if(echoSneak>0 || echoRadiant)yield return new Command_Toggle{
            defaultLabel=DisplayText.Get("Echoed strikes"),defaultDesc=DisplayText.Get((echoSneak>0?"Sneak Attack  +"+echoSneak+" every 6s on an opening. ":"")+
                (echoRadiant?"Radiant Strike  +8 radiant damage on melee hits.":"")),
            icon=DivineArt.Icon(49),isActive=()=>echoRiders,toggleAction=()=>echoRiders=!echoRiders,groupable=false};
        if(echoPages==null || echoPages.Count==0)yield break;
        var command=new Command_Action{defaultLabel=DisplayText.Get("Echo spells · "+echoPool+"/6"),
            defaultDesc=DisplayText.Get("Each spell costs its rank in points. Cantrips are free. Spent points never return."),
            icon=DivineArt.Icon(69),groupable=false,action=()=>{
                var options=new List<FloatMenuOption>();
                foreach(string id in echoPages){
                    int index=SpellLists.Index(id);
                    if(index<0)continue;
                    var page=Pages[index];
                    string label=page.name+" · "+(page.rank==0?"Free":page.rank+" pt")+" · "+ManualRange(id)+" cells";
                    string issue=page.rank>echoPool?"Spent":ComponentProblem(id);
                    options.Add(new FloatMenuOption(DisplayText.Get(label+(issue==null?"":" · "+issue)),issue!=null?null:()=>AimWithCaster(
                        new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,validator=t=>EchoAim(id,t.Thing as Pawn)},
                        t=>StartEcho(id,t.Pawn))));
                }
                if(options.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(options));
            }};
        if(!Caster.Drafted)command.Disable("Draft to cast");
        else if(EchoBusy || Caster.stances.FullBodyBusy || InAntimagic)command.Disable(echoReady>PowerTick?Remaining(echoReady):"Cannot cast now");
        yield return command;
    }
}
