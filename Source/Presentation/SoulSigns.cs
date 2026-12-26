using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    internal enum SoulBeat { Bind, Recall, Enter, Repel, Release }
    readonly record struct ThreadOfLife(Vector3 From,Vector3 To,SoulBeat Beat,int Tick,int Life);
    readonly List<ThreadOfLife> soulSigns=new();

    // A successful resurrection consumes the corpse. Keep only a position,
    // and never trace a path to a world pawn, another map or a hidden host.
    internal static Vector3? SoulOrigin(Thing from,Thing to){
        if(from?.Spawned!=true || from.Map!=to.Map || from.Map!=Find.CurrentMap ||
           !from.Position.InHorDistOf(to.Position,14) || !VisiblePatient(from) ||
           !GenSight.LineOfSight(from.Position,to.Position,from.Map,true))return null;
        return from.DrawPos;
    }
    internal static void SoulAt(Thing from,Thing to,SoulBeat beat)=>SoulAt(SoulOrigin(from,to),to,beat);
    internal static void SoulAt(Vector3? from,Thing to,SoulBeat beat){
        if(to?.Spawned!=true || to.Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || !VisiblePatient(to))return;
        var point=to.DrawPos;
        // Rebirth owns the recall sound and the light on the returned pawn.
        if(beat!=SoulBeat.Recall){
            var cue=beat switch{
                SoulBeat.Enter=>BattleCue.Undertone,SoulBeat.Repel=>BattleCue.Block,
                SoulBeat.Bind=>BattleCue.IceDouble,_=>BattleCue.Release};
            CombatFeedback.Play(cue,point,to.Map,particles:false);
        }
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(to.Position))return;
        var start=from??point;
        point.y=start.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        var signs=to.Map.GetComponent<SpellBursts>().soulSigns;
        if(signs.Count>=16)signs.RemoveAt(0);
        signs.Add(new(start,point,beat,GenTicks.TicksGame,beat switch{
            SoulBeat.Bind=>86,SoulBeat.Recall=>50,SoulBeat.Repel=>31,_=>55}));
    }

    void DrawSouls(bool visible){
        if(soulSigns.Count==0)return;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(3):default;
        for(int i=soulSigns.Count-1;i>=0;i--){
            var e=soulSigns[i];
            float t=(GenTicks.TicksGame-e.Tick)/(float)e.Life;
            if(t<0 || t>=1){soulSigns.RemoveAt(i);continue;}
            if(!visible || !view.Contains(e.To.ToIntVec3()) || e.To.ToIntVec3().Fogged(map))continue;
            bool bind=e.Beat==SoulBeat.Bind, recall=e.Beat==SoulBeat.Recall, repel=e.Beat==SoulBeat.Repel;
            var p=e.To;
            float size=Mathf.Sin(t*Mathf.PI);
            if(bind || recall){
                // A double helix closes around the subject's portrait. When
                // the vessel opens, the rungs peel away in reverse order.
                float u=bind?t:1-t;
                for(int k=0;k<15;k++){
                    float v=k/14f,h=Mathf.Clamp01((u-.43f*v)*5)*Mathf.Clamp01((1-u)*4);
                    if(h<=0)continue;
                    float phase=v*9f+u*7,dx=Mathf.Sin(phase)*(.68f+1.36f*(1-h));
                    var center=p+Vector3.forward*(v*2.24f-1.12f);
                    Stamp(center,Ink.Arc,.14f*h,2*Mathf.Abs(dx)*h,90);
                    Stamp(center+Vector3.right*dx,Ink.Speed,.36f*h,.36f*h,phase*27);
                    Stamp(center-Vector3.right*dx,Ink.Gold,.28f*h,.28f*h,phase*27);
                }
            }else if(repel){
                Stamp(p,Ink.Shield,1.8f*size,1.86f*size);
                for(int k=0;k<6;k++)Stamp(p+Facing(60*k)*(.58f+t),Ink.Wisp,size,.85f*size,k*60);
            }else{
                float radius=e.Beat==SoulBeat.Enter?1-t:t;
                for(int k=0;k<3;k++){
                    float angle=120*k+160*t;
                    Stamp(p+Facing(angle)*(.27f+radius),HideInk.Twist,.6f*size,1.52f*size,angle+67);
                }
                Stamp(p,Ink.Sigil,1.72f*size,.84f*size);
            }
            if(e.From==p || e.From.ToIntVec3().Fogged(map))continue;
            var axis=p-e.From;
            var side=new Vector3(-axis.z,0,axis.x).normalized;
            float bearing=axis.AngleFlat();
            for(int k=0;k<12;k++){
                float u=1.6f*t-.041f*k;
                if(u<=0 || u>=1)continue;
                float f=Mathf.Sin(u*Mathf.PI),w=(1-k/13f)*f;
                var q=e.From+axis*(repel?Mathf.Sin(u*Mathf.PI):u)+side*(.42f*f*Mathf.Sin(7*u));
                Stamp(q,bind||recall?Ink.Wisp:HideInk.Twist,.56f*w,1.35f*w,bearing);
                if(k==0)Stamp(q,Ink.Gold,.91f*f,.91f*f,bearing);
            }
        }
    }
}
