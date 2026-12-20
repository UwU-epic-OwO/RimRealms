using System;

namespace RimDND;

public sealed partial class OriginComp
{
    // Keep class preparation and ancestry separate. A dormant heritage must
    // never leave behind a class spell, or erase a previously stored page.
    internal bool LineageBook=>!HasForm && HeritageName is "Elf" or "Gnome" or "Tiefling" or "Aasimar";
    bool LineageReady=>Ready || !Active && Caster.Spawned && !Caster.Dead && HeritageReady && LineageBook;
    internal bool LineageAdvantage(Ability ability,string effect){
        if(ability is Ability.INT or Ability.WIS or Ability.CHA && HasHeritage("Gnome"))return true;
        if(!HasHeritage("Elf") || effect==null)return false;
        foreach(var page in Pages)
            if(CharmSpell(page.id) && (effect==page.name || effect==page.id || effect.StartsWith(page.name+" · ",StringComparison.Ordinal)))return true;
        return false;
    }
    internal static string LineageMagicDescription(string name,string lineage){
        string words=(name,lineage) switch{
            ("Elf","Wood")=>"Druidcraft · 3 Longstrider · 5 Pass without Trace",
            ("Elf","Drow")=>"Dancing Lights · 3 Faerie Fire · 5 Darkness",
            ("Elf",_)=>"Prestidigitation · 3 Detect Magic · 5 Misty Step",
            ("Gnome","Rock")=>"Mending and Prestidigitation",
            ("Gnome",_)=>"Minor Illusion and Speak with Animals",
            ("Tiefling","Abyssal")=>"Poison Spray · 3 Ray of Sickness · 5 Hold Person",
            ("Tiefling","Chthonic")=>"Chill Touch · 3 False Life · 5 Ray of Enfeeblement",
            ("Tiefling",_)=>"Fire Bolt · 3 Hellish Rebuke · 5 Darkness",
            _=>null
        };
        if(words==null)return "";
        string passive=name switch{
            "Elf"=>"Advantage against charms. Magical sleep cannot affect you.",
            "Gnome"=>"Advantage on Intelligence, Wisdom and Charisma saves.",
            _=>"You also know Thaumaturgy."
        };
        return passive+"\n"+words+".\n"+(name=="Gnome"?
            lineage=="Rock"?"Both cantrips are always prepared.":"Speak with Animals has one free cast per proficiency point each day.":
            "Numbers mark character levels. Each ranked spell grants one free cast every 24 hours.");
    }

    // Per-ID dispatch keeps repeated spellbook and tray scans cheap.
    string LineageSource(string id,out int level){
        level=1;
        string name,choice;
        switch(id){
            case "light":return HasHeritage("Aasimar")?"Aasimar":null;
            case "dancingLights": case "faerieFire":name="Elf";choice="Drow";break;
            case "druidcraft":case "longstrider":case "passTrace":name="Elf";choice="Wood";break;
            case "detectMagic":case "misty":name="Elf";choice="High";break;
            case "prestidigitation":
                if(HasHeritage("Gnome") && Lineage("Gnome")=="Rock")return "Gnome";
                name="Elf";choice="High";break;
            case "mending":name="Gnome";choice="Rock";break;
            case "minorIllusion":case "animals":name="Gnome";choice="Forest";break;
            case "thaumaturgy":return HasHeritage("Tiefling")?"Tiefling":null;
            case "darkness":
                if(HasHeritage("Elf") && Lineage("Elf")=="Drow"){level=5;return "Elf";}
                goto case "bolt";
            case "bolt":case "rebuke":name="Tiefling";choice="Infernal";break;
            case "poisonSpray":case "sicknessRay":case "hold":name="Tiefling";choice="Abyssal";break;
            case "chill":case "falseLife":case "enfeeble":name="Tiefling";choice="Chthonic";break;
            default:return null;
        }
        if(!HasHeritage(name) || Lineage(name)!=choice)return null;
        level=id switch{
            "detectMagic" or "longstrider" or "faerieFire" or "rebuke" or "sicknessRay" or "falseLife"=>3,
            "misty" or "passTrace" or "darkness" or "enfeeble" or "hold"=>5,
            _=>1
        };
        return name;
    }
    internal bool LineageSpell(string id)=>LineageSource(id,out int need)!=null && Math.Max(1,build?.Level??0)>=need;
    int HeritageCastingMod=>Math.Max(SaveMod(Ability.INT),Math.Max(SaveMod(Ability.WIS),SaveMod(Ability.CHA)));
    int LineageLimit(string id)=>id=="animals"?Math.Max(2,Proficiency):1;
    string LineageGift(string id,int rank,bool spend){
        if(!LineageSpell(id) || rank!=Pages[SpellLists.Index(id)].rank)return null;
        string key="ancestry."+id;
        int max=LineageLimit(id),left=Charges(key,max);
        if(left<=0 || spend && !SpendCharge(key,max))return null;
        return "Innate "+left+"/"+max;
    }
    internal string LineageStatus(string id,int rank){
        if(rank==0)return "Innate · Always prepared";
        string key="ancestry."+id;
        int max=LineageLimit(id);
        return "Innate "+Charges(key,max)+"/"+max+" · Always prepared";
    }
}
