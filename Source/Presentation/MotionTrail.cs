using UnityEngine;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class OriginComp
{
    // Keep a short history of real positions, never interpolate through a teleport.
    // A fixed palette bounds the number of materials cached per pawn atlas.
    static readonly Color[] trailColors={
        new(.39f,1f,.49f,.88f),new(.14f,1f,.75f,.81f),new(.05f,.97f,1f,.74f),
        new(.12f,.71f,1f,.68f),new(.28f,.41f,1f,.62f),new(.56f,.24f,1f,.55f),
        new(.81f,.22f,1f,.44f),new(1f,.24f,.78f,.33f),new(1f,.26f,.52f,.19f)
    };
    struct TracePoint { internal Vector3 pos; internal Rot4 facing; internal int tick; }
    TracePoint[] motionTrail;
    int trailCount,trailHead;

    void DrawMotionTrail(){
        var p=Caster;
        // Keep entry and expiry on one predicate. A Haste-only caller used to
        // prevent the first frame of Step, Shift, retreat and pounce.
        bool moving=Hasted || Surging || StillTime.MovingInTime(p) ||
            stepReady>PowerTick+180 && MonkAgile || shiftReady>PowerTick+180 ||
            withdrawUntil>PowerTick || Running(PathClass.Rogue) || pounceUntil>PowerTick && Raging;
        if(!moving && motionTrail==null)return;
        if(!moving || !ShowMotion || p.Downed || HasForm || PortraitSource!=null || MeleeAppearance.Captured(p)){
            motionTrail=null;
            trailCount=trailHead=0;
            return;
        }
        int now=PowerTick;
        var pos=p.DrawPos;
        motionTrail??=new TracePoint[trailColors.Length];
        var last=motionTrail[trailHead];
        float distance=(pos-last.pos).sqrMagnitude;
        if(distance>6.25f || now-last.tick>48)trailCount=0;
        if(trailCount==0 || distance>.28f){
            trailHead=(trailHead+1)%motionTrail.Length;
            motionTrail[trailHead]=new TracePoint{pos=pos,facing=p.Rotation,tick=now};
            trailCount=Mathf.Min(trailCount+1,motionTrail.Length);
        }
        for(int i=trailCount-1;i>=0;i--){
            var mark=motionTrail[(trailHead+motionTrail.Length-i)%motionTrail.Length];
            int fade=Mathf.Max(i,(now-mark.tick)*trailColors.Length/48);
            if(fade>=trailColors.Length || (mark.pos-pos).sqrMagnitude<.19f)continue;
            var cell=mark.pos.ToIntVec3();
            if(!cell.InBounds(p.Map) || cell.Fogged(p.Map))continue;
            mark.pos.y=pos.y-.015f-.002f*i;
            SpellPortrait.Draw(p,mark.pos,mark.facing,trailColors[fade]);
        }
    }
}
