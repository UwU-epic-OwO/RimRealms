using System.Collections.Generic;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class OriginComp
{
    static BattleCue FieldCue(string id)=>id switch{
        "wallFire" or "incCloud"=>BattleCue.Cast,
        "delayedFireball" or "flamingSphere"=>BattleCue.Ray,
        "cloudkill" or "stinkCloud" or "insectPlague"=>BattleCue.Venom,
        "daggers" or "arcaneSword"=>BattleCue.Bind,
        "prismWall" or "faerieFire"=>BattleCue.Prism,
        "conjureFey" or "antimagicField" or "arcaneHand"=>BattleCue.Refraction,
        "guardianFaith" or "conjureCelestial"=>BattleCue.Grace,
        "conjureMinor" or "conjureElemental" or "sleetStorm"=>BattleCue.Frost,
        "reverseGravity"=>BattleCue.Gale,
        "earthquake"=>BattleCue.Hammer,
        "tentacles" or "darkness"=>BattleCue.Curse,
        "spikeGrowth" or "wallThorns" or "conjureWoodland"=>BattleCue.Fury,
        "grease" or "web"=>BattleCue.Turn,
        _=>BattleCue.Dash
    };

    internal readonly record struct FieldFrame(string Id,IntVec3 Center,float Radius,int End,int Next,int Mode){
        internal void Collect(Map map,List<IntVec3> output){
            if(ZoneSpell(Id))ZoneCells(Id,map,Center,output);
            else SpellGeometry.Disc(map,Center,Radius,policy:CellPolicy.VisibleField,buffer:output);
        }
    }
    // Read the real deadlines and location. A new Hand order or dagger move
    // can change the centre while the game is paused.
    internal bool ReadField(Map map,SpellField field,out FieldFrame frame){
        frame=default;
        if(!Caster.Spawned || Caster.Map!=map)return false;
        if(field!=null){
            if((field!=focusField && field!=greaseField) || field.id=="gate")return false;
            frame=new(field.id,field.center,FieldRadius(field.id),field.end,field.nextHit,0);
        }else{
            if(zoneMap!=map.uniqueID || !ZoneSpell(zoneId) || zoneId=="prismWall")return false;
            frame=new(zoneId,zoneCenter,ZoneRadius(zoneId),zoneEnd,zoneNext,handMode);
        }
        return frame.End>PowerTick && frame.Center.InBounds(map);
    }
}

public sealed partial class SpellBursts
{
    // Existing pulse callbacks register live sources. No pawn scanning or
    // geometry per render frame, and no presentation state in saves.
    sealed class FieldView
    {
        internal OriginComp owner;
        internal SpellField field;
        internal FieldFrame frame;
        internal int refresh;
        internal readonly List<IntVec3> cells=new(84);
    }
    readonly List<FieldView> fields=new();
    internal void TrackField(OriginComp owner,SpellField field=null){
        foreach(var view in fields)
            if(view.owner==owner && view.field==field)return;
        if(owner.ReadField(map,field,out _))fields.Add(new FieldView{owner=owner,field=field});
    }
    void DrawFields(bool visible){
        if(fields.Count==0)return;
        int tick=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(9):default;
        for(int i=fields.Count-1;i>=0;i--){
            var f=fields[i];
            if(!f.owner.ReadField(map,f.field,out var current)){
                fields.RemoveAt(i);
                continue;
            }
            if(!visible || !view.Contains(current.Center) || current.Center.Fogged(map) ||
                current.Id=="conjureMinor" && !f.owner.ShowMotion)continue;
            if(f.frame!=current || tick>=f.refresh){
                current.Collect(map,f.cells);
                f.frame=current;
                f.refresh=tick+12;
            }
            PaintField(f,tick,fields.Count>5);
        }
    }

    [StaticConstructorOnStartup]
    static class GroundInk
    {
        // The moving highlights never change the actual radius.
        internal static readonly Material QuietDome=Ink.Bake(new Color(.37f,.72f,.98f),(x,y)=>{
            float r=Mathf.Sqrt(x*x+y*y);
            if(r>1)return 0;
            float edge=Mathf.Clamp01((r-.84f)*6.25f);
            float rim=Mathf.Clamp01(1-Mathf.Abs(r-.984f)*74f);
            float band=Mathf.Clamp01(1-Mathf.Abs(r-.928f)*118f);
            float light=Mathf.Clamp01((-x+y)*.9f-.25f);
            float gleam=Mathf.Clamp01(1-Mathf.Abs(r-.86f)*21f)*light*light;
            return .085f+.29f*edge*edge+.59f*rim+.34f*band+.47f*gleam;
        },384);
        static float Haze(float x,float y)=>.43f*Mathf.Pow(Mathf.Max(0,1-x*x-y*y),2);
        internal static readonly Material Fume=Ink.Bake(new Color(.76f,.96f,.13f),Haze,64),
            Void=Ink.Bake(new Color(.14f,.08f,.26f),Haze,64),
            Oil=Ink.Bake(new Color(.31f,.16f,.06f),(x,y)=>.57f*Mathf.Clamp01((1-x*x-y*y)*5),64),
            Thorn=Ink.Bake(new Color(.45f,.93f,.26f),(x,y)=>
                Mathf.Clamp01((1-y-Mathf.Abs(x-.31f*y)*2.6f)*6)*(.52f+.49f*(1+y)),64),
            Crack=Ink.Bake(new Color(.09f,.045f,.021f),(x,y)=>
                Mathf.Clamp01((.13f-Mathf.Abs(x-.27f*Mathf.Sin(y*7)))*23)*Mathf.Clamp01((1-y*y)*6),64);
    }

    static Material Boundary(string id)=>id switch{
        "delayedFireball" or "flamingSphere" or "incCloud"=>Ink.Rage,
        "darkness" or "tentacles" or "antimagicField"=>Ink.Sigil,
        "sleetStorm" or "conjureMinor" or "conjureElemental" or "web"=>Ink.Wisp,
        "stinkCloud" or "insectPlague" or "cloudkill" or "conjureWoodland" or "spikeGrowth"=>Ink.Speed,
        "conjureFey" or "faerieFire"=>Ink.Daze,
        "earthquake"=>GroundInk.Crack,
        _=>Ink.Gold
    };

    void PaintField(FieldView visual,int tick,bool crowded){
        var frame=visual.frame;
        string id=frame.Id;
        var center=frame.Center;
        var pos=center.ToVector3Shifted();
        pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        float phase=(tick%3600)*.05236f;
        float beat=1-Mathf.Clamp01((tick-frame.Next+(visual.field==null?120:60))/31f);
        float swell=.85f+.15f*Mathf.Sin(2*phase)+.32f*beat;
        float inner=frame.Radius-1;
        bool rim=id is "wallFire" or "wallThorns";
        var color=Boundary(id);
        var cells=visual.cells;
        if(id=="silence"){
            float diameter=2*frame.Radius+.4f;
            Stamp(pos,GroundInk.QuietDome,diameter,diameter);
            foreach(var cell in cells){
                if(cell.Fogged(map) || cell.InHorDistOf(center,inner))continue;
                var dot=cell.ToVector3Shifted();
                dot.y=pos.y;
                float size=.10f+.055f*Mathf.Sin(phase+cell.x+cell.z);
                Stamp(dot,Ink.Wisp,size,size);
            }
            return;
        }
        int stride=Mathf.Max(1,cells.Count/(crowded?10:23));
        for(int i=0;i<cells.Count;i++){
            var cell=cells[i];
            bool outer=!cell.InHorDistOf(center,inner);
            if((!rim && !outer && i%stride!=0 && id!="web") || cell.Fogged(map))continue;
            var p=cell.ToVector3Shifted();
            p.y=AltitudeLayer.FloorEmplacement.AltitudeFor();
            float a=cell.x*1.418f+cell.z*2.771f;
            float wave=Mathf.Sin(phase+a);
            if(id=="web" && FieldArt.SilkAt(cell-center) is Material silk){
                p.y=AltitudeLayer.MoteLow.AltitudeFor();
                Stamp(p,silk,1f,1f);
                if(!crowded && wave>.82f)Stamp(p,Ink.Wisp,.59f,.15f,a*43);
                continue;
            }
            if(id=="tentacles"){
                Stamp(p,FieldArt.Pool,1.62f,1.51f);
                if(i%(crowded?4:2)!=0)continue;
                p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
                float height=(1.82f+.39f*Mathf.Sin(a*3.7f+phase*.81f)+.28f*wave)*swell;
                p+=new Vector3(.19f*Mathf.Cos(a)+.14f*wave,0,.32f*height);
                Stamp(p,FieldArt.Vines[i%3],height*.83f,height,21*wave);
                continue;
            }
            if(id=="sleetStorm" && !crowded)Stamp(p,FieldArt.Mist,1.86f,1.62f);
            if(id=="wallFire" || id=="incCloud")Stamp(p,FieldArt.Bed,1.69f,1.59f);
            if(outer && !rim){
                float length=(.53f+.17f*wave)*swell;
                Stamp(p,color,length,length*.53f,a*54);
            }
            if(!rim && i%stride!=0)continue;
            p.x+=.19f*Mathf.Sin(a);
            p.z+=.21f*Mathf.Cos(a*7);
            switch(id){
                case "wallFire":case "incCloud":
                    p.y=AltitudeLayer.MoteLow.AltitudeFor();
                    Stamp(p,Art.Flame,1.55f,(2.14f+.56f*wave)*swell,17*wave);
                    if(!crowded){
                        var tongue=p+new Vector3(.33f*Mathf.Cos(a),0,.28f+.13f*wave);
                        Stamp(tongue,Art.Flame,.74f,(1.41f-.46f*wave)*swell,-24*wave);
                        if(wave>.47f)Stamp(p,Ink.Flash,.42f,.65f*swell);
                    }
                    if(!crowded)Stamp(p+Vector3.forward*(.57f+.33f*wave),Ink.Gold,.19f,.49f,22*wave);
                    break;
                case "spikeGrowth":case "wallThorns":
                    Stamp(p,GroundInk.Thorn,.73f,(rim?1.43f:.84f)*swell,31*wave);
                    if(rim)Stamp(p,Ink.Vines,1.24f,.82f,a*47);
                    break;
                case "cloudkill":case "stinkCloud":case "darkness":
                    Stamp(p+Vector3.right*(.16f*wave),id=="darkness"?GroundInk.Void:GroundInk.Fume,
                        id=="cloudkill"?2.48f:1.87f,1.72f+.45f*wave);
                    if(id=="cloudkill")Stamp(p,Ink.Speed,.17f,.36f,35*wave);
                    break;
                case "grease":
                    Stamp(p,GroundInk.Oil,1.51f,1.08f,a*42);
                    Stamp(p,Ink.Gold,.16f*swell,.35f*swell,58);
                    break;
                case "sleetStorm":case "reverseGravity":
                    bool up=id=="reverseGravity";
                    float drift=Mathf.Repeat(phase*.69f+a,1);
                    p.z+=(up?drift:1-drift)*.74f;
                    Stamp(p,up?Ink.Down:Ink.Arc,up?.53f:.29f,.81f*Mathf.Sin(Mathf.PI*drift),up?180:19);
                    break;
                case "earthquake":
                    Stamp(p,GroundInk.Crack,1,1.82f*swell,a*57);
                    if(beat>0)Stamp(p+Vector3.forward*beat*.37f,Art.Stone,.48f*beat,.51f*beat,210*beat);
                    break;
                case "insectPlague":
                    Stamp(p+new Vector3(.25f*wave,0,.23f*Mathf.Sin(phase*7+a)),GroundInk.Oil,.26f,.18f,210*wave);
                    break;
                case "faerieFire":case "conjureWoodland":
                    Stamp(p+Vector3.forward*(.32f*wave),id=="faerieFire"?Ink.Daze:Ink.Speed,.29f*swell,.54f*swell);
                    break;
            }
        }
        // A rim never contributes a mark in its safe interior.
        if(rim || !cells.Contains(center))return;
        float spin=(tick%360)*3f;
        switch(id){
            case "delayedFireball":
                int left=frame.End-tick;
                float size=(1.06f+.24f*Mathf.Cos(left*.105f))*(left<=60?1.35f:1);
                Stamp(pos,Ink.Fire,size,size);
                Stamp(pos,Ink.Gold,.56f,.56f,spin);
                for(int i=0;i<6 && i*60<left;i++)
                    Stamp(pos+Vector3Utility.FromAngleFlat(60*i+spin*.17f)*.88f,Ink.Gold,.27f,.41f);
                break;
            case "flamingSphere":
                Stamp(pos,Ink.Fire,2.46f*swell,2.46f*swell);
                Stamp(pos,Radiance.Sun,1.09f*swell,1.09f*swell);
                break;
            case "daggers":case "conjureMinor":case "conjureAnimals":
                bool blades=id=="daggers", ice=id=="conjureMinor";
                for(int i=0;i<6;i++){
                    float angle=spin*(blades?2:1)+60*i;
                    var c=pos+Facing(angle)*(blades?.93f:2.22f);
                    if(cells.Contains(c.ToIntVec3()))
                        Stamp(c,blades?Ink.Sword:ice?Spray.Ice:Ink.Sickle,.55f,1.06f*swell,angle+75);
                }
                break;
            case "arcaneHand":
                Stamp(pos,SpellLights.HandInk,1.48f*swell,1.65f*swell,frame.Mode==2?0:12*Mathf.Sin(phase));
                if(frame.Mode!=0)Stamp(pos,frame.Mode==2?Ink.Armor:Ink.Grip,2.1f,1.61f);
                break;
            case "arcaneSword":case "guardianFaith":
                Stamp(pos,Ink.Sword,.92f,1.92f*swell,24+13*Mathf.Sin(phase));
                if(id=="guardianFaith")Stamp(pos,Ink.Halo,2.1f,1.76f,spin*.18f);
                break;
            case "conjureCelestial":
                Stamp(pos,Ink.Halo,3.19f*swell,1.76f,spin*.16f);
                Stamp(pos+Vector3.forward*.74f,Ink.Flash,1.17f,4.3f*swell);
                break;
            case "conjureFey":case "conjureElemental":
                Stamp(pos,id=="conjureFey"?Ink.Charm:Spray.Ice,1.34f,1.59f*swell,8*Mathf.Sin(phase));
                break;
            case "antimagicField":
                Stamp(pos,GroundInk.Void,3.4f,3.4f);
                Stamp(pos,Ink.Sigil,2.41f,2.41f,-spin*.33f);
                break;
        }
    }
}
