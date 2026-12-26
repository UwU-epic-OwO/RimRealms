using UnityEngine;

namespace RimDND;

internal sealed partial class DivineArt
{
    // Command.iconTexCoords requires a shared texture for the first sixteen designs.
    internal static Texture2D FeatureAtlas()
    {
        var atlas=new Color32[16*N*N];
        for(int id=0;id<16;id++)
        {
            var tile=new DivineArt().Heraldry(id);
            int offset=((3-id/4)*4*N+id%4)*N;
            for(int row=0;row<N;row++)
                System.Array.Copy(tile,row*N,atlas,offset+row*4*N,N);
        }
        return Texture(atlas,4*N);
    }

    static readonly System.Collections.Generic.Dictionary<int,Texture2D> emblems=new();
    internal static Texture2D Emblem(int id)
    {
        if(!emblems.TryGetValue(id,out var icon) || !icon)
            emblems[id]=icon=Texture(new DivineArt().Heraldry(id),N);
        return icon;
    }

    void Shield(int color)
    {
        Shape(Gold,32,4,56,13,53,36,46,48,32,60,18,48,11,36,8,13);
        Shape(Light,32,4,56,13,32,10,14,17,11,36,8,13);
        Shape(Ink,32,10,51,17,47,36,42,45,32,54,22,45,17,36,13,17);
        Shape(color,32,13,48,19,44,36,32,50,20,36,16,19);
        Shape(Ink,32,13,45,20,41,35,32,46);
    }

    void Blade(int s)
    {
        int X(int x)=>s>0?x:64-x;
        Shape(Ink,X(11),44,X(43),9,X(62),2,X(55),21,X(20),53);
        Shape(Light,X(15),44,X(45),12,X(59),5,X(52),19,X(20),49);
        Shape(Sky,X(19),45,X(59),5,X(52),19,X(20),49);
        Shape(Gold,X(6),54,X(18),42,X(22),46,X(10),58);
        Shape(Gold,X(5),33,X(11),33,X(31),53,X(31),59,X(22),54,X(10),42);
        Ring(X(9),55,5,5,Light);
        Ring(X(18),46,5,5,Ruby);
    }

    void Crown()
    {
        Shape(Gold,6,14,22,28,32,6,42,28,58,14,51,44,13,44);
        Shape(Light,6,14,22,28,32,6,28,34,16,32);
        Shape(Bronze,13,44,51,44,49,54,15,54);
        Shape(Gold,14,48,50,48,49,53,15,53);
        Shape(Ruby,32,24,39,34,32,43,25,34);
        Star(32,32,5);
    }

    void Eye(int iris)
    {
        Shape(Gold,2,32,17,18,32,14,47,18,62,32,47,46,32,50,17,46);
        Shape(Ink,6,32,19,21,32,18,45,21,58,32,45,43,32,46,19,43);
        Shape(Light,9,32,23,23,41,23,55,32,41,41,23,41);
        Ring(32,32,13,13,iris);
        Shape(Ink,32,20,38,32,32,44,26,32);
        Ring(27,27,3,3,Light);
    }

    void Tome()
    {
        for(int s=-1;s<=1;s+=2)
        {
            int X(int d)=>32+s*d;
            Shape(Bronze,32,58,X(13),53,X(28),53,X(28),16,32,20);
            Shape(Gold,32,54,X(13),49,X(26),49,X(26),13,32,18);
            Shape(Light,X(1),49,X(10),44,X(23),42,X(23),9,X(10),11,X(1),16);
            for(int y=21;y<41;y+=8)
                Shape(Bronze,X(5),y,X(18),y-4,X(18),y-1,X(5),y+4);
        }
        Shape(Ruby,36,38,43,36,43,58,39,54,36,60);
    }

    void Fire(int x,int y,int r)
    {
        int X(int d)=>x+d*r/20;
        int Y(int d)=>y+d*r/20;
        Shape(Flame,X(-20),Y(6),X(-16),Y(-12),X(-10),Y(-4),X(1),Y(-31),
            X(12),Y(-4),X(18),Y(-13),X(20),Y(8),X(10),Y(20),X(-9),Y(20));
        Shape(Gold,X(-13),Y(7),X(-9),Y(-1),X(-6),Y(5),X(3),Y(-15),X(13),Y(8),x,Y(20));
        Shape(Light,X(-6),Y(12),X(2),y,X(6),Y(13),x,Y(20));
    }

    void Quill()
    {
        Shape(Mint,9,48,16,23,34,9,59,5,51,24,37,29,47,28,34,41,24,41,29,45);
        Shape(Teal,10,48,53,10,39,28,33,30,43,30,32,39,21,41,26,44);
        Shape(Light,3,57,47,16,7,61);
    }

    Color32[] Heraldry(int id)
    {
        Background(id switch {
            41 or 45 or 54 or 1 or 3 or 12 or 16 or 18 or 26 or -11 or 34=>Ruby,
            44 or 46 or 48 or 53 or 5 or 8 or 21 or 24 or 29 or 31 or -13=>Teal,
            47 or 49 or 55 or 6 or 11 or 17 or 25 or 27 or -1 or -7 or -15 or -16=>Violet,
            -3 or -2 or 7 or 35=>0x3565a2,
            >=238 and <=243=>Violet,
            >=200 and <=237=> (id%4) switch {0=>Violet,1=>Teal,2=>Ruby,_=>0x3565a2},
            _=>Bronze
        });
        switch(id)
        {
            case 200: Tome();Star(32,16,15);Star(13,9,6,Sky);Star(50,11,6,Sky);break;
            case 201: Shape(Gold,16,46,16,15,51,6,51,39,46,39,46,19,21,25,21,46);Ring(13,47,9,9,Mint);Ring(43,40,9,9,Mint);Star(30,36,6);break;
            case 202: Fire(33,30,25);Blade(1);Star(37,32,8);break;
            case 203: Ring(47,30,12,5,Gold);Shape(Bronze,9,18,45,18,41,53,13,53);Shape(Gold,15,22,25,22,26,50,18,50);Ring(16,17,8,8,Light);Ring(28,14,9,9,Light);Ring(40,17,7,7,Light);break;
            case 204: Shape(Gold,7,10,32,16,57,10,51,43,32,58,13,43);Shape(Ink,11,19,27,26,21,31,14,29);Shape(Ink,53,19,37,26,43,31,50,29);Shape(Ruby,17,36,32,41,47,36,32,49);break;
            case 205: Wings();Shape(Gold,16,5,55,32,16,59,30,32);Shape(Light,5,22,31,32,5,42,14,32);break;
            case 206: Fire(32,43,16);Ring(32,25,20,4,Gold);Shape(Teal,5,23,59,23,49,43,15,43);Shape(Light,4,21,60,21,60,26,4,26);Star(32,34,8);break;
            case 207: Ring(32,29,20,3,Sky);Shape(Gold,4,34,10,20,32,13,54,20,60,34,32,21);Shape(Light,32,3,42,19,35,16,35,59,29,59,29,16,22,19);break;
            case 208: Shape(Bronze,10,52,42,16,49,23,17,59);Shape(Sky,12,19,27,4,60,30,46,46);Shape(Light,12,19,27,4,36,11,20,26);Star(47,48,12);break;
            case 209: Shield(Teal);Blade(-1);Star(12,28,9);break;
            case 210: Blade(-1);Blade(1);Ring(32,32,7,4,Ruby);break;
            case 211: Ring(32,32,22,3,Sky);Fire(32,30,19);Star(10,35,8,Mint);Star(54,35,8,Sky);Star(32,10,8);break;
            case 212: Wings();Quill();Star(16,17,10);Star(47,42,7,Mint);break;
            case 213: Shield(Ruby);Shape(Gold,32,12,42,30,35,27,35,50,29,50,29,27,22,30);Star(32,34,7);break;
            case 214: Ring(22,26,15,7,Gold);Ring(42,39,15,7,Mint);Shape(Light,16,44,43,17,48,22,21,49);break;
            case 215: Shield(Bronze);Shape(Gold,14,23,32,34,50,23,45,35,32,45,19,35);break;
            case 216: Shield(Sky);Ring(32,29,13,12,Bronze);Star(32,29,14);break;
            case 217: Crown();Star(11,11,8);Star(53,11,8);Star(32,52,10);break;
            case 218: Shield(Teal);Quill();break;
            case 219: Eye(Violet);Blade(1);Star(31,34,9);break;
            case 220: Tome();Blade(1);break;
            case 221: Shield(Teal);Ring(32,29,11,4,Gold);Ring(32,29,5,5,Mint);break;
            case 222: Shield(Violet);Shape(Light,15,20,49,20,45,27,19,27);Shape(Gold,19,32,45,32,40,39,24,39);break;
            case 223: Shape(Gold,9,52,12,28,27,16,28,4,36,12,47,7,45,20,57,37,49,45,33,35,29,56);Shape(Bronze,7,53,10,20,26,15,21,32);Ring(39,23,3,3,Ink);Shape(Teal,29,27,52,34,54,38,28,32);break;
            case 224: Ring(32,31,23,4,Ruby);Ring(32,31,12,3,Gold);Shape(Light,4,56,39,21,36,12,60,4,52,28,44,25,9,61);break;
            case 225: Shape(Mint,22,5,42,5,39,23,53,38,49,54,15,54,11,38,25,23);Shape(Teal,15,38,48,35,44,49,19,49);Ring(31,40,6,6,Light);Shape(Bronze,20,8,44,8,44,15,20,15);break;
            case 226: Shape(Gold,5,54,43,16,49,22,11,60);Shape(Sky,20,11,41,16,55,3,60,8,48,22,55,45,37,34);Shape(Light,20,11,42,16,31,24);break;
            case 227: Ring(32,32,24,3,Gold);Ring(32,32,17,2,Mint);Star(32,32,15,Violet);Star(32,8,7);Star(12,44,7);Star(52,44,7);break;
            case 228: Shield(Ruby);Eye(Gold);break;
            case 229: Ring(30,29,23,23,Sky);Ring(39,22,19,19,Ink);Star(43,17,10,Violet);Star(33,32,7);break;
            case 230: Shield(Teal);Ring(32,29,16,4,Gold);Star(32,29,12);break;
            case 231: Quill();Ring(41,43,13,12,Bronze);Star(41,43,12);break;
            case 232: Shape(Violet,4,53,14,15,32,4,50,15,60,53,32,60);Shape(Ink,10,45,32,16,54,45,32,56);Shape(Mint,15,32,28,37,25,41);Shape(Mint,49,32,36,37,39,41);break;
            case 233: Shape(Light,5,52,25,26,60,8,40,33);Shape(Ruby,16,60,38,37,60,24,42,49);Star(10,49,9);break;
            case 234: Ring(32,32,20,4,Sky);Cross(32,32,26,Gold);Ring(32,32,11,11,Violet);Star(32,32,10);break;
            case 235: PaintSpell(52);Ring(45,14,10,8,Violet);Star(45,14,9);break;
            case 236: Ring(32,32,25,2,Mint);Eye(Sky);Star(32,10,7);Star(32,54,7);break;
            case 237: Blade(1);Blade(-1);Shape(Gold,7,37,24,46,32,35,40,46,57,37,48,56,16,56);break;
            case 238: Wings();Ring(32,31,20,6,Violet);Ring(32,31,12,3,Mint);Star(32,31,8);break;
            case 239: Wings();Shield(Teal);Fire(32,29,12);break;
            case 240: Wings();Blade(1);Star(44,20,12);break;
            case 241: Wings();Tome();Star(32,16,12);break;
            case 242: Wings();Ring(32,30,18,5,Sky);Shape(Light,33,5,55,13,38,28);Star(32,32,10);break;
            case 243: Wings();Eye(Mint);Star(32,32,12);Star(32,7,6);Star(32,57,6);break;
            case 0: Shield(Teal); Blade(1); break;
            case 1:
                Wings();
                Shape(Ink,31,4,50,4,38,25,50,25,20,61,26,37,14,37);
                Shape(Gold,33,6,46,6,34,28,45,28,24,54,30,34,19,34);
                break;
            case 2: Wings(); Crown(); break;
            case 3:
                Shape(Flame,7,10,45,22,59,39,50,56,30,55);
                Shape(Gold,4,26,46,33,50,49,36,51);
                Star(41,40,16);break;
            case 4:
                Shape(Gold,6,22,14,8,23,6,32,21,41,6,50,8,58,22,50,30,47,53,32,59,17,53,14,30);
                Shape(Ink,13,14,32,26,51,14,43,36,32,43,21,36);
                Shape(Teal,19,40,32,46,45,40,42,50,32,54,22,50);
                Star(32,32,11);break;
            case 5:
                Ring(32,32,24,5,Mint);
                Shape(Light,35,17,50,2,53,21);
                Star(32,33,16);break;
            case 6: Ring(32,32,24,3,Gold); Star(32,32,31,Gold); Ring(32,32,12,12,Ruby); Star(32,32,10);break;
            case 7: case -3:
                Shape(Sky,3,7,47,27,38,40);
                Shape(Light,3,7,39,31,37,35);
                for(int s=-1;s<=1;s+=2)Shape(Sky,40+s*19,20,40+s*15,33,40-s*15,55,40-s*19,51);
                Cross(40,38,21,Sky);Star(40,38,15);break;
            case 8: Quill(); Star(17,13,9,Gold);break;
            case 9:
                for(int y=5;y<42;y+=16)Shape(y==5?Light:Gold,8,y+17,32,y,56,y+17,48,y+21,32,y+11,16,y+21);
                break;
            case 10: Blade(-1);Blade(1);break;
            case 11:
                Ring(32,32,28,3,Gold);
                Shape(Violet,32,6,50,29,32,58,14,29);
                Shape(Sky,32,6,32,58,14,29);
                Shape(Light,32,6,26,27,14,29);
                Star(33,28,11);break;
            case 12: Fire(32,37,22);break;
            case 13: case -12: Wings();Star(32,29,18);break;
            case 14: case 37: Tome();break;
            case 15:
                // The sheet overlays a one- or two-digit level in the central field.
                Ring(32,32,28,28,Gold);
                Ring(32,32,25,25,Ink);
                Ring(32,32,22,1,Bronze);
                Shape(Light,16,12,32,1,48,12,32,8);
                Shape(Gold,16,52,32,63,48,52,32,56);
                Star(6,32,5);Star(58,32,5);break;
            case 16: Shield(Ruby);Star(32,30,15);break;
            case 17: case -16:
                Shape(Violet,9,43,24,12,50,4,38,17,49,42);
                Shape(Sky,9,43,24,12,50,4,29,17,24,40);
                Shape(Gold,2,46,18,36,44,33,62,41,48,50,19,54);
                Shape(Ink,6,46,19,42,44,39,57,41,45,46,17,50);
                Star(33,28,10);break;
            case 18:
                Shape(Bronze,7,54,49,5,56,11,14,60);
                Shape(Light,11,5,32,14,47,29,57,51,35,49,32,36,23,27,10,24);
                Shape(Sky,11,5,29,17,43,32,57,51,37,44,34,32,19,22);
                Ring(32,28,6,6,Gold);break;
            case 19:
                Shape(Gold,5,7,15,7,20,16,44,16,49,7,59,7,51,21,51,42,42,54,32,60,22,54,13,42,13,21);
                Shape(Ink,18,21,46,21,44,40,32,51,20,40);
                for(int x=22;x<=42;x+=10)Shape(Light,x,21,x+2,21,x+2,44,x,44);
                Star(32,52,8);break;
            case 20: Star(32,32,31,Gold);Ring(32,32,21,21,Gold);Ring(32,32,17,17,Teal);Cross(32,32,13,Light);break;
            case 21: Quill();Ring(30,31,26,3,Gold);break;
            case 22:
                for(int s=-1;s<=1;s+=2){
                    Shape(Rose,32,54,32+s*24,38,32+s*29,19,32+s*10,27);
                    Shape(Gold,32,56,32+s*20,52,32+s*28,40,32+s*14,42);
                }
                Shape(Light,32,4,42,26,32,51,22,26);break;
            case 23: Wings();Shield(Violet);Cross(32,29,12,Light);break;
            case 24:
                Shape(Gold,5,9,30,12,50,25,58,58,50,47,43,29,27,19,13,16);
                Shape(Light,7,11,53,52,52,54,6,13);
                Shape(Mint,6,53,43,16,36,14,59,5,51,29,48,21,10,58);break;
            case 25:
                Shape(Violet,6,37,15,13,32,4,49,13,58,37,47,56,32,61,17,56);
                Shape(Ink,10,37,32,20,54,37,41,53,32,56,23,53);
                Shape(Gold,12,35,28,38,26,43,19,42);
                Shape(Gold,52,35,36,38,38,43,45,42);break;
            case 26: Wings();Fire(32,34,16);break;
            case 27: Eye(Ruby);Star(32,10,9);Star(32,54,9);break;
            case 28: PaintSpell(28);Heart(32,22,15);break;
            case 29: Wings();Heart(32,32,14);break;
            case 30: Shield(Teal);Shape(Light,4,7,32,31,61,11,33,41);break;
            case 31:
                for(int x=11;x<60;x+=14)Ring(x,x<20||x>45?25:15,6,6,Mint);
                Shape(Gold,13,48,22,32,32,27,42,32,51,48,46,55,32,52,18,55);break;
            case FeatureArt.Feat:
                Shape(Ruby,17,31,47,31,53,60,36,52,32,44,28,52,11,60);
                Ring(32,25,21,21,Gold);Ring(32,25,17,17,Ink);Star(32,25,16);break;
            case FeatureArt.Boon:
                Wings();Ring(32,28,18,18,Gold);Ring(32,28,15,15,Violet);Star(32,27,15);Star(32,52,9,Gold);break;
            case 40: Eye(Ruby);Star(49,13,12,Gold);break;
            case 41: Wings();Shape(Gold,32,5,55,34,40,31,38,57,26,57,24,31,9,34);break;
            case 42: Shape(Gold,10,48,39,20,46,27,18,56);Shape(Light,20,17,33,5,60,31,47,42);break;
            case 43: Ring(32,32,24,3,Gold);Shape(Light,48,10,39,36,16,54,24,27);Star(32,32,8,Ruby);break;
            case 44: Shield(Teal);Heart(32,28,12);break;
            case 45: Blade(1);Star(19,14,10,Gold);break;
            case 46: Wings();Ring(32,32,20,20,Teal);Cross(32,32,17,Light);break;
            case 47: Tome();Star(32,15,13,Gold);break;
            case 48: for(int j=0;j<4;j++)Heart(j%2==0?21:43,j<2?20:42,10);Star(32,32,10,Gold);break;
            case 49: Eye(Teal);Ring(32,32,28,2,Gold);break;
            case 50: Shield(Violet);Star(32,28,14,Gold);break;
            case 51: Ring(32,32,23,4,Gold);Ring(32,32,11,3,Light);Cross(32,32,7,Ruby);break;
            case 52: Quill();Star(17,17,11,Gold);Star(49,47,10,Gold);break;
            case 53: Wings();Shape(Light,36,9,23,31,32,31,22,56,48,24,37,24,44,9);break;
            case 54: Shield(Ruby);Cross(32,29,12,Gold);break;
            case 55: Blade(-1);Fire(46,34,14);break;
            case 56: Ring(32,32,25,3,Gold);Ring(32,32,18,2,Sky);Star(32,32,17);Star(32,6,7);Star(32,58,7);break;
            case 57: Wings();Shield(Ruby);Heart(32,28,11);break;
            case 58: Wings();Shape(Sky,37,4,15,35,29,35,22,61,49,26,35,26,45,4);Star(30,29,10);break;
            case 59: Wings();Heart(32,32,20);Cross(32,30,11,Light);break;
            case 60: Wings();Eye(Violet);Star(32,10,10);break;
            case 61: Wings();Blade(1);Blade(-1);Star(32,33,9);break;
            case 62: Wings();Ring(32,31,22,22,Violet);Spirit(32,16,Mint);Star(32,9,7);break;
            case 34: Blade(1);break;
            case 35: Quill();break;
            case 36: Shield(Teal);Cross(32,29,12,Light);break;
            case 38: Eye(Teal);break;
            case 39: Crown();break;
            case -1:
                for(int j=-1;j<=1;j++){
                    int x=32+j*18,y=j==0?13:24;
                    Shape(Violet,x-9,y,x+9,y,x,60);Star(x,y,12);
                }break;
            case -2: Shield(Sky);Star(32,29,12);break;
            case -4: PaintSpell(52);break;
            case -5: Quill();Shape(Gold,9,54,44,54,54,48,47,59,9,59);break;
            case -6: PaintSpell(42);break;
            case -7: Eye(Violet);break;
            case -8: Shape(Gold,30,4,53,4,34,26,51,26,14,61,26,36,10,36);Shape(Light,30,4,41,4,10,36);break;
            case -9: Ring(32,32,25,5,Sky);Star(32,32,19);Shape(Rose,7,51,51,7,57,13,13,57);break;
            case -10: Spirit(32,17,Mint);Shape(Gold,9,56,32,41,55,56,32,50);break;
            case -11: Fire(15,33,13);Fire(49,33,13);Fire(32,39,20);break;
            case -13: PaintSpell(38);break;
            case -14: Blade(1);Star(23,15,9);Star(47,40,7);break;
            case -15: Eye(Sky);Shape(Violet,3,49,52,6,60,14,11,57);break;
            default: Star(32,32,24);break;
        }
        return Bevel();
    }
}
