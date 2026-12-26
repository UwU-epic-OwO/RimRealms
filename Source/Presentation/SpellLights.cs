using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

// All particles use simulation time and shared materials. Nothing is spawned per frame.
[StaticConstructorOnStartup]
internal static class SpellLights
{
    static Material Soft(Color color,float intensity)=>Ink.Bake(color,(x,y)=>{
        float q=Mathf.Max(0,1-x*x-y*y);
        return intensity*q*q*q;
    },64);
    static readonly Material blue=Soft(new Color(.12f,.55f,1),.79f),
        gold=Soft(new Color(1,.58f,.07f),.68f),white=Soft(new Color(.87f,.99f,1),1.95f),
        ice=Ink.Bake(new Color(.37f,.91f,1),Star,64),
        sun=Ink.Bake(new Color(1,.8f,.31f),(x,y)=>Mathf.Clamp01((.74f-x*x-y*y)*13f)*1.6f,64),
        crown=Ink.Bake(new Color(1,.8f,.35f),(x,y)=>{
            float r=Mathf.Sqrt(x*x+y*y);
            float spoke=Mathf.Pow(Mathf.Abs(Mathf.Cos(6*Mathf.Atan2(y,x))),18);
            return .64f*Mathf.Clamp01(1-Mathf.Abs(r-.54f)*55)+spoke*Mathf.Clamp01((1-r)*2)*Mathf.Clamp01((r-.36f)*9);
        }),
        flame=Ink.Bake(new Color(1,.55f,.05f),(x,y)=>{
            float u=x-.14f*Mathf.Sin(y*4);
            return 1.9f*Mathf.Clamp01(1-u*u*(3.6f+2.9f*y)-y*y);
        },64);
    internal static Material HandInk=>palm;
    static readonly Material palm=Ink.Bake(new Color(.29f,.76f,1f),(x,y)=>{
        float Oval(float u,float v,float w,float h){
            u=(x-u)/w;v=(y-v)/h;
            return Mathf.Clamp01((1-u*u-v*v)*3);
        }
        float shape=Oval(0,-.19f,.48f,.48f);
        shape=Mathf.Max(shape,Oval(-.33f,.35f,.104f,.41f));
        shape=Mathf.Max(shape,Oval(-.09f,.41f,.106f,.5f));
        shape=Mathf.Max(shape,Oval(.15f,.36f,.106f,.45f));
        shape=Mathf.Max(shape,Oval(.37f,.25f,.092f,.36f));
        shape=Mathf.Max(shape,Oval(-.48f-y*.54f,-.025f,.155f,.32f));
        return shape*(.76f+.38f*Star(x*2,(y+.2f)*2));
    },64);
    internal static void Fetch(Vector3 from,Vector3 to,float t){
        for(int i=6;i>=0;i--){
            float u=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*1.35f-i*.035f));
            var p=Vector3.Lerp(from,to,u);
            p.z+=.24f+.7f*Mathf.Sin(u*Mathf.PI);
            float size=(1-i*.13f)*Mathf.Clamp01(5*(1-t));
            Stamp(p,blue,size*1.16f,size*1.16f);
            if(i==0)Stamp(p,palm,size,size,18-36*u);
            else Stamp(p,ice,size*.28f,size*.38f);
        }
    }
    // Spell barriers need a solid silhouette even when the field itself is translucent.
    static readonly Material[] panels={Slab(0),Slab(1),Slab(2)};
    static Material Slab(int kind){
        const int n=96;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
        var pixels=new Color[n*n];
        for(int i=0;i<pixels.Length;i++){
            float x=(i%n+.5f)/n,y=(i/n+.5f)/n;
            float rim=Mathf.Min(Mathf.Min(x,1-x),Mathf.Min(y,1-y));
            if(kind==0){
                float v=Mathf.Repeat(y*3,1),u=Mathf.Repeat(x+.5f*Mathf.Floor(y*3),1);
                float shade=v<.09f || u<.028f || rim<.016f?.3f:v>.86f?1.21f:.81f+.15f*v+.05f*u;
                pixels[i]=new Color(.69f*shade,.62f*shade,.51f*shade);
            }else if(kind==1){
                float q=Mathf.Repeat(x*3,1),h=.78f+.2f*(1-Mathf.Abs(q*2-1));
                if(y>h)continue;
                float cut=Mathf.Repeat(x*2-y*.48f,1);
                float shine=h-y<.04f || cut<.04f || rim<.022f?1f:.3f*y+(q>.5f?.38f:.08f);
                pixels[i]=Color.Lerp(new Color(.12f,.45f,.73f,.91f),new Color(.9f,1,1),shine);
            }else{
                float u=Mathf.Repeat(x+y, .5f),v=Mathf.Repeat(x-y,.5f);
                float line=rim<.035f?1:Mathf.Min(u,v)<.016f?.49f:.07f;
                pixels[i]=Color.Lerp(new Color(.18f,.19f,.83f,.38f),new Color(.62f,.93f,1),line);
            }
        }
        tex.SetPixels(pixels);tex.Apply(false,true);
        return MaterialPool.MatFrom(tex,ShaderDatabase.Transparent,Color.white);
    }
    internal static void Panel(Vector3 p,int kind,int id){
        p.y=AltitudeLayer.BuildingOnTop.AltitudeFor();
        p.z+=.13f;
        Stamp(p,panels[kind],1.01f,1.29f);
        if(kind==0)return;
        float f=Mathf.Repeat(GenTicks.TicksGame%180/180f+id*.381966f,1);
        float size=.24f*Mathf.Sin(f*Mathf.PI);
        Stamp(p+new Vector3(.28f*Mathf.Sin(id+f*4),.01f,f-.44f),ice,size,size*1.6f);
    }
    static float Star(float x,float y)=>1.65f*Mathf.Max(0,1-14*Mathf.Abs(x*y)-x*x-y*y);
    static Vector3 Orbit(float a,float r)=>new(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r*.65f);
    internal static void Draw(Vector3 p,string kind,int id){
        float t=(GenTicks.TicksGame%10800)*(2*Mathf.PI/180f)+id%73;
        float wave=Mathf.Sin(t);
        p.y=AltitudeLayer.BuildingOnTop.AltitudeFor();
        if(kind is "RimRealms_Structure_rune" or "RimRealms_IllusorySign"){
            bool sign=kind=="RimRealms_IllusorySign";
            if(sign)p.z+=.22f+.06f*wave;
            Stamp(p,Ink.Sigil,1.26f,sign?1.2f:.94f,sign?0:t*9.5492966f);
            Stamp(p,sign?ice:Ink.Flash,.52f+.06f*wave,.56f);
            return;
        }
        bool day=kind=="RimRealms_Structure_daylight",fire=kind=="RimRealms_Structure_continualFlame",
            dance=kind=="RimRealms_Structure_dancingLights";
        p.z+=.23f+.065f*wave;
        if(dance){
            for(int i=4;i>0;i--){
                float a=2*t-i*.21f;
                float size=.075f*(5-i);
                Stamp(p+Orbit(a,.4f),blue,size*2,size*2);
                Stamp(p+Orbit(a,.4f),white,size*.48f,size*.48f);
            }
            p+=Orbit(t*2,.4f);
        }
        float radius=(day?2.8f:fire?1.65f:dance?1.1f:1.55f)+.11f*wave;
        Stamp(p,day||fire?gold:blue,radius,radius);
        p.y+=.01f;
        if(day){
            Stamp(p,crown,1.7f,1.7f,t*9.5492966f);
            Stamp(p,sun,.59f,.59f);
            Stamp(p,Ink.Flash,.9f+.12f*wave,1.32f);
        }else if(fire){
            float sway=7*Mathf.Sin(t*4);
            Stamp(p,Ink.Fire,.67f,.88f+.13f*wave,sway);
            Stamp(p,flame,.53f,.84f+.07f*Mathf.Sin(5*t),-sway);
            Stamp(p+new Vector3(0,0,-.11f),white,.26f,.37f);
        }else{
            float size=dance?.44f:.65f;
            Stamp(p,ice,size,size*1.34f,12*wave);
            Stamp(p,white,size*.52f,size*.52f);
        }
        for(int i=0;i<(day?7:fire?5:dance?1:3);i++){
            float f=Mathf.Repeat(t/Mathf.PI+i*.382f,1);
            float size=(fire?.105f:.17f)*Mathf.Sin(Mathf.PI*f);
            var delta=fire?new Vector3(.17f*Mathf.Sin(4*t+i*8),0,.15f+.74f*f):Orbit(t+i*2.4f,(day?.65f:.31f)+f*.24f);
            Stamp(p+delta,day||fire?Ink.Flash:ice,size,size*1.4f);
        }
    }
}

public sealed partial class TinyHut
{
    WardOutline outline;
    public override void DrawExtraSelectionOverlays(){
        base.DrawExtraSelectionOverlays();
        outline.Draw(this,"tinyHut");
    }
    protected override void DrawAt(Vector3 drawLoc,bool flip=false){
        if(!Spawned || Position.Fogged(Map))return;
        base.DrawAt(drawLoc,flip);
        SpellBursts.DrawRune(Position.ToVector3Shifted(),"tinyHut",thingIDNumber);
    }
}

internal struct WardOutline
{
    // Selection can last for hours. Refresh the visible footprint on the
    // game clock, not on every repaint. No preview buffer survives its scope.
    System.Collections.Generic.List<IntVec3> outline;
    int outlineUntil;
    internal void Draw(Thing anchor,string ward){
        int radius=OriginComp.WardRadius(ward);
        if(!anchor.Spawned || radius<=0 || anchor.Position.Fogged(anchor.Map))return;
        if(outline==null || GenTicks.TicksGame>=outlineUntil){
            outline=SpellGeometry.Disc(anchor.Map,anchor.Position,radius,buffer:outline);
            outlineUntil=GenTicks.TicksGame+12;
        }
        GenDraw.DrawFieldEdges(outline,Color.cyan);
    }
}

public sealed partial class SpellStructure
{
    WardOutline outline;
    public override void DrawExtraSelectionOverlays(){
        base.DrawExtraSelectionOverlays();
        outline.Draw(this,ward);
    }
    protected override void DrawAt(Vector3 drawLoc,bool flip=false){
        if(!Spawned || Position.Fogged(Map))return;
        if(ward!=null){
            if(!OriginComp.ImageSpell(ward) || Landscape || ward=="programmedIllusion" && !sprung)
                SpellBursts.DrawRune(drawLoc,ward,thingIDNumber);
            return;
        }
        switch(def.defName){
            case "RimRealms_Structure_prismWall":return; // SpellBursts draws its remaining layers.
            case "RimRealms_Structure_wallStone":SpellLights.Panel(drawLoc,0,thingIDNumber);return;
            case "RimRealms_Structure_wallIce":SpellLights.Panel(drawLoc,1,thingIDNumber);return;
            case "RimRealms_Structure_wallForce":SpellLights.Panel(drawLoc,2,thingIDNumber);return;
            case "RimRealms_Structure_light":case "RimRealms_Structure_daylight":
            case "RimRealms_Structure_continualFlame":case "RimRealms_Structure_dancingLights":
            case "RimRealms_Structure_rune":break;
            default:base.DrawAt(drawLoc,flip);return;
        }
        SpellLights.Draw(drawLoc,def.defName,thingIDNumber);
    }
}
public sealed partial class IllusorySign
{
    protected override void DrawAt(Vector3 drawLoc,bool flip=false){
        if(Spawned && !Position.Fogged(Map))SpellLights.Draw(drawLoc,def.defName,thingIDNumber);
    }
}
