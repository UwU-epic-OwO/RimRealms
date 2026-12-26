using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

// Work spells usually change an object near the selected tile. Keep only the
// resolved sites, even when the fire, wall or dirt is gone by the next frame.
public sealed partial class SpellBursts
{
    readonly record struct WorkMark(string Id,IntVec3 Cell,Vector3 Point,int Start,int Life,float Seed);
    readonly List<WorkMark> workSigns=new();
    internal int WorkSignCount=>workSigns.Count;

    internal void WorkSound(string id,IntVec3 cell){
        var cue=id switch{
            "growth" or "druidcraft" or "goodberry"=>BattleCue.Sprout,
            "wallStone" or "moveEarth" or "carve"=>BattleCue.RaiseWall,
            "wallIce"=>BattleCue.IceDouble,
            "wallForce"=>BattleCue.Raise,
            "knock"=>BattleCue.Sever,
            "arcaneLock"=>BattleCue.Bind,
            "mending" or "stoneShape"=>BattleCue.Temper,
            "weather" or "controlWater"=>BattleCue.Gale,
            "water" or "waterBreathing"=>BattleCue.Undertone,
            "script"=>BattleCue.Refraction,
            "mansion"=>BattleCue.Unfold,
            _=>BattleCue.Grace
        };
        CombatFeedback.Play(cue,cell.ToVector3Shifted(),map,particles:false);
    }
    internal void TraceWard(string id,IntVec3 center,int radius){
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
        string edge=id switch{
            "windWall"=>"windEdge",
            "glyph" or "symbol" or "forbiddance" or "guardsWards"=>"runeEdge",
            _=>"wardEdge"
        };
        foreach(var c in SpellGeometry.Disc(map,center,radius,rim:true))WorkAt(edge,c,center);
    }
    internal void WorkAt(string id,IntVec3 cell,IntVec3 center,Vector3? point=null){
        if(workSigns.Count>=192 || map!=Find.CurrentMap || WorldRendererUtility.WorldRendered ||
            !cell.InBounds(map) || cell.Fogged(map) || !Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(cell))return;
        int life=id switch{
            "weather"=>98,"mansion"=>79,
            "wardEdge" or "runeEdge" or "windEdge"=>38,
            "growth" or "moveEarth" or "water" or "prestidigitation"=>43,
            _=>58
        };
        float rate=id switch{
            "growth" or "moveEarth"=>5f,"wallStone" or "wallIce" or "wallForce"=>6f,
            "waterBreathing" or "controlWater"=>0f,_=>2f
        };
        int start=GenTicks.TicksGame+Mathf.RoundToInt(cell.DistanceTo(center)*rate);
        // Multiple stacks or filth types can occupy one spot.
        if(workSigns.Count>0){
            var last=workSigns[^1];
            if(last.Cell==cell && last.Start==start && last.Id==id)return;
        }
        float seed=Mathf.Sin(cell.x*31.71f+cell.z*19.29f);
        if(id=="growth")start+=Mathf.RoundToInt(5*(1+seed));
        workSigns.Add(new(id,cell,point??cell.ToVector3Shifted(),start,life,seed));
    }
    void DrawWork(bool visible){
        if(workSigns.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(3):default;
        for(int i=workSigns.Count-1;i>=0;i--){
            var mark=workSigns[i];
            int age=now-mark.Start;
            if(age>=mark.Life){
                workSigns[i]=workSigns[^1];
                workSigns.RemoveAt(workSigns.Count-1);
            }else if(age>=0 && visible && view.Contains(mark.Cell) && !mark.Cell.Fogged(map)){
                DrawWorkSite(mark,(float)age/mark.Life);
            }
        }
    }

    [StaticConstructorOnStartup]
    static class WorkInk
    {
        internal static readonly Material Leaf=Ink.Bake(new Color(.42f,.96f,.13f),(x,y)=>{
            float rib=x-.23f*(1-y*y);
            return Mathf.Clamp01((.65f*(1-y*y)-Mathf.Abs(rib))*12)*(.74f+.8f*Mathf.Clamp01(1-Mathf.Abs(rib)*9));
        },64);
        internal static readonly Material Clay=Ink.Bake(new Color(.68f,.43f,.2f),(x,y)=>
            Mathf.Clamp01((.92f-Mathf.Max(Mathf.Abs(x+.16f*y),Mathf.Abs(y))-.2f*Mathf.Abs(x*y))*14)*
            (.69f+.63f*Mathf.Clamp01((y-.43f)*3)),64);
        internal static readonly Material Shard=Ink.Bake(new Color(.24f,.82f,.98f),(x,y)=>{
            float edge=Mathf.Abs(x+.09f*y)+Mathf.Abs(y)*.78f;
            return Mathf.Clamp01((.76f-edge)*15)*(.51f+(x<=0?.17f:0)+.84f*Mathf.Clamp01((edge-.54f)*7));
        },64);
        internal static readonly Material Thread=Ink.Bake(new Color(1,.52f,.09f),(x,y)=>
            Mathf.Clamp01((1-y*y)*6)*1.45f/(1+x*x*14),64);
    }

    static void DrawWorkSite(WorkMark m,float t){
        var p=m.Point;
        p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        float f=Mathf.Sin(Mathf.PI*t),s=m.Seed;
        switch(m.Id){
            case "growth":case "druidcraft":case "goodberry":{
                float size=(m.Id=="growth"?.56f+.16f*s:1.24f)*f;
                var tip=p+new Vector3(.21f*Mathf.Sin(5*t+3*s),0,(.94f+.41f*s)*t-.04f);
                if(m.Id=="growth"){
                    Stamp(tip,WorkInk.Leaf,.59f*size,1.11f*size,s*60+144*t);
                    Stamp(tip+Vector3.forward*.27f,Ink.Gold,.4f*size,.62f*size);
                    break;
                }
                float open=24+56*t;
                for(int n=-1;n<=1;n+=2)
                    Stamp(tip+new Vector3(n*.19f*size,0,.1f*size),WorkInk.Leaf,.48f*size,.84f*size,n*open+17*s);
                Stamp(tip+Vector3.forward*.44f,Ink.Gold,.34f*size,.57f*size);
                break;
            }
            case "wallIce":case "wallStone":case "wallForce":{
                float rise=1-(1-t)*(1-t)*(1-t);
                bool cold=m.Id=="wallIce", force=m.Id=="wallForce";
                var basePoint=p+Vector3.back*.42f;
                var edge=basePoint+Vector3.forward*(rise*1.25f);
                Stamp(edge,cold || force?Ink.Arc:WorkInk.Thread,.48f*f,1.42f*f,90);
                if(force){
                    Stamp(basePoint+Vector3.forward*(.68f*rise),Ink.Shield,1.36f*f,2.06f*rise);
                    for(int n=-1;n<=1;n+=2)Stamp(basePoint+new Vector3(.47f*n,0,rise*.6f),Ink.Arc,.26f*f,1.66f*rise);
                }else for(int n=-1;n<=1;n++){
                    var chip=basePoint+new Vector3(n*.34f,0,rise*(n==0?1.2f:.79f)+.17f*s);
                    if(cold)Stamp(chip,WorkInk.Shard,.69f*f,(n==0?2.42f:1.74f)*f,n*19+7*s);
                    else{
                        Stamp(chip,WorkInk.Clay,.3f*f,.43f*f,(s+n)*65*t);
                        Stamp(chip+Vector3.forward*.29f,Ink.Gold,.21f*f,.58f*f,n*15);
                    }
                }
                break;
            }
            case "carve":case "moveEarth":{
                float scale=m.Id=="carve"?1.55f:1;
                for(int n=-1;n<=1;n++){
                    var q=p+new Vector3(.48f*n*t,0,.64f*f+.21f*s-.32f*t);
                    Stamp(q,WorkInk.Clay,.48f*f*scale,.33f*f*scale,(n+s)*95*t);
                }
                Stamp(p+Vector3.back*.22f,WorkInk.Thread,.27f*f,1.02f*f,90);
                break;
            }
            case "mending":case "stoneShape":{
                // Paired threads stitch together over the damaged object.
                for(int n=0;n<4;n++){
                    float u=Mathf.Clamp01(1.54f*t-.16f*n);
                    var point=p+Vector3.forward*(.32f*n-.48f);
                    Stamp(point,WorkInk.Thread,.38f*Mathf.Sin(Mathf.PI*u),1.07f*(1-u)+.33f,n%2==0?64:116);
                    Stamp(point+Vector3.right*((n%2==0?1:-1)*(.73f-u*.73f)),Ink.Gold,.6f*f,.68f*f,50*t);
                }
                break;
            }
            case "knock":case "arcaneLock":{
                bool unlock=m.Id=="knock";
                float split=unlock?t:1-t;
                for(int n=-1;n<=1;n+=2){
                    var half=p+Vector3.right*(n*(.09f+split*split*.87f));
                    Stamp(half,WorkInk.Thread,.52f*f,1.6f*f,n*32*split);
                    Stamp(half,Ink.Sword,.32f*f,1.3f*f,90);
                }
                Stamp(p,Ink.Halo,1.3f*f,1.3f*f,90*split);
                break;
            }
            case "weather":case "controlWater":{
                bool sky=m.Id=="weather";
                for(int i=0;i<12;i++){
                    float angle=i*30+185*t;
                    var wind=Facing(angle)*((sky?3.6f:2.2f)*t+.4f);
                    wind.z=wind.z*.53f+(sky?3.5f*t:.4f*f);
                    Stamp(p+wind,Ink.Wisp,3.2f*f,1.19f*f,angle);
                    Stamp(p+wind,sky?Ink.Flash:Ink.Arc,.37f*f,.68f*f,angle);
                }
                break;
            }
            case "water":case "waterBreathing":{
                bool rain=m.Id=="water";
                float height=rain?1.62f*(1-t)*(1-t)-.24f:1.37f*t;
                for(int i=-1;i<=1;i++){
                    var drop=p+new Vector3(.32f*i+.13f*s,0,height+.17f*i*s);
                    if(rain)Stamp(drop,Ink.Arc,.22f*f,.89f*f,15);
                    else Stamp(drop,Ink.Shield,.58f*f,.58f*f);
                }
                Stamp(p+Vector3.back*.3f,Ink.Wisp,2.26f*f,.85f*f,14*s);
                break;
            }
            case "prestidigitation":case "purifyFood":
                Stamp(p+Vector3.forward*(t-.45f),Ink.Wisp,2.23f*f,.95f*f,18*s);
                Stamp(p+Vector3.forward*(t-.35f),Ink.Speed,.62f*f,1.17f*f,55*t);
                break;
            case "wardEdge":case "runeEdge":case "windEdge":
                Stamp(p+Vector3.forward*(t*.55f),m.Id=="windEdge"?Ink.Wisp:m.Id=="runeEdge"?Ink.Daze:Ink.Gold,
                    (m.Id=="windEdge"?1.8f:.34f)*f,(1+.19f*s)*f,11*s);
                break;
            case "script":case "mansion":
                Stamp(p,m.Id=="script"?Ink.Sigil:Ink.Halo,2.07f*f,1.38f*f,40*t);
                for(int i=0;i<6;i++){
                    var star=p+Facing(i*60+110*t)*(.9f*f);
                    star.z+=m.Id=="mansion"?t*2f:t;
                    Stamp(star,Ink.Gold,.34f*f,.73f*f);
                }
                break;
        }
    }
}
