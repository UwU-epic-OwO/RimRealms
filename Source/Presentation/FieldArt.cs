using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Mark one affected cell at a time. A doorway can cut a hole in the web
    // and the wall's safe interior never gets a layer of fire.
    [StaticConstructorOnStartup]
    static class FieldArt
    {
        internal static readonly Material Bed=Ink.Bake(new Color(.95f,.23f,.025f),(x,y)=>
            .48f*Mathf.Clamp01((1-x*x-y*y)*1.46f),64);
        internal static readonly Material Mist=Ink.Bake(new Color(.47f,.75f,.88f),(x,y)=>
            .22f*Mathf.Clamp01((1-x*x-y*y)*1.6f),64);
        internal static readonly Material Pool=Ink.Bake(new Color(.085f,.02f,.124f),(x,y)=>
            .49f*Mathf.Clamp01((1-x*x-y*y)*2.3f),64);
        internal static readonly Material[] Vines={Tendril(1,.64f),Tendril(-1,.89f),Tendril(1,1.18f)};
        static readonly Material[,] sections=Weave();

        // Each 1x1 section uses the same web coordinates. Store only traversable
        // offsets within the game's 3.5-cell web, independent of maps or pawns.
        static Material[,] Weave(){
            var tiles=new Material[7,7];
            for(int dx=-3;dx<=3;dx++)
            for(int dz=-3;dz<=3;dz++){
                if(dx*dx+dz*dz>12)continue;
                tiles[dx+3,dz+3]=Ink.Bake(new Color(.8f,.9f,1f),(x,y)=>Silk(dx+.5f*x,dz+.5f*y),48);
            }
            return tiles;
        }
        internal static Material SilkAt(IntVec3 delta)=>Mathf.Abs(delta.x)<=3 && Mathf.Abs(delta.z)<=3
            ?sections[delta.x+3,delta.z+3]:null;
        static float Silk(float x,float y){
            x+=.22f;
            y-=.13f;
            float r=Mathf.Sqrt(x*x+y*y);
            float a=Mathf.Atan2(y,x);
            float thread=a*7+.43f*Mathf.Sin(a*3)+.09f*Mathf.Sin(3*r+2*a);
            float spoke=Mathf.Abs(Mathf.Sin(thread))*r/7;
            float sag=.04f*(Mathf.Cos(thread*2)-.18f)*r;
            float ring=Mathf.Abs(Mathf.Sin((r-sag+.04f*Mathf.Sin(4*a))*6.7f))/6.7f;
            float fiber=Mathf.Min(spoke,ring);
            float variation=.71f+.17f*Mathf.Cos(4*a-3*r);
            return variation*Mathf.Clamp01(1.4f-fiber*29)+.095f*Mathf.Clamp01(1-r*.22f);
        }

        // Paint a tapered curl from root to tip. Self-overlap leaves a
        // continuous dark silhouette with violet along its lit edge.
        static Material Tendril(float side,float curl){
            const int w=96,h=144;
            var pixels=new Color[w*h];
            for(int i=0;i<=174;i++){
                float t=i/174f;
                float a=t*5.4f*curl;
                float px=.5f+side*(.25f*Mathf.Sin(a)*t+.09f*Mathf.Sin(3.4f*a)*t*t);
                float py=.12f+.72f*t+.108f*Mathf.Sin(a*1.4f)*t*t;
                float radius=13.5f*(1-t)+1.3f;
                int cx=Mathf.RoundToInt(px*w),cy=Mathf.RoundToInt(py*h),span=Mathf.CeilToInt(radius+1);
                for(int y=Mathf.Max(0,cy-span);y<=Mathf.Min(h-1,cy+span);y++)
                for(int x=Mathf.Max(0,cx-span);x<=Mathf.Min(w-1,cx+span);x++){
                    float u=(x-cx)/radius,v=(y-cy)/radius;
                    float d=Mathf.Sqrt(u*u+v*v);
                    if(d>1)continue;
                    float lit=Mathf.Clamp01(1-Mathf.Abs(u+.56f)*3.15f);
                    float stripe=.74f+.23f*Mathf.Sin(35*t);
                    Color c=Color.Lerp(new Color(.059f,.026f,.12f),new Color(.88f,.56f,1f),stripe*lit+.28f*t);
                    int j=y*w+x;
                    c.a=Mathf.Max(pixels[j].a,Mathf.Clamp01((1-d)*radius));
                    pixels[j]=c;
                }
            }
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            tex.SetPixels(pixels);
            tex.Apply(false,true);
            return MaterialPool.MatFrom(tex,ShaderDatabase.Transparent,Color.white);
        }
    }
}
