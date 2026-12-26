using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // A snapshot belongs to the contact cell. A pawn can die, start fleeing,
    // or become untargetable on the very tick when the spell takes effect.
    readonly record struct MindSign(string Id,Vector3 Point,Vector3 From,int Start,int Life,
        bool Saved,bool Partial,bool Alternate);
    readonly record struct Chorus(string Id,Vector3 Origin,float[] Reach,int Start);
    readonly List<MindSign> mindSigns=new();
    readonly List<Chorus> choruses=new();

    internal static void MindAt(string id,Thing victim,Pawn source=null,bool saved=false,bool damage=false,bool alternate=false){
        if(victim==null || victim.Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered ||
            !VisiblePatient(victim) || !Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(victim.Position))return;
        var fx=victim.Map.GetComponent<SpellBursts>();
        var point=victim.DrawPos;
        if(!point.ToIntVec3().InBounds(victim.Map))return;
        var from=source!=victim && victim is Pawn subject && fx.VisibleSender(source,subject)?source.DrawPos:point;
        if(!from.ToIntVec3().InBounds(victim.Map))from=point;
        from.y=point.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        int life=saved?35:id switch{
            "maze" or "imprisonment" or "sequester" or "modifyMemory"=>78,
            "psychicScream" or "banishment" or "irresistibleDance"=>61,
            "mindSliver" or "mockery"=>35,_=>48
        };
        if(fx.mindSigns.Count>=64)fx.mindSigns.RemoveAt(0);
        fx.mindSigns.Add(new(id,point,from,GenTicks.TicksGame,life,saved,saved && damage,alternate));
    }

    // The pulse shows where a crowd spell searched. Only the selected targets
    // receive the personal marks, including on spells with a target cap.
    void MindWave(string id,IntVec3 center,int radius){
        var origin=center.ToVector3Shifted();
        origin.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        var lanes=new float[id=="psychicScream"?36:24];
        for(int i=0;i<lanes.Length;i++){
            var dir=Facing(i*360f/lanes.Length);
            for(int r=1;r<=radius;r++){
                var cell=(origin+dir*r).ToIntVec3();
                if(!SpellGeometry.Contains(map,center,cell,radius))break;
                lanes[i]=r;
            }
        }
        if(choruses.Count>=6)choruses.RemoveAt(0);
        choruses.Add(new(id,origin,lanes,GenTicks.TicksGame));
    }

    [StaticConstructorOnStartup]
    static class Psyche
    {
        static float Edge(float delta,float width=.058f)=>1.4f/(1+delta*delta/(width*width));
        static float Eye(float x,float y){
            float t=Mathf.Max(0,.9f-x*x);
            return Edge(Mathf.Abs(y)-.69f*t)*Mathf.Clamp01(t*10)+
                Edge(x,.095f)*Mathf.Clamp01((.44f-Mathf.Abs(y))*10);
        }
        static float Labyrinth(float x,float y){
            float q=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
            // Alternating gaps and returning walls give the seal a visible path.
            float a=y>.7f && Mathf.Abs(x)<.15f?0:Edge(q-.87f,.027f);
            float b=x<-.42f && Mathf.Abs(y)<.15f?0:Edge(q-.59f,.028f);
            float c=y<-.2f && Mathf.Abs(x)<.15f?0:Edge(q-.31f,.029f);
            float wall=x>.31f && x<.59f || x<-.59f && x>-.87f?Edge(y-.21f,.023f):0;
            return a+b+c+wall;
        }
        static float Note(float x,float y){
            float stem=Edge(x-.075f,.068f)*Mathf.Clamp01((.56f-Mathf.Abs(y-.13f))*12);
            float flag=Edge(y+.52f*x-.74f)*Mathf.Clamp01(10*(.26f-Mathf.Abs(x-.31f)));
            return stem+flag+Mathf.Clamp01(2-19*(x+.16f)*(x+.16f)-25*(y+.41f)*(y+.41f));
        }
        static float Crest(float x,float y){
            var span=Mathf.Abs(x);
            return (Edge(y-.6f+1.76f*Mathf.Min(span,Mathf.Abs(span-.82f)),.085f)
                +Edge(y+.46f,.085f))*Mathf.Clamp01((.83f-span)*9);
        }
        internal static readonly Material Gaze=Ink.Bake(new Color(.94f,.18f,.56f),Eye),
            Maze=Ink.Bake(new Color(.63f,.42f,1f),Labyrinth),
            Melody=Ink.Bake(new Color(1f,.54f,.21f),Note,64),
            Crown=Ink.Bake(new Color(1f,.79f,.21f),Crest,64),
            Voice=Ink.Bake(new Color(.88f,.24f,.99f),(x,y)=>Edge(y-.21f*Mathf.Sin(9*x),.15f)*Mathf.Clamp01((1-Mathf.Abs(x))*6),64),
            Thorn=Ink.Bake(new Color(.98f,.24f,.52f),(x,y)=>Mathf.Clamp01(8*(.8f-1.67f*Mathf.Abs(x)-Mathf.Abs(y))),64);
    }

    void DrawMinds(bool visible){
        if(mindSigns.Count==0 && choruses.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(3):default;
        for(int i=choruses.Count-1;i>=0;i--){
            var wave=choruses[i];
            float t=(now-wave.Start)/52f;
            if(t<0 || t>=1){choruses.RemoveAt(i);continue;}
            if(!visible || !view.ExpandedBy(8).Contains(wave.Origin.ToIntVec3()) || wave.Origin.ToIntVec3().Fogged(map))continue;
            bool scream=wave.Id=="psychicScream";
            var ink=wave.Id switch{
                "eyebite"=>Psyche.Gaze,"compulsion"=>Ink.Fear,"psychicScream"=>Psyche.Voice,_=>Ink.Wisp
            };
            float progress=1-(1-t)*(1-t),fade=Mathf.Sin(t*Mathf.PI);
            for(int n=0;n<wave.Reach.Length;n++){
                float angle=n*360f/wave.Reach.Length;
                float r=wave.Reach[n]*progress;
                if(r<.35f)continue;
                var along=Facing(angle);
                var p=wave.Origin+along*r;
                Stamp(p,ink,(scream?.22f:.31f)*r,.85f*fade,angle);
                if(scream && n%2==0)Stamp(p-along*.43f,Ink.Daze,.38f*fade,.83f*fade,angle);
            }
        }
        for(int i=mindSigns.Count-1;i>=0;i--){
            var mark=mindSigns[i];
            int age=now-mark.Start;
            if(age<0 || age>=mark.Life){mindSigns.RemoveAt(i);continue;}
            var cell=mark.Point.ToIntVec3();
            if(!visible || !view.Contains(cell) || cell.Fogged(map))continue;
            DrawMindContact(mark,(float)age/mark.Life);
        }
    }

    static void DrawMindContact(MindSign m,float t){
        var p=m.Point;
        var head=p+Vector3.forward*.54f;
        float f=Mathf.Sin(t*Mathf.PI),u=1-(1-t)*(1-t);
        float rise=Mathf.Clamp01(t*6)*Mathf.Clamp01((1-t)*4);
        var axis=p-m.From;
        if(axis.sqrMagnitude>.1f && t<.32f && !m.From.ToIntVec3().Fogged(Find.CurrentMap)){
            // Short directional accent, never a second projectile or a beam
            // following the victim through walls as they flee.
            float yaw=axis.AngleFlat(),length=Mathf.Min(axis.magnitude,3f);
            var end=head-axis.normalized*(length*(1-t/.32f));
            Stamp(end,Psyche.Voice,length*.48f,.6f*(1-t/.32f),yaw+90);
        }
        if(m.Saved){
            Stamp(head,Ink.Shield,1.42f*f,.93f*f);
            for(int i=-1;i<=1;i+=2){
                var q=head+new Vector3(i*(.3f+u),0,.44f*u);
                var fragment=m.Id switch{
                    "mindSliver" or "befuddlement" or "psychicScream"=>Psyche.Thorn,
                    "bestowCurse" or "hex" or "geas"=>Ink.Sigil,
                    "charmPerson" or "charmMonster" or "enthrall"=>Ink.Charm,
                    "phantasmalKiller" or "phantasmalForce" or "eyebite"=>Psyche.Gaze,
                    "laughter" or "whispers"=>Psyche.Melody,_=>Ink.Wisp
                };
                Stamp(q,fragment,.78f*(1-t),.84f*(1-t),i*33);
            }
            if(m.Partial)Stamp(p,Psyche.Voice,1.72f*f,.81f*f,21);
            return;
        }
        switch(m.Id){
            case "mindSliver":case "befuddlement":
                bool shatter=m.Id=="befuddlement";
                for(int n=0;n<(shatter?9:3);n++){
                    float yaw=shatter?n*40+21:24+155*n;
                    float r=.17f+Mathf.Abs(t-.28f)*(shatter?3.2f:1.93f);
                    Stamp(head+Facing(yaw)*r,Psyche.Thorn,.47f*rise,1.69f*(1-t),yaw);
                }
                Stamp(head,Ink.Daze,1.29f*f,1.7f*f,31);
                break;
            case "maze":
                float size=3.62f*rise;
                Stamp(p,Psyche.Maze,size,size*.86f,-58*(1-u));
                Stamp(p,Ink.Sigil,size*1.16f,size*1.16f,t*128);
                for(int n=0;n<4;n++)Stamp(p+Facing(n*90+90*u)*(1.9f-.7f*u),Ink.Arc,.38f*f,1.2f*f,n*90+90*u);
                break;
            case "banishment":case "sequester":case "imprisonment":
                bool gentle=m.Id=="sequester";
                Stamp(p,gentle?Ink.Shield:Ink.Sigil,2.45f*rise,2.78f*rise,75*t);
                for(int n=-2;n<=2;n++){
                    float dx=n*(.16f+.54f*(1-u));
                    Stamp(p+Vector3.right*dx,gentle?Ink.Wisp:Ink.Arc,.47f*f,(3.55f-.59f*Mathf.Abs(n))*rise);
                }
                break;
            case "fleshStone":case "holdMonster":
                for(int n=0;n<8;n++){
                    float yaw=n*45+70*u;
                    var q=p+Facing(yaw)*(.52f+1.12f*(1-u));
                    Stamp(q,m.Id=="holdMonster"?Ink.Grip:WorkInk.Shard,.63f*rise,.96f*rise,yaw+22);
                }
                break;
            case "psychicScream":case "whispers":case "mockery":
                bool scream=m.Id=="psychicScream";
                for(int k=0;k<(scream?7:3);k++){
                    float yaw=k*(scream?51.43f:120)+23*t;
                    var q=head+Facing(yaw)*(.41f+.85f*u);
                    Stamp(q,scream?Psyche.Thorn:Psyche.Voice,.54f*rise,1.07f*(1-t),yaw);
                }
                Stamp(head,Psyche.Voice,1.82f*f,.98f*f,10*Mathf.Sin(t*28));
                if(scream)Stamp(head,Ink.Daze,1.36f*rise,2.17f*f,t*126);
                break;
            case "irresistibleDance":case "laughter":
                for(int k=0;k<5;k++){
                    float yaw=k*72+t*224;
                    var note=head+Facing(yaw)*.94f+Vector3.forward*(u*.84f-.23f);
                    Stamp(note,Psyche.Melody,.7f*f,.97f*f,12*Mathf.Sin(k+9*t));
                }
                break;
            case "eyebite":case "blindness":case "phantasmalForce":case "phantasmalKiller":case "compulsion":
                var gaze=head+Vector3.forward*(.4f+.42f*u);
                bool deaf=m.Id=="blindness" && m.Alternate;
                bool sleep=m.Id=="eyebite" && m.Alternate;
                Stamp(gaze,deaf?Psyche.Voice:Psyche.Gaze,1.85f*rise,(sleep?1-u:1)*rise*1.27f);
                if(m.Id=="blindness")Stamp(gaze,Ink.Arc,.69f*f,2.4f*f,-53);
                else if(sleep)Stamp(head,Ink.Wisp,2.3f*f,1.3f*f);
                else for(int n=-1;n<=1;n+=2)
                    Stamp(head+Vector3.right*(n*(.39f+.66f*(1-u))),Psyche.Thorn,.51f*f,1.84f*f,n*22);
                break;
            case "modifyMemory":case "charmPerson":case "charmMonster":case "enthrall":
                bool memory=m.Id=="modifyMemory";
                for(int n=0;n<5;n++){
                    float angle=n*72+t*157;
                    var q=head+Facing(angle)*(.45f+.72f*(memory?u:1-u))+Vector3.forward*(memory?u:0);
                    Stamp(q,memory?Ink.Wisp:Ink.Daze,.81f*f,.61f*f,angle);
                }
                Stamp(head,memory?Ink.Arc:Ink.Charm,1.21f*f,1.25f*f,memory?45:0);
                break;
            case "dominateMonster":case "dominatePerson":case "dominateBeast":
            case "massSuggestion":case "suggestion":case "command":
                var crown=head+Vector3.forward*(.51f+.67f*(1-u));
                Stamp(crown,Psyche.Crown,1.32f*rise,.87f*rise);
                if(m.Id.StartsWith("dominate",System.StringComparison.Ordinal))
                    for(int n=-1;n<=1;n++)Stamp(crown+new Vector3(n*.43f,0,-.55f),Ink.Arc,.25f*f,1.39f*f,n*9);
                else Stamp(head,Ink.Down,.87f*f,.61f*f);
                break;
            default:
                // Geas, Hex and Bestow Curse use the same hooked curse brand.
                Stamp(p,Ink.Sigil,2.11f*rise,2.11f*rise,128*t);
                for(int k=0;k<3;k++){
                    float angle=k*120+128*t;
                    Stamp(p+Facing(angle)*(1.47f-u*.87f),Psyche.Thorn,.5f*f,1.43f*f,angle-26);
                }
                break;
        }
    }
}
