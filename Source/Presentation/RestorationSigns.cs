using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    enum Rite { Mend, Tend, Purify, Grow, Greater, Word, Preserve, Return, Fail }
    readonly record struct Restoration(Rite Kind,Thing Patient,Vector3 At,Pawn Source,Vector3 From,
        int Start,int Life,bool Grand);
    readonly List<Restoration> restorations=new();

    static bool VisiblePatient(Thing patient)=>patient.Spawned && !patient.Position.Fogged(patient.Map) &&
        (patient is not Pawn p || p.GetComp<OriginComp>()?.ShowMotion==true && !MeleeAppearance.Captured(p));

    // Only the first visible patient in a group plays the sound. A spell shared
    // with a companion or a Life Cleric still belongs to that same event.
    internal static bool RestoreAt(Thing patient,string id,Pawn source=null,bool audible=true){
        if(patient.Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || !VisiblePatient(patient))return false;
        var kind=id switch{
            "spare"=>Rite.Tend,
            "antidote" or "restore" or "greater"=>Rite.Purify,
            "regenerate"=>Rite.Grow,
            "massCure" or "heal" or "massHeal" or "wish"=>Rite.Greater,
            "pwh"=>Rite.Word,
            "repose"=>Rite.Preserve,
            "clone" or "reviveCompanion" or "revivify" or "raise" or "resurrect" or "reincarnate" or "trueReturn"=>Rite.Return,
            "failedReturn"=>Rite.Fail,
            _=>Rite.Mend
        };
        var fx=patient.Map.GetComponent<SpellBursts>();
        var at=patient.DrawPos;
        if(audible){
            var cue=kind switch{
                Rite.Return=>BattleCue.Rebirth,Rite.Fail=>BattleCue.Release,
                Rite.Preserve=>BattleCue.Grace,Rite.Purify=>BattleCue.Refraction,
                Rite.Tend=>BattleCue.Recover,_=>BattleCue.Heal
            };
            CombatFeedback.Play(cue,at,patient.Map,particles:false);
        }
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(patient.Position))return audible;
        int now=GenTicks.TicksGame;
        var list=fx.restorations;
        if(id=="blessedHealer"){
            for(int i=list.Count-1;i>=0 && list[i].Start==now;i--)
                if(list[i].Patient==patient)return audible;
        }
        if(list.Count>=48)list.RemoveAt(0);
        if(source==patient || patient is not Pawn target || !fx.VisibleSender(source,target))source=null;
        int life=kind switch{Rite.Return=>96,Rite.Word=>74,Rite.Fail=>26,Rite.Tend=>38,_=>55};
        bool grand=id is "massHeal" or "wish" or "pwh" or "greater" or "resurrect" or "trueReturn" or "clone";
        list.Add(new(kind,patient,at,source,source?.DrawPos??at,now,life,grand));
        return audible;
    }

    [StaticConstructorOnStartup]
    static class Petals
    {
        static float Feather(float x,float y){
            // A pointed tip, bowed shaft and faint notches along the outer edge.
            float width=(1-y*y)*(.54f-.19f*y);
            float dx=Mathf.Abs(x-.18f*(1-y*y));
            float edge=Mathf.Clamp01(13*(width-dx));
            return edge*(.6f+.91f*Mathf.Clamp01(1-7*dx)+.23f*Mathf.Cos(y*29-18*dx));
        }
        static float Thread(float x,float y)=>Mathf.Clamp01(1-y*y)*1.55f/(1+34*x*x);
        internal static readonly Material Ivory=Ink.Bake(new Color(1,.78f,.29f),Feather,64),
            Mint=Ink.Bake(new Color(.14f,1,.58f),Feather,64),
            Stream=Ink.Bake(new Color(.1f,1,.68f),Thread,64),
            Sun=Ink.Bake(new Color(1,.78f,.3f),Thread,64);
    }

    void DrawRestoration(bool visible){
        if(restorations.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(3):default;
        for(int i=restorations.Count-1;i>=0;i--){
            var r=restorations[i];
            int age=now-r.Start;
            if(age<0 || age>=r.Life || r.Patient.Map!=map || !r.Patient.Spawned){
                restorations.RemoveAt(i);
                continue;
            }
            if(!visible || !view.Contains(r.Patient.Position) || !VisiblePatient(r.Patient))continue;
            var p=r.Patient.DrawPos;
            if((p-r.At).sqrMagnitude>16){restorations.RemoveAt(i);continue;}
            p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            if(age<18 && r.Source!=null && r.Source.Map==map && VisiblePatient(r.Source) &&
                (r.From-r.Source.DrawPos).sqrMagnitude<6.25f && !r.From.ToIntVec3().Fogged(map)){
                var from=r.From;
                from.y=p.y;
                DrawHealingThread(from,p,age/18f,r.Grand);
            }
            float t=(float)age/r.Life;
            if(r.Kind==Rite.Return)DrawRebirth(p,age,r.Grand);
            else if(r.Kind is Rite.Preserve or Rite.Fail)DrawRepose(p,t,r.Kind==Rite.Fail);
            else DrawHealing(p,t,r.Kind,r.Grand);
        }
    }

    // A short pulse traces the actual selection and the allies reached from
    // that selection. Never draw a full disc over unreached or healthy pawns.
    static void DrawHealingThread(Vector3 from,Vector3 to,float t,bool grand){
        var d=to-from;
        float length=d.magnitude;
        if(length<.8f)return;
        float pulse=Mathf.Sin(t*Mathf.PI);
        var head=Vector3.Lerp(from,to,t);
        float span=Mathf.Min(3f,length*.65f)*pulse;
        Stamp(head,Petals.Stream,.27f,span,d.AngleFlat());
        Stamp(head,grand?Ink.Gold:Ink.Speed,.56f*pulse,.63f*pulse);
    }

    static void DrawHealing(Vector3 p,float t,Rite kind,bool grand){
        float pulse=Mathf.Sin(Mathf.PI*t),rise=Mathf.SmoothStep(0,1,t);
        if(kind==Rite.Tend){
            // Binding bands close around a stabilized wound. No healing halo.
            for(int i=-1;i<=1;i+=2)
                Stamp(p+Vector3.right*(i*.46f*(1-rise)),Petals.Stream,.47f*pulse,1.67f*pulse,i*46f);
            return;
        }
        bool purge=kind==Rite.Purify;
        bool strong=kind is Rite.Word or Rite.Greater;
        var feet=p-Vector3.forward*.36f;
        float size=(grand?2.21f:1.6f)*Mathf.Sqrt(pulse);
        Stamp(feet,purge?Ink.Wisp:Ink.Life,size,size*.39f);
        if(strong || grand)Stamp(feet,Ink.Halo,size*1.32f,size*.54f,-8*t);
        if(grand)Stamp(p+Vector3.forward*.84f,Petals.Sun,.38f*pulse,4.4f*pulse);
        int n=grand?7:strong||kind==Rite.Grow?5:3;
        for(int j=0;j<n;j++){
            float a=j*360f/n+(kind==Rite.Grow?332:124)*t;
            var dir=Facing(a);
            dir.z*=.42f;
            var q=feet+dir*(purge?.41f+t:grand?.87f:.66f);
            q.z+=rise*(1.18f+.48f*(j%2));
            if(purge)Stamp(q,Ink.Wisp,1.17f*pulse,.71f*pulse,a);
            else Stamp(q,kind==Rite.Grow?Petals.Mint:grand && j%2==0?Ink.Gold:Ink.Speed,
                .36f*pulse,(strong?.94f:.64f)*pulse,dir.x*36);
        }
        if(kind==Rite.Word){
            var crown=p+Vector3.forward*(.68f+.58f*rise);
            Stamp(crown,Ink.Halo,1.65f*pulse,.68f*pulse);
            for(int i=-1;i<=1;i++)
                Stamp(crown+new Vector3(.52f*i,0,.31f),Petals.Ivory,.45f*pulse,(i==0?1.5f:1f)*pulse,i*38);
        }
    }

    static void DrawRepose(Vector3 p,float t,bool failed){
        float pulse=Mathf.Sin(t*Mathf.PI);
        float size=failed?1.7f*(1-t):2.2f*pulse;
        Stamp(p,failed?Ink.Sigil:Ink.Shield,size,.51f*size);
        for(int j=0;j<6;j++){
            float a=60*j+t*48f;
            var q=p+Facing(a)*(failed?.45f+.69f*t:1.2f-.72f*t);
            q.z+=failed?-.46f*t:.8f*(1-t);
            Stamp(q,failed?Ink.Daze:Ink.Arc,.32f*pulse,.55f*pulse,a);
        }
    }

    static void DrawRebirth(Vector3 p,int age,bool grand){
        // Inhale, then unfold on the heartbeat in RimRealms_Rebirth.
        float gather=Mathf.Clamp01(age/23f);
        float t=Mathf.Clamp01((age-23)/73f);
        float pulse=Mathf.Sin(t*Mathf.PI);
        float scale=grand?1.24f:1;
        var feet=p-Vector3.forward*.38f;
        if(gather<1){
            for(int i=0;i<8;i++){
                float a=45*i-63*gather;
                var q=p+Facing(a)*((1-gather)*1.86f+.22f);
                Stamp(q,Ink.Gold,.45f*gather,1.18f*gather,a);
            }
        }
        float flare=gather*(1-t);
        Stamp(p+Vector3.forward*(1.4f*flare),Petals.Sun,1.12f*flare,6.7f*flare);
        Stamp(feet,Ink.Halo,(2.53f+2.22f*t)*scale,1.39f*scale*flare);
        if(age<23)return;
        float open=Mathf.SmoothStep(0,1,t*4f);
        var heart=p+Vector3.forward*(.13f+.53f*t);
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<6;j++){
                float angle=side*(26f+14*j+(1-open)*48-17*t);
                float length=(2.42f-.25f*j)*open*scale*(1-t*t);
                var q=heart+Vector3.right*(side*.37f)+Facing(angle)*(length*.5f);
                Stamp(q,Petals.Ivory,.54f*open*(1-t*t),length,angle);
            }
        }
        Stamp(heart+Vector3.forward*(.83f+.31f*t),Ink.Halo,1.6f*pulse,.57f*pulse);
        for(int i=0;i<9;i++){
            float angle=i*40f+t*54;
            var q=feet+Facing(angle)*(1.93f*t*scale);
            q.z+=t*(1+i%3);
            Stamp(q,Ink.Gold,.38f*pulse,.83f*pulse,angle);
        }
    }
}
