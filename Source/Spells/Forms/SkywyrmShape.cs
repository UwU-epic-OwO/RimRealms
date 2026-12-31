using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;
using D=RimDND.DamageFamily;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class OriginComp
{
    int wyrmReady;
    static D BreathFor(ThingDef race)=>Forms.IsWyrm(race?.defName)?SkywyrmComp.ElementOf(race.defName):Creatures.Mapping(race)?.formBreath??D.Unknown;
    D ShapeElement=>BreathFor(FormRace);
    bool HasShapeBreath=>BorrowedPowers && ShapeElement is D.Fire or D.Cold or D.Lightning or D.Poison;
    int ShapeRange=>ShapeElement==D.Lightning?12:9;
    bool ShapeBreathTarget(Pawn p)=>p!=null && p.Spawned && !p.Dead && !p.Downed && p.Map==Caster.Map &&
        p.HostileTo(Caster) && p.Position!=Caster.Position && p.Position.InHorDistOf(Caster.Position,ShapeRange) &&
        GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true) &&
        (ShapeElement!=D.Poison || p.RaceProps.IsFlesh && p.GetStatValue(StatDefOf.ToxicResistance)<1f && p.GetComp<OriginComp>()?.VenomFactor!=0);
    bool CanExhaleShape=>HasShapeBreath && BorrowedReady &&
        !Caster.WorkTagIsDisabled(WorkTags.Violent);
    internal bool ShapeBreath(Pawn target){
        if(!CanExhaleShape || !ShapeBreathTarget(target))return false;
        wyrmReady=PowerTick+360;
        Caster.rotationTracker.FaceTarget(target);
        Caster.stances.SetStance(new Stance_Cooldown(42,target,null));
        var targets=Caster.Map.mapPawns.AllPawnsSpawned.Where(ShapeBreathTarget).ToArray();
        DragonBody.Exhale(Caster,target,targets,24,ShapeElement,reach:ShapeRange);
        return true;
    }
    string ShapeBreathName=>BreathLabel(ShapeElement);
    static string BreathLabel(D element)=>element switch{D.Cold=>"Frost breath",D.Lightning=>"Storm breath",D.Poison=>"Venom breath",_=>"Fire breath"};
    Command_Action ShapeBreathCommand(){
        var command=new Command_Action{defaultLabel=DisplayText.Get(ShapeBreathName),groupable=false,
            defaultDesc="RR_ShapeBreath".Translate(ShapeRange),icon=DivineArt.BreathIcon(ShapeElement),
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                validator=t=>CanExhaleShape && ShapeBreathTarget(t.Thing as Pawn)},t=>ShapeBreath(t.Pawn),
                t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,ShapeRange);})};
        if(!CanExhaleShape)command.Disable(wyrmReady>PowerTick?Remaining(wyrmReady):DisplayText.Get("Cannot breathe now"));
        return command;
    }
}

public sealed partial class SpellBursts
{
    internal void Cut(Vector3 p)=>Add(Kind.Slash,p,32);
    // Locate the jaw on the directional sprite. Keep the far edge fixed
    // to the same world cells used by the damage cone.
    static Vector3 Muzzle(Pawn source){
        if(source.GetComp<MonsterCombat>() is not {} c || !SkywyrmComp.IsNative(source))return Vector3.zero;
        float scale=MonsterProfile.Scale(c.rank)*(source.ageTracker.CurLifeStageIndex<2?.75f:1f);
        return source.Rotation.AsInt switch{
            0=>new Vector3(0,0,.73f)*scale,
            2=>new Vector3(0,0,-.72f)*scale,
            _=>new Vector3(source.Rotation==Rot4.East?.79f:-.79f,0,.28f)*scale};
    }
    internal void Breathe(Pawn source,Vector3 target,int range){
        var p=source.Position.ToVector3Shifted();
        CombatFeedback.Play(BattleCue.Exhale,p,map);
        target.y=p.y;
        var dir=(target-p).normalized;
        float reach=range;
        for(int i=1;i<=range;i++){
            var c=(p+dir*i).ToIntVec3();
            if(!c.InBounds(map) || !GenSight.LineOfSight(p.ToIntVec3(),c,map,true)){reach=i-1;break;}
        }
        if(reach>0)Add(Kind.Plume,p+Muzzle(source),54,0,p+dir*reach);
    }
    [StaticConstructorOnStartup]
    static class Embers
    {
        internal static readonly Material Fire=UltimateArt.Paint((x,y)=>{
            float u=(1+y)*.5f;
            float eddy=.42f*Mathf.Sin(16*x+9*y)+.29f*Mathf.Sin(27*x-10*y)
                +.18f*Mathf.Cos(62*x+11*y)+.11f*Mathf.Sin(117*x-54*y);
            float edge=Mathf.Abs(x+.09f*u*Mathf.Sin(y*11+x*7))/(.095f+.95f*u);
            float heat=1.3f-edge*.86f-u*.79f+eddy*(.09f+.54f*u);
            var color=Color.Lerp(new Color(.62f,.075f,.016f),new Color(1,.54f,.08f),Mathf.Clamp01(heat*1.6f));
            color=Color.Lerp(color,new Color(1,.97f,.68f),Mathf.Clamp01((heat-.61f)*2.5f));
            color.a=.83f*Mathf.Clamp01(heat*3.6f)*Mathf.Clamp01((1-u)*6)*Mathf.Clamp01(u*11)*Mathf.Clamp01((1-Mathf.Abs(x))*9);
            return color;
        });
    }
    static void Plume(Vector3 pos,Vector3 end,float t){
        var axis=end-pos;
        var side=new Vector3(-axis.z,0,axis.x);
        float a=axis.AngleFlat(),length=axis.magnitude;
        for(int i=0;i<6;i++){
            float phase=Mathf.Clamp01((t-i*.096f)/.52f);
            if(phase<=0 || phase>=1)continue;
            float head=Mathf.Min(1,phase*2.55f),tail=.07f+.93f*phase*phase;
            float size=(head-tail)*length;
            if(size<=0)continue;
            var center=pos+axis*((head+tail)*.5f)+side*(.046f*Mathf.Sin(i*12.7f+phase*8));
            Stamp(center,Embers.Fire,size*.93f,size,a+Mathf.Sin(i*2.17f+phase*5)*9);
        }
        for(int i=0;i<42;i++){
            float u=(t-(i/42f)*.53f)/.47f;
            if(u<=0 || u>=1)continue;
            float spread=Mathf.Sin(i*13.713f)*.42f;
            float s=.135f*Mathf.Sin(u*Mathf.PI);
            var p=pos+(axis+side*spread)*(.1f+.9f*u);
            Stamp(p,Ink.Gold,s,4*s,a+spread*55);
        }
    }
}
