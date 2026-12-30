using System;
using System.Text;
using Verse;

namespace RimDND;

// Only allocated for an open stat explanation. Keep the cached gameplay
// multipliers as the authoritative total, including rounding and zeroes.
internal sealed class StatNotes
{
    readonly StringBuilder rows=new();
    int count;
    static string Number(double factor)=>"×"+factor.ToString("0.####");
    static string Change(double pct)=>pct.ToString("+0.##;-0.##;0")+"%";
    void Row(string name,string value){
        rows.Append("\n  ").Append(name).Append("    ").Append(value);
        count++;
    }
    internal void Share(int percent)=>Row("RR_SpeedShare".Translate(),percent+"%");
    internal void Multiply(string name,double value){
        if(Math.Abs(value-1)<.000001)return;
        Row(DisplayText.Get(name??"Form"),Change(100*(value-1)));
    }
    internal void Offset(string name,int value){
        if(value!=0)Row(DisplayText.Get(name),value.ToString("+0;-0"));
    }
    internal void Progression(Progression build,string stat){
        int skills=0;
        build.VisitModifiers((key,pct,group,name,skill)=>{
            if(key!=stat || pct==0)return;
            var label=DisplayText.Get(name);
            if(!string.IsNullOrWhiteSpace(group) && group!=name)label=DisplayText.Get(group)+" · "+label;
            if(skill){
                skills++;
                label+=" ×"+(build.TrainingTier(build.Level)*(build.IsExpert(name)?2:1));
            }
            Row(label,Change(pct));
        },()=>{
            if(skills>1)Row("RR_TrainingSum".Translate(),Change((build.TrainingFactor(stat)-1)*100));
        });
        if(stat is "MeleeCooldownFactor" or "RangedCooldownFactor" && build.Attacks>1)
            Row(DisplayText.Get("Extra Attack"),"÷"+build.Attacks);
    }
    internal void Vitality(OriginComp c,double factor){
        int total=c.InternalVitality;
        var levels=c.Active && !c.LostTraining?c.Build:null;
        int hp=levels?.HitPoints??0;
        int tough=levels?.ToughVitality??0;
        int boon=levels?.FortitudeVitality??0;
        Row("RR_Vitality".Translate(),OriginComp.BaseVitality+" / "+total+" = "+Number(factor));
        Offset("Class levels",hp-tough-boon);
        Offset("Tough",tough);
        Offset("Boon of Fortitude",boon);
        Offset("CON",total-OriginComp.BaseVitality-hp);
    }
    internal string Render(double factor,int offset){
        if(count==0)return null;
        string total=Number(factor)+(offset==0?"":"   "+offset.ToString("+0;-0"));
        return "RimRealms    "+total+rows.ToString();
    }
}
