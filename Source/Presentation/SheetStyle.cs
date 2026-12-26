using UnityEngine;
using Verse;

namespace RimDND;

public enum SheetTheme { Moonrise, Ember, Classic, Vanilla, Glacier }

[StaticConstructorOnStartup]
internal sealed class SheetStyle
{
    static readonly SheetStyle Moon = new("Moonrise",new(.057f,.19f,.21f,.72f),new(.08f,.33f,.35f,.95f),new(.65f,.86f,.84f));
    static readonly SheetStyle Fire = new("Ember",new(.24f,.105f,.09f,.74f),new(.48f,.16f,.10f,.95f),new(.92f,.79f,.65f));
    static readonly SheetStyle Plain = new(null,new(.116f,.147f,.17f),new(.28f,.235f,.165f),new(.70f,.76f,.8f));
    static readonly SheetStyle Native = new(null,new(.23f,.25f,.27f),new(.3f,.35f,.4f),new(.8f,.82f,.85f));
    static readonly SheetStyle Ice = new(null,new(.11f,.22f,.31f),new(.16f,.38f,.49f),new(.69f,.83f,.92f));
    // A window can draw another pawn's panel. Always restore the outer palette.
    static SheetStyle current;
    internal static bool Vanilla=>current==Native;
    internal static Color Accent(Color original)=>Vanilla?Color.white:current==Ice?new Color(.49f,.91f,1f):original;
    internal readonly struct Scope : System.IDisposable {
        readonly SheetStyle previous;
        internal Scope(SheetStyle style){previous=current;current=style;}
        public void Dispose()=>current=previous;
    }
    internal Scope Enter()=>new(this);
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
        SheetTheme.Moonrise=>Moon, SheetTheme.Ember=>Fire,
        SheetTheme.Vanilla=>Native, SheetTheme.Glacier=>Ice, _=>Plain
    };

    internal void Paint(Vector2 size,bool closeButton=true)
    {
        if(this==Ice){
            Widgets.DrawBoxSolid(new Rect(0,0,size.x,size.y),new Color(.047f,.094f,.14f));
            return;
        }
        if(artwork==null) return;
        if(!closeButton){GUI.DrawTexture(new Rect(Vector2.zero,size),artwork);return;}
        // Leave RimWorld's own close button accessible above the border.
        float cut=24/size.y, right=1-24/size.x;
        GUI.DrawTextureWithTexCoords(new Rect(0,0,size.x-24,24),artwork,new Rect(0,1-cut,right,cut));
        GUI.DrawTextureWithTexCoords(new Rect(0,24,size.x,size.y-24),artwork,new Rect(0,0,1,1-cut));
    }
}
