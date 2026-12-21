using System;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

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
    internal static bool Available=>mounted!=null;
    static readonly Assembly gu=mounted?.Method.Module.Assembly;
    static readonly Type storage=gu?.GetType("GiddyUp.StorageUtility");
    static readonly Type utility=gu?.GetType("GiddyUp.MountUtility");
    static readonly MethodInfo data=storage?.GetMethod("GetExtendedPawnData",new[]{typeof(Pawn)});
    static readonly MethodInfo areas=storage?.GetMethod("GetGUAreas");
    static readonly MethodInfo eligibility=gu?.GetType("GiddyUp.IsMountableUtility")?.GetMethod("IsMountable");
    static readonly MethodInfo mount=utility?.GetMethod("GoMount"),dismount=utility?.GetMethod("Dismount");

    internal static bool AllowsLanding(Map map,IntVec3 cell){
        if(areas==null)return true;
        object[] args={map,null,null};
        areas.Invoke(null,args);
        return args[1] is not Area forbidden || !forbidden[cell];
    }
    internal static bool TryMount(Pawn rider,Pawn animal){
        if(mount==null || eligibility==null || !rider.Spawned || !animal.Spawned || rider.Map!=animal.Map ||
            Riding(rider) || Occupied(animal) || rider.Downed || rider.Dead ||
            !(bool)eligibility.Invoke(null,new object[]{animal,null,rider,true,true,true,null}))return false;
        var instant=Enum.Parse(mount.GetParameters()[2].ParameterType,"Instant");
        mount.Invoke(null,new object[]{rider,animal,instant,null,null});
        return Riding(rider);
    }
    internal static void Dismount(Pawn rider,Pawn animal){
        if(rider==null || animal==null || !Riding(rider))return;
        dismount?.Invoke(null,new object[]{rider,animal,null,true,default(IntVec3),false,false});
    }
    // Giddy-Up keeps a reservation for remounting on caravan arrival.
    // Clear only reciprocal links to the departing spirit.
    internal static void Release(Pawn animal){
        if(animal==null || data==null)return;
        var a=data.Invoke(null,new object[]{animal});
        if(a==null)return;
        var assigned=a.GetType().GetProperty("ReservedBy");
        var seated=a.GetType().GetProperty("Rider");
        var rider=seated?.GetValue(a) as Pawn ?? assigned?.GetValue(a) as Pawn;
        if(rider==null)return;
        var r=data.Invoke(null,new object[]{rider});
        if(r==null)return;
        if(r.GetType().GetProperty("Mount")?.GetValue(r)==animal && Riding(rider))Dismount(rider,animal);
        if(r.GetType().GetProperty("ReservedMount") is PropertyInfo link && link.GetValue(r)==animal)
            link.SetValue(r,null);
        assigned?.SetValue(a,null);
        seated?.SetValue(a,null);
    }
    static Pawn Related(Pawn p,string name){
        if(p==null || data==null)return null;
        var record=data.Invoke(null,new object[]{p});
        return record?.GetType().GetProperty(name)?.GetValue(record) as Pawn;
    }
    internal static Pawn ReservedMount(Pawn rider)=>Related(rider,"ReservedMount");
    internal static Pawn ReservedBy(Pawn animal)=>Related(animal,"ReservedBy");
    internal static bool Riding(Pawn rider)=>mounted?.Invoke(rider)==true;
    // A mounted animal normally follows on its next tick. Spell landing checks
    // and combat commands must see the pair together on the current tick.
    internal static void Teleport(Pawn pawn,IntVec3 cell,bool endJob=true){
        Pawn animal=null;
        if(Available){
            if(Occupied(pawn))Dismount(Rider(pawn),pawn);
            else if(Riding(pawn) && Related(pawn,"Mount") is Pawn p && Rider(p)==pawn){
                if(AllowsLanding(pawn.Map,cell) && !cell.IsForbidden(p))animal=p;
                else Dismount(pawn,p);
            }
        }
        pawn.Position=cell;
        if(animal!=null)animal.Position=cell;
        pawn.Notify_Teleported(endJob);
        animal?.Notify_Teleported(false,true);
    }
    internal static bool Occupied(Pawn p)=>p.CurJobDef?.driverClass?.FullName=="GiddyUp.Jobs.JobDriver_Mounted" &&
        string.Equals(p.CurJobDef.modContentPack?.PackageIdPlayerFacing,Package,StringComparison.OrdinalIgnoreCase);
    internal static Pawn Rider(Pawn p)=>Occupied(p) && p.CurJob.targetA.Thing is Pawn rider &&
        rider.Spawned && rider.Map==p.Map && Riding(rider)?rider:null;
    internal static SkywyrmComp Mount(Pawn rider){
        if(!rider.Spawned || rider.Downed || !rider.IsColonistPlayerControlled || !Riding(rider))return null;
        foreach(var thing in rider.Position.GetThingList(rider.Map))
            if(thing is Pawn p && SkywyrmComp.IsNative(p) && Rider(p)==rider)return p.GetComp<SkywyrmComp>();
        return null;
    }
}
