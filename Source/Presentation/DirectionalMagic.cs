using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using D=RimDND.DamageFamily;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    enum Fan { Fire, Frost, Acid, Lightning, Shock, Gale, Spectrum, Dazzle, Fear, Sun }
    readonly record struct SpreadEvent(Fan Kind,IntVec3 Origin,float Angle,List<IntVec3> Cells,int Tick,int Life);
    readonly List<SpreadEvent> spreads=new();

    // Accept only the final cast's owned snapshot. The caster may move or
    // lose concentration, so no pawn or live target belongs in this queue.
    internal void Spread(string id,Pawn caster,IntVec3 aim,List<IntVec3> cells,D element=D.Unknown){
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || cells.Count==0 ||
            caster.GetComp<OriginComp>()?.ShowMotion!=true)return;
        var (fan,cue,life)=id switch{
            "sunbeam"=>(Fan.Sun,BattleCue.Sunburst,33),
            "gustWind"=>(Fan.Gale,BattleCue.Gale,45),
            "thunderwave"=>(Fan.Shock,BattleCue.Thunder,30),
            "fear"=>(Fan.Fear,BattleCue.Curse,41),
            "colorSpray"=>(Fan.Dazzle,BattleCue.Refraction,34),
            "prismSpray"=>(Fan.Spectrum,BattleCue.Prism,48),
            _=>element switch{
                D.Cold=>(Fan.Frost,BattleCue.IceDouble,51),
                D.Acid=>(Fan.Acid,BattleCue.Venom,39),
                D.Lightning=>(Fan.Lightning,BattleCue.Thunder,26),
                D.Thunder=>(Fan.Shock,BattleCue.Thunder,30),
                _=>(Fan.Fire,BattleCue.Exhale,40)
            }
        };
        var origin=caster.Position;
        if(spreads.Count==12)spreads.RemoveAt(0);
        spreads.Add(new(fan,origin,(At(aim)-At(origin)).AngleFlat(),cells,GenTicks.TicksGame,life));
        CombatFeedback.Play(cue,caster.DrawPos,map);
    }

    [StaticConstructorOnStartup]
    static class Spray
    {
        static float Shard(float x,float y){
            float spread=1-Mathf.Abs(y);
            return Mathf.Clamp01((spread-Mathf.Abs(x))*15)*(.34f+.8f*(1-Mathf.Abs(x*2+.3f)));
        }
        internal static readonly Material Ice=Ink.Bake(new Color(.51f,.9f,1),Shard,64),
            Acid=Ink.Bake(new Color(.56f,1,.06f),(x,y)=>Mathf.Clamp01((1-x*x-y*y)*4)*(.62f-.44f*y),64),
            Wind=Ink.Bake(new Color(.68f,.92f,1),(x,y)=>
                (1-x*x)*Mathf.Clamp01(1-8*Mathf.Abs(y-.29f*x*x)),64);
        internal static readonly Material[] Colors={Ink.Rage,Ink.Gold,Acid,Ink.Speed,Ink.Arc,Ink.Daze};
    }

    void DrawSpreads(bool visible){
        if(spreads.Count==0)return;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(1):default;
        for(int i=spreads.Count-1;i>=0;i--){
            var wave=spreads[i];
            int age=GenTicks.TicksGame-wave.Tick;
            if(age>=wave.Life){spreads.RemoveAt(i);continue;}
            if(!visible || age<0 || wave.Origin.Fogged(map))continue;
            var from=At(wave.Origin);
            if(wave.Kind==Fan.Sun){
                DrawSunbeam(wave,age,view);
                continue;
            }
            bool busy=spreads.Count>3;
            // The leading edge travels cell by cell. A held cast does not
            // create any visual event until the resolved pulse is released.
            for(int j=0;j<wave.Cells.Count;j++){
                var c=wave.Cells[j];
                if(!view.Contains(c) || c.Fogged(map))continue;
                var pos=At(c);
                var v=pos-from;
                float d=v.magnitude;
                float step=wave.Kind==Fan.Lightning?.46f:wave.Kind==Fan.Dazzle?.81f:1.6f;
                float localAge=age-step*(d-1);
                if(localAge<0)continue;
                float f=Mathf.Clamp01(1-localAge/(wave.Life*.57f))*(1-age/(float)wave.Life);
                if(f<.015f || busy && f<.47f && j%3!=0)continue;
                float a=v.AngleFlat();
                float phase=j*2.39996f+age*.19f;
                float curl=Mathf.Sin(phase);
                // Break up the square tile grid behind the moving front.
                if(wave.Kind!=Fan.Shock && wave.Kind!=Fan.Gale){
                    pos.x+=.23f*Mathf.Sin(j*37f)+.07f*curl;
                    pos.z+=.27f*Mathf.Cos(j*71f);
                }
                switch(wave.Kind){
                    case Fan.Fire:
                        Stamp(pos,Art.Flame,1.89f*f,(2.76f+.45f*curl)*f,a+curl*12);
                        if(!busy)Stamp(pos,Ink.Gold,.31f*f,1.31f*f,a);
                        break;
                    case Fan.Frost:
                        Stamp(pos,Spray.Ice,(.46f+.24f*curl)*f,2.25f*f,a+curl*15);
                        if(!busy && j%2==0)Stamp(pos,Ink.Wisp,2.3f*f,1.67f*f,a);
                        break;
                    case Fan.Acid:
                        Stamp(pos,Spray.Acid,.84f*f,1.76f*f,a+curl*11);
                        if(!busy)Stamp(pos+new Vector3(.32f*curl,0,-.31f),Spray.Acid,.36f*f,.54f*f,a);
                        break;
                    case Fan.Lightning:
                        Stamp(pos,Ink.Arc,1.12f*f,2.24f*f,a+curl*31);
                        if(!busy && j%2==0)Stamp(pos,Ink.Arc,.63f*f,1.28f*f,a-curl*53);
                        break;
                    case Fan.Shock:case Fan.Gale:
                        bool gust=wave.Kind==Fan.Gale;
                        Stamp(pos,Spray.Wind,2.6f*f,2.1f*f,a);
                        if(gust)Stamp(pos,Ink.Wisp,2.18f*f,1.1f*f,a+90+curl*9);
                        else if(!busy)Stamp(pos,Radiance.Edge,2.08f*f,.7f*f,a);
                        break;
                    case Fan.Fear:
                        Stamp(pos,Ink.Fear,1.23f*f,1.47f*f,12*curl);
                        if(!busy && j%4==0)Stamp(pos,Ink.Sigil,1.81f*f,1.81f*f,age*3);
                        break;
                    case Fan.Dazzle:case Fan.Spectrum:
                        int band=Mathf.Clamp((int)((Mathf.DeltaAngle(wave.Angle,a)+45)/15),0,5);
                        Stamp(pos,Spray.Colors[band],1.26f*f,2.19f*f,a);
                        if(!busy && wave.Kind==Fan.Spectrum)Stamp(pos,Ink.Flash,.43f*f,1.94f*f,a);
                        break;
                }
            }
        }
    }

    void DrawSunbeam(SpreadEvent wave,int age,CellRect view){
        float f=1-age/(float)wave.Life;
        var last=wave.Origin;
        foreach(var cell in wave.Cells){
            if(cell.Fogged(map))break;
            if(view.Contains(cell)){
                var p=At(last);
                var q=At(cell);
                float a=(q-p).AngleFlat();
                Stamp((p+q)*.5f,Radiance.Beam,1.32f*f,(q-p).magnitude*1.18f,a);
                Stamp(q,Radiance.Light,1.97f*f,1.97f*f);
            }
            last=cell;
        }
        if(last!=wave.Origin && view.Contains(last))Orb(At(last),1.88f*f,age*4);
    }
}
