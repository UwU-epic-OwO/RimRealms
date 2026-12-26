using System.Collections.Generic;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Snapshots never expose a new or moving target after the divination ends.
    readonly record struct Vision(Vector3 Point,string Id,int Start,int Life,float Radius,bool Found);
    readonly List<Vision> visions=new();

    internal void Reveal(string id,Vector3 point,float radius=0,bool found=false,bool quiet=false){
        if(map!=Find.CurrentMap || RimWorld.Planet.WorldRendererUtility.WorldRendered)return;
        var cell=point.ToIntVec3();
        if(!cell.InBounds(map) || cell.Fogged(map))return;
        if(!quiet && !found){
            BattleCue cue=id switch{
                "speakDead" or "contactPlane"=>BattleCue.Undertone,
                "magicalSilence" or "dispel" or "curseRemoval"=>BattleCue.Sever,
                "resistVision"=>BattleCue.Block,
                "plants"=>BattleCue.Sprout,
                "calm" or "animals"=>BattleCue.Grace,
                _=>BattleCue.Oracle
            };
            CombatFeedback.Play(cue,point,map,particles:false);
        }
        if(visions.Count>=80 || found && visions.Count>=68)return;
        point.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        visions.Add(new(point,id,GenTicks.TicksGame,found?70:radius>0?96:78,radius,found));
    }

    [StaticConstructorOnStartup]
    static class LensArt
    {
        static float Glow(float d,float width)=>1f/(1+d*d/(width*width));
        static float Lid(float x,float y){
            float k=Mathf.Abs(x);
            return (Glow(Mathf.Abs(y)-.72f+.96f*x*x,.047f)+
                .35f*Glow(Mathf.Abs(y)-.9f+1.2f*x*x,.028f))*Mathf.Clamp01(16*(.9f-k));
        }
        static float Iris(float x,float y){
            float d=Mathf.Sqrt(x*x+y*y);
            return Glow(d-.75f,.11f)+.6f*Glow(d-.44f,.07f)+
                .38f*Glow(d-.6f,.23f)*Mathf.Cos(22*Mathf.Atan2(y,x));
        }
        internal static readonly Material Lids=Ink.Bake(new Color(.39f,.83f,1f),Lid),
            Ring=Ink.Bake(new Color(.28f,.69f,1f),Iris),
            Page=Ink.Bake(new Color(.97f,.75f,.34f),(x,y)=>{
                float u=Mathf.Abs(x), v=y-.26f*u;
                return (Glow(Mathf.Abs(v+.14f)-.57f,.05f)+Glow(u-.86f,.04f)+
                    .78f*Glow(u,.05f)+.6f*Glow(Mathf.Sin(11*v),.22f))*
                    Mathf.Clamp01(12*(.92f-u))*Mathf.Clamp01(12*(.65f-Mathf.Abs(v+.14f)));
            });
    }
    void DrawVisions(bool visible){
        if(visions.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(18):default;
        for(int i=visions.Count-1;i>=0;i--){
            var v=visions[i];
            float t=(now-v.Start)/(float)v.Life;
            if(t>=1){visions.RemoveAt(i);continue;}
            if(!visible || t<0 || !view.Contains(v.Point.ToIntVec3()) || v.Point.ToIntVec3().Fogged(map))continue;
            var p=v.Point;
            float size=Mathf.Clamp01(t*6)*Mathf.Clamp01((1-t)*3.5f);
            if(v.Found){
                var gem=v.Id switch{
                    "detectPoison"=>Ink.Speed,"detectEvil"=>Ink.Daze,"calm"=>Ink.Life,_=>Ink.Gold};
                var at=p+Vector3.forward*(1.12f+.16f*Mathf.Sin(6*t));
                Stamp(at,gem,.56f*size,.8f*size,45);
                for(int j=0;j<4;j++)Stamp(at+Facing(90*j+45)*(.33f+.2f*(1-size)),Ink.Arc,.19f*size,.45f*size,90*j-45);
                continue;
            }
            // A broken wave draws the reach of the search. Only confirmed
            // results get a marker, even when the wave crosses a wall.
            if(v.Radius>0){
                float r=v.Radius*(1-Mathf.Pow(1-Mathf.Min(1,t*1.36f),2));
                int count=Mathf.Clamp((int)(v.Radius*6),18,88);
                for(int j=0;j<count;j++){
                    float a=360f*j/count+18*t;
                    var spot=p+Facing(a)*r;
                    var cell=spot.ToIntVec3();
                    if(!cell.InBounds(map) || cell.Fogged(map))continue;
                    Stamp(spot,Ink.Arc,.23f*size,(.32f+4.9f*r/count)*size,a+90);
                }
            }
            if(v.Id is "magicalSilence" or "curseRemoval" or "dispel" or "resistVision"){
                bool resisted=v.Id=="resistVision";
                for(int j=0;j<8;j++){
                    float a=45*j+32*t;
                    var at=p+Facing(a)*(resisted?.92f:1.75f*t);
                    Stamp(at,resisted?Ink.Gold:Ink.Arc,.37f*size,1.04f*size,a+(resisted?90:25));
                }
                if(!resisted)Stamp(p,Ink.Sickle,1.55f*size,2.8f*size,65-128*t);
                continue;
            }
            var top=p+Vector3.forward*(1.1f+.32f*size);
            if(v.Id is "tongues" or "languages" or "legendLore" or "identify"){
                Stamp(top,LensArt.Page,1.6f*size,1.1f*size);
                Stamp(p+Vector3.forward*(1.04f-1.56f*t),Ink.Flash,1.65f*size,.25f*size);
            }else if(v.Id is "plants" or "animals" or "calm" or "speakDead"){
                for(int j=0;j<7;j++){
                    float a=j*360f/7+126*t;
                    var at=p+Facing(a)*(.98f-.43f*t)+Vector3.forward*(t*1.83f);
                    Stamp(at,v.Id=="speakDead"?Ink.Wisp:Ink.Speed,.49f*size,.96f*size,a+42);
                }
            }else{
                float s=v.Radius>0 || v.Id is "trueSeeing" or "scrying"?1.45f:1;
                var iris=top+Vector3.right*(Mathf.Sin(8*t)*.15f*s);
                Stamp(top,LensArt.Lids,1.92f*s*size,1.07f*s*size*size);
                Stamp(iris,LensArt.Ring,.78f*s*size,.78f*s*size,180*t);
                Stamp(iris,Ink.Flash,.34f*s*size,.61f*s*size);
                for(int j=-1;j<=1;j++)Stamp(top+new Vector3(.51f*j,0,.56f-.14f*j*j)*s,Ink.Arc,.15f*size,.4f*size,j*32);
            }
        }
    }
}
