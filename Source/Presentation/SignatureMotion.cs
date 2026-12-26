using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

internal enum Signature { Song, Words, Wind, Hands, Light, Divinity, Flash, Glory, Mind, Step, Shift, Surge, Escape,
    CounterSong, Aid, Tides, Luck, Indomitable, Majesty, Fey, Twist, Charm, SpellThief, BladeSong,
    Intercede, Opportunity, Polearm, WarCast, Stop, Stone, Thunder, Ember, Rime, Tumble, Acid, Wither, Smite, Critical, Fatal, Mark, PsychicBlade, PsiStrike, Stun,
    Nimbus, Legend, Elder, Marid, Vengeance }

public sealed partial class SpellBursts
{
    // The subject owns the effect. Never draw a link from a hidden supporter or
    // use a weapon, hand or other piece of a pawn's render tree as an effect.
    readonly record struct Accent(Signature Kind,Pawn Subject,Vector3 At,Vector3 Source,int Start,int Life,Pawn Sender,bool Audible);
    readonly List<Accent> accents=new();

    internal static void AccentAt(Signature kind,Pawn subject,Pawn source=null,bool audible=true){
        if(subject?.GetComp<OriginComp>()?.ShowMotion!=true || WorldRendererUtility.WorldRendered || MeleeAppearance.Captured(subject))return;
        var point=subject.DrawPos;
        var map=subject.Map;
        var cue=kind switch{
            Signature.Song=>BattleCue.Inspire, Signature.Words=>BattleCue.Discord,
            Signature.Wind=>BattleCue.Recover, Signature.Flash or Signature.Glory=>BattleCue.Flare,
            Signature.Mind=>BattleCue.Block, Signature.Step or Signature.Escape=>BattleCue.Slip,
            Signature.Surge or Signature.Shift=>BattleCue.Haste,
            _=>ReactionCue(kind)
        };
        var fx=map.GetComponent<SpellBursts>();
        int now=GenTicks.TicksGame;
        if(!fx.AcceptSignature(kind,subject,point,now,ref audible))return;
        if(audible)CombatFeedback.Play(cue,point,map,particles:false);
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(subject.Position))return;
        if(source==subject || !fx.VisibleSender(source,subject))source=null;
        var origin=source?.DrawPos??point;
        int life=kind switch{
            Signature.Song=>73,Signature.Words=>37,Signature.Wind or Signature.Hands or Signature.Light or Signature.Divinity=>56,
            Signature.Flash or Signature.Mind or Signature.Glory=>27,
            Signature.Nimbus or Signature.Legend or Signature.Elder or Signature.Marid or Signature.Vengeance=>68,Signature.Opportunity or Signature.Polearm or Signature.WarCast=>19,_=>31
        };
        if(fx.accents.Count>=32)fx.accents.RemoveAt(0);
        fx.accents.Add(new(kind,subject,point,origin,now,life,source,audible));
    }

    [StaticConstructorOnStartup]
    static class Motifs
    {
        static float Stroke(float d,float width)=>Mathf.Clamp01(1.5f-Mathf.Abs(d)/width);
        static float Note(float x,float y){
            float head=Mathf.Clamp01(1.6f-7*(x+.16f)*(x+.16f)-14*(y+.43f-.33f*x)*(y+.43f-.33f*x));
            float stem=y>-.38f && y<.76f?Stroke(x-.17f,.085f):0;
            float flag=x>.14f && x<.76f?Stroke(y-.69f+1.24f*(x-.15f)*(x-.15f),.121f):0;
            return head+stem+flag;
        }
        static float Trace(float x,float y)=>Stroke(y-.19f*Mathf.Cos(x*3.14f),.06f)*(1-x*x);
        static float Ramp(float x,float y)=>Stroke(y+.7f*Mathf.Abs(x)-.31f,.156f)*Mathf.Clamp01(4*(1-Mathf.Abs(x)));
        internal static readonly Material Tune=Ink.Bake(new Color(1f,.81f,.32f),Note),
            Discord=Ink.Bake(new Color(1f,.31f,.45f),Note),
            Staff=Ink.Bake(new Color(1f,.77f,.39f,.74f),Trace),
            Rise=Ink.Bake(new Color(.35f,1f,.83f),Ramp),
            Push=Ink.Bake(new Color(1f,.65f,.16f),Ramp);
    }

    void DrawSignatures(bool visible){
        for(int j=accents.Count-1;j>=0;j--){
            var a=accents[j];
            int age=GenTicks.TicksGame-a.Start;
            if(age<0 || age>=a.Life || a.Subject.Map!=map){accents.RemoveAt(j);continue;}
            if(!visible || a.Subject.GetComp<OriginComp>()?.ShowMotion!=true || MeleeAppearance.Captured(a.Subject) ||
                !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(a.Subject.Position))continue;
            float t=(float)age/a.Life, fade=1-t, pulse=Mathf.Sin(Mathf.PI*t);
            var p=a.Subject.DrawPos+MeleeAppearance.BodyOffset(a.Subject);
            if((p-a.At).sqrMagnitude>6.25f){accents.RemoveAt(j);continue;}
            p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            var from=p;
            if(VisibleSender(a.Sender,a.Subject) && (a.Source-a.Sender.DrawPos).sqrMagnitude<=6.25f &&
                !a.Source.ToIntVec3().Fogged(map)){
                from=a.Source;
                from.y=p.y;
            }
            if(a.Kind is Signature.Song or Signature.Words){
                bool song=a.Kind==Signature.Song;
                for(int i=0;i<3;i++){
                    float f=Mathf.Clamp01((t-.105f*i)*1.29f);
                    if(f<=0 || f>=1)continue;
                    float arc=Mathf.Sin(f*Mathf.PI);
                    var q=Vector3.Lerp(from,p,Mathf.SmoothStep(0,1,Mathf.Min(1,f*1.48f)));
                    q.z+=.45f+arc*(song?.88f:.39f)+.24f*(i-1)+(song?f:-f*.44f);
                    q.x+=.36f*(i-1);
                    float size=.66f*Mathf.Sqrt(arc);
                    Stamp(q,song?Motifs.Tune:Motifs.Discord,size,size,(song?1:-1)*(i*10-15+f*12));
                }
                if(song)Stamp(p+Vector3.forward*(.54f+t),Motifs.Staff,2.2f*pulse,.6f*pulse,-12);
                else Stamp(p,Ink.Daze,1.95f*pulse,.56f*fade,52);
            }else if(a.Kind is Signature.Wind or Signature.Hands or Signature.Light or Signature.Divinity){
                bool warm=a.Kind is Signature.Hands or Signature.Light;
                Stamp(p+Vector3.back*(.4f-.23f*t),warm?Ink.Halo:Ink.Life,1.76f*pulse,.67f*pulse);
                if(a.Kind==Signature.Light)Stamp(p,Ink.Flash,.7f*pulse,3.1f*pulse);
                for(int i=0;i<5;i++){
                    float b=i*72+t*137;
                    var q=p+Facing(b)*(.57f+.35f*fade);
                    q.z+=t*1.46f-.44f;
                    Stamp(q,warm?Ink.Gold:Ink.Speed,.29f*pulse,.63f*pulse,b-25);
                }
                if(a.Kind==Signature.Wind)Stamp(p+Vector3.forward*t,Motifs.Rise,.91f*pulse,.83f*pulse);
            }else if(a.Kind is Signature.Flash or Signature.Mind or Signature.Glory){
                bool psi=a.Kind==Signature.Mind;
                for(int i=0;i<8;i++){
                    float b=i*45+35*t;
                    Stamp(p+Facing(b)*(.61f+.92f*t),psi?Ink.Arc:Ink.Flash,.2f*fade,psi?.85f*fade:1.8f*fade,psi?b+90:b);
                }
                Stamp(p,psi?Ink.Sigil:a.Kind==Signature.Glory?Ink.Halo:Ink.Gold,2.1f*pulse,2.1f*pulse,45*t);
            }else if(a.Kind is Signature.Escape or Signature.Step or Signature.Surge or Signature.Shift){
                // A short launch accent avoids inventing a second motion trail.
                for(int i=0;i<3;i++){
                    float u=t-.12f*i;
                    if(u<0)continue;
                    float size=(1-u)*.87f;
                    Stamp(p+Vector3.forward*(1.32f*u-.48f*i),a.Kind==Signature.Shift?Motifs.Push:Motifs.Rise,
                        size,.64f*size);
                }
            }else DrawReaction(a.Kind,p,from,t,pulse);
        }
    }
}
