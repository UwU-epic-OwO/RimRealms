using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using D=RimDND.DamageFamily;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    readonly record struct Inheritance(string Name,Pawn Subject,Vector3 Origin,int Start,int Life,int Radius);
    readonly record struct Exhalation(Vector3 From,Vector3 Mouth,float Angle,float[] Lengths,D Element,int Start);
    readonly List<Inheritance> ancestrySigns=new();
    readonly List<Exhalation> exhalations=new();

    static bool VisibleFolk(Pawn p)=>p?.Spawned==true && !WorldRendererUtility.WorldRendered &&
        (p.GetComp<OriginComp>()?.ShowMotion??(!p.Dead && p.Map==Find.CurrentMap &&
            !p.Position.Fogged(p.Map) && !p.IsPsychologicallyInvisible())) && !MeleeAppearance.Captured(p);

    internal static void FolkSense(Pawn subject,string id,int radius){
        if(VisibleFolk(subject))subject.Map.GetComponent<SpellBursts>().Reveal(id,subject.DrawPos,radius,found:radius==0);
    }

    internal static void AncestryAt(Pawn subject,string name){
        if(!VisibleFolk(subject))return;
        var cue=name switch{
            "Heavenly Wings"=>BattleCue.Unfold,"Inner Radiance"=>BattleCue.Flare,"Necrotic Shroud"=>BattleCue.Undertone,
            "Goliath"=>BattleCue.RaiseWall,"Wolfein"=>BattleCue.Roar,"Monolyn"=>BattleCue.Grace,
            "Milira"=>BattleCue.Raise,"Rabbie"=>BattleCue.Volley,"Kiiro"=>BattleCue.Flurry,_=>BattleCue.Rend
        };
        int radius=name switch{"Inner Radiance" or "Necrotic Shroud"=>4,"Monolyn"=>6,"Wolfein"=>8,_=>0};
        var point=subject.DrawPos;
        CombatFeedback.Play(cue,point,subject.Map,particles:false);
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(3+radius).Contains(subject.Position))return;
        int life=name is "Heavenly Wings" or "Inner Radiance" or "Necrotic Shroud"?90:60;
        var signs=subject.Map.GetComponent<SpellBursts>().ancestrySigns;
        if(signs.Count>=32)signs.RemoveAt(0);
        point.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        signs.Add(new(name,subject,point,GenTicks.TicksGame,life,radius));
    }

    // A breath is an instantaneous attack. Freeze its origin and axis, even if
    // the target moves or dies. Sample clear lanes once, never during repaint.
    internal static void BreathAt(Pawn source,Pawn target,D element,bool line,int reach){
        if(!VisibleFolk(source) || target?.Map!=source.Map || target.Position==source.Position)return;
        var map=source.Map;
        var cue=element switch{D.Lightning=>BattleCue.Voltage,D.Cold=>BattleCue.Gale,
            D.Acid or D.Poison=>BattleCue.Venom,_=>BattleCue.Exhale};
        CombatFeedback.Play(cue,source.DrawPos,map,particles:false);
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(reach+1).Contains(source.Position))return;
        var origin=source.Position.ToVector3Shifted();
        origin.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        float angle=(target.Position.ToVector3Shifted()-origin).AngleFlat();
        var lengths=new float[line?1:9];
        for(int i=0;i<lengths.Length;i++){
            var dir=Facing(angle+LaneAngle(i,line));
            for(int d=reach;d>0;d--){
                var cell=(origin+dir*d).ToIntVec3();
                if(!cell.InBounds(map) || cell.Fogged(map) || !GenSight.LineOfSight(source.Position,cell,map,true))continue;
                lengths[i]=d;
                break;
            }
        }
        var list=map.GetComponent<SpellBursts>().exhalations;
        if(list.Count>=16)list.RemoveAt(0);
        list.Add(new(origin,origin+Muzzle(source),angle,lengths,element,GenTicks.TicksGame));
    }

    // DragonBody.InBreath allows a slope of .58 on either side of the axis.
    static float LaneAngle(int index,bool line)=>line?0:(index-4)*6.6f;

    [StaticConstructorOnStartup]
    static class AncestryInk
    {
        static float Feather(float x,float y){
            float spine=x-.23f*(1-y*y),taper=1-y*y;
            float barb=taper-1.75f*Mathf.Abs(spine)+.08f*Mathf.Sin(32*y-15*Mathf.Abs(spine));
            return Mathf.Clamp01(5*barb)*(.68f+.68f*Mathf.Clamp01(1-12*Mathf.Abs(spine)));
        }
        static float Mist(float x,float y){
            float v=(1-x*x-y*y)*(.59f+.15f*Mathf.Sin(13*y+9*x)+.19f*Mathf.Sin(19*x-6*y));
            return Mathf.Max(0,v);
        }
        internal static readonly Material Quill=Ink.Bake(new Color(.98f,.76f,.29f),Feather,64),
            LeftQuill=Ink.Bake(new Color(.98f,.76f,.29f),(x,y)=>Feather(-x,y),64),
            Raven=Ink.Bake(new Color(.24f,.06f,.41f),Feather,64),
            LeftRaven=Ink.Bake(new Color(.24f,.06f,.41f),(x,y)=>Feather(-x,y),64),
            Frost=Ink.Bake(new Color(.39f,.81f,1f),Mist,64),
            Venom=Ink.Bake(new Color(.46f,.86f,.14f),Mist,64),
            Acid=Ink.Bake(new Color(.79f,.99f,.16f),Feather,64);
    }

    void DrawAncestry(bool visible){
        if(ancestrySigns.Count==0 && exhalations.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(14):default;
        for(int i=exhalations.Count-1;i>=0;i--){
            var e=exhalations[i];
            float t=(now-e.Start)/50f;
            if(t<0 || t>=1){exhalations.RemoveAt(i);continue;}
            if(visible && view.Contains(e.From.ToIntVec3()) && !e.From.ToIntVec3().Fogged(map))DrawBreath(e,t);
        }
        for(int i=ancestrySigns.Count-1;i>=0;i--){
            var e=ancestrySigns[i];
            float t=(now-e.Start)/(float)e.Life;
            if(t<0 || t>=1 || e.Subject.Map!=map || visible && !VisibleFolk(e.Subject)){
                ancestrySigns.RemoveAt(i);
                continue;
            }
            if(!visible || !view.Contains(e.Subject.Position))continue;
            var p=e.Subject.DrawPos+MeleeAppearance.BodyOffset(e.Subject);
            p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            if(e.Radius>0 && t<.55f && !e.Origin.ToIntVec3().Fogged(map)){
                // The wave marks the activation radius, not a mobile aura.
                float u=t/.55f, r=e.Radius*u*(2-u), width=.38f*Mathf.Sin(u*Mathf.PI);
                var light=e.Name switch{"Necrotic Shroud"=>Ink.Daze,"Wolfein"=>Ink.Wisp,_=>Ink.Gold};
                for(int j=0;j<24;j++){
                    float a=15*j+u*24;
                    Stamp(e.Origin+Facing(a)*r,light,r*.29f,width,a);
                }
            }
            DrawHeritage(e.Name,p,t);
        }
    }

    static void DrawHeritage(string name,Vector3 p,float t){
        float size=Mathf.Clamp01(7*t)*Mathf.Clamp01(4*(1-t));
        if(name is "Heavenly Wings" or "Inner Radiance" or "Necrotic Shroud" or "Milira"){
            bool dark=name=="Necrotic Shroud",sun=name=="Inner Radiance";
            float open=Mathf.SmoothStep(0,1,t*3)*Mathf.Clamp01((1-t)*3);
            for(int side=-1;side<=1;side+=2){
                var quill=dark?(side<0?AncestryInk.LeftRaven:AncestryInk.Raven):
                    (side<0?AncestryInk.LeftQuill:AncestryInk.Quill);
                var shoulder=p+Vector3.right*(.34f*side)+Vector3.forward*.1f;
                for(int k=0;k<8;k++){
                    float angle=side*(16+open*(32+k*10)+9*Mathf.Sin(9*t-.2f*k));
                    float length=(2.28f-.18f*k)*open;
                    var dir=Facing(angle);
                    Stamp(shoulder+dir*(length*.52f),quill,size*.51f,length,angle);
                    if(k%2==0)Stamp(shoulder+dir*length,dark?Ink.Daze:Ink.Flash,.3f*size,.58f*size,angle);
                }
            }
            var crown=p+Vector3.forward*(1+.21f*open);
            Stamp(crown,dark?Ink.Sigil:Ink.Halo,1.7f*size,.56f*size);
            if(sun)Stamp(crown,Ink.Gold,1.8f*size,2.35f*size);
        }else if(name=="Goliath"){
            var ground=p-Vector3.forward*.46f;
            Stamp(ground,Ink.Halo,3.4f*size,1.63f*size);
            for(int k=0;k<12;k++){
                float u=Mathf.Clamp01(1.42f*t-.1f*(k%4));
                var q=ground+Facing(k*30)*(1.15f+.55f*u);
                q.z+=.95f*u;
                Stamp(q,Ink.Down,.47f*size,1.18f*Mathf.Sin(Mathf.PI*u),180);
            }
        }else if(name is "Wolfein" or "Monolyn" or "Rabbie"){
            var q=p+Vector3.forward*(1.18f+.45f*t);
            bool moon=name=="Rabbie";
            Stamp(q,moon?Ink.Sigil:Ink.Halo,1.25f*size,1.25f*size,90*t);
            Stamp(q,moon?Ink.Daze:Ink.Gold,.8f*size,1.2f*size);
            for(int side=-1;side<=1;side+=2)for(int k=0;k<3;k++){
                float u=Mathf.Clamp01(1.5f*t-.21f*k);
                var arm=q+Vector3.right*(side*(.57f+u));
                Stamp(arm,moon?Ink.Arc:Ink.Wisp,.9f*size,Mathf.Sin(u*Mathf.PI),moon?0:90);
            }
        }else{
            // The three slashes flare out from the flanks. No simulated
            // weapon, hand or pawn movement conflicts with animation mods.
            for(int side=-1;side<=1;side+=2)for(int k=0;k<3;k++){
                float u=Mathf.Clamp01(1.45f*t-.22f*k);
                var q=p+Vector3.right*(side*(.56f+.21f*k+.34f*u))+Vector3.forward*(u-.5f);
                Stamp(q,name=="Revia"?Ink.Rage:name=="Kiiro"?AncestryInk.Quill:Ink.Sickle,
                    .33f*size,1.62f*Mathf.Sin(Mathf.PI*u),side*30);
            }
        }
    }

    static void DrawBreath(Exhalation e,float t){
        bool line=e.Lengths.Length==1;
        if(e.Element==D.Lightning){
            // Bronze Dragonborn send a branching fan. Blue use a single bolt.
            int jitter=(int)(t*12),steps=line?18:10;
            for(int lane=0;lane<e.Lengths.Length;lane+=2){
                float reach=e.Lengths[lane]*Mathf.Clamp01(10*t);
                if(reach<=0)continue;
                float yaw=e.Angle+LaneAngle(lane,line);
                var axis=Facing(yaw);
                var cross=Facing(yaw+90);
                var last=e.Mouth;
                for(int i=1;i<=steps;i++){
                    var q=Vector3.Lerp(e.Mouth,e.From+axis*reach,(float)i/steps)+cross*(.23f*Mathf.Sin(i*71+jitter*28+lane));
                    Segment(last,q,(1-t)*(line?1.2f:.76f));
                    if(i%3==0)Stamp(q,Ink.Wisp,1.8f*(1-t),1.1f*(1-t),yaw);
                    last=q;
                }
            }
            return;
        }
        var mist=e.Element switch{D.Cold=>AncestryInk.Frost,D.Poison or D.Acid=>AncestryInk.Venom,_=>Ink.Fire};
        var tip=e.Element switch{D.Cold=>Ink.Arc,D.Poison=>Ink.Speed,D.Acid=>AncestryInk.Acid,_=>Ink.Gold};
        for(int i=0;i<e.Lengths.Length;i++){
            float angle=e.Angle+LaneAngle(i,line),length=e.Lengths[i];
            if(length<=0)continue;
            var axis=Facing(angle);
            for(int j=0;j<(line?12:4);j++){
                float u=(t-(line?.054f:.14f)*j-.024f*(i%3))/(line?.38f:.52f);
                if(u<=0 || u>=1)continue;
                float progress=1-(1-u)*(1-u),scale=Mathf.Sin(u*Mathf.PI);
                float width=(line?1.12f:.48f+2.3f*progress)*scale;
                var q=Vector3.Lerp(e.Mouth,e.From+axis*length,progress);
                Stamp(q,mist,width,Mathf.Min(length,3.8f)*scale,angle);
                Stamp(q,tip,.37f*scale,1.24f*scale,angle+17*Mathf.Sin(13*i+4*j));
            }
        }
    }
}
