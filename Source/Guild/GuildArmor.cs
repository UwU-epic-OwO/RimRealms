using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

internal static class GuildArmor
{
    internal static GuildEnchantment Find(Pawn pawn,string effect,BodyPartRecord part=null,bool ready=false){
        if(pawn?.apparel==null)return null;
        foreach(var apparel in pawn.apparel.WornApparel){
            var rune=apparel.TryGetComp<GuildEnchantment>();
            if(rune?.effect==effect && (!ready || rune.readyAt<=GuildLedger.Now) &&
                (part==null || Covers(apparel,part)))return rune;
        }
        return null;
    }

    // Damage can be assigned to an internal organ underneath the covered part.
    static bool Covers(Apparel gear,BodyPartRecord part){
        while(part.depth==BodyPartDepth.Inside && part.parent!=null)part=part.parent;
        return gear.def.apparel.CoversBodyPart(part);
    }

    // Only the strongest layer applies. This runs on the actual wound, after vanilla
    // or CE has resolved body part, penetration and armor wear.
    internal static float WoundFactor(Pawn pawn,BodyPartRecord part,DamageDef damage){
        if(pawn?.apparel==null || part==null)return 1f;
        int level=0;
        bool feather=false;
        foreach(var gear in pawn.apparel.WornApparel){
            var rune=gear.TryGetComp<GuildEnchantment>();
            if(rune==null)continue;
            if(damage==DamageDefOf.Crush && rune.effect=="FeatherFall")feather=true;
            if(rune.level>level && Covers(gear,part))level=rune.level;
        }
        return (1f-.05f*Math.Min(level,3))*(feather?.25f:1f);
    }

    internal static void Pulse(Pawn pawn,bool hourly){
        if(!pawn.Spawned || pawn.Dead)return;
        // Exhaust Frost Brand before shedding Cast-Off gear.
        if(pawn.IsBurning() && pawn.TryGetComp<CompAttachBase>()?.GetAttachment(ThingDefOf.Fire) is Fire fire){
            var brand=pawn.equipment?.Primary?.TryGetComp<GuildEnchantment>();
            if(brand?.effect=="FrostBrand" && brand.readyAt<=GuildLedger.Now){
                brand.readyAt=GuildLedger.Now+2500;
                fire.Destroy();
            }else{
                foreach(var gear in pawn.apparel.WornApparel){
                    if(gear.TryGetComp<GuildEnchantment>()?.effect!="CastOff" || !Shed(gear))continue;
                    if(!fire.Destroyed)fire.Destroy();
                    break;
                }
            }
        }
        if(!hourly || pawn.Drafted || pawn.mindState.WasRecentlyCombatantTicks(600))return;
        foreach(var gear in pawn.apparel.WornApparel){
            if(gear.TryGetComp<GuildEnchantment>()?.effect=="SelfRepair" &&
               gear.def.useHitPoints && gear.HitPoints<gear.MaxHitPoints)gear.HitPoints++;
        }
    }

    internal static bool Removable(Apparel gear)=>gear.Wearer is {Spawned:true} pawn &&
        !gear.def.destroyOnDrop && !pawn.apparel.IsLocked(gear);
    internal static bool Shed(Apparel gear)=>gear.TryGetComp<GuildEnchantment>()?.effect=="CastOff" &&
        Removable(gear) && gear.Wearer.apparel.TryDrop(gear);
    internal static void Refresh(Apparel gear)=>gear?.Wearer?.Drawer?.renderer?.SetAllGraphicsDirty();

    internal static void CheckModels(Pawn pawn){
        foreach(var gear in pawn.apparel.WornApparel){
            if(gear.TryGetComp<GuildEnchantment>() is not {effect:"Glamoured",glamourModel:{ } model} rune)continue;
            if(!model.Destroyed && model.MapHeld?.IsPlayerHome==true && model.Wearer==null)continue;
            rune.glamourModel=null;
            Refresh(gear);
        }
    }
}

public sealed partial class OriginComp
{
    void GuildArmorProtection(ref Protections result){
        if(Caster.apparel==null)return;
        foreach(var piece in Caster.apparel.WornApparel){
            var type=piece.TryGetComp<GuildEnchantment>()?.effect switch{
                "Resistance"=>D.Fire,"ResistanceCold"=>D.Cold,"ResistanceLightning"=>D.Lightning,_=>D.Unknown
            };
            if(type!=D.Unknown)GrantGear(ref result,type,piece);
        }
        if(Caster.equipment?.Primary is { } weapon && weapon.TryGetComp<GuildEnchantment>()?.effect=="FrostBrand")
            GrantGear(ref result,D.Fire,weapon);
    }
    static void GrantGear(ref Protections result,D type,Thing gear){
        result.half|=type;
        result.lines?.Add(("RR_GearResist"+type).Translate(gear.LabelCap).ToString());
    }
    internal void TickGuildArmor(int delta){
        var p=Caster;
        if(p.apparel==null || !p.Spawned || !p.IsHashIntervalTick(25,delta))return;
        GuildArmor.Pulse(p,p.IsHashIntervalTick(2500,Math.Max(25,delta)));
        if(p.IsHashIntervalTick(250,Math.Max(25,delta)))GuildArmor.CheckModels(p);
        if((rootEnd!=0 || gripEnd!=0) && GuildArmor.Find(p,"Freedom")!=null){
            rootEnd=gripEnd=0;
            grappler=null;
            SyncLock();
        }
    }
}
