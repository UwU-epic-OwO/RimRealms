using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // During warmup all rocks follow the pending cast. Once the lead meteor
    // lands, only the gameplay scheduler knows which landings still remain.
    static void GatherMeteors(Map map,IntVec3 center,int remaining){
        if(remaining>60)return;
        for(int i=0;i<MeteorPattern.Sites.Length;i++){
            var (offset,delay)=MeteorPattern.Sites[i];
            var cell=center+offset;
            if(SpellGeometry.Reaches(map,center,cell))Falling(map,cell,i,remaining+delay);
        }
    }

    internal static void Falling(Map map,IntVec3 site,int index,int remaining){
        if(remaining<0 || map!=Find.CurrentMap || WorldRendererUtility.WorldRendered ||
            !site.InBounds(map) || site.Fogged(map) ||
            !Find.CameraDriver.CurrentViewRect.ExpandedBy(18).Contains(site))return;
        Fall(At(site),index,remaining);
    }

    static void Fall(Vector3 site,int i,int remaining){
        float t=remaining/(60f-2*i);
        if(t>1)return;
        float slope=.35f+.05f*(i%4);
        float distance=13*t*(1.24f-.24f*t);
        var head=site+new Vector3(slope*distance,0,distance);
        float size=(i==0?2.14f:1.18f)*(1-.48f*t);
        var axis=new Vector3(slope,0,1).normalized*size;
        var side=new Vector3(axis.z,0,-axis.x);
        float angle=Mathf.Atan(slope)*Mathf.Rad2Deg;
        float length=3.45f+.32f*Mathf.Cos(25*t+i);
        Stamp(head+axis*(length*.5f-.16f),Art.Wake,1.52f*size,length*size,angle);
        Stamp(head+axis*.63f,Ink.Gold,.92f*size,2.7f*size,angle);
        Stamp(head,Ink.Fire,1.68f*size,1.68f*size);
        for(int j=1;j<=5;j++){
            float age=Mathf.Repeat(i*.417f+j*.618f-t*3.4f,1);
            float r=(1-age)*size*(j%3==0?.32f:.18f);
            var spark=head+axis*(.17f+3.34f*age)+side*((j%2==0?1:-1)*(.37f+.55f*age));
            Stamp(spark+axis*.17f,Art.Wake,r*1.4f,r*4.6f,angle);
            Stamp(spark,j%3==0?Art.Stone:Ink.Gold,r,r,210*age);
        }
        Stamp(head,Art.Stone,size,size,360*t+i*71);
    }

    static void Bombard(SpellArea area,int age,bool busy){
        var center=At(area.Center);
        float radius=area.Rule.Radius;
        float fade=1-age/(float)area.Rule.Lifetime;
        float reach=radius*(1-Mathf.Pow(1-Mathf.Clamp01(age/15f),2));
        // A shock front follows the reached cells. Keep its edge readable even
        // when a crowd of overlapping effects suppresses individual embers.
        for(int j=1;j<area.Cells.Count;j++){
            var cell=area.Cells[j];
            float d=area.Center.DistanceTo(cell);
            if(d>reach+.64f || d<.1f)continue;
            float wave=Mathf.Clamp01(1-Mathf.Abs(reach-d)*.87f)*Mathf.Clamp01((38-age)/23f);
            if(wave==0 && (busy || j%3!=0))continue;
            var q=At(cell);
            float angle=(q-center).AngleFlat();
            if(wave>0)Stamp(q,Radiance.Edge,1.78f*wave,2.1f*fade,angle);
            if(busy || j%3!=0)continue;
            // Vary each trailing ember's origin inside its own cell. Keep the
            // leading shock front on the actual silhouette of the blast.
            float seed=cell.x*27.13f+cell.z*71.79f;
            float lean=Mathf.Sin(seed+age*.09f);
            q.x+=.34f*Mathf.Sin(seed)+.08f*lean;
            q.z+=.39f*Mathf.Cos(seed*1.49f);
            float flicker=.72f+.28f*Mathf.Sin(seed*2.4f+age*.21f);
            float heat=fade*fade*(.88f+.29f*Mathf.Sin(seed*.79f));
            Stamp(q,Art.Flame,1.43f*heat,3.15f*heat*flicker,30*lean);
            Stamp(q+Vector3.forward*(3.2f*(1-fade)*flicker),Ink.Gold,.25f*heat,.75f*heat,angle);
        }
        // Exactly one flash and spray of rock per resolved hit, even on an
        // empty cell. Adjacent impacts draw from their own terrain snapshot.
        float t=age/34f;
        if(t>=1)return;
        float size=radius*.49f;
        float flash=(1-t)*(1-t)*size;
        Stamp(center,Ink.Fire,3.4f*flash,3.4f*flash);
        Stamp(center,Radiance.Sun,2.4f*flash,1.7f*flash);
        if(busy)return;
        for(int k=0;k<6;k++){
            float a=k*137.51f+area.Center.x*53+area.Center.z*11;
            float h=t*(1-t)*size;
            var chip=center+Vector3Utility.FromAngleFlat(a)*(t*size*1.5f)+Vector3.forward*(h*(3+k%3));
            float scale=size*(1-t)*.29f;
            Stamp(chip,Art.Stone,scale,scale,a+390*t);
        }
    }
}
