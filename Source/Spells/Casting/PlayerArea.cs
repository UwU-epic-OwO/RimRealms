using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Enemy kit permissions never apply to colonists. Share only the footprint,
    // eligibility and collateral checks, and only for explicitly enabled spells.
    static bool AutoArea(string id)=>Blast(id) || RaidField(id);
    static int AreaMinimum(AutoMode mode)=>mode switch{
        AutoMode.Cautious=>4,AutoMode.Balanced=>3,AutoMode.Eager=>2,_=>int.MaxValue
    };
    int TeamAreaMinimum(string id,bool player)=>player?AreaMinimum(Mode(id)):2;
    bool TeamAreaFoe(Pawn p,bool player)=>player?
        !p.IsPrisoner && p.HostileTo(Caster) && AutoTarget(p) &&
        p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)!=true:VisibleRaidFoe(p);
    static string AreaPolicy(string id){
        string text="RR_AutoCluster".Translate(AreaMinimum(AutoMode.Cautious),AreaMinimum(AutoMode.Balanced),AreaMinimum(AutoMode.Eager));
        if(Blast(id))text+=" "+"RR_AutoCollateral".Translate();
        if(SpellBalance.IgnitesGroundCell(id))text+=" "+"RR_AutoFlames".Translate();
        return text;
    }
    bool SafeAutoArea(string id,IntVec3 cell)=>Blast(id)?SafeTeamBlast(id,cell,true):
        RaidField(id) && SafeTeamControl(id,cell,true);

    bool TryPlayerArea(string id,int rank,Pawn enemy){
        if(ControlConcentration(id) && !FocusFree || !enemy.HostileTo(Caster) || CastProblem(id,rank,automatic:true)!=null ||
            !SafeAutoArea(id,enemy.Position))return false;
        return Blast(id)?BeginGround(id,rank,enemy.Position,automatic:true):
            BeginSpell(id,rank,automatic:true,aimCell:enemy.Position);
    }
}
