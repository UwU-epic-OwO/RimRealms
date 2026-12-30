using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    const string CombatPolicy="Engaged hostile within 8 / 16 / 24 cells.";
    static string TalentPolicy(string key)=>key switch{
        "trance"=>"Before a save needing 8–10 / 5–10 / 2–10 on the die.",
        "creation" or "landAid" or "cavalcade"=>"Nearby injured ally at or below 50% / 75% / 100% health.",
        "implosion"=>"At least 3 / 2 / 1 visible hostiles within 7 cells.",
        "flesh" or "mantle"=>"While moving. "+CombatPolicy,
        "bastion"=>"Bastion at or below 0 / 10 / 25. "+CombatPolicy,
        "font" or "naturalRecovery"=>"Recover a spent slot in combat. "+CombatPolicy,
        "natureSanctuary" or "xoDread" or "xwSong" or "innate" or "over" or "wildCompanion"=>CombatPolicy,
        "commandFoe"=>"Charm a humanoid engaged within 4 / 8 / 12 cells. Skip stunned targets.",
        "cutting"=>"Reduce direct hostile hits of at least 20 / 12 / 8 damage.",
        _=>null
    };

    void AutoBeforeSave(int dc,Ability ability){
        if(!Active || tranceEnd>PowerTick || !Auto("trance",1,true) || !PathIs(C.Sorcerer,14,"Clockwork"))return;
        int need=dc-SaveBonus(ability);
        if(need<2 || need>10 || !Auto("trance",need>=8?1:need>=5?2:3,true) || !SpendCharge("trance",1))return;
        tranceEnd=PowerTick+1800;
        Cue(BattleCue.Focus);
    }

    bool AutoTalents(){
        if(!CanAutomate || CastingSpell || !Delegated && policies?.Count is not >0)return false;
        // Only invoke instant actions. Never dispatch targeting or toggle commands here.
        bool Talent(string id){
            var a=TalentActions().FirstOrDefault(x=>x.Id==id);
            if(a==null || a.Disabled!=null)return false;
            a.Use();
            return true;
        }
        bool Nature(string id){
            if(NatureProblem(id)!=null)return false;
            NatureUse(id);
            return true;
        }
        if(Auto("creation",1,true) || Auto("landAid") || Auto("cavalcade",1,true)){
            float hp=NearbyInjured().Select(p=>p.health.summaryHealth.SummaryHealthPercent).DefaultIfEmpty(2f).Min();
            int urgency=hp<=.5f?1:hp<=.75f?2:hp<=1?3:4;
            if(Auto("landAid",urgency,ShapeLeft<=1) && Nature("landAid") ||
                Auto("creation",urgency,true) && Nature("creation") ||
                Auto("cavalcade",urgency,true) && Talent("cavalcade"))return true;
        }
        var foe=EngagedTarget();
        if(foe==null || !foe.HostileTo(Caster))return false;
        int danger=foe.Position.InHorDistOf(Caster.Position,8)?1:foe.Position.InHorDistOf(Caster.Position,16)?2:3;
        if(Auto("commandFoe",1,majestyUntil<=PowerTick) && foe.Position.InHorDistOf(Caster.Position,4*(int)Mode("commandFoe")) &&
            foe.GetComp<OriginComp>()?.Controlled(Condition.Charmed)!=true && DazeFoe("commandFoe",foe))return true;
        if(Auto("magicalCunning",PactUsed>=PactCapacity?1:PactUsed>=CunningLimit?2:3,true) && CunningProblem==null){
            UseCunning();return true;
        }
        if(Mode("bastion")!=AutoMode.Off && Auto("bastion",danger,Charges("sorcery",Sorcerer)<4) && bastion<=(Mode("bastion") switch{
            AutoMode.Cautious=>0,AutoMode.Balanced=>10,_=>25}) && Talent("bastion"))return true;
        if(Auto("oathPower",danger,true) && OathProblem()==null &&
            (Oath!=DevotionOath || PrayerEnemies(Caster,6).Length>0)){
            OathAction().Use();
            return true;
        }
        if(foe.Position.InHorDistOf(Caster.Position,24)){
            if(Auto("xoDread",danger,Charges("xoDread",OccultCap("xoDread"))<=1) && OccultUse("xoDread"))return true;
            if(Auto("xwSong",danger,Charges("xwSong",Proficiency)<=1) && StartSong())return true;
        }
        if(Auto("innate",danger,Charges("innate",2)<=1) && Talent("innate") ||
            Charges("over",1)>0 && Auto("over",danger,true) && Talent("over"))return true;
        if(Auto("contactPatron",danger,true) && PactLevel>=9 && patronInsightEnd<=PowerTick && SpellReady && Charges("contactPatron",1)>0){
            PatronActions().First().Use();
            return true;
        }
        if(!Caster.WorkTagIsDisabled(WorkTags.Violent)){
            if(Auto("implosion",1,true) && PrayerEnemies(Caster,7).Length>=4-(int)Mode("implosion") && Talent("implosion"))return true;
            if(Auto("hurlHell",danger,true) && Patron("Fiend",14) && StrikePatron(foe,true) ||
                Auto("awakenMind",danger,true) && Patron("Great Old One") && !Linked(foe) && StrikePatron(foe,false))return true;
        }
        if(Caster.pather.Moving && (Auto("flesh",danger,Charges("sorcery",Sorcerer)<=1) && Talent("flesh") ||
            Auto("mantle",danger,SongLeft<=1) && inspiringMoveUntil<=PowerTick && Nature("mantle")))return true;
        if(Auto("natureSanctuary",danger,ShapeLeft<=1) && PlaceSanctuary(Caster.Position))return true;
        if(Mode("wildCompanion")!=AutoMode.Off && Auto("wildCompanion",danger,ShapeLeft<=1) && Nature("wildCompanion") ||
            Auto("naturalRecovery",danger,true) && Nature("naturalRecovery"))return true;
        return Mode("font")!=AutoMode.Off && Auto("font",danger,Charges("sorcery",Sorcerer)<=FontRank+1) && Talent("font");
    }
}
