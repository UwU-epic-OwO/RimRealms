using UnityEngine;

namespace RimDND;

internal sealed partial class DivineArt
{
    // Keep mount commands independent of the numbered spell atlas.
    static readonly Texture2D[] breaths=new Texture2D[5];
    internal static Texture2D BreathIcon(DamageFamily element,bool automatic=false){
        int index=automatic?4:element switch{DamageFamily.Cold=>1,DamageFamily.Lightning=>2,DamageFamily.Poison=>3,_=>0};
        if(!breaths[index])breaths[index]=new DivineArt().PaintBreath(index);
        return breaths[index];
    }
    Texture2D PaintBreath(int index){
        int scale=index switch{1=>Sky,2=>0xd1b4ff,3=>0xb8dc69,4=>Gold,_=>0xf08349};
        int shadow=index switch{1=>0x3d79af,2=>0x7761bf,3=>0x608432,4=>Bronze,_=>Ruby};
        Background(shadow);
        // Swept horns, cheek fin and open jaw in profile.
        Shape(shadow,3,12,21,17,17,6,33,14,39,24,25,36,7,49,12,35,3,37,10,25);
        Shape(Light,3,5,24,16,32,20,15,18);
        Shape(scale,7,55,12,35,5,39,14,24,26,16,38,18,43,25,53,29,49,35,32,30,25,34,35,44,25,43,20,38);
        Shape(Ink,22,21,38,24,35,29,30,28);
        Shape(Light,28,23,35,25,33,27);
        Shape(Ink,45,27,49,29,46,30);
        Shape(Light,36,31,41,32,38,37);
        if(index==4){
            Ring(46,46,12,3,Light);
            Ring(46,46,4,4,Gold);
            foreach(int dir in new[]{-1,1}){
                Shape(Light,45,46+dir*8,47,46+dir*8,47,46+dir*16,45,46+dir*16);
                Shape(Light,46+dir*8,45,46+dir*8,47,46+dir*16,47,46+dir*16,45);
            }
        }else if(index==2){
            Shape(Light,32,36,48,42,44,45,61,56,37,49,41,45);
        }else if(index==3){
            foreach(var p in new[]{(39,40,4),(44,51,6),(55,46,5),(56,57,3)}){
                Ring(p.Item1,p.Item2,p.Item3,p.Item3,scale);
                Ring(p.Item1-1,p.Item2-1,1,1,Light);
            }
        }else if(index==1){
            Star(39,41,6);Star(51,50,11,Sky);Star(51,50,7);Star(56,39,4);
        }else{
            Shape(Flame,31,36,47,42,43,36,61,46,54,46,60,60,41,54,34,46,43,49);
            Shape(Gold,34,38,50,45,55,55,44,51,48,51);
        }
        return Texture(Bevel(),N);
    }
}
