using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

internal enum Motion { Slip, Bind, Turn, Ambush, Hammer, Fury, Flurry, Palm, Guard, Thrust, Frenzy, Radiant, Counter }

public sealed partial class OriginComp
{
    // Never expose an invisible attacker by drawing a line back to them.
    internal bool ShowMotion=>VisibleStatus && !Veiled && !HiddenFromSearch;
    void Respond(Motion kind,Thing source=null,bool audible=true)=>SpellBursts.MotionAt(kind,Caster,source,audible);
    void Contact(Motion kind,Pawn victim)=>SpellBursts.MotionAt(kind,victim,Caster);
}

public sealed partial class SpellBursts
{
    // An event marks an exchange, not a second damage event. It owns no jobs,
    // saved deadlines or pawn offsets. Pause freezes the motion on its current frame.
    readonly record struct Exchange(Motion Kind,Pawn Pawn,Vector3 Point,float Angle,int Tick,int Life);
    readonly List<Exchange> exchanges=new();
    internal int LiveExchanges=>exchanges.Count;

    internal static void MotionAt(Motion kind,Pawn subject,Thing other=null,bool audible=true){
        if(subject?.Spawned!=true || subject.Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered ||
           subject.GetComp<OriginComp>()?.ShowMotion!=true ||
           !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(subject.Position))return;
        var map=subject.Map;
        var fx=map.GetComponent<SpellBursts>();
        int now=GenTicks.TicksGame;
        for(int i=fx.exchanges.Count-1;i>=0;i--){
            var recent=fx.exchanges[i];
            if(now-recent.Tick>6)break;
            if(recent.Pawn==subject && recent.Kind==kind)return;
            // Multiple riders on one weapon impact share the first accent.
            if(recent.Tick==now && recent.Pawn==subject)audible=false;
        }
        if(fx.exchanges.Count>=48)return;
        bool known=other!=null && other.Spawned && other.Map==map && !other.Position.Fogged(map) &&
            (other is not Pawn p || p.GetComp<OriginComp>()?.ShowMotion==true);
        var pos=subject.DrawPos;
        float angle=known && other.Position!=subject.Position?(other.DrawPos-pos).AngleFlat():subject.Rotation.AsAngle;
        int life=kind switch{Motion.Fury=>49,Motion.Palm=>42,Motion.Flurry=>23,
            Motion.Thrust or Motion.Frenzy or Motion.Counter=>16,Motion.Radiant=>21,_=>29};
        fx.exchanges.Add(new(kind,subject,pos,angle,now,life));
        if(!audible)return;
        var cue=kind switch{
            Motion.Slip or Motion.Thrust=>BattleCue.Slip,
            Motion.Bind=>BattleCue.Bind,Motion.Turn=>BattleCue.Turn,
            Motion.Hammer or Motion.Palm=>BattleCue.Hammer,
            Motion.Fury=>BattleCue.Roar,Motion.Ambush=>BattleCue.Ambush,
            Motion.Frenzy=>BattleCue.Flurry,Motion.Radiant=>BattleCue.Turn,Motion.Counter=>BattleCue.Bind,
            Motion.Guard=>BattleCue.Guard,_=>BattleCue.Flurry
        };
        CombatFeedback.Play(cue,pos,map);
    }

    [StaticConstructorOnStartup]
    static class Steel
    {
        // A hard leading edge, soft fringe and tapered tips. Bake once, never per frame.
        static float Sweep(float x,float y){
            float width=Mathf.Max(0,1-x*x);
            float d=(y+.48f-1.18f*x*x)/(.026f+.107f*width);
            return (1.8f/(1+d*d)+.32f/(1+d*d*.06f))*Mathf.Min(1,width*3.4f);
        }
        static float Edge(float x,float y)=>Mathf.Clamp01((1-y*y)*2.5f)/(1+140*x*x);
        internal static readonly Material Wind=Ink.Bake(new Color(.22f,1f,.93f),Sweep),
            Blade=Ink.Bake(new Color(1,.86f,.47f),Sweep),
            Vein=Ink.Bake(new Color(.99f,.21f,.07f),Sweep),
            Ghost=Ink.Bake(new Color(.78f,.55f,1),Sweep),
            EdgeLight=Ink.Bake(new Color(1,.98f,.85f),Edge);
        internal static readonly Color[] Shadow={new(.3f,1f,.89f,.68f),new(.23f,.73f,1f,.5f),new(.59f,.37f,1f,.35f),new(.57f,.33f,.94f,.19f)};
    }

    void DrawExchanges(bool visible){
        if(exchanges.Count==0)return;
        int now=GenTicks.TicksGame;
        for(int i=exchanges.Count-1;i>=0;i--){
            var e=exchanges[i];
            int age=now-e.Tick;
            if(age>=e.Life || age<0 || !e.Pawn.Spawned || e.Pawn.Map!=map){
                exchanges.RemoveAt(i);
                continue;
            }
            if(!visible || !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(e.Point.ToIntVec3()) ||
                e.Point.ToIntVec3().Fogged(map) || e.Pawn.GetComp<OriginComp>() is not OriginComp comp || !comp.ShowMotion)continue;
            float t=(float)age/e.Life, fade=1-t, pop=Mathf.Sin(Mathf.PI*Mathf.Pow(t,.67f));
            float a=e.Angle;
            var axis=Vector3Utility.FromAngleFlat(a);
            var side=new Vector3(axis.z,0,-axis.x);
            var pt=e.Point;
            pt.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            switch(e.Kind){
                case Motion.Slip:
                    // A glancing cut and a lateral recoil. The original stays visible and takes half damage.
                    if(!comp.HasForm && comp.PortraitSource==null && !e.Pawn.Downed &&
                       (e.Pawn.DrawPos-e.Point).sqrMagnitude<1.44f){
                        for(int k=2;k>=0;k--){
                            var echo=e.Point+side*((.46f+k*.33f)*pop)-axis*(.17f*pop);
                            var c=echo.ToIntVec3();
                            if(!c.InBounds(map) || c.Fogged(map) || !c.Standable(map) ||
                               !GenSight.LineOfSight(e.Point.ToIntVec3(),c,map,true))continue;
                            echo.y-=.016f+.003f*k;
                            SpellPortrait.Draw(e.Pawn,echo,e.Pawn.Rotation,Steel.Shadow[Mathf.Min(3,k+(int)(t*3))]);
                        }
                    }
                    Stamp(pt-axis*(t-.23f)*1.7f,Steel.EdgeLight,.31f*fade,1.96f*fade,a);
                    Stamp(pt+side*pop*.75f,Steel.Wind,1.69f*fade,.63f*pop,a-90);
                    break;
                case Motion.Bind:
                case Motion.Turn:
                    bool parry=e.Kind==Motion.Bind;
                    var guard=pt+axis*(.43f+.19f*pop);
                    if(parry){
                        Stamp(guard,Steel.EdgeLight,.76f*fade,1.82f*fade,a+53-16*t);
                        Stamp(guard,Steel.EdgeLight,.76f*fade,1.82f*fade,a-53+16*t);
                    }else{
                        Stamp(guard+side*t,Steel.Wind,2.12f*fade,1.09f*fade,a+145+93*t);
                        Stamp(guard+side*t*.8f,Steel.Wind,1.69f*fade,.7f*fade,a+180+93*t);
                    }
                    Stamp(guard,parry?Ink.Gold:Ink.Speed,1.35f*fade,1.35f*fade);
                    for(int k=-3;k<=3;k++){
                        float b=a+k*29;
                        Stamp(guard+Vector3Utility.FromAngleFlat(b)*(1.55f*(1-fade*fade)),parry?Ink.Gold:Ink.Speed,.16f*fade,.65f*fade,b);
                    }
                    break;
                case Motion.Fury:
                case Motion.Hammer:
                    bool rage=e.Kind==Motion.Fury;
                    float radius=(rage?1.26f:.91f)*(1-fade*fade*fade);
                    for(int k=0;k<8;k++){
                        float b=45*k+13;
                        var pos=pt+Vector3Utility.FromAngleFlat(b)*radius;
                        if(rage)pos.z+=t*.68f;
                        Stamp(pos,Ink.Rage,.49f*fade,(k%2==0?1.2f:.8f)*fade,rage?15-k*4:b);
                    }
                    for(int k=-1;k<=1;k+=2)
                        Stamp(pt+side*(k*radius*.64f),Steel.Vein,1.89f*fade,1.05f*pop,a-90*k);
                    if(!rage)Stamp(pt,Steel.EdgeLight,.79f*fade,2.24f*fade,a+14);
                    break;
                case Motion.Ambush:
                    Stamp(pt+side*(t-.27f),Steel.Ghost,2.46f*fade,.93f*fade,a+52+43*t);
                    Stamp(pt,Steel.EdgeLight,.72f*fade,2.56f*fade,a+54);
                    Stamp(pt,Ink.Daze,.94f*fade,.94f*fade);
                    break;
                case Motion.Guard:
                case Motion.Palm:
                    bool palm=e.Kind==Motion.Palm;
                    for(int k=0;k<3;k++){
                        float b=120*k+t*130;
                        Stamp(pt+Vector3Utility.FromAngleFlat(b)*(palm?1.22f*fade:.78f),palm?Steel.Ghost:Steel.Blade,
                            1.43f*fade,.7f*fade,b+180);
                    }
                    if(palm)Stamp(pt,Ink.Daze,1.26f*pop,1.26f*pop);
                    break;
                case Motion.Thrust:
                    Stamp(pt-axis*(.72f*fade),Steel.EdgeLight,.52f*fade,1.8f*fade,a);
                    break;
                case Motion.Counter:
                    // A counter was launched. Show a return arc on the avenger
                    // even if the weapon later misses or the victim blocks it.
                    Stamp(pt+axis*(.52f+.31f*pop),Steel.Blade,1.87f*fade,.94f*pop,a+140+80*t);
                    Stamp(pt+axis*(.74f*pop),Steel.Ghost,1.17f*fade,.61f*pop,a+140+80*t);
                    break;
                case Motion.Frenzy:
                case Motion.Radiant:
                    // A single contact flares, with no follow-up blade or projectile.
                    bool holy=e.Kind==Motion.Radiant;
                    var contact=pt+axis*.29f;
                    for(int k=0;k<5;k++){
                        float b=holy?72*k+18:a+110+35*k;
                        var spark=contact+Vector3Utility.FromAngleFlat(b)*(.17f+.64f*(1-fade*fade));
                        Stamp(spark,holy?Ink.Gold:Ink.Rage,.21f*fade,.86f*fade,b);
                    }
                    if(holy)Stamp(contact,Ink.Halo,1.28f*pop,1.28f*pop,a+95*t);
                    else Stamp(contact,Steel.Vein,1.33f*fade,.54f*pop,a+180);
                    break;
                case Motion.Flurry:
                    for(int k=0;k<3;k++){
                        float u=(age-4*k)/15f;
                        if(u<0 || u>=1)continue;
                        var strike=pt+side*(.34f*(k-1))+axis*(.89f*(1-u));
                        Stamp(strike,Steel.Wind,1.08f*(1-u),.64f*(1-u),a+(k-1)*27);
                        Stamp(strike,Ink.Speed,.41f*(1-u),1.28f*(1-u),a);
                    }
                    break;
            }
        }
    }
}
