using UnityEngine;
using Verse;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class IconFinish
{
    // A common struck-metal setting ties painted and line-art symbols together.
    static Texture2D seal;
    static Texture2D Seal(){
        const int n=128;
        var pixels=new Color32[n*n];
        for(int i=0;i<pixels.Length;i++){
            float x=(i%n-63.5f)/63.5f,y=(i/n-63.5f)/63.5f;
            float r=Mathf.Sqrt(x*x+y*y);
            float light=Mathf.Clamp01(.52f+.38f*(y-x));
            Color metal=Color.Lerp(new Color(.46f,.23f,.09f),new Color(1f,.87f,.57f),light);
            float crest=Mathf.Abs(x)+Mathf.Abs(y);
            Color c;
            if(crest<1 && Mathf.Max(Mathf.Abs(x),Mathf.Abs(y))>.81f)c=metal;
            else if(r>.93f)continue;
            else if(r>.88f || r>.8f && r<.82f)c=metal;
            else c=Color.Lerp(new Color(.07f,.05f,.09f),new Color(.25f,.15f,.16f),1-r);
            pixels[i]=c;
        }
        var t=new Texture2D(n,n,TextureFormat.RGBA32,true){filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        t.SetPixels32(pixels);t.Apply(true,true);
        return t;
    }
    internal static void Inset(ref float x,ref float y,ref float size){
        if(size<28)return;
        GUI.DrawTexture(new Rect(x,y,size,size),seal??=Seal());
        x+=size*.105f;y+=size*.105f;size*=.79f;
    }
    internal static void Draw(Texture2D atlas,Rect uv,float x,float y,float size,float brightness)
    {
        var old=GUI.color;
        GUI.color=new Color(brightness,brightness,brightness,old.a);
        if(atlas!=FeatureArt.Atlas || uv!=FeatureArt.UV(FeatureArt.Level))Inset(ref x,ref y,ref size);
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),atlas,uv);
        GUI.color=old;
    }
}
