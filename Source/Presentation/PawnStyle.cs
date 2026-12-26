using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal int themeOverride=-1;
    internal SheetStyle PawnStyle=>SheetStyle.For(themeOverride is >=0 and <=(int)SheetTheme.Glacier ? (SheetTheme)themeOverride : RimDndMod.Settings.theme);
    internal void ThemeButton(Rect r)
    {
        var ink=GUI.color;var font=Text.Font;var anchor=Text.Anchor;
        Text.Anchor=TextAnchor.MiddleCenter;Text.Font=GameFont.Small;
        ClassWindow.OverviewWash(r,Mouse.IsOver(r)?PawnStyle.Selected:new Color(.02f,.03f,.05f,.8f));
        GUI.color=PawnStyle.Muted;
        string name=themeOverride<0?"Default":((SheetTheme)themeOverride).ToString();
        Widgets.Label(r,DisplayText.Get((r.width>=124?"Theme · "+name:"Theme  ›")).Truncate(r.width));
        GUI.color=ink;Text.Font=font;Text.Anchor=anchor;
        TooltipHandler.TipRegion(r,DisplayText.Get("Choose a theme for "+Caster.LabelShortCap+". Default follows mod settings."));
        if(!Widgets.ButtonInvisible(r))return;
        var options=new List<FloatMenuOption>{new(DisplayText.Get("Default · "+RimDndMod.Settings.theme),()=>themeOverride=-1)};
        foreach(SheetTheme theme in Enum.GetValues<SheetTheme>())
            options.Add(new FloatMenuOption(DisplayText.Get(theme.ToString()),()=>themeOverride=(int)theme));
        Find.WindowStack.Add(ChoiceMenu.Create(options));
    }
    internal void OpenProficiencies()=>CharacterSheet.Open(Caster,SheetPage.Training);
}
