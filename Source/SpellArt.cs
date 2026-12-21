using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Bake once, including the five wall states. Nothing here advances gameplay RNG.
    [StaticConstructorOnStartup]
    static class Art
    {
        internal static readonly Material Ring=Ink.Bake(new Color(1,.48f,.09f),(x,y)=>
            .74f*Mathf.Clamp01(1-12*Mathf.Abs(x*x+y*y-.87f)),256);
        internal static readonly Material Dial=Ink.Bake(new Color(.48f,.84f,1),(x,y)=>{
            float r=Mathf.Sqrt(x*x+y*y),a=Mathf.Atan2(x,y);
            float tick=Mathf.Abs(Mathf.Sin(30*a));
            float v=Mathf.Abs(r-.91f)<.009f || Mathf.Abs(r-.74f)<.005f?.62f:0;
            if(r>.76f && r<.88f && Mathf.Abs(Mathf.Sin(6*a))<.078f)return 1.3f;
            if(r>.825f && r<.88f && tick<.22f)return .86f;
            return v;
        },384);
        internal static readonly Material Stone=Meteorite();
        static Material Meteorite(){
            // The nearest two facet centres define a broken, glowing seam.
            Vector2[] seeds={new(-.28f,.24f),new(.31f,.43f),new(.58f,-.09f),new(.06f,-.47f),
                new(-.59f,-.23f),new(-.54f,.67f),new(-.9f,.11f),new(.58f,-.59f)};
            const int size=96;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color[size*size];
            for(int j=0;j<size;j++)for(int i=0;i<size;i++){
                float x=(i+.5f)*2/size-1,y=(j+.5f)*2/size-1;
                float radius=x*x+y*y+.07f*Mathf.Sin(8*x-6*y)+.048f*Mathf.Cos(12*y);
                if(radius>.76f)continue;
                float first=5,second=5;
                int index=0;
                for(int k=0;k<seeds.Length;k++){
                    float d=(seeds[k]-new Vector2(x,y)).sqrMagnitude;
                    if(d<first){second=first;first=d;index=k;}
                    else if(d<second)second=d;
                }
                float heat=Mathf.Max(Mathf.Clamp01((radius-.48f)*4.6f),
                    Mathf.Clamp01(1-14*(second-first))*(.84f+.16f*Mathf.Sin(x*16+y*7)));
                var rock=Color.Lerp(new Color(.12f,.08f,.09f),new Color(.42f,.23f,.16f),(index*7%11)*.1f);
                var ember=Color.Lerp(new Color(1,.19f,.015f),new Color(1,.91f,.42f),heat*heat);
                pixels[j*size+i]=Color.Lerp(rock,ember,Mathf.Sqrt(heat));
            }
            tex.SetPixels(pixels);
            tex.Apply(false,true);
            return MaterialPool.MatFrom(tex,ShaderDatabase.Transparent,Color.white);
        }
        internal static readonly Material[] Panels={Panel(0),Panel(1),Panel(2),Panel(3),Panel(4)};
        static Material Panel(int layer){
            Color[] hues={new(1,.24f,.07f),new(.17f,.72f,1),new(1,.85f,.12f),new(.29f,.93f,.33f),new(.7f,.26f,1)};
            const int w=96,h=144;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[w*h];
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                float x=(i+.5f)/w,y=(j+.5f)/h,k=Mathf.Abs(x-.5f);
                float roof=1-.32f*k;
                if(y>roof)continue;
                float band=(1-y/roof)*(5-layer);
                int index=layer+(int)band;
                var hue=Color.Lerp(hues[index],hues[Mathf.Min(4,index+1)],Mathf.SmoothStep(0,1,Mathf.Clamp01((band%1-.68f)*3.125f)));
                float edge=Mathf.Min(.5f-k,roof-y);
                float gleam=edge<.015f?.72f:Mathf.Abs(y-.65f+1.16f*k)<.014f?.46f:
                    y>.65f-1.16f*k?(x>.5f?.24f:.03f):(x<.5f?.12f:0);
                var color=Color.Lerp(hue,Color.white,gleam);
                color.a=.92f;
                pixels[j*w+i]=color;
            }
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            return MaterialPool.MatFrom(texture,ShaderDatabase.Transparent,Color.white);
        }
    }

    static ThingDef prismDef;
    void DrawPrisms(){
        var panels=map.listerThings.ThingsOfDef(prismDef??=ThingDef.Named("RimRealms_Structure_prismWall"));
        if(panels.Count==0)return;
        var view=Find.CameraDriver.CurrentViewRect.ExpandedBy(2);
        foreach(var thing in panels){
            if(thing is not SpellStructure p || !view.Contains(p.Position) || p.Position.Fogged(map))continue;
            var pos=p.DrawPos;
            pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            pos.z+=.24f;
            Stamp(pos,Art.Panels[Layer(p)],1f,1.57f);
            float glint=Mathf.Max(0,Mathf.Cos((GenTicks.TicksGame%240)*Mathf.PI/120-(pos.x+pos.z)*.78f));
            if(glint>.5f)Stamp(pos+Vector3.forward*.71f,Ink.Flash,.35f*glint,.65f*glint);
        }
    }
    internal static void Clock(Vector3 pos,float left){
        pos.y=AltitudeLayer.FloorEmplacement.AltitudeFor();
        Stamp(pos,Art.Dial,4.45f,4.45f);
        float angle=360*(1-left);
        var arm=new Vector3(Mathf.Sin(angle*Mathf.Deg2Rad),0,Mathf.Cos(angle*Mathf.Deg2Rad));
        Stamp(pos+arm*.9f,Ink.Arc,.24f,1.94f,angle);
        Stamp(pos+arm*1.78f,Ink.Flash,.29f,.56f,angle);
        for(int i=0;i<6;i++)if(i<6*left)
            Stamp(pos+new Vector3(-Mathf.Sin(i*Mathf.PI/3),0,Mathf.Cos(i*Mathf.PI/3))*2.05f,Ink.Gold,.24f,.37f,60*i);
    }

    static void Weave(Vector3 pos,float t,bool forge){
        float size=Mathf.Sin(Mathf.PI*t);
        Stamp(pos,forge?Ink.Halo:Ink.Sigil,2.5f*size,1.6f*size);
        for(int i=0;i<8;i++){
            var a=45*i+90*t;
            var node=pos+Vector3Utility.FromAngleFlat(a)*(1-t)*1.65f;
            node.z+=.4f*size;
            Stamp(node,forge?Ink.Gold:Ink.Daze,.36f*size,.61f*size,a);
            if(i%2==0)Segment(node,pos,.085f*size);
        }
        if(t>.58f)Stamp(pos,Ink.Flash,2.2f*size,3f*size);
    }

    internal static void Fall(Vector3 center,int remaining){
        center.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        for(int i=0;i<7;i++){
            float t=remaining/(60f-4*i);
            if(t>1)continue;
            var offset=i==0?Vector3.zero:Vector3Utility.FromAngleFlat(60*i)*(3.4f+i%3);
            var head=center+offset+new Vector3(6*t,0,12*t);
            float size=(i==0?1.62f:.92f)*(1-.48f*t);
            var axis=new Vector3(.447f,0,.894f)*size;
            Stamp(head+axis*1.4f,Ink.Fire,size,4.1f*size,26.56f);
            Stamp(head+axis*.7f,Ink.Gold,.92f*size,2.9f*size,26.56f);
            Stamp(head,Ink.Fire,1.68f*size,1.68f*size);
            for(int j=1;j<=4;j++){
                var spark=head+axis*(.7f+.44f*j)+new Vector3(1,0,-.5f)*(.44f*size*Mathf.Sin(i*7+j*4+t*14));
                Stamp(spark,Ink.Gold,.16f*size,.47f*size,26.56f);
            }
            Stamp(head,Art.Stone,size,size,360*t+i*71);
        }
    }
}
