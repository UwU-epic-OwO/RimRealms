using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

internal enum SubclassSign { Bind, Burst, Fragment, Dread, Topple, Ward, Pierce, Mystic, Echo, Palm, Rime, Splinter, Hunger, Efreet, Fangs }

public sealed partial class SpellBursts
{
    // A contact is already resolved. Keep the flash on the struck cell, including
    // lethal hits. Links are snapshots of visible contacts, never homing shots.
    readonly record struct Rider(SubclassSign Kind,Vector3 At,Vector3 From,Pawn Sender,int Tick,int Life,bool Applied,bool Rooted);
    readonly List<Rider> subclassSigns=new();

    internal static void SubclassHit(SubclassSign kind,Pawn target,Pawn sender,bool applied=false,bool rooted=false){
        if(target?.GetComp<OriginComp>()?.ShowMotion!=true || target.Downed || WorldRendererUtility.WorldRendered ||
            MeleeAppearance.Captured(target))return;
        var map=target.Map;
        var at=target.DrawPos+MeleeAppearance.BodyOffset(target);
        bool secondary=kind is SubclassSign.Fragment or SubclassSign.Echo or SubclassSign.Splinter;
        if(!secondary){
            var cue=kind switch{
                SubclassSign.Bind=>BattleCue.Shackle, SubclassSign.Burst=>BattleCue.Refraction,
                SubclassSign.Dread=>BattleCue.Discord, SubclassSign.Topple=>BattleCue.Hammer,
                SubclassSign.Ward=>BattleCue.Bind, SubclassSign.Pierce=>BattleCue.Sever,
                SubclassSign.Mystic=>BattleCue.Flurry, SubclassSign.Palm=>BattleCue.Gale,
                SubclassSign.Rime=>BattleCue.Frost, SubclassSign.Hunger=>BattleCue.Drag,
                SubclassSign.Fangs=>BattleCue.Rend,
                _=>BattleCue.Kindle
            };
            CombatFeedback.Play(cue,at,map,particles:false);
        }
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(target.Position))return;
        var fx=map.GetComponent<SpellBursts>();
        if(sender==target || !fx.VisibleSender(sender,target))sender=null;
        var from=sender?.DrawPos??at;
        at.y=from.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        int life=kind switch{
            SubclassSign.Palm or SubclassSign.Hunger or SubclassSign.Ward=>42,
            SubclassSign.Pierce or SubclassSign.Fragment=>21,
            _=>32
        };
        if(fx.subclassSigns.Count>=32)fx.subclassSigns.RemoveAt(0);
        fx.subclassSigns.Add(new(kind,at,from,sender,GenTicks.TicksGame,life,applied,rooted));
    }

    [StaticConstructorOnStartup]
    static class RiderInk
    {
        static float Stroke(float d,float w)=>Mathf.Clamp01(1.45f-Mathf.Abs(d)/w);
        static float Finger(float x,float y,float tip)=>Stroke(x,.078f)*Mathf.Clamp01(12*(tip-y))*Mathf.Clamp01(8*(y+.19f));
        static float Hand(float x,float y){
            float heel=Mathf.Clamp01(1.8f-7*x*x-5*(y+.29f)*(y+.29f));
            float thumb=Stroke(x+.55f+.54f*y,.105f)*Mathf.Clamp01(11*(.15f-y))*Mathf.Clamp01(8*(y+.53f));
            return heel+thumb+Finger(x+.33f,y,.68f)+Finger(x+.11f,y,.86f)+Finger(x-.11f,y,.74f)+Finger(x-.33f,y,.48f);
        }
        static float Crystal(float x,float y){
            float d=1-Mathf.Abs(y)-Mathf.Abs(x)*1.3f;
            return Mathf.Clamp01(d*12)*(.72f+Stroke(x+.11f,.12f));
        }
        static float Crescent(float x,float y)=>Stroke(x*x+y*y-.68f,.085f)*Mathf.Clamp01(2*y);
        internal static readonly Material Palm=Ink.Bake(new Color(.24f,1f,.82f),Hand),
            Ice=Ink.Bake(new Color(.32f,.9f,1f),Crystal,64),
            Thorn=Ink.Bake(new Color(.82f,.03f,.33f),Crystal,64),
            Wave=Ink.Bake(new Color(.25f,1f,.85f),Crescent),
            Omen=Ink.Bake(new Color(.89f,.18f,.97f),Crescent);
    }

    void DrawSubclass(bool visible){
        for(int i=subclassSigns.Count-1;i>=0;i--){
            var e=subclassSigns[i];
            int age=GenTicks.TicksGame-e.Tick;
            if(age<0 || age>=e.Life){subclassSigns.RemoveAt(i);continue;}
            var p=e.At;
            if(!visible || !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(p.ToIntVec3()) ||
                !p.ToIntVec3().InBounds(map) || p.ToIntVec3().Fogged(map))continue;
            float t=(float)age/e.Life, fade=1-t, pulse=Mathf.Sin(Mathf.PI*t), spread=1-fade*fade*fade;
            bool linked=e.Sender!=null && e.Sender.Map==map && e.Sender.GetComp<OriginComp>()?.ShowMotion==true &&
                !MeleeAppearance.Captured(e.Sender) && (e.Sender.DrawPos-e.From).MagnitudeHorizontal()<2.5f &&
                (p-e.From).sqrMagnitude>.04f && e.From.ToIntVec3().InBounds(map) && !e.From.ToIntVec3().Fogged(map);
            var from=linked?e.From:p;
            float yaw=linked?(p-from).AngleFlat():0;
            switch(e.Kind){
                case SubclassSign.Bind:
                    for(int k=0;k<3;k++){
                        float a=120*k+t*115;
                        Stamp(p+Facing(a)*(.28f+.84f*fade*fade),RiderInk.Wave,.98f*fade,.85f*fade,a);
                    }
                    if(e.Applied)Stamp(p+Vector3.back*.21f,Ink.Grip,1.62f*pulse,1.28f*pulse,t*28);
                    break;
                case SubclassSign.Burst:
                    Stamp(p,Ink.Halo,2.1f*spread,2.1f*spread*fade,90*t);
                    Stamp(p,Ink.Flash,2.8f*fade,2.8f*fade,t*91);
                    break;
                case SubclassSign.Fragment:
                case SubclassSign.Splinter:
                    bool ice=e.Kind==SubclassSign.Splinter;
                    if(linked)Stamp(Vector3.Lerp(from,p,spread),ice?RiderInk.Ice:Ink.Sword,.41f*fade,.96f*fade,yaw);
                    if(ice)RimeContact(p,t,e.Applied,.72f);
                    else Stamp(p,Ink.Gold,1.38f*pulse,1.38f*pulse,t*120);
                    break;
                case SubclassSign.Dread:
                    var eye=p+Vector3.forward*(.45f+spread*.72f);
                    for(int k=0;k<2;k++)Stamp(eye,RiderInk.Omen,1.64f*pulse,.82f*pulse,k*180);
                    Stamp(eye,RiderInk.Thorn,.43f*pulse,.72f*pulse);
                    if(e.Applied)Stamp(p,Ink.Fear,1.19f*fade,1.39f*fade);
                    break;
                case SubclassSign.Topple:
                    Stamp(p+Vector3.forward*(1.36f-1.9f*spread),Ink.Down,1.65f*fade,1.4f*fade);
                    if(e.Applied)Stamp(p+Vector3.back*.54f,Ink.Halo,2.6f*pulse,.64f*pulse);
                    break;
                case SubclassSign.Ward:
                case SubclassSign.Hunger:
                    bool ward=e.Kind==SubclassSign.Ward;
                    for(int k=0;k<3;k++){
                        float a=120*k+130*t;
                        Stamp(p+Facing(a)*(.61f+.51f*fade),ward?RiderInk.Wave:RiderInk.Thorn,.85f*fade,1.1f*fade,a+32);
                        if(!linked || !e.Applied)continue;
                        var q=Vector3.Lerp(p,from,Mathf.SmoothStep(0,1,t))+Facing(a)*pulse*.65f;
                        Stamp(q,ward?Ink.Speed:Ink.Daze,.58f*pulse,.84f*pulse,yaw);
                    }
                    if(e.Rooted)Stamp(p+Vector3.back*.25f,Ink.Vines,1.64f*pulse,1.23f*pulse);
                    break;
                case SubclassSign.Pierce:
                    Stamp(p,Ink.Arc,1.05f*fade,3.3f*fade,yaw);
                    Stamp(p+Facing(yaw)*spread*.76f,RiderInk.Ice,.44f*fade,1.8f*fade,yaw);
                    break;
                case SubclassSign.Mystic:
                case SubclassSign.Echo:
                case SubclassSign.Palm:
                    bool palm=e.Kind==SubclassSign.Palm;
                    float size=palm?1.45f:e.Kind==SubclassSign.Mystic?1.05f:.82f;
                    if(linked){
                        for(int k=0;k<3;k++){
                            float f=Mathf.Clamp01((t-.06f*k)*2.56f);
                            float w=size*(.56f+f)*Mathf.Sin(f*Mathf.PI);
                            if(w>.04f)Stamp(Vector3.Lerp(from,p,f),RiderInk.Wave,1.45f*w,w,yaw);
                        }
                    }
                    float h=size*Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.11f)*1.13f));
                    Stamp(p+Vector3.forward*.46f*spread,RiderInk.Palm,h,h,-12);
                    Stamp(p,Ink.Speed,2f*size*fade,2f*size*fade,yaw);
                    if(e.Applied)Stamp(p+Vector3.back*.5f,Ink.Down,1.9f*pulse,.95f*pulse);
                    break;
                case SubclassSign.Rime:
                    RimeContact(p,t,e.Applied,1);
                    break;
                case SubclassSign.Efreet:
                    for(int k=0;k<4;k++){
                        float a=90*k+230*t;
                        Stamp(p+Facing(a)*.69f*fade+Vector3.forward*spread,Ink.Fire,.39f*fade,1.16f*fade,a+35);
                    }
                    break;
                case SubclassSign.Fangs:
                    // The wolf is a damage bonus. The jaws mark each actual
                    // pulse on the quarry without suggesting a new summon.
                    float bite=(e.Applied?1.22f:.9f)*Mathf.Min(1,fade*2);
                    for(int side=-1;side<=1;side+=2){
                        var jaw=p+Vector3.forward*(side*(.08f+.52f*fade*fade*fade));
                        Stamp(jaw,RiderInk.Omen,1.76f*bite,1.28f*bite,side==1?0:180);
                        for(int tooth=-1;tooth<=1;tooth+=2)
                            Stamp(jaw+new Vector3(tooth*.43f,0,side*.2f)*bite,RiderInk.Thorn,.27f*bite,.75f*bite,19*tooth*side);
                    }
                    break;
            }
        }
    }

    static void RimeContact(Vector3 p,float t,bool halted,float scale){
        float pulse=scale*Mathf.Sin(t*Mathf.PI);
        for(int i=-2;i<=2;i++){
            var foot=p+Vector3.back*.54f+Vector3.right*(i*.29f*scale);
            var axis=Facing(i*17);
            float height=pulse*(1.45f-.23f*Mathf.Abs(i));
            Stamp(foot+axis*height*.5f,RiderInk.Ice,.36f*pulse,height,i*17);
        }
        if(halted)Stamp(p+Vector3.back*.54f,Ink.Shield,2.1f*pulse,.63f*pulse);
    }
}
