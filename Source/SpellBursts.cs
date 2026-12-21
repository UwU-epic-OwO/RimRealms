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
    enum Kind { Heal, Flash, Flame, Arc, Forge, Creation, Curse, Shock, Bless, GreaterBless }
    readonly record struct Part(Kind Type, Vector3 Point, Vector3 End, int Start, int Life);
    readonly List<Part> parts = new();
    public SpellBursts(Map map) : base(map) {}

    void Add(Kind kind, Vector3 point, int life, int delay=0, Vector3 end=default)
    {
        if(parts.Count>=320)return;
        point.y=end.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        parts.Add(new(kind,point,end,GenTicks.TicksGame+delay,life));
    }

    internal void Pulse(BattleCue cue, Vector3 point)
    {
        if(cue==BattleCue.Heal)Add(Kind.Heal,point,58);
        else if(cue==BattleCue.Forge)Add(Kind.Forge,point,80);
        else if(cue==BattleCue.Creation)Add(Kind.Creation,point,90);
        else if(cue==BattleCue.Curse)Add(Kind.Curse,point,36);
        else if(cue==BattleCue.Meteor){
            Add(Kind.Shock,point,46);
            for(int i=0;i<29;i++){
                float radius=1.35f*Mathf.Sqrt(i);
                Add(Kind.Flame,point+Vector3Utility.FromAngleFlat(i*137.51f)*radius,46,(int)(radius*2),point);
            }
        }else Add(Kind.Flash,point,15);
    }

    internal void Blessing(Vector3 point,int rank){
        if(map==Find.CurrentMap && !WorldRendererUtility.WorldRendered && !point.ToIntVec3().Fogged(map))
            Add(rank>=6?Kind.GreaterBless:Kind.Bless,point,48);
    }

    internal void Blast(string id, IntVec3 origin, IntVec3 aim, List<IntVec3> cells)
    {
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
        var view=Find.CameraDriver.CurrentViewRect.ExpandedBy(2);
        var last=origin;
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
                    Add(Kind.Arc,last.ToVector3Shifted(),23,0,c.ToVector3Shifted());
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
                case Kind.Shock:
                    Stamp(pos,Art.Ring,16*t,16*t);
                    Stamp(pos,Ink.Flash,10*fade,10*fade);
                    break;
                case Kind.Flame:
                    float lean=Mathf.Sin(pos.x*17f+pos.z*21f+t*5f);
                    float width=(2.42f+.48f*lean)*fade*fade;
                    pos+=(pos-p.End)*(.15f*t-.075f);
                    pos.z+=t*.8f;
                    Stamp(pos,Ink.Fire,width,1.16f*width,lean*29);
                    pos.x+=lean*.36f;
                    pos.z+=t*.73f;
                    Stamp(pos,Ink.Gold,.39f*fade,.92f*fade,lean*15);
                    break;
                case Kind.Arc:
                    var d=p.End-pos;
                    var mid=pos+d*.5f+new Vector3(-d.z,0,d.x)*(.27f*Mathf.Sin(pos.x+pos.z*23+age/4*7));
                    float w=fade*(age%9<6?.73f:.32f);
                    Segment(pos,mid,w);
                    Segment(mid,p.End,w);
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
