using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink = RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

// Short-lived, map-local graphics only. Use simulation time so pause freezes the effect.
public sealed partial class SpellBursts : MapComponent
{
    enum Kind { Heal, Flash, Flame, Arc, Forge, Creation, Curse, Bless, GreaterBless, Flare, Discharge, Shimmer, Ice, Slash, Plume, Hand,
        Tangle, Drift, Mesmerize, Dread, Lattice, Radiance, Wither, Shackles,
        IceShard, AcidDrop, Stone, Foam, Lightning, Moon, Death, Voice, Nightmare, Shock, Cinder }
    readonly record struct Part(Kind Type, Vector3 Point, Vector3 End, int Start, int Life);
    readonly List<Part> parts = new();
    public SpellBursts(Map map) : base(map) {}

    void Add(Kind kind, Vector3 point, int life, int delay=0, Vector3 end=default)
    {
        if(parts.Count>=320)return;
        point.y=end.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        parts.Add(new(kind,point,end,GenTicks.TicksGame+delay,life));
    }

    internal void Fetch(Vector3 from,Vector3 to)=>Add(Kind.Hand,from,32,end:to);

    internal void Pulse(BattleCue cue, Vector3 point)
    {
        if(cue==BattleCue.Heal)Add(Kind.Heal,point,58);
        else if(cue==BattleCue.Forge)Add(Kind.Forge,point,80);
        else if(cue==BattleCue.Creation)Add(Kind.Creation,point,90);
        else if(cue==BattleCue.Curse)Add(Kind.Curse,point,36);
        else Add(Kind.Flash,point,15);
    }

    internal void Refract(Vector3 point,bool ice){
        Add(ice?Kind.Ice:Kind.Shimmer,point,ice?68:31);
    }

    internal void Blessing(Vector3 point,int rank){
        if(map==Find.CurrentMap && !WorldRendererUtility.WorldRendered && !point.ToIntVec3().Fogged(map))
            Add(rank>=6?Kind.GreaterBless:Kind.Bless,point,48);
    }

    // The casting deadline drives the flight. Interrupted casts leave no projectile behind.
    internal static void Charge(string id,Vector3 from,Vector3 to,int left,int rank)
    {
        from.y=to.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        var delta=to-from;
        if(delta.sqrMagnitude<.01f)return;
        var axis=delta.normalized;
        float angle=delta.AngleFlat();
        var hand=from+axis*Mathf.Min(.82f,delta.magnitude*.4f);
        bool fire=id=="fireball";
        float gathered=Mathf.Clamp01((48-left)/(fire?30f:48f));
        float size=gathered*(1f+.06f*Mathf.Clamp(rank-3,0,6));
        int count=Mathf.Clamp(rank+2,5,10);
        for(int i=0;i<count;i++){
            float spin=i*360f/count+gathered*170;
            var rim=hand+Vector3Utility.FromAngleFlat(spin)*(1.35f-gathered);
            if(fire)Stamp(rim,Ink.Gold,.21f*size,.42f*size,30-spin);
            else Segment(rim,hand,size*(.28f+.16f*Mathf.Sin(i*4+left*.63f)));
        }
        var head=hand;
        if(fire && left<18){
            float travel=1-left/18f;
            head=Vector3.Lerp(hand,to,travel);
            float trail=Mathf.Min((head-hand).magnitude,3.8f);
            Stamp(head-axis*(trail*.45f),Ink.Fire,.7f*size,trail*1.42f,angle);
            for(int i=1;i<=7;i++){
                var spark=head-axis*(trail*i/7f)+new Vector3(-axis.z,0,axis.x)*(.28f*Mathf.Sin(i*11+left));
                Stamp(spark,Ink.Gold,.16f,.36f,angle);
            }
        }
        Stamp(head,fire?Ink.Fire:Ink.Shield,1.53f*size,1.53f*size,angle);
        Stamp(head,fire?Ink.Flash:Ink.Arc,.85f*size,1.35f*size,angle);
    }

    internal void Blast(string id, IntVec3 origin, IntVec3 aim, List<IntVec3> cells)
    {
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
        var view=Find.CameraDriver.CurrentViewRect.ExpandedBy(2);
        var last=origin;
        if(view.Contains(aim) && !aim.Fogged(map))
            Add(id=="fireball"?Kind.Flare:Kind.Discharge,aim.ToVector3Shifted(),id=="fireball"?32:26);
        foreach(var c in cells)
        {
            // Reuse the actual footprint, including obstructions. Never bridge unseen cells.
            if(view.Contains(c) && !c.Fogged(map)){
                if(id=="fireball"){
                    // Break up the tile grid without drawing from the simulation's RNG.
                    float seed=c.x*37f+c.z*17f;
                    var offset=new Vector3(Mathf.Sin(seed),0,Mathf.Cos(1.79f*seed))*.31f;
                    Add(Kind.Flame,c.ToVector3Shifted()+offset,35+(c.x*7+c.z*3)%16,
                        Mathf.RoundToInt(4f*c.DistanceTo(aim)),aim.ToVector3Shifted());
                }
                else if(last!=c && !last.Fogged(map))
                    Add(Kind.Arc,last.ToVector3Shifted(),29,0,c.ToVector3Shifted());
            }
            last=c;
        }
    }

    static ThingDef gateDef;
    void DrawGates()
    {
        var gates=map.listerThings.ThingsOfDef(gateDef??=ThingDef.Named("RimRealms_ArcanePortal"));
        if(gates.Count==0)return;
        var view=Find.CameraDriver.CurrentViewRect.ExpandedBy(2);
        float spin=(GenTicks.TicksGame%300)*1.2f;
        foreach(var gate in gates){
            if(!view.Contains(gate.Position) || gate.Position.Fogged(map))continue;
            var p=gate.Position.ToVector3Shifted();
            p.y=AltitudeLayer.FloorEmplacement.AltitudeFor();
            Stamp(p,Ink.Sigil,2.78f,2.78f,spin);
            Stamp(p,Ink.Halo,2.08f,2.08f,-spin);
            Stamp(p,Ink.Shield,1.94f,1.94f,spin);
            for(int i=0;i<4;i++){
                float a=spin+90*i;
                Stamp(p+Vector3Utility.FromAngleFlat(a)*1.19f,Ink.Gold,.34f,.6f,a);
            }
        }
    }

    public override void MapComponentUpdate()
    {
        bool visible=Find.CurrentMap==map && !WorldRendererUtility.WorldRendered;
        if(visible){DrawGates();DrawPrisms();}
        DrawMonsterMarks(visible);
        DrawAreas(visible);
        DrawRays(visible);
        DrawSpreads(visible);
        DrawExchanges(visible);
        DrawDefenses(visible);
        DrawSignatures(visible);
        DrawReleases(visible);
        DrawFields(visible);
        DrawPassages(visible);
        DrawWork(visible);
        DrawRestoration(visible);
        DrawSupport(visible);
        DrawVisions(visible);
        DrawSubclass(visible);
        DrawAncestry(visible);
        DrawSummons(visible);
        DrawForms(visible);
        DrawMinds(visible);
        DrawSeals(visible);
        DrawSouls(visible);
        if(parts.Count==0)return;
        int now=GenTicks.TicksGame;
        for(int i=parts.Count-1;i>=0;i--){
            var p=parts[i];
            int age=now-p.Start;
            if(age>=p.Life){
                parts[i]=parts[parts.Count-1];
                parts.RemoveAt(parts.Count-1);
                continue;
            }
            if(!visible || age<0)continue;
            float t=(float)age/p.Life, fade=1f-t;
            var pos=p.Point;
            switch(p.Type){
                case Kind.Tangle:case Kind.Drift:case Kind.Mesmerize:case Kind.Dread:case Kind.Lattice:
                    DrawControl(p,t);break;
                case Kind.IceShard:case Kind.AcidDrop:case Kind.Stone:case Kind.Foam:case Kind.Lightning:
                case Kind.Moon:case Kind.Death:case Kind.Voice:case Kind.Nightmare:case Kind.Shock:case Kind.Cinder:
                    DrawDisc(p,t);break;
                case Kind.Hand: SpellLights.Fetch(pos,p.End,t);break;
                case Kind.Radiance:case Kind.Wither:case Kind.Shackles:
                    DrawPrayer(p,t);break;
                case Kind.Slash: UltimateArt.Slash(pos,t);break;
                case Kind.Plume: Plume(pos,p.End,t);break;
                case Kind.Flare:
                    float burst=1-fade*fade*fade;
                    Stamp(pos,Ink.Fire,5.8f*fade,5.8f*fade);
                    Stamp(pos,Ink.Flash,6.4f*fade,6.4f*fade,35*t);
                    for(int j=0;j<13;j++){
                        float a=j*137.51f;
                        var spark=pos+Vector3Utility.FromAngleFlat(a)*((1.2f+.42f*(j%4))*burst);
                        spark.z+=t*.83f;
                        Stamp(spark,Ink.Gold,.28f*fade,1.32f*fade,90-a);
                    }
                    break;
                case Kind.Discharge:
                    Stamp(pos,Ink.Shield,2.6f*fade,2.6f*fade);
                    for(int j=0;j<7;j++){
                        float a=j*360f/7;
                        var tip=pos+Vector3Utility.FromAngleFlat(a)*(.9f+.36f*Mathf.Sin(j*13f+age/4));
                        Segment(pos,tip,.55f*fade);
                    }
                    break;
                case Kind.Forge:case Kind.Creation:
                    Weave(pos,t,p.Type==Kind.Forge);
                    break;
                case Kind.Curse:
                    Stamp(pos,Ink.Sigil,1.6f*fade,1.6f*fade,-120*t);
                    for(int n=0;n<3;n++){
                        var shard=pos+Vector3Utility.FromAngleFlat(n*120+65*t)*fade;
                        Stamp(shard,Ink.Daze,.38f*fade,.94f*fade,n*120+65*t);
                    }
                    break;
                case Kind.Bless:case Kind.GreaterBless:
                    float rise=Mathf.Sin(t*Mathf.PI);
                    Stamp(pos,Ink.Halo,1.9f*rise,.87f*rise);
                    if(p.Type==Kind.GreaterBless){
                        pos.z+=1.4f*t;
                        Stamp(pos,Ink.Halo,2.2f*rise,.94f*rise);
                        for(int k=0;k<6;k++){
                            var star=pos+Vector3Utility.FromAngleFlat(k*60+90*t)*.94f;
                            Stamp(star,Ink.Gold,.27f*rise,.54f*rise);
                        }
                    }
                    break;
                case Kind.Shimmer:case Kind.Ice:
                    bool ice=p.Type==Kind.Ice;
                    float shimmer=Mathf.Sin(Mathf.PI*t);
                    for(int k=0;k<(ice?12:6);k++){
                        float azimuth=360f*k/(ice?12:6)+110*t;
                        var flake=pos+Vector3Utility.FromAngleFlat(azimuth)*(ice?fade:1.24f*t);
                        flake.z+=ice?1.9f*t-.83f:.28f*t;
                        Stamp(flake,Ink.Arc,.22f*shimmer,.62f*shimmer,ice?15:azimuth);
                        if(k%2==0)Stamp(flake,Ink.Wisp,.66f*shimmer,.36f*shimmer,azimuth);
                    }
                    if(ice)Stamp(pos,Ink.Shield,1.42f*shimmer,1.96f*shimmer);
                    break;
                case Kind.Flame:
                    float lean=Mathf.Sin(pos.x*17f+pos.z*21f+t*5f);
                    float width=(1.83f+.55f*lean)*Mathf.Pow(fade,.76f);
                    pos+=(pos-p.End)*(.55f*t-.16f);
                    pos.z+=t*.8f;
                    Stamp(pos,Art.Flame,width,(1.04f+.65f*t)*width,lean*24);
                    if(t<.35f)Stamp(pos,Ink.Fire,width*1.15f,width*(1.1f-t*2f),lean*28);
                    pos.x+=lean*.36f;
                    pos.z+=t*.73f;
                    Stamp(pos,Ink.Gold,.39f*fade,.92f*fade,lean*15);
                    break;
                case Kind.Arc:
                    var d=p.End-pos;
                    var side=new Vector3(-d.z,0,d.x);
                    float phase=pos.x*17+pos.z*23+age/4*7;
                    float jitter=Mathf.Sin(phase);
                    var mid=pos+d*.5f+side*(.32f*jitter);
                    // A brief second stroke retraces the channel while thinner forks die away.
                    float w=fade*(age<7?1.05f:age is >=11 and <=16?1.22f:.43f);
                    Segment(pos,mid,w);
                    Segment(mid,p.End,w);
                    if(Mathf.Abs(jitter)>.78f){
                        var bend=mid+side*(.41f*jitter)+d*.23f;
                        var tip=bend+side*(.37f*jitter)-d*.14f;
                        Segment(mid,bend,w*.52f);
                        Segment(bend,tip,w*.33f);
                    }
                    break;
                case Kind.Heal:
                    float scale=Mathf.Sin(Mathf.PI*t);
                    Stamp(pos,Ink.Life,2.3f*scale,1.17f*scale);
                    for(int k=0;k<6;k++){
                        var star=pos+Vector3Utility.FromAngleFlat(60*k+110*t)*.64f;
                        star.z+=t*1.3f;
                        Stamp(star,Ink.Speed,.48f*scale,.8f*scale);
                    }
                    break;
                case Kind.Flash:
                    Stamp(pos,Ink.Flash,2.65f*fade,2.65f*fade,t*40);
                    break;
            }
        }
    }
    static void Segment(Vector3 a,Vector3 b,float width)
        =>Stamp((a+b)*.5f,Ink.Arc,width,(b-a).magnitude*1.3f,(b-a).AngleFlat());
}
