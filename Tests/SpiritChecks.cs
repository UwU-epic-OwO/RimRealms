using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeSpirits(Action<bool,string> check){
        var state=(build,spells,toLearn,unprepared,divineReady,sustainedSpells,spiritsBound);
        spiritsBound=null;
        try{
            foreach(var (id,type,rank,work) in new[]{
                ("beast",C.Druid,2,"Hauling"),("celestial",C.Cleric,5,"Healing light"),
                ("construct",C.Wizard,4,"Hauling"),("aberration",C.Wizard,4,"Research"),
                ("fiend",C.Warlock,6,"Firefighting")}){
                BondClass(type,17);
                Caster.stances.SetStance(new Stance_Mobile());
                ProbeLoadout(id);
                if(id!="beast")ToggleBond(id);
                if(CastProblem(id,rank) is string reason)throw new InvalidOperationException("Cannot cast "+id+" · "+reason);
                check(BeginSpell(id,rank,Caster) && ReleaseSpell(),"Cast "+id);
                var p=Spirit(id);
                check(p!=null && p.Spawned && !p.IsColonist && p.needs.mood==null && p.drafter!=null &&
                    (id=="celestial"?p.RaceProps.Animal && p.WingsSound && p.IsPlayerControlled:
                     id=="beast"?p.RaceProps.Animal && p.RaceProps.body==ThingDef.Named("Wolf_Timber").race.body && p.IsPlayerControlled:
                        id is "construct" or "fiend"?!p.RaceProps.Humanlike && p.GiftOrganReady && p.CanCarryCargo:p.workSettings.WorkIsActive(DefDatabase<WorkTypeDef>.GetNamed(work))),"Draftable "+id+" with "+work);
                if(id=="beast"){
                    check(p.thinker.MainThinkTree.defName=="RimRealms_WolfOrders" &&
                        p.thinker.MainThinkTree.thinkRoot.subNodes.Any(n=>n is CanHaulSummon),"Native wolf hauling AI");
                    var draft=p.GetGizmos().OfType<Command_Toggle>().First();
                    draft.toggleAction();
                    check(p.Drafted && p.GetGizmos().Any(g=>g is Command_Action c && c.defaultLabel=="Dismiss"),"Native wolf draft and dismissal");
                    draft.toggleAction();
                }
                if(GenCommandLine.CommandLineArgPassed("rrgifts"))p.ProbeGift(Caster,check);
                check(!CallSpirit(id) && p.Sustained==(id!="beast"),"Single "+id+" with chosen duration");
                if(id=="fiend")check(PactLeft(6)==0 && PactLeft(5)==PactCapacity && spells.arcanumDue[6]==0,"Held Arcanum excludes Pact slots");
                else check(SlotsLeft(rank)==Capacity(rank)-1,"Spent or held "+id);
                if(id=="construct")p.Kill(null);else p.Dissolve();
                check(p.Destroyed && Spirit(id)==null && (id=="fiend"?spells.arcanumDue[6]==PowerTick+SlotDay:
                    spells.returns[rank].Single()==PowerTick+SlotDay),"Release "+id);
            }
        }finally{
            if(spiritsBound!=null)foreach(var p in spiritsBound.ToArray())p.Dissolve();
            (build,spells,toLearn,unprepared,divineReady,sustainedSpells,spiritsBound)=state;
            Invalidate();
        }
    }

    internal void SetupHero(C type,int level,Action<bool,string> check){
        BondClass(type,level);
        build.XP=0;
        if(type==C.Wizard && level==17){
            FundTestMagic();
            ToggleBond("construct");
            check(BeginSpell("construct",4,Caster) && ReleaseSpell(),"Bind guardian");
        }
    }
    internal void PreviewSpirit(string id,Action<bool,string> check){
        int rank=Pages[DivineIndex(id)].rank;
        check(BeginSpell(id,rank,Caster) && ReleaseSpell() && Spirit(id)!=null,"Playground can cast "+id);
    }
    internal void PreviewCourt(Action<bool,string> check){
        check(SummonEarth() && SummonFey(),"Earth and fey join the court");
    }
    internal bool PlaygroundBond()=>Spirit("construct") is {Spawned:true,Sustained:true} && HeldSlots(4)==1 && Sustain("construct");
}

public sealed partial class SummonedPawn
{
    internal void ProbeGift(Pawn ally,Action<bool,string> check){
        var toggle=SpiritToggle();
        toggle.toggleAction();
        check(!CanUseGift,"Disable "+Aspect);
        toggle.toggleAction();
        if(Aspect=="celestial"){
            var cut=HediffMaker.MakeHediff(HediffDef.Named("Cut"),ally,ally.RaceProps.body.corePart);
            cut.Severity=5;
            ally.health.AddHediff(cut);
            TickSpiritPower(60);
            check(cut.Severity<=.001f && powerReady==GenTicks.TicksGame+720,$"Healing light mends fresh wounds ({cut.Severity}, {powerReady-GenTicks.TicksGame} ticks)");
            return;
        }
        var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Map.Tile);
        var where=GenAdj.CellsAdjacent8Way(this).First(c=>c.Standable(Map) && c.GetFirstPawn(Map)==null &&
            c.AdjacentTo8WayOrInside(ally.Position) && GenSight.LineOfSight(c,ally.Position,Map,true));
        GenSpawn.Spawn(enemy,where,Map);
        try{
            if(Aspect=="construct"){
                var shot=new DamageInfo(DamageDefOf.Bullet,30,.5f,-1,enemy);
                Interpose(ally,ref shot);
                check(shot.Amount==6,"Guardian catches 24 damage");
            }else{
                enemy.health.Reset();
                enemy.TakeDamage(new DamageInfo(DamageDefOf.Bite,3,2f,-1,this));
                check(powerReady==GenTicks.TicksGame+360,"Triggered "+Aspect+" on natural attack");
                if(Aspect=="beast")check(enemy.stances.stunner.Stunned,"Pack stun");
            }
        }finally{if(!enemy.Destroyed && !enemy.Dead)enemy.Destroy();}
    }
}

public sealed partial class GameProbe
{
    void Playground(bool reload,Action<bool,string> check,Action<string> report){
        Find.TickManager.Pause();
        var map=Find.CurrentMap;
        var group=map.mapPawns.FreeColonists.ToList();
        if(!reload){
            var leader=group.First(p=>p.Awake() && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent));
            group.Remove(leader);
            group.Insert(0,leader);
            while(group.Count<5){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,mustBeCapableOfViolence:true,canGeneratePawnRelations:false));
                GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(leader.Position,map,4),map);
                group.Add(p);
            }
            int n=0;
            foreach(var (type,level) in new[]{(C.Wizard,17),(C.Cleric,17),(C.Druid,17),(C.Warlock,11),(C.Wizard,1)})
                group[n++].GetComp<OriginComp>().SetupHero(type,level,check);
            var parts=Current.Game.components;
            int index=parts.IndexOf(this);
            parts.RemoveAt(index);
            try{GameDataSaveLoader.SaveGame("RimRealms Playground");}
            finally{parts.Insert(index,this);}
        }
        foreach(var p in group)report(p.LabelShort+" "+p.GetComp<OriginComp>().ClassLabel);
        var wizard=group.Single(p=>p.GetComp<OriginComp>().Wizard==17);
        if(!GenCommandLine.CommandLineArgPassed("rrspirits"))CameraJumper.TryJumpAndSelect(wizard);
        check(wizard.GetComp<OriginComp>().PlaygroundBond() && group.Any(p=>p.GetComp<OriginComp>().Wizard==1),
            "Playground has a held guardian and a level 1 Wizard");
        if(!reload)return;
        var learner=group.Single(p=>p.GetComp<OriginComp>().Wizard==1);
        Find.Selector.ClearSelection();
        Find.Selector.Select(learner);
        var novice=learner.GetComp<OriginComp>();
        if(Prefs.DevMode)check(novice.DeveloperXP()!=null && novice.GrantDevXP(300)==300 && novice.Earned,"Live XP command and advancement");
        foreach(var (type,id) in new[]{(C.Wizard,"aberration"),(C.Druid,"beast"),(C.Cleric,"celestial"),(C.Warlock,"fiend")})
            group.First(p=>p.GetComp<OriginComp>().Build.Rank(type)>1).GetComp<OriginComp>().PreviewSpirit(id,check);

        if(!GenCommandLine.CommandLineArgPassed("rrspirits")){
            if(Prefs.DevMode)((Command_Action)novice.DeveloperXP()).action();
            return;
        }
        Find.Selector.ClearSelection();
        wizard.GetComp<OriginComp>().PreviewCourt(check);
        var place=GenRadial.RadialCellsAround(wizard.Position,40,true).First(c=>Enumerable.Range(-9,19).All(x=>
            Enumerable.Range(-1,3).All(z=>{
                var t=c+new IntVec3(x,0,z);
                return t.InBounds(map) && t.Standable(map) && !t.Fogged(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null;
            })));
        int i=-9;
        foreach(var spirit in map.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().ToArray()){
            spirit.Position=place+new IntVec3(i,0,0);
            spirit.Notify_Teleported();
            spirit.Rotation=Rot4.South;
            spirit.drafter.Drafted=true;
            i+=3;
        }
        subject=map.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().Single(s=>s.SpiritId=="celestial");
        Find.Selector.Select(subject);
        Find.CameraDriver.SetRootPosAndSize(subject.DrawPos,8f);
        check(i==12,"Seven spirits on map");
    }
}
