using UnityEngine;
using Verse;
using static RimDND.OriginComp;

namespace RimDND;

// Screen-aligned map art. Leave the HUD, camera and input coordinates alone.
[StaticConstructorOnStartup]
internal static class TimeLens
{
    static readonly Material veil=Filter(),lens=Distortion();
    static Material Filter(){
        const int n=128;
        var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=(2*x+1f)/n-1,v=(2*y+1f)/n-1;
            float r=Mathf.Clamp01(.6f*u*u+.6f*v*v);
            var c=Color.Lerp(new Color(.18f,.42f,.56f,.23f),new Color(.035f,.024f,.13f,.68f),r);
            pixels[y*n+x]=c;
        }
        texture.SetPixels(pixels);texture.Apply(false,true);
        return MaterialPool.MatFrom(texture,ShaderDatabase.TransparentPostLight,Color.white);
    }
    static Material Distortion(){
        var black=new Texture2D(1,1,TextureFormat.RGBA32,false);
        black.SetPixel(0,0,Color.black);black.Apply(false,true);
        var mat=MaterialPool.MatFrom(black,ShaderDatabase.MoteGlowDistortBG,Color.white);
        mat.SetTexture("_DistortionTex",Texture2D.whiteTexture);
        mat.SetFloat("_brightnessMultiplier",1f);
        return mat;
    }
    // The game's distortion shader offsets the captured map along (2*uv-1).
    // Encode a tapered rotation in the grid UVs. Keep the border stationary.
    static readonly Mesh wind=Curl(1),unwind=Curl(-1);
    static Mesh Curl(float direction){
        const int n=48,row=n+1;
        var vertices=new Vector3[row*row];
        var uv=new Vector2[row*row];
        var indices=new int[n*n*6];
        int k=0;
        for(int y=0;y<=n;y++)for(int x=0;x<=n;x++){
            int i=y*row+x;
            float u=x/(float)n-.5f,v=y/(float)n-.5f;
            vertices[i]=new Vector3(u,0,v);
            float a=direction*1.8f*Mathf.Pow(Mathf.Clamp01(1-4*(u*u+v*v)),1.5f);
            float c=1-Mathf.Cos(a),s=Mathf.Sin(a);
            uv[i]=new Vector2(.5f+.5f*(u*c+v*s),.5f+.5f*(v*c-u*s));
            if(x==n||y==n)continue;
            indices[k++]=i;indices[k++]=i+row;indices[k++]=i+1;
            indices[k++]=i+1;indices[k++]=i+row;indices[k++]=i+row+1;
        }
        return new Mesh{vertices=vertices,uv=uv,triangles=indices};
    }
    internal static void Draw(Map map,int left){
        var camera=Find.CameraDriver;
        var center=Find.Camera.transform.position;
        center.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        // RootSize is a zoom target. Use the actual view, including the camera's zoom interpolation.
        var view=camera.CurrentViewRect;
        float h=Mathf.Max(view.Height,Find.Camera.orthographicSize*2f)*1.06f;
        float w=Mathf.Max(view.Width*1.06f,h*UI.screenWidth/UI.screenHeight);
        int age=StillTime.Duration-left;
        float motion=Mathf.Clamp01(Prefs.ScreenShakeIntensity);
        if(motion>0 && !Find.Targeter.IsTargeting && !Find.TickManager.Paused && (age<49 || left<16)){
            float t=age<49?age/49f:left/16f;
            float curl=Mathf.Sin(Mathf.PI*t)*(age<49?.97f:.52f)*motion;
            lens.SetFloat("_distortionIntensity",curl);
            var matrix=Matrix4x4.TRS(center,Quaternion.identity,new Vector3(w,1,h));
            GenDraw.DrawMeshNowOrLater(age<49?wind:unwind,matrix,lens,false,null);
        }
        Stamp(center.WithYOffset(.01f),veil,w,h);
        foreach(var thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Projectile)){
            if(thing is not Projectile shot || !shot.Spawned || !camera.CurrentViewRect.Contains(shot.Position) ||
                shot.Position.Fogged(map))continue;
            var point=shot.ExactPosition;
            point.y=center.y+.02f;
            var axis=shot.ExactRotation*Vector3.forward;
            axis.y=0;
            if(shot is ArcaneBolt){
                Stamp(point-axis*.31f,StatusInk.Fire,.46f,1.35f,axis.AngleFlat());
                Stamp(point,StatusInk.Gold,.34f,.68f,axis.AngleFlat());
                continue;
            }
            Stamp(point-axis*.47f,StatusInk.Arc,.32f,1.15f,axis.AngleFlat());
            Stamp(point,StatusInk.Gold,.24f,.42f,axis.AngleFlat());
        }
    }
}
