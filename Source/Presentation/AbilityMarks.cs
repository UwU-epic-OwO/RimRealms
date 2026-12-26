using UnityEngine;

namespace RimDND;

internal static class AbilityMarks
{
    internal static void Draw(int index,float x,float y,float size,Color tint)
    {
        var old=GUI.color;
        GUI.color=tint;
        IconFinish.Inset(ref x,ref y,ref size);
        GUI.color=new Color(1,1,1,tint.a);
        GUI.DrawTexture(new Rect(x,y,size,size),DivineArt.Emblem(34+index));
        GUI.color=old;
    }
}
