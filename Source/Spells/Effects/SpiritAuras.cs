using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Keep the pawn's silhouette readable. Each spirit has its own cadence,
    // driven by game ticks so pausing freezes the effect in place.
    void DrawSpiritAura(string id)
    {
        if(!VisibleStatus)return;
        var p=Caster.DrawPos;
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        int tick=(PowerTick+Caster.thingIDNumber)%720;
        float t=tick*Mathf.Deg2Rad;
        switch(id)
        {
            case "beast":
                for(int i=0;i<3;i++){
                    float a=2*t+i*2.094395f;
                    float scale=.24f+.07f*Mathf.Cos(a);
                    Stamp(p+new Vector3(.54f*Mathf.Cos(a),0,.22f*Mathf.Sin(a)-.17f),
                        StatusInk.Speed,scale,scale*1.4f);
                }
                break;
            case "construct":
                if(Caster.def.defName==SummonedPawn.BrassBody)return;
                p.y=AltitudeLayer.MoteLow.AltitudeFor();
                p.z-=.23f;
                Stamp(p,StatusInk.Halo,1.44f,1.44f,tick*.5f);
                for(int i=0;i<4;i++){
                    float angle=90*i-tick*.5f;
                    Stamp(p+Vector3Utility.FromAngleFlat(angle)*.53f,StatusInk.Gold,.2f,.35f,angle);
                }
                break;
            case "celestial":
                if(Caster.def.defName==SummonedPawn.Seraph)return;
                p.z+=.68f+.05f*Mathf.Sin(3*t);
                Stamp(p,StatusInk.Halo,.95f,.38f);
                Stamp(p,StatusInk.Gold,.24f,.38f+.1f*Mathf.Cos(3*t));
                break;
            case "fiend":
                if(Caster.def.defName==SummonedPawn.Hound)return;
                for(int i=0;i<4;i++){
                    int side=i%2==0 ? -1 : 1;
                    float rise=((tick+15*i)%60)/60f;
                    float scale=Mathf.Sin(rise*Mathf.PI);
                    Stamp(p+new Vector3(side*(.41f+.11f*rise),0,.84f*rise-.4f),
                        StatusInk.Rage,.29f*scale,.54f*scale,-side*14f);
                }
                break;
            case "aberration":
                for(int side=-1;side<=1;side+=2){
                    float drift=side*Mathf.Sin(2*t);
                    var pos=p+new Vector3(side*(.53f+.08f*Mathf.Cos(2*t)),0,.2f+.2f*drift);
                    Stamp(pos,StatusInk.Sigil,.51f,.51f,side*tick);
                    Stamp(pos,StatusInk.Daze,.25f,.36f+.1f*drift);
                }
                break;
        }
    }
}
