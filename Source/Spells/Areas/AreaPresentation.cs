using System.Collections.Generic;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Only the map holds impact graphics. Nothing here is saved or advances Rand.
    readonly List<(SpellArea area,int start)> impacts=new();
    internal void ShowArea(SpellArea area){
        if(impacts.Count>=12)impacts.RemoveAt(0);
        impacts.Add((area,GenTicks.TicksGame));
    }

    [StaticConstructorOnStartup]
    static class Radiance
    {
        internal static readonly Material Sun=Ink.Bake(new Color(1,.96f,.68f),(x,y)=>{
            float r=Mathf.Sqrt(x*x+y*y);
            return Mathf.Clamp01((.43f-r)*40)*1.75f+.87f*Mathf.Pow(1-r,2)*Mathf.Clamp01((1-r)*8);
        }), Light=Ink.Bake(new Color(1,.89f,.45f),(x,y)=>.8f*Mathf.Pow(Mathf.Max(0,1-x*x-y*y),3)),
        Ray=Ink.Bake(new Color(1,.97f,.78f),(x,y)=>{
            float u=(y+1)*.5f;
            return Mathf.Pow(Mathf.Max(0,1-Mathf.Abs(x)),4)*u*u*(1-u)*8;
        }), Beam=Ink.Bake(new Color(1,.47f,.05f),(x,y)=>
            (.72f/(1+9*x*x)+.98f/(1+110*x*x))*Mathf.Clamp01((1-Mathf.Abs(y))*22)),
        Edge=Ink.Bake(new Color(1,.77f,.19f),(x,y)=>Mathf.Max(0,1-x*x)*(.65f/(1+12*y*y)+.55f/(1+140*y*y))),
        Ember=Ink.Bake(new Color(1,.14f,.015f),(x,y)=>{
            float u=(y+1)*.5f;
            float w=x+.23f*Mathf.Sin(9*u)*u;
            return Mathf.Max(0,1-y*y-w*w*(1+4*u))*1.15f*(1.35f-u);
        }),
        Spiral=Ink.Bake(new Color(1,.21f,.008f),(x,y)=>{
            float r=Mathf.Sqrt(x*x+y*y), a=Mathf.Atan2(x,y);
            float noise=.45f*Mathf.Sin(12*a+20*r)+.2f*Mathf.Sin(23*a-25*r)+.13f*Mathf.Sin(51*a+14*r);
            float ridge=.5f+.5f*Mathf.Cos(5*a+12*r+noise);
            return (Mathf.Pow(ridge,5)+.18f*ridge)*Mathf.Clamp01((1-r)*5)*Mathf.Clamp01(r*5);
        },256);
    }

    static Vector3 At(IntVec3 cell){
        var p=cell.ToVector3Shifted();
        p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        return p;
    }
    static void Orb(Vector3 p,float size,float spin){
        Stamp(p,Radiance.Light,size*2.1f,size*2.1f);
        Stamp(p,Radiance.Sun,size,size);
        Stamp(p,Radiance.Sun,size*.88f,size*.88f);
        for(int i=0;i<12;i++){
            float a=spin+i*30;
            float len=size*(i%3==0?1.16f:.7f);
            Stamp(p+Vector3Utility.FromAngleFlat(a)*(.53f*len),Radiance.Ray,size*.13f,len,a);
        }
    }
    internal static void Gather(AreaRule rule,Map map,IntVec3 cell,int remaining){
        if(rule==AreaRule.MeteorSwarm){GatherMeteors(map,cell,remaining);return;}
        float u=1-Mathf.Clamp01(remaining/55f);
        if(u<=0)return;
        var p=At(cell);
        if(rule==AreaRule.Sunburst){
            Orb(p+Vector3.forward*(.9f*u),u*(3.5f+.2f*Mathf.Sin(18*u)),u*72);
        }else if(rule==AreaRule.FlameStrike){
            Stamp(p,Ink.Halo,u*4,u*4,130*u);
            float h=24*Mathf.Clamp01(remaining/16f);
            Stamp(p+Vector3.forward*(h+12),Radiance.Beam,u*.95f,24);
            Stamp(p,Radiance.Light,u*4,u*3);
        }else{
            for(int i=0;i<22;i++){
                float a=i*137.51f+u*(125+i*2);
                float r=(1.5f+i%5*.5f)*(1-.49f*u);
                Stamp(p+Vector3Utility.FromAngleFlat(a)*r,Ink.Fire,.26f*u,1.35f*u,a-72);
            }
            Stamp(p,Radiance.Spiral,4*u,4*u,220*u);
        }
    }

    void DrawAreas(bool visible){
        for(int i=impacts.Count-1;i>=0;i--){
            var (area,start)=impacts[i];
            int age=GenTicks.TicksGame-start;
            if(age>=area.Rule.Lifetime){impacts.RemoveAt(i);continue;}
            if(!visible || age<0 || area.Center.Fogged(map) ||
                !Find.CameraDriver.CurrentViewRect.ExpandedBy(area.Rule.Radius+2).Contains(area.Center))continue;
            // One Meteor Swarm can occupy seven small footprints at once.
            DrawArea(area,age,impacts.Count>(area.Rule==AreaRule.MeteorSwarm?7:3));
        }
    }
    static void DrawArea(SpellArea area,int age,bool busy){
        var rule=area.Rule;
        if(rule==AreaRule.MeteorSwarm){Bombard(area,age,busy);return;}
        var p=At(area.Center);
        bool fire=rule==AreaRule.FireStorm, sun=rule==AreaRule.Sunburst;
        float t=age/(float)rule.Lifetime,fade=1-t;
        float radius=rule.Radius;
        float front=1-Mathf.Pow(1-Mathf.Clamp01(age/(fire?30f:20f)),2);
        float reach=radius*front;
        bool open=area.Cells.Count==GenRadial.NumCellsInRadius(rule.Radius);
        if(fire){
            float size=2f*radius*(.26f+.81f*front)*Mathf.Min(1,fade*2.4f);
            if(open)Stamp(p,Radiance.Spiral,size,size,t*415);
            Stamp(p,Radiance.Spiral,size*.42f,size*.42f,t*650+32);
        }else if(sun){
            float flash=Mathf.Clamp01(1-age/31f);
            Stamp(p,Radiance.Light,2*radius*fade,2*radius*fade);
            if(flash>0)Orb(p+Vector3.forward*(flash*.9f),flash*(4+10*front),72+t*80);
        }else{
            float beam=Mathf.Clamp01((33-age)/15f);
            if(beam>0){
                Stamp(p+Vector3.forward*14,Radiance.Beam,beam*(6+.62f*Mathf.Sin(2*age)),29);
                for(int j=-2;j<=2;j++)Stamp(p+new Vector3(j*beam*.74f,0,13),Radiance.Beam,.27f*beam,27);
                Stamp(p,Radiance.Sun,6*beam,4*beam);
            }
        }
        // Sample only cells reached by this impact. The outward front and
        // lingering edge remain visible even with no victims or targeting UI.
        for(int i=0;i<area.Cells.Count;i++){
            var c=area.Cells[i];
            float d=area.Center.DistanceTo(c);
            if(d>reach+.6f || d<.1f)continue;
            var q=At(c);
            var v=(q-p)/d;
            float a=v.AngleFlat();
            float phase=i*2.39996f+age*.094f;
            float wave=Mathf.Clamp01(1-Mathf.Abs(reach-d)*.74f);
            if(wave>0 && d>1 && (!busy || i%2==0))
                Stamp(q,Radiance.Edge,2.04f*wave,1.85f*fade,a);
            if(busy && i%4!=0)continue;
            if(sun){
                if(i%3!=0)continue;
                float ray=fade*(.6f+.4f*Mathf.Sin(phase));
                float length=(open?d:1.4f)*ray;
                Stamp(q-v*(length*.48f),Radiance.Ray,.92f*fade,length,a);
                Stamp(q,Ink.Flash,.35f*ray,.75f*ray,a);
            }else{
                float heat=fire?Mathf.Clamp01(.46f+.53f*Mathf.Sin(a*.087266f+d*.91f-11*t)+.15f*Mathf.Cos(phase)):1;
                float h=heat*fade*(1.6f+.59f*Mathf.Sin(phase));
                float tilt=fire?a-68:Mathf.Sin(phase)*16;
                if(h>.12f)Stamp(q+Vector3.forward*(fire?.12f:.35f*h),Radiance.Ember,1.02f*h,2.38f*h,tilt);
                if(i%2==0 && h>.32f)Stamp(q,Ink.Flash,.48f*h,1.14f*h,tilt);
                if(i%3==0)Stamp(q+Vector3.forward*(t*3)+v*(.31f*Mathf.Sin(phase)),Ink.Gold,.19f*fade,.54f*fade,fire?tilt:12);
            }
        }
    }
}
