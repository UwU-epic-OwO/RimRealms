using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimDND;

// Animate the five necks on the original directional body mesh. Never
// mutate a shared MeshPool plane. The parallel renderer only reads poses.
[StaticConstructorOnStartup]
internal static class HydraMotion
{
    static readonly Vector2[][] sockets={
        new[]{new Vector2(48,154),new Vector2(61,90),new Vector2(115,43),new Vector2(182,78),new Vector2(210,132)},
        new[]{new Vector2(128,213),new Vector2(213,175),new Vector2(136,143),new Vector2(207,104),new Vector2(158,48)},
        new[]{new Vector2(44,101),new Vector2(65,165),new Vector2(116,209),new Vector2(181,182),new Vector2(210,118)}
    };
    static readonly Mesh[,,] poses=new Mesh[4,5,6];
    static HydraMotion(){
        var h=new Harmony("rimrealms.monster.motion");
        h.Patch(AccessTools.Method(typeof(PawnRenderNodeWorker),"ScaleFor"),postfix:new HarmonyMethod(typeof(HydraMotion),nameof(Scale)));
        h.Patch(AccessTools.Method(typeof(PawnRenderNodeWorker),"RotationFor"),postfix:new HarmonyMethod(typeof(HydraMotion),nameof(Turn)));
        h.Patch(AccessTools.Method(typeof(PawnRenderNode),"GetMesh"),postfix:new HarmonyMethod(typeof(HydraMotion),nameof(Pose)));
        h.Patch(AccessTools.DeclaredMethod(typeof(PawnRenderer),"ParallelGetPreRenderResults"),prefix:new HarmonyMethod(typeof(HydraMotion),nameof(Live)));
    }
    static void Live(PawnRenderer __instance,Pawn ___pawn,ref bool disableCache){
        if(___pawn.GetComp<MonsterCombat>() is not {} c)return;
        bool active=c.headTick>GenTicks.TicksGame;
        if(c.rank!=MonsterRank.Ordinary || active || c.spinUntil>GenTicks.TicksGame)disableCache=true;
        // Draw requests retain their meshes. Refresh once more to restore the resting plane.
        if((active || c.posed) && __instance.renderTree?.rootNode is {} node){
            node.requestRecache=true;
            c.posed=active;
        }
    }
    static void Turn(PawnRenderNode __0,PawnDrawParms __1,ref Quaternion __result){
        if(__0 is not PawnRenderNode_AnimalPart_Body || (__1.flags&(PawnRenderFlags.Portrait|PawnRenderFlags.Cache|PawnRenderFlags.Statue))!=0 ||
           __1.pawn.GetComp<MonsterCombat>() is not {} c)return;
        int left=c.spinUntil-GenTicks.TicksGame;
        if(left>0 && left<=18)__result=Quaternion.AngleAxis(360f*(1f-left/18f),Vector3.up)*__result;
    }
    static void Scale(PawnRenderNode __0,PawnDrawParms __1,ref Vector3 __result){
        if(__0 is PawnRenderNode_AnimalPart_Body && __1.pawn.GetComp<MonsterCombat>() is {rank:not MonsterRank.Ordinary} c)
            __result*=MonsterProfile.Scale(c.rank);
    }
    static Vector2 Joint(int dir,int head){
        var q=sockets[dir==3?1:dir][head]/256f;
        return new Vector2(dir==3?.5f-q.x:q.x-.5f,.5f-q.y);
    }
    internal static Vector3 Socket(Pawn p,int head){
        var q=Joint(p.Rotation.AsInt,head);
        return new Vector3(q.x,0,q.y)*(3.6f*MonsterProfile.Scale(p.GetComp<MonsterCombat>().rank));
    }
    internal static void Bite(Pawn p,int head){
        var c=p.GetComp<MonsterCombat>();
        c.headTick=GenTicks.TicksGame+10;
        c.lastJaw=head;
        int dir=p.Rotation.AsInt;
        for(int i=0;i<6;i++)poses[dir,head,i]??=Flex(dir,head,i);
    }
    static void Pose(PawnRenderNode __instance,PawnDrawParms __0,ref Mesh __result){
        if(__instance is not PawnRenderNode_AnimalPart_Body || __0.pawn?.def.defName!="RimRealms_Hydra" ||
           (__0.flags&(PawnRenderFlags.Portrait|PawnRenderFlags.Cache|PawnRenderFlags.Statue))!=0)return;
        var c=__0.pawn.GetComp<MonsterCombat>();
        int remaining=c.headTick-GenTicks.TicksGame;
        if(remaining<=0 || remaining>10)return;
        var pose=poses[__0.facing.AsInt,c.lastJaw,Mathf.Min(5,Mathf.Min(remaining,11-remaining)-1)];
        if(pose is not null)__result=pose;
    }
    static Mesh Flex(int dir,int head,int frame){
        const int steps=30,row=steps+1;
        var vertices=new Vector3[row*row];
        var uv=new Vector2[vertices.Length];
        var triangles=new int[steps*steps*6];
        var tip=Joint(dir,head);
        var forward=new Rot4(dir).FacingCell;
        float reach=.125f*Mathf.Sin((frame+1)*Mathf.PI/12f);
        // Outer necks reach around adjacent jaws instead of folding across them.
        var axis=new Vector2(forward.x,forward.z);
        float alignment=Vector2.Dot(axis,tip);
        var offset=(axis*Mathf.Lerp(.28f,.85f,Mathf.InverseLerp(.05f,.30f,alignment))
            +(tip-axis*alignment)*.7f)*reach;
        for(int y=0;y<=steps;y++)
            for(int x=0;x<=steps;x++){
                int i=y*row+x;
                float u=x/(float)steps,v=y/(float)steps;
                uv[i]=new Vector2(dir==3?1-u:u,v);
                var q=new Vector2(u-.5f,v-.5f);
                // Keep the four resting jaws stationary. Let the neck base bend
                // gradually into the torso as the active head reaches forward.
                float d=Vector2.Distance(q,tip);
                float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.075f,d));
                for(int j=0;j<5;j++)if(j!=head)
                    weight*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.18f,Vector2.Distance(q,Joint(dir,j))));
                q+=offset*weight;
                vertices[i]=new Vector3(q.x*3.6f,0,q.y*3.6f);
                if(x==steps || y==steps)continue;
                int t=6*(y*steps+x);
                triangles[t]=i;triangles[t+1]=i+row;triangles[t+2]=i+1;
                triangles[t+3]=i+1;triangles[t+4]=i+row;triangles[t+5]=i+row+1;
            }
        var mesh=new Mesh{vertices=vertices,uv=uv,triangles=triangles};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
