using UnityEngine;
using Verse;
using static RimDND.OriginComp;
using Ink=RimDND.OriginComp.StatusInk;
using static UnityEngine.Mathf;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class UltimateArt
{
    static readonly Color purple=new(.67f,.13f,1),pink=new(1,.53f,1),dark=new(.075f,.012f,.14f),
        blood=new(.89f,.025f,.13f),silver=new(.92f,.96f,1);
    static readonly Material iris=Paint(Eye),blade=Paint(Blade),
        sigil=Paint((x,y)=>Mandala(x,y,purple)),seal=Paint((x,y)=>Mandala(x,y,blood)),
        violet=Ink.Bake(purple,(x,y)=>.68f*Exp(-3*(x*x+y*y))),
        red=Ink.Bake(blood,(x,y)=>.85f*Exp(-3*(x*x+y*y))),
        edge=Ink.Bake(blood,(x,y)=>1.65f*Exp(-18*x*x-4*y*y));
    internal static Material Paint(System.Func<float,float,Color> sample){
        const int n=384;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            pixels[y*n+x]=sample((2*x+1f)/n-1,(2*y+1f)/n-1);
        tex.SetPixels(pixels);tex.Apply(true,true);
        return MaterialPool.MatFrom(tex,ShaderDatabase.TransparentPostLight,Color.white);
    }
    static Color Eye(float x,float y){
        float r=Sqrt(x*x+y*y),rim=Abs(y)-.43f*(1-Pow(Abs(x)*1.12f,1.6f));
        if(rim>.07f)return Color.clear;
        if(rim>.02f)return purple;
        if(rim>-.04f)return pink;
        if(r>.34f)return dark;
        if(r>.29f || (x+.12f)*(x+.12f)+(y-.12f)*(y-.12f)<.006f)return Color.white;
        if(Abs(x)<.084f*(1-Abs(y)*3.6f))return dark;
        return Color.Lerp(purple,pink,Clamp01(r*3));
    }
    static Color Mandala(float x,float y,Color ink){
        float r=Sqrt(x*x+y*y),a=Atan2(y,x);
        float u=Repeat(a*12/PI+.5f,1)-.5f;
        float v=Repeat(a*6/PI+.5f,1)-.5f;
        float petal=.61f+.13f*Cos(12*a);
        if(Abs(r-.96f)<.006f || Abs(r-.764f)<.008f || Abs(r-petal)<.009f)return ink;
        if(Abs(Abs(u)*.19f+Abs(r-.858f)-.064f)<.011f ||
            Abs(u)<.042f && r>.8f && r<.91f || Abs(v)<.032f && r>.53f && r<.7f)
            return Color.Lerp(ink,Color.white,.59f);
        return Color.clear;
    }
    static Color Blade(float x,float y){
        float shaft=Abs(x+.43f+.11f*y);
        if((x+.5f)*(x+.5f)+(y-.63f)*(y-.63f)<.014f)return shaft<.04f?Color.white:blood;
        if(y>-.91f && y<.89f && shaft<.045f)
            return shaft>.029f?silver:y<-.36f && Repeat(y,.08f)<.018f?blood:dark;
        float u=(x+.68f)/1.57f;
        if(u<0 || u>1)return Color.clear;
        float d=.83f-1.12f*u*u*u-y,w=.33f*(1-u*u);
        if(d<0 || d>w)return Color.clear;
        if(d<.018f)return blood;
        if(d>w*.71f)return silver;
        return Color.Lerp(dark,new Color(.47f,.08f,.16f),d/w);
    }
    internal static void Scythe(Vector3 p,float t){
        p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        float rise=SmoothStep(0,1,t*4),sweep=SmoothStep(0,1,(t-.68f)/.32f);
        float size=3.6f*rise;
        Stamp(p,seal,size,size,75*t);
        Stamp(p,red,size*.45f,size*.45f);
        for(int i=0;i<6;i++){
            float angle=i*60+75*t;
            Stamp(p+Vector3Utility.FromAngleFlat(angle)*rise*.94f,edge,.088f,1.52f*rise,angle);
        }
        var hand=p+new Vector3(.2f,.07f,1.22f*rise-.94f*sweep);
        Stamp(hand,blade,3.35f*rise,3.35f*rise,-22-18*t+140*sweep);
        if(sweep>0)Stamp(p,edge,.21f*sweep,6*sweep,58);
    }
    internal static void Slash(Vector3 p,float t){
        Stamp(p,edge,.34f*(1-t),6.5f*(1-t*t),58);
        for(int i=0;i<16;i++){
            float angle=i*137.5f;
            Stamp(p+Vector3Utility.FromAngleFlat(angle)*(.45f+2.1f*t),edge,.1f*(1-t),.72f*(1-t),angle);
        }
    }
    internal static void Eyes(Vector3 p,int now,int left){
        float age=210-left;
        float open=SmoothStep(0,1,age/32)*SmoothStep(0,1,left/42f);
        float phase=(now%3600)*.01f;
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        if(open>.01f){
            var ground=p;ground.y=AltitudeLayer.FloorEmplacement.AltitudeFor();
            Stamp(ground,sigil,5.65f*open,5.65f*open,age*.36f);
            Stamp(ground,sigil,3.12f*open,3.12f*open,-age*.37f);
            for(int i=0;i<8;i++){
                float a=i*45+age*.36f;
                var q=p+Vector3Utility.FromAngleFlat(a)*(2.19f*open);
                float blink=Clamp01(Abs(Sin(phase*2+i*.72f))*6);
                Stamp(q,violet,1.6f*open,1.3f*open);
                Stamp(q,iris,open,open*(.08f+.92f*blink));
            }
        }
        float w=.56f+1.1f*open;
        var crown=p+new Vector3(0,.04f,1.03f+.53f*open+.055f*Sin(phase*3));
        Stamp(crown,violet,w*1.6f,w);
        Stamp(crown,iris,w,w);
    }
}
