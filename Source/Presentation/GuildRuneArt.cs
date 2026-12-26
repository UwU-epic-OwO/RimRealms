using RimWorld;
using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink = RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

// Draw on top of the real equipment and projectile meshes. Never recolor a
// shared graphic or replace modded projectile classes, flight or collision.
[StaticConstructorOnStartup]
internal static class GuildRuneArt
{
    internal sealed class Hue
    {
        internal readonly Color tint;
        internal readonly Material sheen,flare;
        internal readonly BattleCue cue;
        internal Hue(Color tint,BattleCue cue){
            this.tint=tint;
            this.cue=cue;
            sheen=Ink.Bake(tint,(x,y)=>{
                float r=Mathf.Clamp01(1-x*x-y*y);
                return r*r*(.52f+.59f*Mathf.Clamp01(1-6*Mathf.Abs(x)));
            },64);
            flare=Ink.Bake(tint,(x,y)=>{
                float u=Mathf.Abs(x),v=Mathf.Abs(y);
                return Mathf.Max(0,1.6f-2.1f*(u+v+6*u*v))+.27f*Mathf.Clamp01(1-x*x-y*y);
            },64);
        }
    }

    static readonly Hue flame=new(new(1f,.25f,.015f),BattleCue.Cast),
        frost=new(new(.13f,.84f,1f),BattleCue.Frost),
        dragon=new(new(.43f,1f,.13f),BattleCue.Hammer),
        holy=new(new(1f,.78f,.15f),BattleCue.Dawn),
        drain=new(new(.73f,.18f,1f),BattleCue.Reap),
        blood=new(new(1f,.055f,.16f),BattleCue.Sever),
        oath=new(new(.09f,1f,.65f),BattleCue.Ambush),
        arcane=new(new(.44f,.56f,1f),BattleCue.Temper);

    internal static Hue ColorFor(string effect)=>effect switch{
        "FlameTongue" or "Ember"=>flame, "FrostBrand"=>frost, "DragonSlayer"=>dragon,
        "Disruption" or "Warning"=>holy, "LifeStealing"=>drain, "Wounding"=>blood,
        "Oathbow"=>oath, _=>arcane
    };

    internal static bool Visible(Map map,IntVec3 cell)=>map!=null && map==Find.CurrentMap &&
        !WorldRendererUtility.WorldRendered && cell.InBounds(map) && !cell.Fogged(map);

    // One material per original and hue. Preserve the original texture, alpha,
    // shader, masks and quality variations. No second sprite or light source.
    static readonly Dictionary<(Material,Hue),Material> filters=new();
    internal static Material Tint(Material original,Thing w){
        if(original==null || w?.ParentHolder is not Pawn_EquipmentTracker holder ||
           w.TryGetComp<GuildEnchantment>() is not { } gear || (gear.effect==null && gear.level<=0))return original;
        var pawn=holder.pawn;
        if(!pawn.Spawned || !Visible(pawn.Map,pawn.Position) || pawn.IsPsychologicallyInvisible() ||
           MeleeAppearance.Captured(pawn) || pawn.GetComp<OriginComp>() is
             {CompositePortrait:true} or {ReplacesPawnArt:true} or {ShowMotion:false})return original;
        var hue=ColorFor(gear.effect);
        if(!filters.TryGetValue((original,hue),out var result) || result==null){
            var color=original.color;
            var tint=Color.Lerp(Color.white,hue.tint,.36f);
            result=new Material(original){color=new Color(color.r*tint.r,color.g*tint.g,color.b*tint.b,color.a)};
            filters[(original,hue)]=result;
        }
        return result;
    }

    internal static void Trail(Thing shot,string effect,Vector3 point,Vector3 axis){
        if(!shot.Spawned || !Visible(shot.Map,shot.Position))return;
        var hue=ColorFor(effect);
        point.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        float angle=axis.AngleFlat();
        Stamp(point,hue.flare,.24f,.37f,angle);
        var side=new Vector3(-axis.z,0,axis.x);
        Stamp(point-axis*.46f,hue.sheen,.17f,1.12f,angle);
        if(hue==flame){
            for(int i=0;i<3;i++){
                float sway=.1f*Mathf.Sin(GenTicks.TicksGame*.45f+shot.thingIDNumber+i*4);
                Stamp(point-axis*(.48f+.27f*i)+side*sway,i==0?Ink.Gold:Ink.Fire,.11f,.31f,angle+80*sway);
            }
        }else if(hue==frost){
            for(int i=-1;i<=1;i+=2)
                Stamp(point-axis*.29f+side*(i*.1f),hue.flare,.13f,.51f,angle+20*i);
        }else if(hue==drain || hue==blood){
            Stamp(point-axis*.89f+side*.09f,hue.flare,.19f,.25f,angle);
        }else{
            Stamp(point-axis*.17f,hue.flare,.27f,.17f,angle+45);
        }
    }
}

public sealed partial class SpellBursts
{
    int nextRuneSound,runeTick,runeCount;
    internal void RuneImpact(string effect,Vector3 point){
        var cell=point.ToIntVec3();
        if(!GuildRuneArt.Visible(map,cell) || !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(cell))return;
        int now=GenTicks.TicksGame;
        if(now!=runeTick){runeCount=0;runeTick=now;}
        if(runeCount++>=6)return;
        var hue=GuildRuneArt.ColorFor(effect);
        // One sound per volley, not one per pellet. Cosmetic effects must not
        // perturb combat rolls when the player pans the camera.
        if(now>=nextRuneSound){
            nextRuneSound=now+18;
            CombatFeedback.Play(hue.cue,point,map,particles:false);
        }
        Rand.PushState(now*397 ^ cell.GetHashCode());
        try{
            var flash=FleckMaker.GetDataStatic(point,map,FleckDefOf.LightningGlow,.62f);
            flash.instanceColor=hue.tint;
            map.flecks.CreateFleck(flash);
            for(int i=0;i<3;i++){
                var spark=FleckMaker.GetDataStatic(point,map,FleckDefOf.MicroSparksFast,.63f);
                spark.instanceColor=hue.tint;
                spark.velocityAngle=now%120+i*120;
                spark.velocitySpeed=i%2==0?2.6f:1.7f;
                map.flecks.CreateFleck(spark);
            }
        }finally{Rand.PopState();}
    }
}
