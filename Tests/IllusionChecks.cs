using System;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeIllusions(Action<bool,string> check){
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,8,false).First(c=>StructureAim("magicMouth",c));
        foreach(var id in ControlPages.Select(p=>p.id).Where(ImageSpell).Concat(new[]{"magicMouth"})){
            check(GroundSpell(id) && StructureAim(id,cell),"Placeable illusion · "+id);
            CastStructure(id,cell,Pages[DivineIndex(id)].rank);
            var a=cell.GetEdifice(map) as SpellStructure;
            try{
                check(a?.ward==id && a.author==Caster,"Illusion anchor · "+id);
                if(id=="programmedIllusion" || id=="magicMouth"){
                    a.when=2;
                    check(a.Responds(Caster),"Colonist trigger · "+id);
                    a.when=3;
                }
                WardPulse(a);
                if(id=="mislead")check(Misleading,"Mislead conceals the caster");
                if(ControlConcentration(id)){
                    check(focusedImage==a,"Image concentration · "+id);
                    EndConcentration();
                    check(!a.Spawned && focusedImage==null,"Releasing focus dismisses the image");
                }
            }finally{if(a?.Spawned==true)a.Destroy();}
        }
    }
}
