using UnityEngine;
using Verse;

namespace RimDND;

public enum SheetTheme { Moonrise, Ember, Classic }

[StaticConstructorOnStartup]
internal sealed class SheetStyle
{
    static readonly SheetStyle Moon = new("Moonrise",new(.057f,.19f,.21f,.72f),new(.08f,.33f,.35f,.95f),new(.65f,.86f,.84f));
    static readonly SheetStyle Fire = new("Ember",new(.24f,.105f,.09f,.74f),new(.48f,.16f,.10f,.95f),new(.92f,.79f,.65f));
    static readonly SheetStyle Plain = new(null,new(.116f,.147f,.17f),new(.28f,.235f,.165f),new(.70f,.76f,.8f));
    internal readonly Color Row, Selected, Muted;
    readonly Texture2D artwork;

    SheetStyle(string asset,Color row,Color selected,Color muted)
    {
        Row=row; Selected=selected; Muted=muted;
        if(asset!=null) artwork=ContentFinder<Texture2D>.Get("RimDND/"+asset);
    }

    // Future class themes can resolve here without changing how the sheet lays out stats.
    internal static SheetStyle For(SheetTheme theme) => theme switch
    {
        SheetTheme.Moonrise=>Moon, SheetTheme.Ember=>Fire, _=>Plain
    };

    internal void Paint(Vector2 size,bool closeButton=true)
    {
        if(artwork==null) return;
        if(!closeButton){GUI.DrawTexture(new Rect(Vector2.zero,size),artwork);return;}
        // Leave RimWorld's own close button accessible above the border.
        float cut=24/size.y, right=1-24/size.x;
        GUI.DrawTextureWithTexCoords(new Rect(0,0,size.x-24,24),artwork,new Rect(0,1-cut,right,cut));
        GUI.DrawTextureWithTexCoords(new Rect(0,24,size.x,size.y-24),artwork,new Rect(0,0,1,1-cut));
    }
}
