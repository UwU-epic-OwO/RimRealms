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
        if(!wing && !warn && p.GetComp<MonsterCombat>() is {} c)c.spinUntil=GenTicks.TicksGame+18;
        CombatFeedback.Play(warn?BattleCue.Roar:wing?BattleCue.Gale:BattleCue.Hammer,p.DrawPos,p.Map,particles:false);
        p.Map.GetComponent<SpellBursts>().MonsterMark(p,p.DrawPos+p.Rotation.FacingCell.ToVector3(),warn?2:wing?3:4,-1,radius);
    }
}

public sealed partial class SpellBursts
{
    readonly record struct BeastMark(Pawn Pawn,Vector3 Origin,Vector3 Target,int Kind,int Head,int Radius,int Start);
    readonly List<BeastMark> beastMarks=new();
    internal void MonsterMark(Pawn p,Vector3 target,int kind,int head,int radius){
        if(beastMarks.Count<96)beastMarks.Add(new(p,p.DrawPos,target,kind,head,radius,GenTicks.TicksGame));
    }
    void DragonArc(Vector3 a,float heading,float t,int radius,bool wings){
        float size=Mathf.Sin(Mathf.PI*t);
        void Stroke(Vector3 from,Vector3 to,Material mat,float width){
            var q=to.ToIntVec3();
            if(!q.InBounds(map) || q.Fogged(map))return;
            Stamp((from+to)*.5f,mat,width,(to-from).magnitude*1.15f,(to-from).AngleFlat());
        }
        if(wings){
            // Two hinged spars and a fan of trailing rays follow the downstroke.
            foreach(int side in new[]{-1,1}){
                float angle=heading+side*(46+85*t);
                var root=a+Vector3Utility.FromAngleFlat(heading+side*90)*.48f;
                var elbow=root+Vector3Utility.FromAngleFlat(angle-20*side)*1.15f;
                var tip=elbow+Vector3Utility.FromAngleFlat(angle+21*side)*(1.15f+.6f*size);
                Stroke(root,elbow,Ink.Flash,.18f*size);
                Stroke(elbow,tip,Ink.Flash,.15f*size);
                for(int i=0;i<7;i++){
                    var hinge=Vector3.Lerp(tip,elbow,i/7f);
                    var end=hinge+Vector3Utility.FromAngleFlat(angle+side*(69+i*9))*(1.1f-i*.075f)*size;
                    Stroke(hinge,end,Ink.Arc,.23f*size);
                }
                for(int i=0;i<9;i++){
                    float yaw=heading+side*(40+12*i);
                    var q=a+Vector3Utility.FromAngleFlat(yaw)*radius*Mathf.Sqrt(t);
                    Stroke(q,q+Vector3Utility.FromAngleFlat(yaw)*size*.55f,Ink.Wisp,.16f*size);
                }
            }
        }else{
            float yaw=heading+180+360*t;
            Vector3 prev=a;
            for(int i=1;i<=12;i++){
                var point=a+Vector3Utility.FromAngleFlat(yaw-i*3)*radius*(i/12f);
                Stroke(prev,point,Ink.Gold,(.42f-.023f*i)*size);
                prev=point;
            }
            for(int i=1;i<=22;i++){
                var q=a+Vector3Utility.FromAngleFlat(yaw-36-i*6)*radius;
                Stroke(prev,q,Ink.Fire,(.32f-.013f*i)*size);
                prev=q;
            }
        }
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
            if(e.Kind>=3){
                DragonArc(a,e.Kind==3?e.Pawn.Rotation.AsAngle:(b-a).AngleFlat(),t,e.Radius,e.Kind==3);
                continue;
            }
            if(e.Kind==2){
                float r=e.Radius;
                for(int k=0;k<32;k++){
                    float yaw=k*11.25f+18*t;
                    var q=a+Vector3Utility.FromAngleFlat(yaw)*r;
                    if(!q.ToIntVec3().InBounds(map) || q.ToIntVec3().Fogged(map))continue;
                    Stamp(q,Ink.Gold,.30f,.18f+.14f*t,yaw);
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
