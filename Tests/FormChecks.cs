using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;
namespace RimDND;
public sealed partial class OriginComp
{
    internal void PrimeMist()=>ResolveTransformation("mistForm",Caster,"Mist");
    internal bool PrimeFormSave(){
        var ally=Caster.Map.mapPawns.FreeColonists.First(p=>p!=Caster && !p.Downed);
        return foldedWeapon!=null && ResolveTransformation("mistForm",ally,"Mist") && MaintainsForm(ally);
    }
    internal void CheckSavedForm(Action<bool,string> check){
        var gun=foldedWeapon;
        var other=formFocus?.GetComp<OriginComp>();
        check(gun!=null && Caster.inventory.Contains(gun) && other?.IsMist==true && MaintainsForm(formFocus),"Loaded stowed weapon and linked mist");
        EndConcentration();
        check(!other.HasForm && HasForm,"Concentration restores only the target");
        DismissForm();
        check(Caster.equipment.Primary==gun && !Caster.inventory.Contains(gun),"Re-equip after load");
    }
    internal void ProbeAnimalCaster(Action<bool,string> check){
        var animal=PawnGenerator.GeneratePawn(Forms.Race("Bear_Grizzly").race.AnyPawnKind,Faction.OfPlayer,Caster.Map.Tile);
        GenSpawn.Spawn(animal,Caster.Position,Caster.Map);
        var c=animal.GetComp<OriginComp>();
        c.build=new Progression();
        try{
            check(c.build.Take(C.Wizard,Progression.Trainings(C.Wizard)[0],"") && c.AssumeInnateForm("Human",2500),"Native beast assumes human form");
            check(c.SpellReady && c.ComponentProblem("bolt")==null && c.TryArmor() && c.ReleaseSpell(),"Human guise supplies speech and gestures for nonhuman caster");
            c.CheckBodyArt(check);
            c.EndForm();
            check(!c.HasForm && !c.FormHumanlike && !c.SpellReady,"Nonhuman caster reverts");
        }finally{animal.DeSpawn();}
    }
    Action restoreShapeDemo;
    internal void ShapeDemo(){
        var saved=(build,usedCharges,heroReady,heroUntil,preferredWild);
        restoreShapeDemo=()=>{ClearForms();(build,usedCharges,heroReady,heroUntil,preferredWild)=saved;Invalidate();};
        usedCharges=null;heroReady=heroUntil=null;
        build=new Progression{XP=355000};
        for(int n=1;n<=6;n++)
            if(!build.Take(C.Druid,n==1?Progression.Trainings(C.Druid)[0]:"","",n==3?"Moon":""))throw new Exception("Druid ranks "+n);
        build.XP=0;
        Invalidate();
    }
    internal void CloseDemo(){restoreShapeDemo();restoreShapeDemo=null;}
    internal void ProbeForms(Action<bool,string> check){
        if(ModsConfig.IsActive("sarg.alphaanimals") && ModsConfig.IsActive("mooloh.dndmenagerie"))ProbeProviders(check);
        ShapeDemo();
        var original=Read();
        var records=Caster.health.hediffSet.hediffs.ToArray();
        try{
            foreach(var id in Forms.Bodies.Keys.Where(s=>Forms.Legal("innate",s))){
                check(AssumeInnateForm(id,600) && Read().Scores.Length==6 && birthAttacks?.Count>0,"Usable body "+id);
                CheckBodyArt(check);
                EndForm();
            }
            check(TryHero(C.Druid,wild:"Bear_Grizzly") && ShapeLeft==2 && !TryHero(C.Druid),"Wild Shape spends one use");
            check(Read().Scores.Take(3).SequenceEqual(new[]{19,10,16}) && Read().Scores.Skip(3).SequenceEqual(original.Scores.Skip(3)),"Keep mental scores in bear form");
            check(FormBlocksCasting && Caster.WorkTagIsDisabled(WorkTags.Crafting),"Beasts cannot craft or cast");
            CheckBodyArt(check);
            int life=CurrentVitality;
            var hit=new DamageInfo(DamageDefOf.Blunt,9);
            bool absorbed=false;
            FormHit(ref hit,ref absorbed);
            check(absorbed && CurrentVitality==life-9,"Form injury");
            check(StartForm("poly","Hare",Caster,120) && Read().Scores[3]==2 && !StartForm("poly","Cougar",Caster,120),"Polymorph overlays Wild Shape only once");
            absorbed=false;
            FormHit(ref hit,ref absorbed);
            check(absorbed && form.id=="Bear_Grizzly" && CurrentVitality==life-12,"Excess damage reaches wounded underlying form");
            hit.SetAmount(life);
            absorbed=false;
            FormHit(ref hit,ref absorbed);
            check(!HasForm && !absorbed && hit.Amount==12 && Read()==original,"Revert and pass through only excess");
            check(records.SequenceEqual(Caster.health.hediffSet.hediffs),"No permanent changes to original health");
            check(ResolveTransformation("shapechange",Caster,"Bear_Grizzly") && !ChangeShape("Human"),"Shapechange starts on cooldown");
            int expiry=form.until;
            changeReady=0;
            check(ChangeShape("Hare") && !ChangeShape("Human") && CurrentVitality==6,"Smaller body caps vitality");
            changeReady=0;
            check(ChangeShape("Human") && form.until==expiry && CurrentVitality==6 && !FormBlocksCasting,"No healing or extension on reshaping");
            EndConcentration();
            check(AssumeInnateForm("Human",180) && FormHumanoidBody && !FormBlocksCasting,"Humanoid guise permits casting");
            CheckBodyArt(check);
            form.until=PowerTick;
            TickForm();
            check(!HasForm,"Expired form reverts");
            build.XP=355000;
            for(int n=7;n<=18;n++)check(build.Take(C.Druid,"",""),"Druid rank "+n);
            check(StartForm("wild","Thrumbo",Caster,90) && !FormBlocksCasting,"Beast Spells at 18");
            EndForm();
            check(StartForm("mistForm","Mist",Caster,90) && FormBlocksCasting,"Mist still blocks Beast Spells");
            CheckBodyArt(check);
        }finally{CloseDemo();}
    }
    internal void CheckBodyArt(Action<bool,string> check){
        var r=Caster.Drawer.renderer;
        r.EnsureGraphicsInitialized();
        check(r.renderTree.rootNode.children[0] is BorrowedBodyNode n && n.PrimaryGraphic!=null,"Form sprite "+form.id);
    }
}
