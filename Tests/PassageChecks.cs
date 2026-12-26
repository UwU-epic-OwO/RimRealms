using System;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbePassages(Action<bool,string> check){
        var map=Caster.Map;
        var fx=map.GetComponent<SpellBursts>();
        var sites=Find.CameraDriver.CurrentViewRect.Cells.Where(c=>c.InBounds(map) && !c.Fogged(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null).Take(3).ToArray();
        check(sites.Length==3,"Three visible open cells for passage tests");
        var pet=SummonedPawn.CallFey(Caster,sites[0]);
        try{
            check(pet.Spawned && fx.ShowsPassage(sites[0],false,"fey"),"A fey appears at its actual spawn cell");
            int sounds=CombatFeedback.SoundSequence;
            TravelBySpell("door",pet,sites[1]);
            TravelBySpell("door",pet,sites[2],audible:false);
            check(pet.Position==sites[2] && fx.ShowsPassage(sites[0],true,"door") &&
                fx.ShowsPassage(sites[1],false,"door") && fx.ShowsPassage(sites[2],false,"door") &&
                CombatFeedback.SoundSequence==sounds+1,"Two crossings mark their real endpoints with a single group sound");
            pet.Dissolve();
            check(pet.Destroyed && fx.ShowsPassage(sites[2],true,"fey"),"Dismissal closes on the creature’s last cell");
            fx.CheckPassagePool(check,sites[0],sites[1]);
        }finally{
            if(!pet.Destroyed)pet.Dissolve();
        }
    }
}

public sealed partial class SpellBursts
{
    internal bool ShowsPassage(IntVec3 cell,bool closing,string id)=>
        passages.Any(p=>p.Cell==cell && p.Closing==closing && p.Art==Motif(id));

    internal void CheckPassagePool(Action<bool,string> check,IntVec3 from,IntVec3 to){
        int prior=passages.Count;
        Cross(map,from,from,"misty",false);
        CircleAt(map,IntVec3.Invalid);
        check(passages.Count==prior,"Invalid and stationary crossings leave no marks");
        for(int i=0;i<PassageLimit;i++)Cross(map,from,to,"misty",false);
        check(passages.Count==PassageLimit,"Overlapping portal effects are bounded");
        for(int i=0;i<passages.Count;i++)passages[i]=passages[i] with {Started=GenTicks.TicksGame-60};
        DrawPassages(false);
        check(passages.Count==0,"Expired passage marks retire off-camera");
    }
}
