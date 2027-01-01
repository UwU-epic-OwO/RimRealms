using System;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Counterspells, rescue and safe group openings have already had their
    // own pass. Share tactical priorities, never permissions or resources.
    enum AttackTier : byte { Skip, Cantrip, Damage, Control, Signature, Immediate }

    bool RankedOffense(string[] pool,Pawn target,bool raid){
        var foe=target.GetComp<OriginComp>();
        bool close=target.Position.AdjacentTo8WayOrInside(Caster.Position);
        bool ranged=target.equipment?.Primary?.def.IsRangedWeapon==true;
        bool casting=foe?.CastingSpell==true;
        bool missile=Build.Subclass(C.Cleric)=="Arcana" || ArcaneFighter+ArcaneRogue>0 || Build.Level<=2 && Build.ClassAt(1)==C.Wizard;
        bool stars=Build.Subclass(C.Druid)=="Stars";
        AttackTier Tier(string id,int rank)=>id switch{
            "magicMissile" when foe?.Shielded==true=>AttackTier.Skip,
            "pwk" when raid=>AttackTier.Immediate,
            "silence" when casting=>AttackTier.Immediate,
            "shockGrasp" when close=>AttackTier.Immediate,
            "enfeeble" when close && !ranged=>AttackTier.Immediate,
            "drain" when close && WorstWound(Caster)!=null=>AttackTier.Immediate,
            "magicMissile" when missile=>AttackTier.Signature,
            "guiding" when stars=>AttackTier.Signature,
            "blindness" when ranged=>AttackTier.Control,
            "hold" or "holdMonster" or "laughter" or "mindWhip" when casting || close=>AttackTier.Control,
            _ when RaidField(id) || Blast(id)=>AttackTier.Control,
            _=>rank>0?AttackTier.Damage:AttackTier.Cantrip
        };

        Span<AttackTier> tiers=stackalloc AttackTier[pool.Length];
        tiers.Clear();
        for(int i=0;i<pool.Length;i++){
            string id=pool[i];
            if(raid?!DirectRaidSpell(id):Mode(id)==AutoMode.Off)continue;
            int page=SpellLists.Index(id);
            if(!AvailablePage(page) || !Prepared(id))continue;
            tiers[i]=Tier(id,Pages[page].rank);
        }

        // Rotate only among peers. A failed range, safety or reserve check
        // tries the next peer before falling back to a lower tier.
        Span<int> peers=stackalloc int[pool.Length];
        for(var tier=AttackTier.Immediate;tier>AttackTier.Skip;tier--){
            int count=0;
            for(int i=0;i<pool.Length;i++)if(tiers[i]==tier)peers[count++]=i;
            if(count==0)continue;
            int start=(int)((uint)(Caster.thingIDNumber+PowerTick/180)%count);
            for(int n=0;n<count;n++){
                string id=pool[peers[(start+n)%count]];
                if(raid?TryRaidAttack(id,target):TryAutoAttack(id,target))return true;
            }
        }
        return false;
    }
}
