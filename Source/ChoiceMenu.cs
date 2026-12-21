using System.Collections.Generic;
using Verse;

namespace RimDND;

internal static class ChoiceMenu
{
    // FloatMenu caches option heights inside its constructor. A compact sheet
    // or tray may have disabled wrapping while drawing its single-line labels.
    internal static FloatMenu Create(List<FloatMenuOption> options)
    {
        bool wrap=Text.WordWrap;
        try
        {
            Text.WordWrap=true;
            return new FloatMenu(options);
        }
        finally { Text.WordWrap=wrap; }
    }
}
