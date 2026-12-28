using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// A targeting preference for offensive spells only. Do not start a weapon
// job or replace the engagement used by martials, pets and defensive magic.
public sealed partial class OriginComp
{
    Pawn spellOrder;
    internal Pawn SpellOrder=>spellOrder;
    static bool AttackSpell(string id)=>id is "bolt" or "ray" || AutoOffense(id);
    // Initialize after the partial class has built the spell catalogue.
    static class OrderCantrips
    {
        internal static readonly string[] Ids=OffensiveOrder.Where(id=>Pages[DivineIndex(id)].rank==0)
            .Append("bolt").ToArray();
    }
    bool DirectedCast=>CastingSpell && spells.automatic && AttackSpell(spells.cast);
    bool OrderEnemy(Pawn p)=>VisiblePawn(p) && !p.Downed && !p.IsPrisoner && p.HostileTo(Caster) &&
        p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)!=true;
    internal bool CanOrderSpells(Pawn p)=>CanCommandHero && Caster.Drafted && !Caster.Downed &&
        !Caster.InMentalState && !LostTraining && HasBook && !Caster.WorkTagIsDisabled(WorkTags.Violent) && OrderEnemy(p);

    internal void OrderSpells(Pawn target){
        if(target==spellOrder || target!=null && !CanOrderSpells(target))return;
        if(DirectedCast)CancelCast();
        spellOrder=target;
        nextSpellCheck=0;
    }
    void CheckSpellOrder(){
        if(!Caster.Drafted || Caster.Downed || Caster.InMentalState || !CanCommandHero || !OrderEnemy(spellOrder))
            OrderSpells(null);
    }
    Pawn SpellAttackTarget()=>spellOrder==null?EngagedTarget():AutoTarget(spellOrder)?spellOrder:null;
    bool OrderedAimValid(string id){
        if(spellOrder==null || !DirectedCast)return true;
        if(!CanOrderSpells(spellOrder) || !AutoTarget(spellOrder))return false;
        if(!AutoArea(id))return spells.target==spellOrder;
        // Keep the telegraphed cell. A different cluster cannot inherit the order.
        var aim=spells.destination;
        return aim.IsValid && (Blast(id)?BlastCells(id,aim):ControlCells(id,aim,Caster.Map)).Contains(spellOrder.Position);
    }

    // An explicit order also permits prepared, auto-safe attack cantrips.
    // Keep the stored policies and all ranked costs, ranges and reserves intact.
    AutoMode AttackMode(string id){
        var mode=Mode(id);
        return mode==AutoMode.Off && spellOrder!=null && System.Array.IndexOf(OrderCantrips.Ids,id)>=0?AutoMode.Eager:mode;
    }
    void OrderedCantrip(Pawn enemy){
        if(spellOrder!=enemy || !CanAutomate)return;
        foreach(var id in OrderCantrips.Ids){
            // Configured cantrips already had their turn at their chosen range.
            if(Mode(id)!=AutoMode.Off || !AvailablePage(SpellLists.Index(id)) || !Prepared(id))continue;
            if(id=="bolt" && !SafeShot(enemy,false))continue;
            if(BeginSpell(id,0,enemy,true))return;
        }
    }
}

public sealed class SpellTargetOrders : FloatMenuOptionProvider
{
    protected override bool Drafted=>true;
    protected override bool Undrafted=>false;
    protected override bool Multiselect=>true;
    protected override bool RequiresManipulation=>false;
    protected override FloatMenuOption GetSingleOptionFor(Pawn target,FloatMenuContext context){
        var casters=context.ValidSelectedPawns.Select(p=>p.GetComp<OriginComp>())
            .Where(c=>c?.CanOrderSpells(target)==true).ToArray();
        if(casters.Length==0)return null;
        bool clear=casters.All(c=>c.SpellOrder==target);
        string label=(clear?"RR_ClearSpellTarget":"RR_SetSpellTarget").Translate(target.LabelShortCap);
        return new FloatMenuOption(label,()=>{
            foreach(var c in casters){
                if(clear && c.SpellOrder!=target)continue;
                c.OrderSpells(clear?null:target);
            }
        }){tooltip=new TipSignal("RR_SpellTargetHelp".Translate())};
    }
}
