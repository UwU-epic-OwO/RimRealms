using RimWorld;
using Verse;
using HarmonyLib;

namespace RimDND;

public sealed partial class SummonedPawn
{
    internal const string Seraph="RimRealms_Seraph";
    internal const string Skywyrm="RimRealms_Skywyrm";
    internal bool Winged=>def.defName is Seraph or Skywyrm;
    string WingDef=>def.defName==Skywyrm?"RR_DrakeWing":"RR_SeraphWing";
    const int WingRange=15;
    int soarReady;
    int nextPlumage;
    string lastPlumage;
    // The first record is the lion's own left, independent of facing. A wounded
    // wing can prevent takeoff without disappearing from the body.
    internal string Plumage{
        get{
            int gone=0,side=1;
            foreach(var part in RaceProps.body.AllParts){
                if(part.def.defName!=WingDef)continue;
                if(health.hediffSet.PartIsMissing(part))gone|=side;
                side<<=1;
            }
            return gone switch{1=>"_leftgone",2=>"_rightgone",3=>"_grounded",_=>""};
        }
    }
    internal void CheckPlumage(){
        string current=MissingSprite;
        if(lastPlumage==current)return;
        lastPlumage=current;
        Drawer?.renderer?.SetAllGraphicsDirty();
    }
    void ExposeSeraph(){
        if(Winged)Scribe_Values.Look(ref soarReady,"rrSoarReady");
    }
    internal bool WingsSound{
        get{
            if(!Winged || health?.hediffSet==null)return false;
            var set=health.hediffSet;
            int wings=0;
            foreach(var part in RaceProps.body.AllParts){
                if(part.def.defName!=WingDef)continue;
                if(set.PartIsMissing(part) || set.GetPartHealth(part)<part.def.GetMaxHealth(this)*.5f)return false;
                wings++;
            }
            return wings==2;
        }
    }
    string Grounded(){
        if(!WingsSound)return "Both wings need at least half health";
        if(!Spawned || !Drafted)return "Draft to fly";
        if(Downed || InMentalState || !this.Awake() || stances.stunner.Stunned || stances.FullBodyBusy ||
            !health.capacities.CapableOf(PawnCapacityDefOf.Moving) || carryTracker?.CarriedThing!=null)return "Cannot take flight now";
        if(soarReady>GenTicks.TicksGame)return "Ready in "+((soarReady-GenTicks.TicksGame+59)/60)+"s";
        return Position.Roofed(Map)?"Move outside to take flight":null;
    }
    bool WingLanding(IntVec3 c)=>Grounded()==null && c.InBounds(Map) && c.InHorDistOf(Position,WingRange) &&
        c.Standable(Map) && !c.Fogged(Map) && !c.Roofed(Map) && c.GetFirstPawn(Map)==null && !c.ContainsStaticFire(Map) &&
        GenSight.LineOfSight(Position,c,Map,true,cell=>!cell.Roofed(Map));
    internal bool Soar(IntVec3 c){
        if(!WingLanding(c))return false;
        var map=Map;
        soarReady=GenTicks.TicksGame+360;
        pather.StopDead();
        CombatFeedback.Play(BattleCue.Dash,DrawPos,map);
        GenSpawn.Spawn(PawnFlyer.MakeFlyer(ThingDefOf.PawnFlyer,this,c,null,null),c,map);
        return true;
    }
    Command_Action WingCommand(){
        var cmd=new Command_Action{
            defaultLabel="Soar",defaultDesc="Fly up to 15 cells across open ground every 6 seconds. A roof blocks the flight. The spirit can still walk if a wing falls below half health.",
            icon=DivineArt.Icon(67),groupable=false,
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
                validator=t=>Spawned && t.Map==Map && WingLanding(t.Cell)
            },t=>Soar(t.Cell),t=>{if(Spawned)GenDraw.DrawRadiusRing(Position,WingRange);})
        };
        if(Grounded() is string reason)cmd.Disable(reason);
        return cmd;
    }
}

// Use the native animal tree, preserving shadows, damage flashes and overlays.
[StaticConstructorOnStartup]
static class SeraphPlumage
{
    static SeraphPlumage(){
        var harmony=new Harmony("rimrealms.seraph");
        harmony.Patch(AccessTools.Method(typeof(PortraitsCache),nameof(PortraitsCache.Get)),
            prefix:new HarmonyMethod(typeof(SeraphPlumage),nameof(FramePortrait)));
        harmony.Patch(
            AccessTools.Method(typeof(PawnRenderNode_AnimalPart),nameof(PawnRenderNode_AnimalPart.GraphicFor)),
            postfix:new HarmonyMethod(typeof(SeraphPlumage),nameof(Resolve)));
    }
    // The colonist bar normally centers a human head well above the pawn origin.
    // The folded-wing sprites carry the face at the lower edge of the body.
    static void FramePortrait(Pawn __0,UnityEngine.Vector2 __1,ref UnityEngine.Vector3 __3,ref float __4){
        if(__0 is not SummonedPawn {NativeSpiritBody:true} p || __1!=ColonistBarColonistDrawer.PawnTextureSize ||
            __3!=ColonistBarColonistDrawer.PawnTextureCameraOffset || __4!=ColonistBarColonistDrawer.PawnTextureCameraZoom ||
            p.GetComp<OriginComp>()?.HasForm==true)return;
        __3=UnityEngine.Vector3.zero;
        __4=p.def.defName switch{
            SummonedPawn.Skywyrm=>.69f,SummonedPawn.Briar=>1.16f,SummonedPawn.Hound=>.92f,_=>.87f
        };
    }
    static void Resolve(PawnRenderNode_AnimalPart __instance,Pawn __0,ref Graphic __result){
        if(__0 is not SummonedPawn lion || !lion.NativeSpiritBody ||
            __instance is not PawnRenderNode_AnimalPart_Body || __result==null ||
            lion.GetComp<OriginComp>()?.HasForm==true)return;
        string suffix=lion.MissingSprite;
        if(suffix!="")__result=GraphicDatabase.Get<Graphic_Multi>("Things/RimRealms/Spirits/"+suffix,
            __result.Shader,__result.drawSize,__result.color);
    }
}
