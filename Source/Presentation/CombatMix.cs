using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Triggered by the existing vanilla and CE impact hooks. Count a recent
    // burst without scanning projectiles or touching another mod's sounds.
    internal static void NoteGunfire(Thing shot){
        var map=shot.Map;
        if(map==null || map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
        var cell=shot.Position;
        if(!cell.InBounds(map) || Find.CameraDriver==null ||
           !Find.CameraDriver.CurrentViewRect.ExpandedBy(4).Contains(cell) || cell.Fogged(map))return;
        map.GetComponent<SpellBursts>()?.mix.Shot(cell,GenTicks.TicksGame);
    }

    readonly CombatMix mix=new();
    internal float CueGain(BattleCue cue,IntVec3 cell)=>mix.Gain(cue,cell,GenTicks.TicksGame);
}

// Local, transient mix. At most twelve sound events and four shot locations
// are consulted for a requested cue. No per-frame or per-pawn work.
internal sealed class CombatMix
{
    readonly record struct Sample(int Tick,IntVec3 At,BattleCue Cue);
    readonly Sample[] voices=new Sample[12],shots=new Sample[4];
    int voiceIndex,shotIndex,voiceCount,shotCount;

    internal void Shot(IntVec3 at,int now){
        shots[shotIndex]=new(now,at,default);
        shotIndex=(shotIndex+1)%shots.Length;
        if(shotCount<shots.Length)shotCount++;
    }

    internal float Gain(BattleCue cue,IntVec3 at,int now){
        int gunfire=0,nearby=0,repeats=0;
        for(int i=0;i<shotCount;i++){
            var shot=shots[i];
            if(now-shot.Tick is >=0 and <=24 && shot.At.InHorDistOf(at,28))gunfire++;
        }
        for(int i=0;i<voiceCount;i++){
            var other=voices[i];
            if(now-other.Tick is <0 or >15 || !other.At.InHorDistOf(at,12))continue;
            nearby++;
            if(other.Cue==cue)repeats++;
        }
        voices[voiceIndex]=new(now,at,cue);
        voiceIndex=(voiceIndex+1)%voices.Length;
        if(voiceCount<voices.Length)voiceCount++;

        // Preserve the bespoke clock rhythm and the intensity curve of a
        // meteor volley. Rays have a separate, smaller impact radius budget.
        if(cue is BattleCue.ClockTick or BattleCue.ClockTock or BattleCue.Freeze or BattleCue.Resume or
            BattleCue.Drone or BattleCue.MeteorShard or BattleCue.Bombardment or BattleCue.Infall)return 1;
        bool crowded=gunfire>=2 || nearby>=3;
        bool incidental=cue is BattleCue.Focus or BattleCue.Kindle or BattleCue.Guard or BattleCue.Strike or
            BattleCue.Flurry or BattleCue.Ambush or BattleCue.Hammer or BattleCue.Dash or BattleCue.Impact;
        bool alert=cue is BattleCue.Sever or BattleCue.Release or BattleCue.Break or BattleCue.Raise or
            BattleCue.Slip or BattleCue.Parry or BattleCue.Bind or BattleCue.Turn or BattleCue.Block;
        if(incidental)return repeats>0?.26f:crowded?.48f:1f;
        if(repeats>0)return alert?.72f:.60f;
        if(!crowded)return 1;
        if(alert)return 1.36f;
        return nearby>=5?.78f:gunfire>=2?1.22f:1f;
    }
}
