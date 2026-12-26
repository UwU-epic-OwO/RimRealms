using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Borrow SMYH's mesh and both materials, including gloves, race colors and
// prosthetics. Never invent a hand for an unsupported race or an absent mod.
internal readonly record struct Fists(Mesh Mesh,Material Main,Material Off,float Size)
{
    internal bool Ready=>Mesh!=null && Main!=null;
    internal void Draw(Vector3 origin,MartialFrame frame){
        origin=frame.Root(origin);
        origin.y+=.065f;
        var axis=frame.Forward;
        var side=new Vector3(axis.z,0,-axis.x);
        void Punch(bool right,Material mat,float extension,float size,Mesh mesh){
            float sign=right?1:-1;
            var pos=origin+size*(axis*(.26f+extension*.39f)+side*(sign*(.19f-.10f*extension)));
            pos.z-=.12f*size;
            pos.y+=sign*.004f;
            GenDraw.DrawMeshNowOrLater(mesh,pos,Quaternion.AngleAxis(axis.AngleFlat()+sign*(28-23*extension),Vector3.up),mat,false);
        }
        Punch(true,Main,Off==null?Mathf.Max(frame.Left,frame.Right):frame.Right,Size,Mesh);
        if(Off!=null)Punch(false,Off,frame.Left,Size,Mesh);
    }
}

[StaticConstructorOnStartup]
internal static class MartialHands
{
    delegate bool Fetch(Pawn pawn,out Mesh mesh,out Material material,out float size);
    static readonly Type drawer;
    static readonly MethodInfo prime;
    static readonly Func<Pawn,bool> skip,missing;
    static readonly Action<Pawn> sizeCache;
    static readonly FieldInfo off;
    static Fetch fetch;
    static MartialHands(){
        if(!ModsConfig.IsActive(AppearanceCompatibility.Hands))return;
        try{
            drawer=AccessTools.TypeByName("ShowMeYourHands.HandDrawer");
            var api=AccessTools.TypeByName("ShowMeYourHands.ShowMeYourHandsMain");
            if(drawer==null || api==null)return;
            T Bind<T>(string name) where T:Delegate=>(T)AccessTools.DeclaredMethod(drawer,name).CreateDelegate(typeof(T));
            prime=AccessTools.PropertyGetter(drawer,"HandColor");
            off=AccessTools.Field(api,"offHandGraphics");
            sizeCache=Bind<Action<Pawn>>("ensurePawnBodySizeCached");
            skip=Bind<Func<Pawn,bool>>("shouldSkipPawnPostDraw");
            missing=Bind<Func<Pawn,bool>>("PawnIsMissingAHand");
            if(prime!=null && off!=null)fetch=Bind<Fetch>("TryGetAllTimeHandDrawData");
        }catch(Exception e){Log.Warning("[RimRealms] Optional fist renderer unavailable. "+e.Message);}
    }

    // Only during a new action, never from the parallel pawn renderer.
    internal static Fists For(Pawn p){
        if(fetch==null || !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))return default;
        try{
            if(skip(p))return default;
            foreach(var comp in p.AllComps){
                if(!drawer.IsInstanceOfType(comp))continue;
                sizeCache(p);
                prime.Invoke(comp,null);
                if(!fetch(p,out var mesh,out var material,out float size))break;
                // SMYH replaces its dictionaries when the game unloads assets.
                // Never retain an old one across a map or save change.
                var graphics=off.GetValue(null) as Dictionary<Pawn,Graphic>;
                Material second=null;
                if(!missing(p))
                    second=graphics!=null && graphics.TryGetValue(p,out var other)?other?.MatSingle:material;
                return new(mesh,material,second,Mathf.Clamp(size,.55f,1.35f));
            }
        }catch(Exception e){
            Log.WarningOnce("[RimRealms] Keeping default hands for this pawn. "+e.Message,132485690);
        }
        return default;
    }
}
