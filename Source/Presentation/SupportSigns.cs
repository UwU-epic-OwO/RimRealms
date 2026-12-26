using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class OriginComp
{
    // Called only for a visible recipient at the instant the boon lands.
    // Concealment gets a one-shot shimmer at that point, never a moving marker.
    void BoonArrival(string id,int rank,Pawn from,bool audible,bool reduce){
        var sign=SignForBoon(id);
        if(sign==BoonSign.Veil){
            CombatFeedback.Play(BattleCue.Refraction,Caster.DrawPos,Caster.Map,audible);
            return;
        }
        var cue=sign switch{
            BoonSign.Wing=>BattleCue.Dash, BoonSign.Guard=>BattleCue.Raise,
            BoonSign.Mind=>BattleCue.Glimpse, BoonSign.Edge=>BattleCue.Temper,
            BoonSign.Life when id=="feast"=>BattleCue.Inspire,
            BoonSign.Star=>BattleCue.Unfold, _=>BattleCue.Grace
        };
        if(audible)CombatFeedback.Play(cue,Caster.DrawPos,Caster.Map,particles:false);
        if(ShowMotion && !WorldRendererUtility.WorldRendered && !MeleeAppearance.Captured(Caster))
            Caster.Map.GetComponent<SpellBursts>().SupportAt(id,sign,rank,Caster,from,reduce);
    }

    internal bool HasSupportMark(string id)=>id=="aid"?TempHP>0 && temporary.source=="Aid":HasBoon(id);
}

public sealed partial class SpellBursts
{
    // These spells select the party once. A persistent disc would suggest that
    // newcomers receive the boon or that leaving the circle removes it.
    readonly record struct SupportMark(string Id,BoonSign Sign,int Rank,Pawn Subject,Vector3 At,
        Pawn Source,Vector3 From,int Start,int Life,bool Reduce);
    readonly List<SupportMark> supportMarks=new();

    internal void SupportAt(string id,BoonSign sign,int rank,Pawn subject,Pawn source,bool reduce){
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(subject.Position))return;
        if(source==null || source==subject || !source.Position.InHorDistOf(subject.Position,12) || !VisibleSender(source,subject))source=null;
        var at=subject.DrawPos;
        if(supportMarks.Count>=64)supportMarks.RemoveAt(0);
        supportMarks.Add(new(id,sign,rank,subject,at,source,source?.DrawPos??at,GenTicks.TicksGame,48+3*rank,reduce));
    }

    [StaticConstructorOnStartup]
    static class SupportInk
    {
        // Open arches leave the pawn's face clear and read separately from the
        // shield and temporary HP bubbles which indicate remaining capacity.
        static float Arc(float x,float y){
            float r=Mathf.Sqrt(x*x+y*y);
            float tip=Mathf.Clamp01(5*(y+.13f));
            return tip*(1.35f*Mathf.Clamp01(1-22*Mathf.Abs(r-.78f))+
                        .43f*Mathf.Clamp01(1-10*Mathf.Abs(r-.74f)));
        }
        static float Leaf(float x,float y){
            float blade=1-y*y-1.35f*Mathf.Abs(x-.25f*y*y);
            return Mathf.Clamp01(blade*6)*(.66f+.9f*Mathf.Clamp01(1-9*Mathf.Abs(x-.25f*y*y)));
        }
        internal static readonly Material Crown=Ink.Bake(new Color(.22f,.83f,1f),Arc),
            Thought=Ink.Bake(new Color(.84f,.43f,1f),Arc),
            Pinion=Ink.Bake(new Color(.59f,.91f,1f),Leaf,64),
            Laurel=Ink.Bake(new Color(.22f,1f,.58f),Leaf,64);
    }

    void DrawSupport(bool visible){
        if(supportMarks.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(2):default;
        for(int i=supportMarks.Count-1;i>=0;i--){
            var e=supportMarks[i];
            int age=now-e.Start;
            if(age<0 || age>=e.Life || e.Subject.Map!=map){
                supportMarks.RemoveAt(i);
                continue;
            }
            if(!visible || !view.Contains(e.Subject.Position))continue;
            var target=e.Subject.GetComp<OriginComp>();
            if(target?.ShowMotion!=true || !target.HasSupportMark(e.Id) || MeleeAppearance.Captured(e.Subject)){
                supportMarks.RemoveAt(i);
                continue;
            }
            var p=e.Subject.DrawPos+MeleeAppearance.BodyOffset(e.Subject);
            p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            // Fan out from the selected ally. The local animation follows the
            // beneficiary even if a speed spell carries them past the camera.
            if(age<21 && e.Source!=null && (e.At-e.Subject.DrawPos).sqrMagnitude<9f &&
                VisibleSender(e.Source,e.Subject) && (e.Source.DrawPos-e.From).sqrMagnitude<9f){
                var from=e.Source.DrawPos;
                from.y=p.y;
                if((p-from).sqrMagnitude>1.5f)SendBoon(from,p,age,e.Sign);
            }
            DrawBoon(e,p,(float)age/e.Life);
        }
    }

    void SendBoon(Vector3 from,Vector3 to,int age,BoonSign sign){
        var light=sign switch{
            BoonSign.Mind=>Ink.Daze,BoonSign.Life=>Ink.Speed,
            BoonSign.Guard or BoonSign.Wing=>Ink.Wisp,_=>Ink.Gold
        };
        for(int j=0;j<4;j++){
            float f=(age-j*1.5f)/16;
            if(f<=0 || f>=1)continue;
            var q=Vector3.Lerp(from,to,f);
            q.z+=Mathf.Sin(f*Mathf.PI)*.6f;
            var cell=q.ToIntVec3();
            if(!cell.InBounds(map) || cell.Fogged(map))continue;
            float size=(.53f-.10f*j)*Mathf.Sin(f*Mathf.PI);
            Stamp(q,light,1.45f*size,.8f*size,(to-from).AngleFlat()-90);
        }
    }

    static void DrawBoon(SupportMark e,Vector3 p,float t){
        float pulse=Mathf.Sin(Mathf.PI*t),fade=1-t;
        float size=pulse*(.92f+.048f*e.Rank);
        var feet=p-Vector3.forward*.35f;
        switch(e.Sign){
            case BoonSign.Guard:{
                // The canopy springs up from two shoulders, then closes.
                float width=2.25f*size;
                var crown=feet+Vector3.forward*(.2f+.64f*t);
                Stamp(crown,SupportInk.Crown,width,2.37f*size);
                if(e.Rank>=4)Stamp(crown,SupportInk.Crown,width*.87f,2.05f*size);
                bool bark=e.Id=="barkskin";
                var rune=bark?SupportInk.Laurel:e.Id=="fireShield"?Ink.Fire:Aegis.Shard(GuardLayer.Shield);
                for(int j=-2;j<=2;j++){
                    float angle=j*(64-36*t);
                    var q=crown+Facing(angle)*(.66f+.33f*fade);
                    Stamp(q,rune,.25f*size,.62f*size,angle);
                }
                break;
            }
            case BoonSign.Mind:{
                var mind=p+Vector3.forward*(.58f+.44f*t);
                for(int side=-1;side<=1;side+=2){
                    float theta=side*90+125*t;
                    Stamp(mind,SupportInk.Thought,1.75f*size,.81f*size,theta);
                    Stamp(mind+Facing(theta)*(.65f*size),Ink.Daze,.35f*size,.35f*size);
                }
                Stamp(mind,Ink.Sigil,.85f*size,.85f*size,-175*t);
                if(e.Rank>=5)Stamp(feet,Ink.Sigil,1.9f*size,.64f*size);
                break;
            }
            case BoonSign.Life:{
                // Aid and Feast already have a temporary HP formation.
                if(e.Id is not ("aid" or "feast"))Stamp(feet,Ink.Halo,2.35f*size,.82f*size);
                int count=e.Rank>=3?3:2;
                for(int side=-1;side<=1;side+=2)for(int j=0;j<count;j++){
                    var q=feet+new Vector3(side*(.64f+.21f*pulse-.09f*j),0,.86f*t+.23f*j);
                    Stamp(q,SupportInk.Laurel,.2f*size,.47f*size,side*(58-32*t-j*19));
                }
                if(e.Id=="beacon")Stamp(p+Vector3.forward*(.8f+t),Ink.Flash,.64f*size,2.25f*size);
                break;
            }
            case BoonSign.Wing:{
                for(int side=-1;side<=1;side+=2)for(int j=0;j<3;j++){
                    var q=feet+new Vector3(side*(.42f+.46f*pulse+.1f*j),0,.13f*j+t*.71f);
                    Stamp(q,SupportInk.Pinion,.17f*size,(.39f+.19f*j)*size,side*(103-56*t-10*j));
                }
                if(e.Rank>=3)Stamp(feet,Ink.Wisp,2.4f*size,.65f*size);
                break;
            }
            case BoonSign.Edge:{
                for(int side=-1;side<=1;side+=2){
                    var q=feet+new Vector3(side*(.76f-.34f*t),0,.19f+t*.65f);
                    Stamp(q,Ink.Sword,.58f*size,1.64f*size,side*(48*fade-26*t));
                    Stamp(q+Vector3.forward*.42f,Ink.Gold,.33f*size,.42f*size);
                }
                if(e.Rank>=3)Stamp(feet,Ink.Halo,1.72f*size,.53f*size);
                break;
            }
            default:{
                float travel=e.Reduce?fade:t;
                Stamp(feet,Ink.Halo,(1.4f+travel)*size,.81f*size);
                for(int j=0;j<5;j++){
                    float a=j*72+122*travel;
                    var q=feet+Facing(a)*(.52f+.31f*travel);
                    q.z+=1.24f*travel;
                    Stamp(q,Ink.Gold,.31f*size,.62f*size,a);
                }
                break;
            }
        }
    }
}
