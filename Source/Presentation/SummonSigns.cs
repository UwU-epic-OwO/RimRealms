using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Calls share the passage pool and the caller's audible flag (a Conjurer's
    // second body is silent). Never make a facsimile of the summoned pawn.
    static bool IsSummonSign(string id)=>id is "dragon" or "fiend" or "celestial" or "construct" or "earth"
        or "beast" or "fey" or "insect" or "steed" or "phantom" or "simulacrum" or "aberration"
        or "animate" or "createUndead" or "unseen" or "familiar" or "planarBinding";

    static BattleCue SummonCue(string id,PassageArt art)=>id switch{
        "animate" or "createUndead"=>BattleCue.Knell,
        "earth" or "insect"=>BattleCue.Hammer,
        "steed" or "phantom"=>BattleCue.Gale,
        "beast" or "fey"=>BattleCue.Unfold,
        "planarBinding"=>BattleCue.Bind,
        _=>PassageCue(art)
    };

    [StaticConstructorOnStartup]
    static class CallingInk
    {
        static float Talon(float x,float y){
            float d=Mathf.Abs(x-.42f*y*y+.15f);
            float w=1-y*y;
            return Mathf.Clamp01(12*(w*.33f-d))+.37f*Mathf.Clamp01(4*(w*.67f-d));
        }
        internal static readonly Material Fang=Ink.Bake(new Color(.94f,1,.73f),Talon,64),
            Ember=Ink.Bake(new Color(1,.28f,.04f),Talon,64),
            Iris=Ink.Bake(new Color(.93f,.38f,1),(x,y)=>{
                float rim=Mathf.Abs(Mathf.Abs(y)-.76f*(1-1.28f*x*x));
                float iris=Mathf.Abs(x*x*6+y*y-.36f);
                return 1.2f/(1+rim*rim*200)+.87f/(1+iris*iris*58);
            });
    }

    static void DrawCalling(Vector3 p,Passage mark,float t){
        string id=mark.Spirit;
        bool closing=mark.Closing;
        float f=Mathf.Sin(t*Mathf.PI);
        float u=closing?1-t:t;
        float size=mark.Grand?1.42f:id is "familiar" or "unseen"?.74f:1f;
        float radius=size*(.2f+1.15f*Mathf.Sqrt(u));
        var floor=p+Vector3.back*(.36f*size);
        var ring=mark.Art switch{
            PassageArt.Grove=>Ink.Life,PassageArt.Shade or PassageArt.Fold=>Ink.Sigil,
            PassageArt.Ice or PassageArt.Mist=>Ink.Shield,_=>Ink.Halo
        };
        // A floor seal unfolds under the new body. The reverse contracts to
        // one last glint on the final occupied cell, even after destruction.
        Stamp(floor,ring,2.25f*radius,radius*f);
        if(closing && t>.62f){
            float spark=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.62f)/.38f));
            Stamp(floor,Ink.Flash,1.62f*spark,.72f*spark);
        }
        switch(id){
            case "celestial":case "dragon":{
                bool gold=id=="celestial";
                for(int side=-1;side<=1;side+=2){
                    for(int i=0;i<5;i++){
                        float yaw=side*(21+13*i+30*u);
                        var tip=p+Facing(yaw)*(.34f+radius*(.92f-i*.067f))+Vector3.forward*.32f*f;
                        Stamp(tip,gold?Petals.Ivory:WorkInk.Shard,.61f*f,(1.82f-.18f*i)*f,yaw);
                        if(i%2==0)Stamp(tip+Facing(yaw)*.53f*f,gold?Ink.Gold:Ink.Wisp,.73f*f,.87f*f,yaw);
                    }
                }
                if(gold)Stamp(p+Vector3.forward*(.78f+.73f*u),Ink.Halo,1.64f*f,.55f*f);
                break;
            }
            case "fiend":{
                for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<3;i++){
                        var vent=floor+new Vector3(side*(.24f+radius*(.26f+i*.18f)),0,.35f+u*.74f);
                        float h=(2.20f+.42f*Mathf.Sin(i*4+u*12))*f;
                        Stamp(vent,Embers.Fire,.91f*f,h,side*(13+8*i));
                        Stamp(vent+Vector3.forward*.51f*h,Ink.Gold,.31f*f,.82f*f,side*18);
                    }
                break;
            }
            case "aberration":{
                var eye=p+Vector3.forward*(.86f+.57f*u);
                Stamp(eye,CallingInk.Iris,2.26f*f,1.16f*f*f);
                Stamp(eye,Ink.Daze,.34f*f,.99f*f);
                break;
            }
            case "planarBinding":{
                for(int i=0;i<3;i++)
                    Stamp(floor+Vector3.forward*(i*.56f+.4f*t),Ink.Grip,(2.58f-1.3f*t)*f,.64f*f,i%2==0?18:-18);
                break;
            }
            default:{
                var mote=id switch{
                    "earth"=>WorkInk.Clay,"construct"=>WorkInk.Thread,"insect"=>CallingInk.Fang,
                    "beast"=>Petals.Mint,"fey"=>WorkInk.Leaf,"steed"=>Petals.Ivory,"simulacrum"=>WorkInk.Shard,
                    "animate" or "createUndead"=>Ink.Daze,_=>Ink.Wisp
                };
                for(int i=0;i<8;i++){
                    float angle=i*45+u*144;
                    var dir=Facing(angle);
                    dir.z*=.52f;
                    bool shards=id=="simulacrum" && closing;
                    var q=floor+dir*(shards?2.2f*t:radius);
                    q.z+=(shards?f:u)*size*(i%2==0?.7f:1.57f);
                    float w=id is "unseen" or "familiar" or "phantom"?1.51f:.46f;
                    Stamp(q,mote,w*f,(id=="earth"?.48f:.94f)*f,angle+72);
                }
                if(id is "animate" or "createUndead")
                    Stamp(p+Vector3.forward*.53f*u,Ink.Sigil,1.6f*f,2.43f*f,35*u);
                break;
            }
        }
    }

    // Immediate combat results are brief imprints at contact. Do not tether
    // moving targets to a remote summon or draw through fog after a teleport.
    readonly record struct GiftImpact(string Id,Vector3 From,Vector3 To,int Start);
    readonly List<GiftImpact> giftImpacts=new();
    internal static void SpiritGift(SummonedPawn source,Pawn target,string id){
        var map=source.Map;
        if(map==null || map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || target.Map!=map ||
            !VisiblePatient(source) || !VisiblePatient(target))return;
        var cue=id switch{
            "construct"=>BattleCue.Block,"earth" or "steed"=>BattleCue.Hammer,
            "phantom"=>BattleCue.Slip,"fiend"=>BattleCue.Rend,
            "simulacrum" or "aberration"=>BattleCue.Discord,"insect"=>BattleCue.Bind,
            _=>BattleCue.Strike
        };
        var at=target.DrawPos;
        if(!at.ToIntVec3().InBounds(map) || at.ToIntVec3().Fogged(map))return;
        CombatFeedback.Play(cue,at,map,particles:false,gain:.76f);
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(target.Position))return;
        var list=map.GetComponent<SpellBursts>().giftImpacts;
        if(list.Count<32)list.Add(new(id,source.DrawPos,at,GenTicks.TicksGame));
    }
    void DrawSummons(bool visible){
        if(giftImpacts.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(2):default;
        for(int i=giftImpacts.Count-1;i>=0;i--){
            var g=giftImpacts[i];
            int age=now-g.Start;
            if(age<0 || age>=24){
                giftImpacts[i]=giftImpacts[giftImpacts.Count-1];
                giftImpacts.RemoveAt(giftImpacts.Count-1);
                continue;
            }
            if(!visible || !view.Contains(g.To.ToIntVec3()) || g.To.ToIntVec3().Fogged(map))continue;
            DrawGiftImpact(g,age/24f);
        }
    }
    static void DrawGiftImpact(GiftImpact g,float t){
        var p=g.To;
        p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        var delta=g.To-g.From;
        delta.y=0;
        float a=delta.AngleFlat(),f=Mathf.Sin(t*Mathf.PI);
        switch(g.Id){
            case "construct":
                Stamp(p-delta*.37f,SupportInk.Crown,2.03f*f,2.21f*f,a);
                Stamp(p,Ink.Flash,.62f*f,1.24f*f,a+90);
                break;
            case "phantom":case "insect":
                Stamp(p,g.Id=="insect"?Ink.Grip:Ink.Wisp,2.4f-1.72f*t,1.6f*f,a);
                Stamp(p,g.Id=="insect"?Ink.Grip:Ink.Wisp,2.4f-1.72f*t,1.6f*f,a+90);
                break;
            case "earth":case "steed":
                var floor=p+Vector3.back*.37f;
                Stamp(floor,Ink.Halo,3.2f*t,1.4f*f);
                for(int i=0;i<5;i++)
                    Stamp(floor+Facing(72*i)*t+Vector3.forward*.4f*f,WorkInk.Clay,.29f*f,.34f*f,140*t+55*i);
                break;
            case "aberration":case "simulacrum":
                Stamp(p+Vector3.forward*.77f,CallingInk.Iris,1.72f*f,.93f*f);
                Stamp(p,Ink.Daze,1.31f*f,1.31f*f,90*t);
                break;
            default:
                var claw=g.Id=="fiend"?CallingInk.Ember:g.Id=="fey"?Petals.Mint:CallingInk.Fang;
                for(int i=-1;i<=1;i++)
                    Stamp(p+Facing(a+90)*(.24f*i)+Facing(a)*(.87f*t-.43f),claw,.42f*f,1.69f*f,a+18);
                break;
        }
    }
}
