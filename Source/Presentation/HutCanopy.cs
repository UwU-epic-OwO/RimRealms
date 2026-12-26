using System;
using UnityEngine;
using Verse;

namespace RimDND;

// A fabric dome over the actual two-cell bed, with a warm slit in the
// entrance when occupied. One pair of textures is shared by every shelter.
[StaticConstructorOnStartup]
internal static class HutCanopy
{
    static readonly Material empty=Bake(false),occupied=Bake(true);
    static Material Bake(bool closed){
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        var pixels=new Color[n*n];
        Color ink=new(.065f,.074f,.12f),gold=new(1f,.78f,.39f),trim=new(.53f,.88f,.93f);
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            float x=(2*i+1f)/n-1,y=(2*j+1f)/n-1,a=Math.Abs(x);
            float baseY=-.84f+.22f*x*x;
            float arch=.70f-1.54f*x*x;
            float cap=.70f-1.5f*a;
            float hem=y-baseY;
            float side=.88f-.13f*(y+.72f);
            float e=Math.Min(Math.Min(hem,side-a),arch-y);
            Color c=new(0,0,0,0);
            if(x*x+Mathf.Pow((y+.65f)*3.5f,2)<.91f)c=new Color(.025f,.03f,.08f,.48f);
            if(e>=0){
                float seam=Math.Abs(y-cap);
                var fabric=Color.Lerp(new Color(.14f,.19f,.34f),new Color(.30f,.55f,.64f),.47f+.38f*y-.2f*x);
                c=y>cap?fabric:Color.Lerp(new Color(.22f,.18f,.36f),new Color(.38f,.34f,.62f),hem*.72f);
                if(y>cap && Math.Abs(y-(.70f-2.5f*x*x))<.013f)c=trim;
                if(hem<.12f)c=hem<.068f?ink:gold;
                if(seam<.054f)c=seam<.026f?gold:ink;
                if(e<.042f)c=ink;
                else if(e<.077f && hem>.15f)c=trim;
                float opening=(closed?.023f:.3f)*Mathf.Clamp01((.20f-y)*1.2f)-a;
                if(y<.14f && opening>-.033f && hem>.04f){
                    c=opening<0?ink:closed?gold:Color.Lerp(new Color(.91f,.48f,.22f),ink,Mathf.Clamp01(hem*1.25f));
                }
                float fold=Math.Abs(a-(.12f+.35f*(.13f-y)));
                if(fold<.012f && y<.12f && hem>.12f)c=new Color(.67f,.65f,.88f);
                if(Math.Abs(a-.58f)+Math.Abs(y+.39f)*.55f<.038f)c=gold;
            }
            float crescent=x*x+(y-.36f)*(y-.36f);
            if(crescent<.013f && (x-.054f)*(x-.054f)+(y-.403f)*(y-.403f)>.008f)c=gold;
            if(a<.022f && y>.69f && y<.89f)c=ink;
            if(a+.63f*Math.Abs(y-.837f)<.079f)c=gold;
            pixels[j*n+i]=c;
        }
        tex.SetPixels(pixels);tex.Apply(true,true);
        return MaterialPool.MatFrom(tex,ShaderDatabase.Transparent,Color.white);
    }

    internal static void Draw(TinyHut hut,Vector3 loc){
        loc.y=AltitudeLayer.BuildingOnTop.AltitudeFor();
        bool sleeping=hut.GetCurOccupant(0) is Pawn p && TinyHut.Sheltered(p);
        OriginComp.Stamp(loc,sleeping?occupied:empty,1.94f,2.28f);
        float t=GenTicks.TicksGame*.025f+hut.thingIDNumber;
        loc.y=AltitudeLayer.MoteLow.AltitudeFor();
        for(int i=0;i<3;i++){
            float phase=t+2.0944f*i;
            float size=.11f+.055f*Mathf.Sin(phase);
            OriginComp.Stamp(loc+new Vector3(.57f*Mathf.Cos(phase),0,.80f+.17f*Mathf.Sin(phase*2)),OriginComp.StatusInk.Gold,size,size);
        }
    }
}
