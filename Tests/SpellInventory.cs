using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // This inventories registrations on a fresh pawn. A family probe is a test
    // pointer, not a claim that each effect or feedback cue has run successfully.
    internal void ProbeSpellInventory(Action<bool,string> check,Action<string> report){
        var issues=new List<string>();
        var ids=new HashSet<string>(StringComparer.Ordinal);
        foreach(var p in Pages){
            if(string.IsNullOrWhiteSpace(p.id) || !ids.Add(p.id))issues.Add("missing/duplicate ID "+p.id);
            if(p.rank is <0 or >9 || string.IsNullOrWhiteSpace(p.name) || string.IsNullOrWhiteSpace(p.school) ||
                string.IsNullOrWhiteSpace(p.detail))issues.Add("invalid page "+p.id);
        }
        // Validate uniqueness before touching the indexed spell lists.
        check(issues.Count==0,"Spell inventory definitions "+Pages.Length+" "+string.Join(", ",issues.Take(8)));
        var classes=(PathClass[])Enum.GetValues(typeof(PathClass));
        var rows=new List<string>{"id\tname\trank\tschool\tfamily\trelease\ttarget form\tgeometry\tsave\tduration\tconcentration\tresource\tcomponents\tclass access (level)\tregistered area cues\tfamily probe\tissues"};
        var geometryCount=0;
        foreach(string key in StrikeData.Info.Keys.Concat(ZoneData.Rules.Keys).Concat(UtilityData.Book.Keys))
            if(!ids.Contains(key))issues.Add("orphan rule "+key);
        for(int i=0;i<Pages.Length;i++){
            var page=Pages[i];
            string id=page.id;
            int before=issues.Count;
            void Require(bool ok,string reason){if(!ok)issues.Add(id+" "+reason);}
            Require(SpellLists.Index(id)==i,"index mismatch");
            var families=new List<string>();
            void Match(bool applies,string name){if(applies)families.Add(name);}
            Match(id is "bolt" or "armor" or "haste" or "shield" or "ray","Spell");
            Match(id=="hand","MageHand");
            Match(StrikeSpell(id),"StrikeSpell");
            // Images and Symbol use the control book for saves, but place
            // a ward on the map. Their release belongs to CastStructure.
            bool wardControl=ImageSpell(id) || id=="symbol";
            Require(!wardControl || ControlSpell(id) && StructureSpell(id),"missing control ward registration");
            Match(ControlSpell(id) && !wardControl,"ControlSpell");
            Match(BoonSpell(id),"BoonSpell");
            Match(SoulSpell(id),"Soul");
            Match(AnimalSpell(id),"AnimalSpell");
            Match(FormSpell(id) || id is "pwk" or "pws" or "pwh","FormSpell");
            Match(IsSpirit(id) || id is "earth" or "fey","Spirit");
            Match(id is "unseen" or "familiar","Companion");
            Match(ReturnSpell(id),"Return");
            // Animate Dead has a grave-school tag; it resolves from a corpse.
            // Reincarnate and Create Undead similarly live in the utility book.
            Match(GraveSpell(id) && id!="animate","Grave");
            Match(UtilitySpell(id) && id is not ("reincarnate" or "createUndead"),"Utility");
            Match(CombatPrayer(id) || id=="sacred","Prayer");
            Match(id is "bless" or "holyAura" or "deathWard" or "antidote" or "greater" or "restore" or
                "spare" or "word" or "cure" or "massWord" or "massCure" or "heal" or "regenerate" or "massHeal","Healing");
            Match(CallSpell(id),"Call");
            Match(CraftSpell(id),"Craft");
            Match(DivinationSpell(id),"Divination");
            Match(WaySpell(id),"Way");
            Match(StructureSpell(id),"Structure");
            Match(ZoneSpell(id),"Zone");
            Match(Blast(id) || ConjuredFieldRadius(id)>0 || Blink(id) || id is "gate" or "circle","Ground");
            string family=string.Join("+",families);
            Require(families.Count==1,families.Count==0?"no release family":"conflict "+family);
            Require((i<ArcanePages)==(family=="Spell"),"arcane boundary");
            bool ground=GroundSpell(id),strike=StrikeGroundCast(id),control=ControlGroundCast(id),prayer=AreaPrayer(id);
            Require(!strike || StrikeSpell(id),"missing point strike");
            Require(!control || ControlSpell(id),"missing point control");
            Require(!prayer || CombatPrayer(id),"missing area prayer");
            Require(!UtilityGround(id) || UtilitySpell(id),"missing utility definition");
            Require(new[]{ground,strike,control,prayer}.Count(x=>x)<=1,"overlapping ground routes");
            Require(ground==(family is "Call" or "Craft" or "Divination" or "Way" or "Structure" or "Zone" or "Ground" || UtilityGround(id)),
                "ground dispatch mismatch");
            string route=id=="hand"?"hand":id=="shield"?"reaction":i<ArcanePages?"arcane":
                ground?"ground":ReturnSpell(id)?"corpse":strike?"strike point/pawn":control?"control point/pawn":
                prayer?"prayer point/pawn":"divine";
            string target=id switch{
                "hand"=>"item or Trickster door/switch", "shield"=>"self", "door"=>"cell + optional passenger", "teleport"=>"cell/world + party",
                "messenger"=>"animal + recipient","dragonBreath"=>"ally then exhale toward cell",
                "circle"=>"cell + settlement", "disintegrate" or "elementalism"=>"special/pawn",
                _ when ReturnSpell(id)=>"corpse",
                _ when ProjectileAttack(id)=>"cell/object/pawn",
                _ when ground=>"cell or specialized menu",
                _ when strike || control || prayer=>"cell/pawn",
                _ when IsSpirit(id) || WeaponStrike(id) || UtilitySelf(id) || id is "unseen" or "familiar" or "earth" or "fey" or "falseLife" or "mirror" or "food" or "spirits" or "blade" or "weapon" or "shapechange" or "alterSelf" or "ethereal" or "disguiseSelf" or "thaumaturgy" or "meldStone"=>"self",
                _=>"pawn"
            };
            string shape=id switch{
                "lightningBolt" or "sunbeam"=>"line","thunderwave"=>"cone "+FieldRadius(id),
                "dragonBreath"=>"granted cone "+StrikeRange(id),"prismWall"=>"panels",
                _ when StrikeCone(id)=>"cone "+StrikeRange(id),
                _ when ControlCone(id)=>"cone "+ControlRange(id),
                "meteorSwarm"=>MeteorPattern.Sites.Length+" discs "+AreaRule.MeteorSwarm.Radius,
                _ when StrikeSpell(id) && StrikeData.Info[id].radius>0=>"disc "+StrikeData.Info[id].radius,
                _ when StructureSpell(id) && WardRadius(id)>0=>"ward "+WardRadius(id),
                _ when ControlSpell(id) && ControlRadius(id)>0=>"disc "+ControlRadius(id),
                _ when ZoneSpell(id)=>(ZoneRim(id)?"rim ":"zone ")+ZoneRadius(id),
                _ when prayer=>"disc "+PrayerRadius(id),
                _ when FieldRadius(id)>0=>"disc "+FieldRadius(id),
                _ when Radius(id)>0=>"group "+Radius(id),
                _ when BoonSpell(id) && BoonRadius(id)>0=>"group "+BoonRadius(id),
                _=>""
            };
            if(shape.Length>0)geometryCount++;
            var grants=new List<string>();
            foreach(var c in classes){
                int level=SpellLists.Required(c,"",i);
                if(level>0)grants.Add(c+" "+level);
                foreach(string sub in ClassCatalog.Options(c)){
                    int n=SpellLists.Required(c,sub,i);
                    if(n>0 && n!=level)grants.Add(c+"/"+sub+" "+n);
                }
            }
            Require(grants.Count>0,"no class or subclass access");
            string cost=(page.rank==0?"cantrip":"slot "+page.rank)+(OptionalRitual(id)?" / ritual":"")+
                (CanSustain(id)?" / held":"");
            string cues="";
            if(AreaRule.For(id) is { } rule){
                Require(rule.Id==id && rule.Radius>0 && rule.Lifetime>0 && (prayer || strike),"invalid area definition");
                cues=rule.Charge+" / "+rule.Impact;
            }
            string probe=id switch{
                "hand"=>"HandChecks","unseen"=>"ServantChecks","familiar"=>"FamiliarChecks","pwh" or "pws"=>"WordChecks",
                "wish"=>"WishChecks","greater" or "restore"=>"RestorationChecks",
                _ when wardControl=>"ControlSpellChecks; StructureChecks",
                _=>family=="Healing"?"SpellChecks":family+"Checks"
            };
            rows.Add(string.Join("\t",new[]{id,page.name,page.rank.ToString(),page.school,family,route,target,shape,
                SaveAbility(id)?.ToString()??"",Duration(id),Concentration(id)?"yes":"",cost,Components(id),
                string.Join("; ",grants),cues,probe,string.Join("; ",issues.Skip(before))}
                .Select(v=>(v??"").Replace('\t',' ').Replace('\r',' ').Replace('\n',' '))));
        }
        File.WriteAllLines(Path.Combine(GenFilePaths.SaveDataFolderPath,"spell-inventory.tsv"),rows,new UTF8Encoding(true));
        report($"spell-inventory.tsv · {Pages.Length} spells · {geometryCount} shaped entries · {issues.Count} issues");
        check(issues.Count==0,"Spell dispatch and class access "+string.Join(", ",issues.Take(8)));
    }
}
