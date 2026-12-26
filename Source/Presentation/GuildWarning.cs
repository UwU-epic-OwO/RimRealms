using UnityEngine;
using Verse;

namespace RimDND;

public sealed class GuildWarning : GameComponent
{
    public GuildWarning(Game game){}
    public override void GameComponentUpdate(){
        var g=GuildLedger.CurrentLedger;
        if(g.mark.IsValid && g.leader?.Map is Map map && map==Find.CurrentMap && !g.mark.Fogged(map))
            GenDraw.DrawRadiusRing(g.mark,2,Color.red);
    }
}
