using System.Collections.Generic;
using Verse;

namespace RimDND;

// Only the caster saves the field. Occupancy is determined from current positions,
// including friends, new arrivals and overlapping spheres from different casters.
internal sealed class SilenceFields : MapComponent
{
    readonly List<OriginComp> sources=new();
    public SilenceFields(Map map):base(map){}
    internal void Track(OriginComp source){
        if(!sources.Contains(source))sources.Add(source);
    }
    internal void Forget(OriginComp source)=>sources.Remove(source);
    internal int Until(IntVec3 cell){
        int end=0;
        foreach(var owner in sources){
            if(owner.SilenceArea(map) is not SpellField field || field.end<=end)continue;
            if(OriginComp.InSilence(map,field.center,cell))end=field.end;
        }
        return end;
    }
}

public sealed partial class OriginComp
{
    internal static bool InSilence(Map map,IntVec3 center,IntVec3 cell)=>
        SpellGeometry.Contains(map,center,cell,PrayerRadius("silence"),CellPolicy.Field);
    internal SpellField SilenceArea(Map map)=>focusField?.id=="silence" && Caster.Map==map &&
        !Caster.Dead && !Caster.Downed && focusField.end>PowerTick?focusField:null;
    int FieldSilenceEnd=>Caster.Map?.GetComponent<SilenceFields>().Until(Caster.Position)??0;
    int SilenceUntil=>System.Math.Max(silenceEnd,FieldSilenceEnd);

    void RegisterSilence(){
        if(focusField?.id!="silence" || !Caster.Spawned)return;
        Caster.Map.GetComponent<SilenceFields>().Track(this);
        Caster.Map.GetComponent<SpellBursts>().TrackField(this,focusField);
    }
    bool StartSilence(IntVec3 center){
        EndConcentration();
        focusField=new SpellField{id="silence",center=center,end=PowerTick+720};
        RegisterSilence();
        // Interrupt immediately, even if a victim's next tick comes after release.
        var map=Caster.Map;
        foreach(var pawn in map.mapPawns.AllPawnsSpawned)
            if(!pawn.Dead && InSilence(map,center,pawn.Position))
                pawn.GetComp<OriginComp>()?.InterruptSpeech();
        return true;
    }
}
