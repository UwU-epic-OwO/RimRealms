using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    [StaticConstructorOnStartup]
    static class RiftInk
    {
        static float Thread(float x,float w)=>Mathf.Clamp01(1.3f-Mathf.Abs(x)/w);
        // A pointed arch on straight jambs, with a second narrow gilt border.
        static float Vault(float x,float y){
            float a=Mathf.Abs(x);
            float d=Mathf.Sqrt((a+.56f)*(a+.56f)+2.05f*Mathf.Pow(Mathf.Max(0,y-.08f),2));
            return (Thread(d-1.29f,.055f)+.55f*Thread(d-1.41f,.032f)+
                .28f*Thread(d-1.31f,.16f))*Mathf.Clamp01((1+y)*6);
        }
        static float Braid(float x,float y){
            float strand=.26f*Mathf.Sin(22*y);
            return (Thread(x-strand,.17f)+.62f*Thread(x+strand,.18f))*Mathf.Clamp01((1-Mathf.Abs(y))*12);
        }
        internal static readonly Material Arch=Ink.Bake(new Color(.48f,.61f,1f),Vault),
            Cord=Ink.Bake(new Color(1f,.71f,.28f),Braid,64),
            Shard=Ink.Bake(new Color(.88f,.59f,.24f),(x,y)=>
                Mathf.Clamp01(7*(.83f-Mathf.Abs(x+.27f*y)-.48f*Mathf.Abs(y)))*(.74f+.42f*y),32),
            Veil=Ink.Bake(new Color(.51f,.25f,.91f),(x,y)=>
                Mathf.Clamp01(1.5f-1.62f*(x*x+y*y))*(.39f+.16f*Mathf.Cos(13*x+y*4)),64);
    }

    static bool DrawRift(Vector3 p,Passage mark,float t,float phase,float glow,float size){
        var floor=p+Vector3.back*.39f;
        float open=Mathf.Clamp01(t*7)*Mathf.Clamp01((1-t)*4);
        switch(mark.Art){
            case PassageArt.Door:
            case PassageArt.Portal:
            case PassageArt.Planes:{
                bool door=mark.Art==PassageArt.Door,planes=mark.Art==PassageArt.Planes;
                float span=(.3f+.7f*Mathf.SmoothStep(0,1,phase*1.8f))*open*size;
                float height=(door?2.44f:2.1f)*size*open;
                var center=floor+Vector3.forward*(height*.42f);
                Stamp(floor,Ink.Sigil,2.15f*span,span*.86f);
                Stamp(center,RiftInk.Veil,1.56f*span,height);
                if(door){
                    Stamp(center,RiftInk.Arch,1.94f*span,height);
                    Stamp(center+Vector3.forward*height*.45f,Ink.Gold,.47f*open,.84f*open);
                }else{
                    Stamp(center,Ink.Sigil,1.96f*span,height,0);
                    Stamp(center,Ink.Shield,1.41f*span,.9f*height);
                    if(planes)Stamp(center,Ink.Halo,2.5f*span,.92f*height,phase*75-38);
                }
                if(mark.Grand || !door){
                    int count=mark.Grand?10:5;
                    for(int i=0;i<count;i++){
                        float a=i*360f/count+phase*145;
                        var arm=Facing(a);
                        arm.x*=1.14f*span;
                        arm.z*=.55f*height;
                        Stamp(center+arm,i%2==0?Ink.Gold:Ink.Arc,.24f*glow,.56f*glow,a+33);
                    }
                }
                return true;
            }
            case PassageArt.Stone:{
                var d=Facing(mark.Yaw);
                var cross=Facing(mark.Yaw+90);
                if(mark.Barrier){
                    // Only crossed wall cells split. Adjacent clear floor and fog
                    // are never painted as part of the temporary opening.
                    Stamp(p,RiftInk.Veil,.88f*open,1.21f,mark.Yaw);
                    for(int side=-1;side<=1;side+=2){
                        var lip=p+cross*(side*.4f*glow);
                        Stamp(lip,Ink.Arc,.46f*open,1.15f,mark.Yaw);
                        for(int n=0;n<4;n++){
                            var q=lip+d*(n*.27f-.4f)+cross*(side*glow*(.11f+.19f*(n%2)));
                            Stamp(q,RiftInk.Shard,.29f*open,.38f*open,mark.Yaw+side*(37*n+60*t));
                        }
                    }
                }else{
                    for(int n=0;n<3;n++){
                        var q=p+d*(t-.24f*n-(mark.Closing?0:.51f));
                        Stamp(q,Ink.Down,1.28f*glow,.71f*glow,mark.Yaw+180);
                    }
                }
                return true;
            }
            case PassageArt.Rope:{
                float length=open*(mark.Closing?1.5f:2.65f);
                var top=p+Vector3.forward*(length+.07f);
                Stamp(top,Ink.Halo,1.74f*open,.57f*open);
                Stamp(top,Ink.Gold,1.6f*glow,.3f*glow);
                Stamp(top-Vector3.forward*(length*.5f),RiftInk.Cord,.38f*glow,length);
                for(int n=0;n<5;n++){
                    float u=(.2f*n+t)%1;
                    Stamp(p+Vector3.forward*(u*length),Ink.Gold,.35f*glow,.42f*glow);
                }
                return true;
            }
            case PassageArt.Mist:
            case PassageArt.Pull:
            case PassageArt.Parcel:{
                bool mist=mark.Art==PassageArt.Mist,parcel=mark.Art==PassageArt.Parcel;
                float r=.23f+phase*(mist?.87f:.68f);
                var d=Facing(mark.Yaw);
                var center=p+d*(mark.Closing?t:-(1-t))*(parcel?.29f:.64f);
                if(parcel)Stamp(center,Ink.Halo,2*r*open,1.43f*r*open,phase*82);
                for(int i=0;i<6;i++){
                    float a=phase*154+i*60;
                    var q=center+Facing(a)*r;
                    if(mist){
                        q.z+=phase*.62f-.32f;
                        Stamp(q,Ink.Wisp,1.87f*glow,1.15f*glow,a+76);
                        if(i%2==0)Stamp(q,Ink.Arc,.26f*glow,.78f*glow,mark.Yaw+10*i);
                    }else Stamp(q,parcel?Ink.Gold:Ink.Arc,.33f*open,.76f*open,parcel?a:a+75);
                }
                if(!mist)Stamp(center,parcel?Ink.Flash:Ink.Wisp,.73f*glow,1.9f*glow,mark.Yaw);
                return true;
            }
            default:return false;
        }
    }
}
