using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class OriginComp
{
    // The release snapshot can outlive a target or a destroyed item. Never
    // reinterpret an invalid or hidden target as a successful cast on self.
    SpellBursts.PrayerPoint ReleasePoint(){
        if(!ShowMotion)return default;
        if(spells.target!=null)return spells.target.Map==Caster.Map?SpellBursts.PrayerAt(spells.target):default;
        Thing item=spells.objectTarget??spells.body;
        var map=Caster.Map;
        if(item!=null && (!item.Spawned || item.Map!=map))return default;
        var cell=item?.Position??spells.destination;
        if(!cell.IsValid)return SpellBursts.PrayerAt(Caster);
        return cell.InBounds(map) && !cell.Fogged(map)?new(map,cell.ToVector3Shifted()):default;
    }

    internal static string SchoolOf(string id){
        int index=SpellLists.Index(id);
        return index<0?null:Pages[index].school;
    }

    void DrawSchoolSign(){
        if(!CastingSpell || AreaRule.For(spells.cast)!=null || spells.cast is "fireball" or "lightningBolt" or "bolt" or "ray" ||
            !ShowMotion || WorldRendererUtility.WorldRendered)return;
        int left=spells.release-PowerTick;
        if(left<0 || left>66)return;
        SpellBursts.GatherSign(Caster.DrawPos,SchoolOf(spells.cast),spells.rank,left);
    }
}

public sealed partial class SpellBursts
{
    // A school identifies the magic being cast, never the save result. Keep
    // signals on the caster until release so interrupted casts leave no residue.
    [StaticConstructorOnStartup]
    static class Runes
    {
        static float Line(float x,float spread=.04f)=>1.33f/(1+x*x/(spread*spread));
        static float Figure(float x,float y,int kind){
            float r=Mathf.Sqrt(x*x+y*y),a=Mathf.Atan2(x,y);
            float mark=kind switch{
                0=>Line(Mathf.Max(Mathf.Abs(x),Mathf.Abs(y-.12f))-.53f+.26f*Mathf.Max(0,-y)),
                1=>Line(r-.50f-.17f*Mathf.Cos(3*a)),
                2=>Line(Mathf.Abs(y)+.7f*x*x-.32f)+Line(r-.115f),
                3=>Line(r-.44f+.16f*Mathf.Cos(5*a)),
                4=>Line(r-.43f-.22f*Mathf.Cos(4*a)),
                5=>Line(r-.42f)+Line(Mathf.Sqrt((x-.15f)*(x-.15f)+y*y)-.43f),
                6=>Line(Mathf.Abs(x)-.22f*(1+Mathf.Cos(6*y))-.04f)*Mathf.Clamp01((.66f-Mathf.Abs(y))*8),
                _=>Line(Mathf.Abs(x)+Mathf.Abs(y)-.63f)
            };
            float band=Line(r-.813f,.024f)*Mathf.Clamp01(4*Mathf.Cos(4*a)+3);
            return (mark+band)*Mathf.Clamp01((.94f-r)*12);
        }
        internal static readonly Material[] Seals=Make();
        static Material[] Make(){
            Color[] colors={new(.38f,.81f,1),new(.68f,.46f,1),new(1,.83f,.32f),new(1,.42f,.72f),
                new(1,.58f,.17f),new(.5f,.48f,1),new(.38f,1,.67f),new(.96f,.69f,.34f)};
            var art=new Material[colors.Length];
            for(int j=0;j<art.Length;j++){
                int index=j;
                art[j]=Ink.Bake(colors[j],(x,y)=>Figure(x,y,index));
            }
            return art;
        }
    }
    static int Seal(string school)=>school switch{
        "Abjuration"=>0,"Conjuration"=>1,"Divination"=>2,"Enchantment"=>3,
        "Evocation"=>4,"Illusion"=>5,"Necromancy"=>6,"Transmutation"=>7,_=>-1
    };
    internal static void GatherSign(Vector3 pos,string school,int rank,int left){
        int index=Seal(school);
        if(index<0)return;
        float u=Mathf.Clamp01(1-left/66f);
        float scale=(.73f+rank*.064f)*Mathf.SmoothStep(.14f,1,u);
        pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        pos.z+=.8f;
        Stamp(pos,Runes.Seals[index],scale,scale,(index==2?0:1-u)*45);
        if(rank<3)return;
        int n=rank>=7?6:3;
        for(int i=0;i<n;i++){
            float a=i*360f/n+u*145;
            var point=pos+Facing(a)*scale*(.83f-.26f*u);
            Stamp(point,index is 1 or 5?Ink.Wisp:index==6?Ink.Speed:Ink.Gold,.13f*scale,.31f*scale,a);
        }
    }

    internal static BattleCue ResolutionCue(string id,string school)=>id switch{
        "chill" or "magicJar" or "drain" or "blight"=>BattleCue.Undertone,
        "rebuke"=>BattleCue.Ray,
        _ when WeaponStrike(id)=>BattleCue.Strike,
        _=>school switch{
            "Necromancy"=>BattleCue.Undertone,
            "Abjuration" or "Transmutation"=>BattleCue.Temper,
            "Enchantment" or "Illusion" or "Divination"=>BattleCue.Glimpse,
            _=>BattleCue.Unfold
        }
    };

    readonly record struct ReleaseMark(Vector3 Position,int Seal,int Tick,int Life,float Scale);
    readonly List<ReleaseMark> releases=new();
    internal static void FinishSign(string id,int rank,PrayerPoint at){
        if(at.Map==null || at.Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
        var cell=at.Position.ToIntVec3();
        if(!cell.InBounds(at.Map) || cell.Fogged(at.Map))return;
        string school=SchoolOf(id);
        CombatFeedback.Play(ResolutionCue(id,school),at.Position,at.Map);
        int index=Seal(school);
        if(index<0 || !Find.CameraDriver.CurrentViewRect.ExpandedBy(1).Contains(cell))return;
        var marks=at.Map.GetComponent<SpellBursts>().releases;
        if(marks.Count>=24)marks.RemoveAt(0);
        var pos=at.Position;
        pos.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        marks.Add(new(pos,index,GenTicks.TicksGame,25+rank*2,1.12f+.14f*rank));
    }

    void DrawReleases(bool visible){
        for(int i=releases.Count-1;i>=0;i--){
            var m=releases[i];
            int age=GenTicks.TicksGame-m.Tick;
            if(age>=m.Life || age<0){releases.RemoveAt(i);continue;}
            if(!visible || !Find.CameraDriver.CurrentViewRect.Contains(m.Position.ToIntVec3()) ||
                m.Position.ToIntVec3().Fogged(map))continue;
            float t=age/(float)m.Life;
            float scale=m.Scale*(.56f+.44f*Mathf.Sin(t*4.5f))*Mathf.Min(1,(1-t)*5);
            Stamp(m.Position+Vector3.forward*(.45f+t*.84f),Runes.Seals[m.Seal],scale,scale,m.Seal==2?0:-23*t);
        }
    }
}
