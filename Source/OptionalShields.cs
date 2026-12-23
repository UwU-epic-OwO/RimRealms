using System;
using System.Linq;
using System.Reflection;
using Verse;

namespace RimDND;

// Resolve only an already loaded provider. Never make the CLR load VEF for Core.
internal static class OptionalShields
{
    internal static readonly Type Physical, Bubble;
    internal static readonly FieldInfo Equipped;
    static readonly PropertyInfo Usable;
    static bool failed;

    static OptionalShields()
    {
        var provider = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VEF");
        if (provider == null) return;
        try
        {
            Bubble = provider.GetType("VEF.Apparels.CompShieldBubble");
            Physical = provider.GetType("VEF.Apparels.CompShield");
            Equipped = Physical?.GetField("equippedOffHand");
            Usable = Physical?.GetProperty("UsableNow");
            if (Equipped?.FieldType != typeof(bool) || Usable?.PropertyType != typeof(bool) || !Usable.CanRead)
                Disable("missing off-hand shield members");
        }
        catch (Exception e) { Disable(e.Message); }
    }

    static void Disable(string reason)
    {
        failed = true;
        Log.Warning("[RimRealms] VEF off-hand shield detection unavailable: " + reason);
    }

    internal static bool IsBubble(ThingWithComps item)
    {
        if (Bubble != null)
            foreach (var comp in item.AllComps)
                if (Bubble.IsInstanceOfType(comp)) return true;
        return false;
    }

    internal static bool IsPhysical(ThingWithComps item)
    {
        if (Physical == null || failed) return false;
        foreach (var comp in item.AllComps)
        {
            if (!Physical.IsInstanceOfType(comp)) continue;
            try { return Equipped.GetValue(comp) is true && Usable.GetValue(comp) is true; }
            catch (Exception e) { Disable(e.Message); return false; }
        }
        return false;
    }
}
