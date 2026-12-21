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
        // A curled plume with a rounded base. Fade all the way to the texture edge.
        internal static readonly Material Flame=Ink.Bake(new Color(1,.31f,.015f),(x,y)=>{
            float u=(y+1)*.5f;
            float bend=x+.24f*Mathf.Sin(7*u)*u;
            float baseHeat=1-bend*bend*2.8f-(y+.29f)*(y+.29f)*3.1f;
            float tongue=1-bend*bend*(4+23*u*u)-y*y*1.23f;
            float flame=Mathf.Max(baseHeat,tongue);
            return Mathf.Clamp01((1-Mathf.Abs(y))*9)*Mathf.Clamp01(flame*1.25f)*(1.43f-.93f*u);
        });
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
        internal static readonly Material Wake=Ink.Bake(new Color(1,.31f,.035f),(x,y)=>{
            float t=.5f*(y+1);
            float width=(1-t)*(.68f+.11f*Mathf.Sin(21*t))+.02f;
            float across=(x+.09f*Mathf.Sin(15*t)*t)/width;
            float heat=Mathf.Max(0,1-across*across);
            return (1.65f*heat+.22f*Mathf.Clamp01(1-.3f*across*across))*
                Mathf.Clamp01(1.26f-1.25f*t)*Mathf.Clamp01(12*t);
        });
        internal static readonly Material[] Panels=MakePanels();
        static Material[] MakePanels(){
            var result=new Material[20];
            for(int n=0;n<result.Length;n++)result[n]=Panel(n/4,n%4);
            return result;
        }
        // Four consecutive cells share a continuous crown and refracted colour field.
        // Preserve the outermost element along the upper edge even on a damaged panel.
        internal static float Crown(float u)=>.90f+.049f*Mathf.Sin(u)+.025f*Mathf.Sin(3*u+.6f);
        static Material Panel(int layer,int phase){
            Color[] hues={new(1,.21f,.12f),new(.08f,.78f,1),new(1,.79f,.07f),new(.13f,.98f,.43f),new(.67f,.23f,1)};
            const int w=72,h=112;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[w*h];
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                float x=(i+.5f)/w+phase,y=(j+.5f)/h,u=x*Mathf.PI*.5f;
                float roof=Crown(u),depth=roof-y;
                if(depth<-.02f)continue;
                // Crossing diagonals break up the glass into irregular, angled faces.
                float a=Mathf.Repeat(x*1.5f+y*1.25f+.1f*Mathf.Sin(2*u),1);
                float b=Mathf.Repeat(x*.75f-y*2+.12f*Mathf.Sin(u),1);
                float edge=Mathf.Min(Mathf.Min(a,1-a),Mathf.Min(b,1-b));
                float face=a>b?.042f:-.042f;
                float wave=.18f*Mathf.Sin(2*u+y*3)+.1f*Mathf.Cos(u-y*5)+face;
                float f=Mathf.Clamp01(depth/roof+wave*Mathf.Sin(Mathf.PI*y/roof));
                float band=f*(4-layer);
                int index=layer+(int)band;
                float mix=Mathf.SmoothStep(0,1,band%1);
                var hue=Color.Lerp(hues[index],hues[Mathf.Min(4,index+1)],mix);
                float rim=Mathf.Clamp01(1-Mathf.Abs(depth)*55);
                float facet=Mathf.Clamp01(1-edge*46)*.34f;
                float gleam=.05f+face+.15f*b+.74f*rim+facet;
                var color=Color.Lerp(hue,Color.white,gleam);
                color.a=(.61f+.13f*a+.12f*mix+rim+facet)*Mathf.Clamp01(1+depth*50)*Mathf.Clamp01(y*15);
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
            int phase=(p.Position.x+p.Position.z)&3;
            Stamp(pos,Art.Panels[4*Layer(p)+phase],1.01f,1.68f);
            float time=GenTicks.TicksGame%180/180f;
            float glint=Mathf.Max(0,Mathf.Cos(2*Mathf.PI*time-(pos.x+pos.z)*.78f));
            float dx=.32f*Mathf.Sin(2*Mathf.PI*time+phase);
            float height=1.68f*(Art.Crown((phase+.5f+dx)*Mathf.PI*.5f)-.5f);
            if(glint>.08f)Stamp(pos+new Vector3(dx,0,height),Ink.Flash,.38f*glint,.63f*glint);
            float drift=Mathf.Repeat(time*2+p.thingIDNumber*.38197f,1);
            float scale=.22f*Mathf.Sin(drift*Mathf.PI);
            Stamp(pos+new Vector3(-dx,0,drift*1.68f-.54f),Ink.Arc,scale,scale*1.8f);
        }
    }
    internal static void Clock(Vector3 pos,float left){
        pos.y=AltitudeLayer.FloorEmplacement.AltitudeFor();
        Stamp(pos,Art.Dial,4.45f,4.45f);
        float wave=Mathf.Clamp01((1-left)*10);
        if(wave<1){
            for(int i=0;i<24;i++){
                float a=i*15;
                var rim=pos+Vector3Utility.FromAngleFlat(a)*(2+7*wave);
                Stamp(rim,Ink.Arc,.46f*(1-wave),1.18f+wave*2,90-a);
            }
        }
        float angle=360*(1-left);
        var arm=new Vector3(Mathf.Sin(angle*Mathf.Deg2Rad),0,Mathf.Cos(angle*Mathf.Deg2Rad));
        Stamp(pos+arm*.9f,Ink.Arc,.24f,1.94f,angle);
        Stamp(pos+arm*1.78f,Ink.Flash,.29f,.56f,angle);
        for(int i=0;i<12;i++)if(i<12*left)
            Stamp(pos+new Vector3(-Mathf.Sin(i*Mathf.PI/6),0,Mathf.Cos(i*Mathf.PI/6))*2.05f,Ink.Gold,.24f,.37f,30*i);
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
            float slope=.42f+.045f*(i%4);
            float distance=12*t*(1.24f-.24f*t);
            var head=center+offset+new Vector3(slope*distance,0,distance);
            float size=(i==0?1.62f:.92f)*(1-.48f*t);
            var axis=new Vector3(slope,0,1).normalized*size;
            var side=new Vector3(axis.z,0,-axis.x);
            float angle=Mathf.Atan(slope)*Mathf.Rad2Deg;
            float length=3.45f+.32f*Mathf.Cos(25*t+i);
            Stamp(head+axis*(length*.5f-.16f),Art.Wake,1.52f*size,length*size,angle);
            Stamp(head+axis*.63f,Ink.Gold,.92f*size,2.7f*size,angle);
            Stamp(head,Ink.Fire,1.68f*size,1.68f*size);
            for(int j=1;j<=6;j++){
                float age=Mathf.Repeat(i*.417f+j*.618f-t*3.4f,1);
                float r=(1-age)*size*(j%3==0?.32f:.18f);
                var spark=head+axis*(.17f+3.34f*age)+side*((j%2==0?1:-1)*(.37f+.55f*age));
                Stamp(spark+axis*.17f,Art.Wake,r*1.4f,r*4.6f,angle);
                Stamp(spark,j%3==0?Art.Stone:Ink.Gold,r,r,210*age);
            }
            Stamp(head,Art.Stone,size,size,360*t+i*71);
        }
    }
}
