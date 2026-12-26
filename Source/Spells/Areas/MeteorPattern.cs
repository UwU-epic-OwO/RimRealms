using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;

// One formation for warmup, manual safety, targeting and the released volley.
// Resolve each crater from its own centre, including any newly closed doors.
internal static class MeteorPattern
{
    internal static readonly (IntVec3 Offset,int Delay)[] Sites={
        (IntVec3.Zero,0),(new(5,0,0),8),(new(-4,0,2),12),
        (new(-2,0,-4),21),(new(2,0,5),26),(new(3,0,-3),37),(new(-3,0,4),43)
    };

    internal static int Landings(Map map,IntVec3 aim){
        if(!aim.InBounds(map))return 0;
        int mask=0;
        for(int i=0;i<Sites.Length;i++)
            if(SpellGeometry.Reaches(map,aim,aim+Sites[i].Offset))mask|=1<<i;
        return mask;
    }

    internal static List<IntVec3> Footprint(Map map,IntVec3 aim,List<IntVec3> cells=null){
        cells??=new List<IntVec3>(192);
        cells.Clear();
        int mask=Landings(map,aim);
        for(int i=0;i<Sites.Length;i++){
            if((mask&(1<<i))==0)continue;
            var center=aim+Sites[i].Offset;
            int count=GenRadial.NumCellsInRadius(AreaRule.MeteorSwarm.Radius);
            for(int j=0;j<count;j++){
                var cell=center+GenRadial.RadialPattern[j];
                // Only previously resolved discs can overlap this one.
                if(!SpellGeometry.Reaches(map,center,cell))continue;
                bool duplicate=false;
                for(int k=0;k<i;k++)
                    if((mask&(1<<k))!=0 && SpellGeometry.Contains(map,aim+Sites[k].Offset,cell,AreaRule.MeteorSwarm.Radius)){
                        duplicate=true;
                        break;
                    }
                if(!duplicate)cells.Add(cell);
            }
        }
        return cells;
    }
}

// An already released meteor continues after its caster falls or changes maps.
// Save only committed gameplay data. Visuals are derived from pending landings.
public sealed partial class MeteorFlights : MapComponent
{
    internal sealed class Volley : IExposable
    {
        internal Pawn caster;
        internal IntVec3 aim;
        internal int start,mask,next,dc,damage;
        internal bool sculpt;
        internal List<int> struck=new();
        public Volley(){}
        public void ExposeData(){
            Scribe_References.Look(ref caster,"caster");
            Scribe_Values.Look(ref aim,"aim");
            Scribe_Values.Look(ref start,"start");
            Scribe_Values.Look(ref mask,"mask");
            Scribe_Values.Look(ref next,"next");
            Scribe_Values.Look(ref dc,"dc");
            Scribe_Values.Look(ref damage,"damage");
            Scribe_Values.Look(ref sculpt,"sculpt");
            Scribe_Collections.Look(ref struck,"struck",LookMode.Value);
            struck??=new();
        }
    }
    List<Volley> flights;
    public MeteorFlights(Map map):base(map){}
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Collections.Look(ref flights,"rrFallingMeteors",LookMode.Deep);
    }
    internal int Pending=>flights?.Count??0;
    internal void Release(Pawn caster,IntVec3 aim,int dc,int damage,bool sculpt){
        int mask=MeteorPattern.Landings(map,aim);
        if(mask==0)return;
        var v=new Volley{caster=caster,aim=aim,start=GenTicks.TicksGame,mask=mask,dc=dc,damage=damage,sculpt=sculpt};
        (flights??=new()).Add(v);
        Advance(v,0);
    }
    public override void MapComponentTick(){
        if(flights==null)return;
        for(int i=flights.Count-1;i>=0;i--){
            var v=flights[i];
            if(v!=null)Advance(v,GenTicks.TicksGame-v.start);
            if(v==null || v.next>=MeteorPattern.Sites.Length)flights.RemoveAt(i);
        }
        if(flights.Count==0)flights=null;
    }
    public override void MapComponentUpdate(){
        if(flights==null || Find.CurrentMap!=map)return;
        foreach(var v in flights){
            int elapsed=GenTicks.TicksGame-v.start;
            for(int i=v.next;i<MeteorPattern.Sites.Length;i++){
                if((v.mask&(1<<i))==0)continue;
                var site=MeteorPattern.Sites[i];
                SpellBursts.Falling(map,v.aim+site.Offset,i,site.Delay-elapsed);
            }
        }
    }
    void Advance(Volley v,int age){
        while(v.next<MeteorPattern.Sites.Length && MeteorPattern.Sites[v.next].Delay<=age){
            int i=v.next++;
            if((v.mask&(1<<i))==0)continue;
            var site=v.aim+MeteorPattern.Sites[i].Offset;
            if(!site.InBounds(map) || site.Fogged(map))continue;
            var area=AreaRule.MeteorSwarm.Resolve(map,site);
            var victims=area.Cells.SelectMany(c=>c.GetThingList(map).OfType<Pawn>())
                .Where(p=>!p.Dead && !v.struck.Contains(p.thingIDNumber) &&
                    !(v.sculpt && v.caster?.Faction!=null && p.Faction==v.caster.Faction))
                .OrderBy(p=>p==v.caster).ThenBy(p=>p.Position.DistanceToSquared(site)).ThenBy(p=>p.thingIDNumber).ToArray();
            // One spatial cue per actual impact. Never bake future hits into
            // the first sound, since walls can remove sites and game speed varies.
            if(i!=0)CombatFeedback.Play(BattleCue.MeteorShard,site.ToVector3Shifted(),map);
            area.Impact(map,v.caster,i==0);
            if(TrainingDummy.OnRange(v.caster,map) && v.caster.GetComp<OriginComp>() is OriginComp caster){
                foreach(var cell in area.Cells)
                    if(cell.GetEdifice(map) is TrainingDummy d && d.Simulates(v.caster) && !v.struck.Contains(d.thingIDNumber)){
                        v.struck.Add(d.thingIDNumber);
                        caster.PracticeMeteor(v,d);
                    }
            }
            foreach(var pawn in victims){
                if(!pawn.Spawned || pawn.Map!=map || pawn.Dead)continue;
                v.struck.Add(pawn.thingIDNumber);
                OriginComp.MeteorHit(v,pawn);
            }
        }
    }
}


public sealed partial class OriginComp
{
    internal void PracticeMeteor(MeteorFlights.Volley v,TrainingDummy dummy){
        const string id="meteorSwarm";
        int half=SaveDamage(null,Ability.DEX,v.damage,PracticeSave(dummy,id,v.dc))/2;
        if(half<=0)return;
        PracticeHit(dummy,id,DamageDefOf.Burn,half,.35f);
        PracticeHit(dummy,id,DamageDefOf.Blunt,half,.65f,"eruptEarth");
    }
    internal static void MeteorHit(MeteorFlights.Volley v,Pawn target){
        const string spell="meteorSwarm";
        var source=v.caster?.GetComp<OriginComp>();
        bool saved=source!=null && v.caster.Spawned && v.caster.Map==target.Map
            ?source.SpellSaved(spell,target,false,v.dc)
            :target.GetComp<OriginComp>()?.RollSave(v.caster?.thingIDNumber??0,v.caster?.LabelShort??"",
                Ability.DEX,v.dc,Pages[DivineIndex(spell)].name,spell:true)==true;
        int half=SaveDamage(target,Ability.DEX,v.damage,saved)/2;
        if(half<=0)return;
        ApplySpellDamage(v.caster,target,spell,new DamageInfo(DamageDefOf.Burn,half,.35f,-1,v.caster),spell);
        if(target.Spawned && !target.Dead)
            ApplySpellDamage(v.caster,target,"eruptEarth",new DamageInfo(DamageDefOf.Blunt,half,.65f,-1,v.caster),spell);
    }
}
