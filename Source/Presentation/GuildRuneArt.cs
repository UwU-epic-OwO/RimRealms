using RimWorld;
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

    internal static void Weapon(Pawn pawn,GuildEnchantment gear,Vector3 pos,float angle){
        if(!pawn.Spawned || !Visible(pawn.Map,pawn.Position) || pawn.IsPsychologicallyInvisible() ||
           MeleeAppearance.Captured(pawn) || pawn.GetComp<OriginComp>() is
             {CompositePortrait:true} or {ReplacesPawnArt:true} or {ShowMotion:false})return;
        var hue=ColorFor(gear.effect);
        var forward=SpellBursts.Facing(angle);
        var side=new Vector3(-forward.z,0,forward.x);
        float phase=(GenTicks.TicksGame+gear.parent.thingIDNumber%120)*.11f;
        float pulse=.5f+.5f*Mathf.Sin(phase);
        pos.y+=.035f;
        Stamp(pos+forward*.08f,hue.sheen,.28f+.1f*pulse,.95f,angle);
        var tip=pos+forward*(.19f+.13f*pulse);
        Stamp(tip,hue.flare,.35f,.55f,angle+45);
        if(hue==flame){
            for(int i=0;i<3;i++){
                float t=Mathf.Repeat(phase*.24f+i/3f,1);
                Stamp(pos+forward*(.35f-i*.21f)+side*(t*.18f),Ink.Fire,.15f*(1-t),.28f*(1-t),angle+65);
            }
        }else if(hue==frost){
            Stamp(tip,hue.flare,.44f,.44f,angle);
        }
    }

    internal static void Trail(Thing shot,string effect,Vector3 point,Vector3 axis){
        if(!shot.Spawned || !Visible(shot.Map,shot.Position))return;
        var hue=ColorFor(effect);
        point.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        float angle=axis.AngleFlat();
        Stamp(point,hue.flare,.39f,.58f,angle);
        var side=new Vector3(-axis.z,0,axis.x);
        Stamp(point-axis*.46f,hue.sheen,.29f,1.48f,angle);
        if(hue==flame){
            for(int i=0;i<3;i++){
                float sway=.1f*Mathf.Sin(GenTicks.TicksGame*.45f+shot.thingIDNumber+i*4);
                Stamp(point-axis*(.48f+.27f*i)+side*sway,i==0?Ink.Gold:Ink.Fire,.17f,.46f,angle+80*sway);
            }
        }else if(hue==frost){
            for(int i=-1;i<=1;i+=2)
                Stamp(point-axis*.29f+side*(i*.1f),hue.flare,.21f,.74f,angle+20*i);
        }else if(hue==drain || hue==blood){
            Stamp(point-axis*.89f+side*.09f,hue.flare,.19f,.25f,angle);
        }else{
            Stamp(point-axis*.17f,hue.flare,.43f,.27f,angle+45);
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
            var flash=FleckMaker.GetDataStatic(point,map,FleckDefOf.LightningGlow,.94f);
            flash.instanceColor=hue.tint;
            map.flecks.CreateFleck(flash);
            for(int i=0;i<5;i++){
                var spark=FleckMaker.GetDataStatic(point,map,FleckDefOf.MicroSparksFast,.63f);
                spark.instanceColor=hue.tint;
                spark.velocityAngle=now%72+i*72;
                spark.velocitySpeed=i%2==0?2.6f:1.7f;
                map.flecks.CreateFleck(spark);
            }
        }finally{Rand.PopState();}
    }
}
