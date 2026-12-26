using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    enum Silhouette { Grove, Vapor, Weave, Crown, Wyrm }
    readonly record struct Molting(Pawn Body,Vector3 At,Silhouette Shape,bool Return,bool Broken,int Start,int Life);
    readonly List<Molting> molts=new();
    int lastChorus=-1;

    internal static void FormAt(Pawn body,BodyForm state,bool returning=false){
        if(body.Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || !VisiblePatient(body))return;
        var fx=body.Map.GetComponent<SpellBursts>();
        int now=GenTicks.TicksGame;
        bool broken=returning && state.vitality<=0;
        var shape=state.id=="Mist"?Silhouette.Vapor:Forms.IsWyrm(state.id)?Silhouette.Wyrm:
            state.source is "shapechange" or "truePoly"?Silhouette.Crown:
            state.source is "innate" or "wild"?Silhouette.Grove:Silhouette.Weave;
        var at=body.DrawPos;
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(4).Contains(body.Position))return;
        // Animal Shapes can put a whole party into (or out of) a form together.
        if(state.source!="innate" || fx.lastChorus!=now){
            if(state.source=="innate")fx.lastChorus=now;
            var cue=broken?BattleCue.Break:returning?BattleCue.Release:shape switch{
                Silhouette.Vapor=>BattleCue.Gale,Silhouette.Grove=>BattleCue.Fury,
                Silhouette.Wyrm=>BattleCue.Roar,Silhouette.Crown=>BattleCue.Unfold,_=>BattleCue.Refraction};
            CombatFeedback.Play(cue,at,body.Map,particles:false);
        }
        var list=fx.molts;
        for(int i=list.Count-1;i>=0;i--)if(list[i].Body==body)list.RemoveAt(i);
        if(list.Count>=32)list.RemoveAt(0);
        list.Add(new(body,at,shape,returning,broken,now,returning?42:shape is Silhouette.Wyrm or Silhouette.Crown?78:56));
    }

    [StaticConstructorOnStartup]
    static class HideInk
    {
        internal static readonly Material Leaf=Ink.Bake(new Color(.48f,.91f,.16f),Edge,64),
            Scale=Ink.Bake(new Color(1,.56f,.12f),Edge,64),
            Twist=Ink.Bake(new Color(.69f,.32f,1),Edge,64);
        static float Edge(float x,float y){
            float d=Mathf.Abs(x+.24f*(1-y*y))+.81f*Mathf.Abs(y);
            return Mathf.Clamp01((.8f-d)*9)*(.35f+Mathf.Clamp01(6*(d-.47f))+.9f*Mathf.Clamp01(1-9*Mathf.Abs(x+.21f)));
        }
    }

    void DrawForms(bool visible){
        for(int i=molts.Count-1;i>=0;i--){
            var sign=molts[i];
            int age=GenTicks.TicksGame-sign.Start;
            if(age>=sign.Life || !sign.Body.Spawned || sign.Body.Map!=map || !VisiblePatient(sign.Body) ||
                !sign.Body.Position.InHorDistOf(sign.At.ToIntVec3(),5)){molts.RemoveAt(i);continue;}
            if(!visible)continue;
            float t=(float)age/sign.Life;
            var pos=sign.Body.DrawPos;
            pos.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            if(sign.Broken){
                for(int n=0;n<14;n++){
                    float angle=n*137.51f;
                    var shard=pos+Facing(angle)*(.38f+Mathf.Sqrt(t)*(1+n%4*.46f));
                    shard.z-=t*t;
                    Stamp(shard,n%3==0?Ink.Arc:HideInk.Twist,.22f*(1-t),.73f*(1-t),angle+t*170);
                }
                continue;
            }
            float u=sign.Return?1-t:t, f=Mathf.Sin(t*Mathf.PI);
            bool grand=sign.Shape is Silhouette.Wyrm or Silhouette.Crown;
            if(sign.Shape==Silhouette.Vapor){
                for(int n=0;n<9;n++){
                    float angle=n*40+u*250;
                    var cloud=pos+Facing(angle)*(.5f+u*(1+n%3*.35f));
                    Stamp(cloud,Ink.Wisp,2.6f*f,1.6f*f,angle);
                }
                continue;
            }
            if(sign.Shape==Silhouette.Wyrm){
                // Two articulated fans open out behind the new body.
                for(int side=-1;side<=1;side+=2)for(int rib=0;rib<6;rib++){
                    float yaw=side*(16+rib*9+u*48);
                    float length=(3.6f-rib*.32f)*f;
                    var tip=pos+Facing(yaw)*(.8f+length*.5f);
                    Stamp(tip,Ink.Arc,.65f*f,length,yaw);
                    Stamp(tip,HideInk.Scale,.24f*f,length*.87f,yaw);
                }
            }
            bool grove=sign.Shape==Silhouette.Grove;
            var mote=grand?HideInk.Scale:grove?HideInk.Leaf:HideInk.Twist;
            for(int j=0;j<(grand?20:14);j++){
                float angle=j*137.5f+u*205;
                var offset=Facing(angle)*(.53f+u*(grand?2.45f:1.44f));
                offset.z=offset.z*.68f+(u-.35f)*.98f;
                var p=pos+offset;
                Stamp(p,mote,.25f*f,(.48f+.14f*(j%3))*f,angle+u*110);
                if(j%2==0)Stamp(p-offset*.14f,grove?Ink.Speed:grand?Ink.Gold:Ink.Daze,.39f*f,.39f*f);
            }
            if(!grove){
                float r=(grand?3.8f:2.6f)*f;
                Stamp(pos,grand?Ink.Halo:Ink.Sigil,r,r*.47f);
            }
        }
    }
}
