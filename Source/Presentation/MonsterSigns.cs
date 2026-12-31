using System.Collections.Generic;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

internal static class MonsterSigns
{
    internal static void Swing(Pawn p,Pawn target,string part,int head){
        if(p.GetComp<OriginComp>()?.ShowMotion!=true || target.GetComp<OriginComp>()?.ShowMotion==false)return;
        if(head>=0)HydraMotion.Bite(p,head);
        bool bite=part is "Teeth" or "HeadAttackTool";
        CombatFeedback.Play(bite?BattleCue.Rend:BattleCue.Flurry,p.DrawPos,p.Map,particles:false,gain:head>=0?.48f:.72f);
        p.Map.GetComponent<SpellBursts>().MonsterMark(p,target.DrawPos,bite?1:0,head,0);
    }
    internal static void Sweep(Pawn p,bool wing,int radius,bool warn){
        if(p.GetComp<OriginComp>()?.ShowMotion!=true)return;
        CombatFeedback.Play(warn?BattleCue.Roar:wing?BattleCue.Gale:BattleCue.Hammer,p.DrawPos,p.Map,particles:false);
        p.Map.GetComponent<SpellBursts>().MonsterMark(p,p.DrawPos,warn?2:wing?3:4,-1,radius);
    }
}

public sealed partial class SpellBursts
{
    readonly record struct BeastMark(Pawn Pawn,Vector3 Origin,Vector3 Target,int Kind,int Head,int Radius,int Start);
    readonly List<BeastMark> beastMarks=new();
    internal void MonsterMark(Pawn p,Vector3 target,int kind,int head,int radius){
        if(beastMarks.Count<96)beastMarks.Add(new(p,p.DrawPos,target,kind,head,radius,GenTicks.TicksGame));
    }
    void DrawMonsterMarks(bool visible){
        for(int i=beastMarks.Count-1;i>=0;i--){
            var e=beastMarks[i];
            float t=(GenTicks.TicksGame-e.Start)/(e.Kind==2?24f:18f);
            if(t>=1 || t<0){beastMarks.RemoveAt(i);continue;}
            if(!visible || !VisibleFolk(e.Pawn))continue;
            Vector3 a=e.Origin,b=e.Target;
            if(e.Kind==2)a=e.Pawn.DrawPos;
            a.y=b.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            float size=Mathf.Sin(t*Mathf.PI);
            if(e.Kind>=2){
                bool warning=e.Kind==2,wind=e.Kind==3;
                float r=e.Radius*(warning?1:Mathf.Sqrt(t));
                for(int k=0;k<32;k++){
                    float yaw=k*11.25f+(warning?18:wind?40:225)*t;
                    var q=a+Vector3Utility.FromAngleFlat(yaw)*r;
                    if(!q.ToIntVec3().InBounds(map) || q.ToIntVec3().Fogged(map))continue;
                    Stamp(q,warning?Ink.Gold:wind?Ink.Arc:Ink.Fire,warning?.25f:r*.33f,warning?.12f+.12f*t:.55f*size,yaw);
                    if(wind && k%2==0)Stamp(q,Ink.Flash,.14f*size,1.6f*size,yaw);
                }
                continue;
            }
            if(e.Head>=0){
                a+=HydraMotion.Socket(e.Pawn,e.Head);
                var q=Vector3.Lerp(a,b,Mathf.Min(1,2*t));
                Stamp((a+q)/2,Ink.Wisp,.15f*size,(a-q).magnitude,(q-a).AngleFlat());
                Stamp(q,Ink.Gold,.41f*size,.41f*size);
            }
            float angle=(b-a).AngleFlat();
            if(e.Kind==1){
                for(int side=-1;side<=1;side+=2)
                    for(int tooth=-1;tooth<=1;tooth++){
                        var q=b+Vector3Utility.FromAngleFlat(angle)*(.18f*tooth)+
                            Vector3Utility.FromAngleFlat(angle+90)*side*(.04f+.48f*(1-t)*(1-t));
                        Stamp(q,Ink.Gold,.16f*size,.45f*size,angle+90*side);
                    }
            }else for(int k=-1;k<=1;k++){
                float yaw=angle+45;
                var q=b+Vector3Utility.FromAngleFlat(yaw+90)*(.17f*k)+Vector3Utility.FromAngleFlat(yaw)*(t-.45f);
                Stamp(q,Ink.Fire,.16f*size,1.42f*size,yaw);
                Stamp(q,Ink.Flash,.07f*size,1.2f*size,yaw);
            }
        }
    }
}
