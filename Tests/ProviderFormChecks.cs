using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeFormCandidates(Action<bool,string> check){
        var race=Forms.Race("Hare");
        var art=Forms.Kind(race).lifeStages.Last().bodyGraphicData;
        PawnKindDef Kind(string id,GraphicData other=null)=>new(){
            defName=id,race=race,modContentPack=race.modContentPack,
            lifeStages=new(){new PawnKindLifeStage{bodyGraphicData=art,femaleGraphicData=other}}
        };
        var native=Kind("native");
        var skin=Kind(race.defName);
        skin.modContentPack=DefDatabase<HediffDef>.GetNamed("RimRealms_ChangedBody").modContentPack;
        var blank=Kind("blank",new GraphicData{texPath=" ",graphicClass=typeof(Graphic_Multi)});
        var wrong=Kind("wrong",new GraphicData{texPath=art.texPath,graphicClass=typeof(Pawn)});
        var badSize=Kind("badSize",new GraphicData{texPath=art.texPath,graphicClass=art.graphicClass,drawSize=UnityEngine.Vector2.zero});
        var invalid=Kind("invalid");
        invalid.combatPower=float.NaN;
        var choices=Forms.Candidates(new[]{null,skin,wrong,blank,native,badSize,invalid});
        check(choices.SequenceEqual(new[]{native,skin}),"Prefer native adult art and skip malformed alternate skins");
        check(!Forms.NaturalVerb(typeof(Verb)) && !Forms.NaturalVerb(null) && !Forms.Usable(null),
            "Ignore incompatible attack definitions");
    }

    internal void ProbeProviders(Action<bool,string> check){
        ProbeFormCandidates(check);
        var settings=RimDndMod.Settings;
        var previous=settings.mappedFormsOnly;
        var p=Caster;
        var saved=p.verbTracker.AllVerbs.Select(v=>(v,v.tool,v.verbProps,v.maneuver)).ToArray();
        try{
            settings.mappedFormsOnly=false;
            var external=Forms.Bodies.Keys.Where(id=>Forms.Provider(id)!=null).ToArray();
            var animals=external.Where(id=>Creatures.Mapping(Forms.Race(id))==null && Forms.Race(id).GetModExtension<FormProfile>()==null && Forms.Legal("wild",id)).ToArray();
            check(animals.Length>0 && animals.All(id=>Forms.Legal("poly",id)),"Inferred beasts "+animals.Length+" of "+external.Length);
            settings.mappedFormsOnly=true;
            check(animals.All(id=>!Forms.Legal("shapechange",id) && !Forms.Legal("poly",id)) && Forms.Legal("wild","Hare"),"Mapped-only filters inferred animals");
            foreach(var id in new[]{"AA_Behemoth","DND_FaerieDragon"}){
                check(Forms.Legal("truePoly",id) && Forms.Legal("shapechange",id) && !Forms.Legal("wild",id) &&
                    !Forms.Legal("poly",id) && !Forms.Legal("animalShapes",id),"Dragon gates "+id);
            }
            settings.mappedFormsOnly=false;
            check(ResolveTransformation("truePoly",p,"AA_Behemoth") && HasShapeBreath &&
                FormBlocksCasting && LostTraining && Creature.Is(CreatureType.Dragon),"True Polymorph grants physical breath only");
            EndForm();
            check(ResolveTransformation("truePoly",p,"DND_FaerieDragon") && !HasShapeBreath,"Faerie dragon cannot breathe fire");
            EndForm();
            foreach(var id in external){
                var race=Forms.Race(id);
                var tools=race.tools.Where(t=>t!=null).Select(t=>(t,t.linkedBodyPartsGroup)).ToArray();
                if(!AssumeInnateForm(id,600)){check(false,"Enter "+id);continue;}
                CheckBodyArt(check);
                check(form.Valid && Read().Scores.Length==6 && FormRace==race && birthAttacks?.Count>0 &&
                    p.meleeVerbs.GetUpdatedAvailableVerbsList(false).Any(e=>e.verb.tool!=null &&
                        race.tools.Any(t=>t!=null && t!=e.verb.tool && t.GetType()==e.verb.tool.GetType() && t.power==e.verb.tool.power)),"Borrow attacks "+id);
                EndForm();
                check(tools.All(x=>x.t.linkedBodyPartsGroup==x.linkedBodyPartsGroup) &&
                    saved.All(x=>x.v.tool==x.tool && x.v.verbProps==x.verbProps && x.v.maneuver==x.maneuver),"Restore "+id);
            }
        }finally{ClearForms();settings.mappedFormsOnly=previous;}
    }

    // Disposable colony only. Call with two healthy colonists, save immediately,
    // reload, then call with the same pair and reload=true.
    internal void ProbeProviderRoundTrip(OriginComp other,bool reload,Action<bool,string> check){
        var p=Caster;
        var arms=p.RaceProps.body.AllParts.Where(a=>a.def==BodyPartDefOf.Arm).ToArray();
        bool PriorAnatomy()=>p.health.hediffSet.PartIsMissing(arms[1]) && p.health.hediffSet.hediffs.Any(h=>h.Part==arms[0] && h.def.defName=="BionicArm");
        if(reload){
            check(PriorAnatomy(),"Restored bionic and missing arm on reload");
            check(HasForm && form.Valid && form.id=="AA_Behemoth" && birthAttacks?.Count>0,"Provider reload");
            check(!other.HasForm,"Mismatched provider reverted");
            var gun=foldedWeapon;
            EndForm();check(gun!=null && p.equipment.Primary==gun,"Equipment restored on reload");
            return;
        }
        build=AdventurerDraft(PathClass.Wizard,18,false,null,"Conjurer");Invalidate();
        p.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicArm"),arms[0]);
        p.health.AddHediff(HediffDefOf.MissingBodyPart,arms[1]);
        ProbeProviders(check);
        check(PriorAnatomy(),"Bionic and missing arm preserved after all forms");
        check(ResolveTransformation("shapechange",p,"AA_Behemoth") && HasShapeBreath && !LostTraining,"Shapechange keeps training and grants fire");
        var victim=PawnGenerator.GeneratePawn(PawnKindDef.Named("Muffalo"),null,p.Map.Tile);
        GenSpawn.Spawn(victim,GenAdj.CellsAdjacent8Way(p).First(x=>x.Standable(p.Map) && x.GetFirstPawn(p.Map)==null),p.Map);
        var attack=p.meleeVerbs.TryGetMeleeVerb(victim);
        check(attack?.tool!=null && attack.CanHitTarget(victim) && p.meleeVerbs.TryMeleeAttack(victim,attack,false),"Actual melee "+attack?.tool?.GetType());
        if(!victim.Destroyed)victim.Destroy();
        EndForm();
        if(p.equipment.Primary==null)p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_AssaultRifle")));
        check(AssumeInnateForm("AA_Behemoth",60000) && other.AssumeInnateForm("DND_FaerieDragon",60000),"Enter forms before save");
        if(other.HasForm)other.form.provider="missing.provider";
    }
}
