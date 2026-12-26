using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class OriginComp
{
    // An empty area rang out without encountering resistance. Keep its cue
    // distinct from both a successful hostile effect and a resisted one.
    static BattleCue ControlCue(string id,bool attempted,bool resisted)=>
        !attempted ? BattleCue.Refraction : resisted ? BattleCue.Block :
        id switch{
            "sequester" or "maze" or "banishment"=>BattleCue.Refraction,"slow"=>BattleCue.Drag,
            "holdMonster" or "imprisonment" or "command" or "fleshStone"=>BattleCue.Shackle,
            "mindSliver" or "befuddlement"=>BattleCue.Sever,
            "psychicScream" or "whispers" or "laughter" or "mockery" or "compulsion"=>BattleCue.Discord,
            "enthrall" or "suggestion" or "massSuggestion" or "charmMonster" or "charmPerson"=>BattleCue.Glimpse,
            "irresistibleDance"=>BattleCue.Inspire,
            "eyebite" or "phantasmalForce" or "phantasmalKiller" or "blindness"=>BattleCue.Undertone,
            _=>BattleCue.Curse
        };
}

public sealed partial class SpellBursts
{
    internal void ControlRipple(string id,IntVec3 center,int radius){
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || radius<=0)return;
        var view=Find.CameraDriver.CurrentViewRect.ExpandedBy(radius+1);
        if(!view.Contains(center))return;
        if(id is "psychicScream" or "compulsion" or "enthrall" or "eyebite" or "massSuggestion")
            MindWave(id,center,radius);
        else SeedControlRipple(id,center,radius);
    }

    void SeedControlRipple(string id,IntVec3 center,int radius){
        var mark=id switch {
            "entangle"=>Kind.Tangle,"sleep" or "slow"=>Kind.Drift,"antipathy"=>Kind.Dread,
            "forcecage"=>Kind.Lattice,_=>Kind.Mesmerize
        };
        using var buffer=SpellGeometry.Preview();
        var cells=SpellGeometry.Disc(map,center,radius,buffer:buffer.Cells);
        SeedDisc(mark,center,radius,cells,40,mark==Kind.Drift?38:27,16,false);
    }

    static void DrawControl(Part part,float t){
        var p=part.Point;
        float angle=(p-part.End).AngleFlat();
        float a=Mathf.Sin(t*Mathf.PI);
        switch(part.Type){
            case Kind.Tangle:
                Stamp(p,Ink.Vines,.98f*a,.34f+.38f*a,angle+32*t);
                break;
            case Kind.Drift:
                p.z+=.44f*t;
                Stamp(p,Ink.Wisp,1.37f*a,.66f,18*Mathf.Sin(angle+5*t));
                break;
            case Kind.Dread:
                Stamp(p,Ink.Fear,.58f*a,.87f*a,angle);
                break;
            case Kind.Lattice:
                Stamp(p,Ink.Armor,.62f*a,.92f*a,angle);
                break;
            case Kind.Mesmerize:
                Stamp(p,Ink.Daze,.57f*a,.83f*a,angle+135*t);
                Stamp(p,Ink.Wisp,.94f*a,.48f,angle-90*t);
                break;
        }
    }
}
