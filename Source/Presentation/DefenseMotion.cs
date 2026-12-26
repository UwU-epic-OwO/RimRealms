using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

internal enum GuardLayer { Plate, Shield, Life, Ward }
internal enum GuardEvent { Form, Hit, Shatter }

public sealed partial class OriginComp
{
    // Snapshot the incoming bearing only if the attacker is already visible.
    // A hidden attacker, an explosion or a native armor roll has no direction.
    void RaiseProtection(GuardLayer layer){
        if(ShowMotion)SpellBursts.Defend(Caster,layer,GuardEvent.Form,null);
    }

    internal void PlateContact(){
        if(Armored && ShowMotion)ImpactProtection(GuardLayer.Plate,false,null);
    }

    void ImpactProtection(GuardLayer layer,bool broken,Thing attacker){
        if(WorldRendererUtility.WorldRendered)return;
        SpellBursts.Defend(Caster,layer,broken?GuardEvent.Shatter:GuardEvent.Hit,attacker);
        // A single packet can pass through several different pools.
        if(PowerTick-lastWardSound<(broken?1:10))return;
        var cue=broken?BattleCue.Break:layer==GuardLayer.Plate?BattleCue.Bind:BattleCue.Block;
        CombatFeedback.Play(cue,Caster.DrawPos,Caster.Map,particles:false);
        lastWardSound=PowerTick;
    }

    void DrawProtection(){
        float life=TempHP;
        bool plate=Armored, shield=Shielded, ward=(arcaneWard>0 || bastion>0 || dragonWard>0) && Active;
        if(!(plate || shield || ward || life>0) || !ShowMotion || MeleeAppearance.Captured(Caster))return;
        var p=Caster.DrawPos+MeleeAppearance.BodyOffset(Caster);
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        float phase=(PowerTick+Caster.thingIDNumber*17)%360;
        float wave=Mathf.Sin(phase*Mathf.Deg2Rad*3);
        // Plate hugs the shoulders and waist. Independent wards sit outside
        // the two expendable bubbles, so depletion remains readable.
        if(plate)Stamp(p,SpellBursts.Aegis.Plate,1.45f,1.56f+.025f*wave);
        if(shield){
            float size=1.91f+.035f*wave;
            Stamp(p,SpellBursts.Aegis.Facets,size,size,wave*5);
        }
        if(life>0){
            float flash=Mathf.Clamp01((tempFlash-PowerTick)/15f);
            float size=2.26f+.03f*wave+.1f*flash;
            Stamp(p,Ink.Life,size,size,4*wave);
            int lights=Mathf.CeilToInt(8*life/Mathf.Max(.001f,temporary.maximum));
            for(int i=0;i<lights;i++)
                Stamp(p+SpellBursts.Facing(i*45)*(.393f*size),Ink.Speed,.22f+.06f*flash,.26f+.08f*flash,i*45);
        }
        if(ward)Stamp(p,SpellBursts.Aegis.Ward,2.62f,2.62f,phase*.25f);
    }
}

public sealed partial class SpellBursts
{
    [StaticConstructorOnStartup]
    internal static class Aegis
    {
        static float Line(float d,float width=.036f)=>1f/(1+d*d/(width*width));
        static float PlateShape(float x,float y){
            x=Mathf.Abs(x);
            float shoulder=Mathf.Max(Mathf.Abs(x-.68f)-.16f,Mathf.Abs(y-.11f+.27f*(x-.66f))-.19f);
            float edge=Mathf.Abs(y+.34f-.29f*x);
            float belt=Line(edge,.047f)*Mathf.Clamp01((.72f-x)*12)*Mathf.Clamp01((x-.09f)*8);
            return .92f*Line(shoulder)+.38f*Line(shoulder+.12f)+.72f*belt+.44f*Line(edge-.16f)*Mathf.Clamp01(5*(.64f-x));
        }
        static float FacetShape(float x,float y){
            x=Mathf.Abs(x);y=Mathf.Abs(y);
            float d=Mathf.Max(y,x*.8660254f+y*.5f)-.713f;
            float lit=Mathf.Abs(y*.8660254f-x*.5f);
            return .9f*Line(d,.027f)+.32f*Line(d+.075f,.016f)+
                (d<0f?.08f+Mathf.Clamp01((d+.22f)*5)*.46f*Line(lit):0);
        }
        static float WardShape(float x,float y){
            float r=Mathf.Sqrt(x*x+y*y);
            float facet=Mathf.Abs(Mathf.Sin(4*Mathf.Atan2(x,y)));
            float edge=Mathf.Abs(r-.8f)+facet*.24f;
            return Line(edge-.1f,.023f)+.46f*Line(r-.8f,.018f)*Mathf.Clamp01((facet-.55f)*7);
        }
        static float ShardShape(float x,float y)=>1.45f*Mathf.Clamp01((1-Mathf.Abs(x)-Mathf.Abs(y))*3);
        internal static readonly Material Plate=Ink.Bake(new(.74f,.54f,1f),PlateShape),
            Facets=Ink.Bake(new(.1f,.78f,1f),FacetShape),
            Ward=Ink.Bake(new(1f,.66f,.14f),WardShape,192);
        static readonly Material[] Shards={
            Ink.Bake(new(.74f,.54f,1f),ShardShape,48),Ink.Bake(new(.1f,.78f,1f),ShardShape,48),
            Ink.Bake(new(.24f,1f,.6f),ShardShape,48),Ink.Bake(new(1f,.66f,.14f),ShardShape,48)
        };
        internal static Material Shard(GuardLayer layer)=>Shards[(int)layer];
    }

    readonly record struct Defense(Pawn Pawn,Vector3 Point,GuardLayer Layer,GuardEvent Event,float Bearing,int Tick);
    readonly List<Defense> defenses=new();

    internal static void Defend(Pawn pawn,GuardLayer layer,GuardEvent kind,Thing attacker){
        if(WorldRendererUtility.WorldRendered || !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(pawn.Position))return;
        var fx=pawn.Map.GetComponent<SpellBursts>();
        var pos=pawn.DrawPos;
        float bearing=float.NaN;
        if(attacker!=null && attacker!=pawn && attacker.Spawned && attacker.Map==pawn.Map &&
            !attacker.Position.Fogged(pawn.Map) && (attacker is not Pawn p || p.GetComp<OriginComp>()?.ShowMotion==true))
            bearing=(attacker.DrawPos-pos).AngleFlat();
        int now=GenTicks.TicksGame;
        for(int i=fx.defenses.Count-1;i>=0;i--){
            var old=fx.defenses[i];
            if(old.Pawn!=pawn || old.Layer!=layer)continue;
            if(old.Event==kind && now-old.Tick<5)return;
            if(kind==GuardEvent.Shatter || kind==GuardEvent.Form)fx.defenses.RemoveAt(i);
        }
        if(fx.defenses.Count>=40)fx.defenses.RemoveAt(0);
        fx.defenses.Add(new(pawn,pos,layer,kind,bearing,now));
    }

    void DrawDefenses(bool visible){
        if(defenses.Count==0)return;
        int now=GenTicks.TicksGame;
        for(int i=defenses.Count-1;i>=0;i--){
            var e=defenses[i];
            int age=now-e.Tick;
            int life=e.Event==GuardEvent.Hit?19:32;
            if(age<0 || age>=life || e.Pawn.Map!=map || e.Pawn.GetComp<OriginComp>()?.ShowMotion!=true ||
                (e.Pawn.DrawPos-e.Point).sqrMagnitude>6.25f){
                defenses.RemoveAt(i);
                continue;
            }
            if(!visible || !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(e.Pawn.Position))continue;
            if(MeleeAppearance.Captured(e.Pawn))continue;
            Vector3 p=e.Pawn.DrawPos+MeleeAppearance.BodyOffset(e.Pawn);
            p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            float t=age/(float)life,fade=1-t;
            float radius=e.Layer switch{GuardLayer.Plate=>.5f,GuardLayer.Shield=>.76f,GuardLayer.Life=>.89f,_=>1.05f};
            var shard=Aegis.Shard(e.Layer);
            if(e.Event==GuardEvent.Hit){
                bool aimed=!float.IsNaN(e.Bearing);
                for(int j=-2;j<=2;j++){
                    float a=aimed?e.Bearing+j*(14+19*t):72*j;
                    float strength=aimed?1-.23f*Mathf.Abs(j):.64f;
                    var point=p+Facing(a)*(radius+.34f*t);
                    Stamp(point,shard,.28f*fade,.79f*fade*strength,a+90);
                    if(j==0 && aimed)Stamp(point,Ink.Flash,.78f*fade,.78f*fade,a);
                }
                continue;
            }
            bool forming=e.Event==GuardEvent.Form;
            int count=e.Layer switch{GuardLayer.Plate=>4,GuardLayer.Shield=>6,_=>8};
            for(int j=0;j<count;j++){
                float a=360f*j/count;
                float travel=forming?fade*fade:1-fade*fade;
                float dist=radius+travel*(j%2==0?1.14f:.73f);
                float angle=a+(forming?-43*travel:14*travel);
                Vector3 point=p+Facing(angle)*dist;
                if(!forming)point.z-=.54f*t*t;
                float size=forming?Mathf.Sin(t*Mathf.PI):fade;
                Stamp(point,shard,.24f*size,.65f*size,a+(forming?90:0)+(j%2==0?1:-1)*travel*94);
                if(!forming && j%2==0)Stamp(point+Facing(angle+50)*.3f,shard,.11f*fade,.32f*fade,a-170*t);
            }
        }
    }
}
