using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using D=RimDND.DamageFamily;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // These spells resolve instantly. Trail the discharge from the impact
    // along its path, never schedule a second impact or follow a fleeing pawn.
    readonly record struct RayMark(string Id,D Type,Vector3 From,Vector3 To,int Tick,int Life,int Count,bool Stopped,bool Audible);
    const int RayLimit=32;
    readonly List<RayMark> rays=new();

    static BattleCue RaySound(string id,D type,bool stopped)=>stopped?BattleCue.Block:id switch{
        "magicMissile"=>BattleCue.Volley,
        "disintegrate"=>BattleCue.Rend,
        "tollDead"=>BattleCue.Knell,
        "thornWhip"=>BattleCue.Drag,
        "fingerDeath"=>BattleCue.Reap,
        _=>type switch{
            D.Lightning=>BattleCue.Voltage,D.Thunder=>BattleCue.Thunder,D.Fire=>BattleCue.Impact,
            D.Psychic=>BattleCue.Discord,D.Necrotic=>BattleCue.Undertone,D.Radiant=>BattleCue.Flare,
            D.Cold=>BattleCue.Refraction,D.Poison or D.Acid=>BattleCue.Venom,D.Piercing=>BattleCue.Bind,
            _=>BattleCue.Unfold
        }
    };

    // A leading impact owns a cue even when the mix is busy. Secondary forks
    // stay silent and don't lower the next cast's volume. Keep SoundSequence
    // advancing so the school's fallback cannot add a second chime.
    float RayGain(IntVec3 cell,int now){
        int nearby=0;
        for(int i=rays.Count-1;i>=0;i--){
            var other=rays[i];
            int age=now-other.Tick;
            if(age>8)break;
            if(age<0 || !other.Audible || !other.To.ToIntVec3().InHorDistOf(cell,5))continue;
            if(++nearby==3)return .18f;
        }
        return nearby==0?1f:nearby==1?.55f:.32f;
    }
    internal void RaySign(string id,D type,Vector3 from,Vector3 to,int rank,int hits,bool audible,bool stopped=false){
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
        var dst=to.ToIntVec3();
        if(!dst.InBounds(map) || dst.Fogged(map))return;
        var src=from.ToIntVec3();
        if(!src.InBounds(map) || src.Fogged(map))from=to;
        int now=GenTicks.TicksGame;
        if(audible)CombatFeedback.Play(RaySound(id,type,stopped),to,map,particles:false,gain:RayGain(dst,now));
        var view=Find.CameraDriver.CurrentViewRect.ExpandedBy(3);
        if(!view.Contains(dst) && !view.Contains(src) && !view.Contains(((from+to)*.5f).ToIntVec3()))return;
        if(rays.Count>=RayLimit)rays.RemoveAt(0);
        from.y=to.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        int count=id is "magicMissile" or "eldritch"?Mathf.Clamp(hits,1,11):1;
        rays.Add(new(id,type,from,to,now,stopped?16:24+Mathf.Clamp(rank,0,9)*2,count,stopped,audible));
    }

    [StaticConstructorOnStartup]
    static class RayInk
    {
        static float Core(float x,float y)=>(.57f/(1+7*x*x)+1.04f/(1+136*x*x))*Mathf.Clamp01((1-Mathf.Abs(y))*15);
        internal static readonly Material Jade=Ink.Bake(new Color(.18f,1,.56f),Core,64),
            Indigo=Ink.Bake(new Color(.55f,.24f,1),Core,64),
            Missile=Ink.Bake(new Color(.67f,.42f,1),(x,y)=>{
                float tip=y-.27f;
                float glow=1.72f*Mathf.Max(0,1-1.6f*x*x-3.1f*tip*tip);
                return glow+.86f*Mathf.Max(0,1-10*x*x-y*y)*Mathf.Clamp01(.6f-y);
            },48),
            Rose=Ink.Bake(new Color(1,.2f,.59f),Core,64),
            Lime=Ink.Bake(new Color(.64f,.96f,.09f),Core,64),
            Dust=Ink.Bake(new Color(.28f,1,.61f),(x,y)=>Mathf.Clamp01((.75f-Mathf.Max(Mathf.Abs(x),Mathf.Abs(y)))*10),32);
    }

    static Material Channel(RayMark r)=>r.Id switch{
        "magicMissile"=>RayInk.Indigo,"disintegrate"=>RayInk.Jade,
        _=>r.Type switch{
            D.Fire or D.Radiant=>Radiance.Beam,D.Psychic=>RayInk.Rose,
            D.Poison or D.Acid or D.Piercing=>RayInk.Lime,D.Necrotic=>RayInk.Indigo,
            D.Force=>RayInk.Jade,_=>Ink.Arc
        }
    };
    static void Stroke(Vector3 a,Vector3 b,Material mat,float width){
        var vector=b-a;
        Stamp((a+b)*.5f,mat,width,vector.magnitude*1.08f,vector.AngleFlat());
    }
    // A crowded salvo keeps its fan and endpoint. Limit the paths we submit
    // to the renderer without changing the number of missiles that resolved.
    static int VisibleLanes(RayMark r,bool busy)=>busy?Mathf.Min(3,r.Count):r.Count;
    static void ChannelPath(RayMark r,Material mat,int age,float fade,bool busy){
        var v=r.To-r.From;
        if(v.sqrMagnitude<.01f || fade<=0)return;
        var side=new Vector3(v.z,0,-v.x).normalized;
        bool fork=r.Type==D.Lightning, vine=r.Id=="thornWhip";
        int steps=fork?Mathf.Clamp(Mathf.CeilToInt(v.magnitude),4,busy?6:15):
            vine || r.Count>1?busy?3:7:1;
        float spread=Mathf.Min(.64f,v.magnitude*.12f);
        int lanes=VisibleLanes(r,busy);
        for(int k=0;k<lanes;k++){
            var last=r.From;
            float lane=(k-(lanes-1)*.5f)*spread*(lanes>5?.55f:1f);
            float energy=fade*(.84f+.16f*Mathf.Cos(age*.77f+k));
            for(int j=1;j<=steps;j++){
                float u=(float)j/steps;
                float bow=fork?spread*Mathf.Sin(73*j+age/3*17):vine?.42f*Mathf.Sin(11*u-age*.26f):lane;
                var next=r.From+v*u+side*(Mathf.Sin(u*Mathf.PI)*bow);
                Stroke(last,next,mat,energy*(r.Id=="disintegrate"?1.25f:r.Count>1?.49f:.72f));
                if(!busy && fork && j%3==1)
                    Stroke(last,last+(next-last)*.5f+side*(.66f*Mathf.Cos(j)),Ink.Arc,.36f*fade);
                if(!busy && vine)Stamp(next,Ink.Vines,.61f*fade,.87f*fade,v.AngleFlat()+j*65);
                last=next;
            }
            if(r.Count>1){
                float u=Mathf.Clamp01(.66f+.043f*age-.045f*k);
                var point=r.From+v*u+side*(Mathf.Sin(u*Mathf.PI)*lane);
                Stamp(point,r.Id=="eldritch"?Ink.Speed:RayInk.Missile,.54f*fade,.98f*fade,v.AngleFlat());
            }
        }
    }
    static void RayContact(RayMark r,Material mat,float t,bool busy){
        var p=r.To;
        float f=1-t, rise=Mathf.Sin(Mathf.PI*t);
        if(r.Stopped){
            // A failed penetration or resisted spell scatters sideways.
            float a=(p-r.From).AngleFlat();
            for(int i=-1;i<=1;i+=2){
                var at=p+Facing(a+i*90)*(.26f+.7f*t);
                Stamp(at,Ink.Wisp,f*1.6f,f*.82f,a+52*i);
            }
            return;
        }
        if(r.Id=="disintegrate"){
            Stamp(p,Ink.Life,2.1f*f,2.1f*f);
            for(int i=0;i<(busy?5:15);i++){
                var chip=p+Facing(137.5f*i)*((.33f+.17f*(i%4))*rise);
                chip.z+=t*(1.23f+.14f*(i%6));
                Stamp(chip,RayInk.Dust,.16f*f,.21f*f,i*13+145*t);
            }
        }else if(r.Type==D.Necrotic || r.Type==D.Psychic){
            bool bell=r.Id=="tollDead";
            Stamp(p,Ink.Sigil,1.84f*f,1.84f*f,122*t);
            if(bell)Stamp(p,Ink.Armor,1+2*rise,.48f+1.1f*rise);
            for(int i=0;i<3;i++){
                var at=p+Facing(i*120+156*t)*(.87f*f);
                Stamp(at,mat,.42f*f,1.2f*f,i*120+156*t);
            }
        }else{
            var fleck=r.Type switch{
                D.Acid or D.Poison=>Spray.Acid,D.Cold=>Spray.Ice,D.Fire=>Radiance.Ember,
                D.Piercing=>Ink.Vines,D.Radiant=>Ink.Gold,D.Lightning=>Ink.Arc,_=>mat
            };
            int n=busy?3:Mathf.Clamp(r.Life/5,4,8);
            for(int i=0;i<n;i++){
                float a=i*360f/n+t*18;
                var at=p+Facing(a)*(.24f+.58f*rise);
                Stamp(at,fleck,.34f*f,.91f*f,a);
            }
        }
    }
    void DrawRays(bool visible){
        if(rays.Count==0)return;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(3):default;
        for(int i=rays.Count-1;i>=0;i--){
            var r=rays[i];
            int age=GenTicks.TicksGame-r.Tick;
            if(age>=r.Life || age<0){rays.RemoveAt(i);continue;}
            if(!visible || r.To.ToIntVec3().Fogged(map))continue;
            bool busy=rays.Count>5;
            var mat=Channel(r);
            float t=age/(float)r.Life;
            if(t<.6f && !r.From.ToIntVec3().Fogged(map))ChannelPath(r,mat,age,1-t/.6f,busy);
            if(view.Contains(r.To.ToIntVec3()))RayContact(r,mat,t,busy);
        }
    }
}
