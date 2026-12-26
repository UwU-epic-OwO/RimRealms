using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Storm of Vengeance gets its current element from the actual pulse.
    // A resisted or empty cast still has one identifiable area impact.
    static (Kind mark,BattleCue cue) DiscStyle(string id,string element)=>id switch{
        "callLightning"=>(Kind.Lightning,BattleCue.Thunder),
        "lightningArrow"=>(Kind.Lightning,BattleCue.Voltage),
        "iceKnife"=>(Kind.IceShard,BattleCue.Refraction),
        "acidSplash"=>(Kind.AcidDrop,BattleCue.Venom),
        "moonbeam"=>(Kind.Moon,BattleCue.Dawn),
        "divineWord"=>(Kind.Voice,BattleCue.Sunburst),
        "tidalWave" or "tsunami"=>(Kind.Foam,BattleCue.Gale),
        "circleDeath"=>(Kind.Death,BattleCue.Reap),
        "weird"=>(Kind.Nightmare,BattleCue.Vision),
        "eruptEarth"=>(Kind.Stone,BattleCue.Hammer),
        "vitriolicSphere"=>(Kind.AcidDrop,BattleCue.Venom),
        "freezingSphere"=>(Kind.IceShard,BattleCue.IceDouble),
        "stormVengeance"=>element switch{
            "frostRay"=>(Kind.IceShard,BattleCue.IceDouble),
            "acidArrow"=>(Kind.AcidDrop,BattleCue.Venom),
            "shockGrasp"=>(Kind.Lightning,BattleCue.Thunder),
            _=>(Kind.Shock,BattleCue.Thunder)
        },
        _=>(Kind.Shock,BattleCue.Strike)
    };

    internal void StrikeDisc(string id,IntVec3 center,float radius,List<IntVec3> cells,string element){
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || radius<=0 ||
           !center.InBounds(map) || center.Fogged(map))return;
        var (mark,cue)=DiscStyle(id,element);
        if(cells.Count>0 && Find.CameraDriver.CurrentViewRect.ExpandedBy(Mathf.CeilToInt(radius)+1).Contains(center))
            SeedDisc(mark,center,radius,cells,56,radius>=6?43:32,mark==Kind.Lightning?5:18,true);
        CombatFeedback.Play(cue,center.ToVector3Shifted(),map);
    }

    // Both disc families use the resolved cells in radial order. Spread the
    // budget across the whole footprint and keep the outer edge under load.
    // Parts retain only coordinates. Callers may return preview buffers at once.
    void SeedDisc(Kind mark,IntVec3 center,float radius,List<IntVec3> cells,int limit,int life,int spread,bool core){
        int count=Mathf.Min(cells.Count,parts.Count>180?16:limit);
        var point=center.ToVector3Shifted();
        for(int i=0;i<count;i++){
            var cell=cells[count==1?0:i*(cells.Count-1)/(count-1)];
            if(!core && cell==center)continue;
            int delay=Mathf.RoundToInt(spread*cell.DistanceTo(center)/radius);
            Add(mark,cell.ToVector3Shifted(),life,delay,point);
        }
    }

    static void DrawDisc(Part part,float t){
        var p=part.Point;
        var d=p-part.End;
        bool center=d.sqrMagnitude<.01f;
        float a=center?0:d.AngleFlat(),f=Mathf.Sin(t*Mathf.PI);
        float seed=Mathf.Sin(p.x*37+p.z*71);
        float size=f*(1.05f+.23f*seed);
        switch(part.Type){
            case Kind.Cinder:
                // Edge-on sparks sweep along the radius. Avoid a solid sheet
                // of fire over the pawn and the result of its saving throw.
                float yaw=center?seed*30:a+seed*16;
                var spark=p+Facing(yaw)*(.36f*(t-.5f));
                Stamp(spark,Art.Flame,.53f*size,1.41f*size,yaw);
                Stamp(spark+Facing(yaw)*(.46f*t),Ink.Gold,.28f*size,.8f*size,yaw);
                break;
            case Kind.Lightning:
                if(center){
                    var last=p;
                    for(int j=1;j<=9;j++){
                        var next=p+new Vector3(.8f*Mathf.Sin(j*4.77f+Mathf.Floor(t*6)),0,j*1.1f);
                        Segment(last,next,.64f*(1-t));
                        last=next;
                    }
                }
                Stamp(p,Ink.Arc,.41f*size,1.53f*size,a+seed*43);
                break;
            case Kind.Moon:
                if(center){
                    Stamp(p+Vector3.forward*5,Ink.Arc,4.2f*f,12,0);
                    Stamp(p,Ink.Shield,4.5f*f,2.25f*f);
                }
                Stamp(p,Ink.Wisp,1.6f*size,.76f*size,a);
                break;
            case Kind.Stone:
                Stamp(p,Ink.Rage,.72f*size,1.9f*size,a+2*seed);
                Stamp(p+Vector3.forward*(.64f*f),Ink.Grip,.73f*size,.44f*size,a+90*t);
                break;
            case Kind.Foam:
                p.z+=.46f*f;
                Stamp(p,Ink.Wisp,2.4f*size,1.53f*size,a+12*seed);
                Stamp(p,Spray.Wind,1.78f*size,.65f*size,a+10*seed);
                break;
            case Kind.IceShard:
                Stamp(p,Spray.Ice,.69f*size,1.73f*size,a+24*seed);
                Stamp(p,Ink.Arc,.38f*size,1.4f*size,a-24*seed);
                break;
            case Kind.AcidDrop:
                Stamp(p,Ink.Life,1.18f*size,.53f*size,a);
                Stamp(p+Vector3.forward*(.84f*f),Spray.Acid,.32f*size,.64f*size,a+75*t);
                break;
            case Kind.Death:
                Stamp(p,Ink.Sickle,.63f*size,1.56f*size,a+115*t);
                Stamp(p,Ink.Sigil,.82f*size,.82f*size,-a-144*t);
                break;
            case Kind.Nightmare:
                Stamp(p,Ink.Sigil,1.68f*size,.76f*size,seed*28);
                Stamp(p,Ink.Fear,.51f*size,1.23f*size,seed*28);
                break;
            case Kind.Voice:
                if(center)Stamp(p,Ink.Halo,3.2f*f,3.2f*f,t*80);
                Stamp(p,Radiance.Ray,.48f*size,2.05f*size,a);
                break;
            case Kind.Shock:
                Stamp(p,Ink.Arc,.84f*size,1.86f*size,a+90);
                break;
        }
    }
}
