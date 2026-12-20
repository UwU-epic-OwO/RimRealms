using System;
using System.Linq;
using System.Reflection;
using Verse;

namespace RimDND;

// Giddy-Up owns pairing, eligibility, movement, orders and dismounting.
// Its Mounted job starts while the rider is still climbing aboard.
internal static class DragonRiding
{
    const string Package="MemeGoddess.GiddyUp";
    static readonly Func<Thing,bool> mounted=FindApi();
    static Func<Thing,bool> FindApi(){
        if(!ModsConfig.IsActive(Package))return null;
        var type=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>a.GetName().Name=="GiddyUpCore")
            ?.GetType("GiddyUp.StorageUtility");
        var method=type?.GetMethod("IsMounted",BindingFlags.Public|BindingFlags.Static,null,new[]{typeof(Thing)},null);
        if(method?.ReturnType==typeof(bool))
            return (Func<Thing,bool>)method.CreateDelegate(typeof(Func<Thing,bool>));
        Log.Warning("[RimRealms] Giddy-Up rider controls unavailable. Use the dragon's commands.");
        return null;
    }
    internal static bool Riding(Pawn rider)=>mounted?.Invoke(rider)==true;
    internal static bool Occupied(Pawn p)=>p.CurJobDef?.driverClass?.FullName=="GiddyUp.Jobs.JobDriver_Mounted" &&
        string.Equals(p.CurJobDef.modContentPack?.PackageIdPlayerFacing,Package,StringComparison.OrdinalIgnoreCase);
    internal static Pawn Rider(Pawn p)=>Occupied(p) && p.CurJob.targetA.Thing is Pawn rider &&
        rider.Spawned && rider.Map==p.Map && Riding(rider)?rider:null;
    internal static SkywyrmComp Mount(Pawn rider){
        if(!rider.Spawned || !rider.IsColonistPlayerControlled || !Riding(rider))return null;
        foreach(var thing in rider.Position.GetThingList(rider.Map))
            if(thing is Pawn p && SkywyrmComp.IsNative(p) && Rider(p)==rider)return p.GetComp<SkywyrmComp>();
        return null;
    }
}
