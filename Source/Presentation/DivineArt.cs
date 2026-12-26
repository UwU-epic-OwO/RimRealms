using UnityEngine;

namespace RimDND;

// Coordinates are in a 64-unit square with the origin at the top left.
[Verse.StaticConstructorOnStartup]
internal sealed partial class DivineArt
{
    internal const int Count=485;
    static readonly Texture2D[] cache=new Texture2D[Count];
    const int N=128;
    const int Ink=0x18151e,Gold=0xe8b96b,Light=0xfff5d6,Bronze=0xa46234,Mint=0xa2e1bf,
        Teal=0x37857d,Rose=0xe48779,Ruby=0x9e3949,Sky=0x97cfe3,Violet=0x9276ba,Flame=0xd85c32;
    readonly Color32[] pixels=new Color32[N*N];

    internal static Texture2D Icon(int index){
        if(!cache[index])cache[index]=new DivineArt().Paint(index);
        return cache[index];
    }

    internal static void Draw(int i,float x,float y,float size,float brightness)
    {
        IconFinish.Draw(Icon(i),new Rect(0,0,1,1),x,y,size,brightness);
    }

    static Color32 Dye(int rgb,byte alpha=255)=>new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,alpha);

    // Fill spans between successive edge crossings. Only runs once per spell.
    void Shape(int color,params int[] p)
    {
        var cuts=new int[p.Length/2];
        var dye=Dye(color);
        for(int row=0;row<N;row++)
        {
            float y=(row+.5f)/2;
            int count=0;
            for(int a=p.Length-2,b=0;b<p.Length;a=b,b+=2)
            {
                if((p[a+1]>y)==(p[b+1]>y)) continue;
                float x=p[a]+(y-p[a+1])*(p[b]-p[a])/(p[b+1]-p[a+1]);
                cuts[count++]=Mathf.Clamp(Mathf.RoundToInt(2*x),0,N);
            }
            System.Array.Sort(cuts,0,count);
            for(int k=0;k<count;k+=2)
                for(int x=cuts[k];x<cuts[k+1];x++) pixels[(N-row-1)*N+x]=dye;
        }
    }

    void Ring(int x,int y,int radius,int width,int color)
    {
        var dye=Dye(color);
        int inner=radius-width;
        for(int j=0;j<N;j++)
        for(int i=0;i<N;i++)
        {
            float dx=(i+.5f)/2-x,dy=(j+.5f)/2-y,d=dx*dx+dy*dy;
            if(d<=radius*radius && d>=inner*inner) pixels[(N-j-1)*N+i]=dye;
        }
    }

    void Star(int x,int y,int r,int color=Light)
    {
        int w=r/3;
        Shape(color,x,y-r,x+w,y-w,x+r,y,x+w,y+w,x,y+r,x-w,y+w,x-r,y,x-w,y-w);
    }

    void Cross(int x,int y,int r,int color)
    {
        int w=(r+1)/3;
        Shape(color,x-w,y-r,x+w,y-r,x+w,y-w,x+r,y-w,x+r,y+w,x+w,y+w,
            x+w,y+r,x-w,y+r,x-w,y+w,x-r,y+w,x-r,y-w,x-w,y-w);
    }

    void Heart(int x,int y,int r)
    {
        int h=r/2;
        Shape(Ruby,x,y+r,x-r,y,x-r,y-h,x-h,y-r,x,y-h,x+h,y-r,x+r,y-h,x+r,y);
        Shape(Rose,x,y+r-5,x-r,y-2,x-r,y-h,x-h,y-r,x,y-h,x+h,y-r,x+r,y-h,x+r,y-3);
        Shape(Light,x-r+3,y-2,x-r+3,y-h,x-h,y-r+3,x-h+3,y-h);
    }

    void Wings()
    {
        for(int s=-1;s<=1;s+=2)
        {
            int X(int d)=>32+s*d;
            Shape(Gold,32,45,X(12),23,X(30),12,X(27),26,X(21),30,X(26),29,
                X(22),38,X(15),41,X(21),41,X(13),49,32,52);
            Shape(Light,X(6),36,X(12),23,X(30),12,X(25),22);
            Shape(Light,X(7),42,X(26),29,X(21),35);
        }
    }

    void Spirit(int x,int y,int color)
    {
        Ring(x,y,9,9,Ink);
        Ring(x,y,7,7,color);
        Shape(color,x-12,y+21,x-7,y+8,x+7,y+8,x+12,y+21,x,y+17);
        Shape(Ink,x-5,y-2,x,y,x+5,y-2,x+3,y+3,x-3,y+3);
    }

    Texture2D Paint(int i)
    {
        int hue=i==1?Bronze:i==7?Violet:i==3||i==8?Ruby:i==4||i==11?Gold:Teal;
        if(i>=13) hue=i switch
        {
            172=>Flame,170 or 173=>Violet,18 or 62 or 68=>Ruby,19 or 26 or 57 or 60 or 69=>Violet,17 or 21 or 23 or 25 or 66=>Bronze,
            34 or 35 or 36=>Violet,37=>Ruby,38=>0x676922,
            16 or 20 or 27 or 67=>Gold,_=>Teal
        };
        Background(hue);
        if(i>=75)PaintExpansion(i+225);else PaintSpell(i);
        return Texture(Bevel(),N);
    }

    void Background(int hue)
    {
        for(int y=0;y<N;y++)
        for(int x=0;x<N;x++)
        {
            float u=(x+.5f-64)/64,v=(y+.5f-64)/64;
            float t=Mathf.Clamp01(1-u*u-v*v);
            Color c=Color.Lerp(Dye(Ink),Dye(hue),t*t*.85f);
            c.a=Mathf.Clamp01(t*3);
            pixels[y*N+x]=c;
        }
    }

    void PaintSpell(int i)
    {
        switch(i)
        {
            case 0: // A single heartbeat beneath a halo
                Ring(32,16,12,4,Gold);
                Heart(32,37,19);
                Shape(Light,3,37,21,37,27,25,34,43,39,32,43,37,61,37,60,41,41,41,
                    40,40,33,54,27,36,24,41,4,41);
                break;
            case 1:
                Shape(Flame,31,61,15,53,9,39,17,18,20,31,31,17,36,2,44,16,42,32,52,22,55,41,47,54);
                Shape(Gold,32,60,17,46,19,35,24,40,36,17,41,43,49,34,46,50);
                Star(32,43,16);
                break;
            case 2:
            case 6: // Speech and echo
                if(i==6) {Ring(32,30,29,3,Sky); Ring(32,30,23,2,Mint);}
                Shape(Teal,10,12,54,12,54,45,33,45,14,59,18,45,10,45);
                Shape(Mint,10,12,54,12,54,40,31,40,17,51,19,40,10,40);
                Cross(32,26,12,Teal);
                Cross(32,26,10,Light);
                if(i==6){Star(10,12,9,Gold);Star(53,46,10,Gold);}
                break;
            case 3:
            case 8:
                if(i==8) {Heart(15,22,12); Heart(49,22,12);}
                int cy=i==8?38:32;
                Heart(32,cy,i==8?19:25);
                Cross(32,cy,12,Light);
                if(i==3) Star(52,12,10,Gold);
                break;
            case 4:
                Wings();
                Star(32,27,25,Gold);
                Star(32,27,16);
                Shape(Sky,32,20,37,27,32,34,27,27);
                break;
            case 5: // Drop and cleansing spark
                Shape(Teal,32,3,52,34,52,46,43,56,32,60,20,56,12,46,12,34);
                Shape(Sky,32,3,50,35,46,46,32,54,18,47,14,36);
                Shape(Light,32,13,23,38,18,40,19,33);
                Star(42,35,18);
                Star(53,13,7,Gold);
                break;
            case 7:
                Shape(Gold,32,3,57,13,53,40,45,52,32,62,19,52,11,40,7,13);
                Shape(Ink,32,9,51,17,48,38,41,49,32,56,23,49,16,38,13,17);
                Ring(32,28,14,14,Violet);
                Ring(32,28,11,11,Light);
                Shape(Light,26,32,38,32,38,44,26,44);
                Ring(27,29,4,4,Ink); Ring(37,29,4,4,Ink);
                break;
            case 9:
                Wings();
                Cross(32,32,23,Teal);
                Cross(32,32,19,Mint);
                Cross(32,32,14,Light);
                break;
            case 10:
                Shape(Mint,29,60,29,38,13,34,5,15,23,19,32,31,38,15,59,5,54,27,36,38,35,60);
                Shape(Teal,32,36,54,11,42,31);
                Shape(Teal,30,37,10,20,25,29);
                Star(20,48,10);
                Star(47,43,8,Gold);
                break;
            case 11:
                Ring(32,32,25,4,Gold);
                Ring(32,32,18,2,Light);
                for(int x=12;x<=52;x+=40)
                    for(int y=12;y<=52;y+=40) Star(x,y,9);
                Star(32,32,23,Gold);
                Star(32,32,15);
                break;
            case 12:
                Ring(32,32,25,3,Gold);
                Cross(32,23,18,Teal);
                Cross(32,23,15,Mint);
                Cross(32,23,11,Light);
                foreach(int x in new[]{14,32,50})
                {
                    int y=x==32?46:40;
                    Ring(x,y,6,6,Light);
                    Shape(Gold,x-9,y+13,x-5,y+7,x+5,y+7,x+9,y+13);
                }
                break;
            case 13: // Revivify
                Ring(32,32,25,3,Mint);
                Heart(32,36,17);
                Shape(Gold,40,3,18,35,30,35,23,60,48,26,35,26);
                Shape(Light,36,13,24,32,34,32,28,49,43,29,32,29);
                break;
            case 14: // Raise dead
                Shape(Sky,13,54,16,28,23,22,41,22,48,28,51,54);
                Shape(Teal,18,52,20,30,26,26,38,26,44,30,46,52);
                Cross(32,39,9,Ink);
                Shape(Gold,6,51,58,51,61,58,3,58);
                Shape(Light,10,24,32,3,54,24,32,15);
                break;
            case 15: // Resurrection
            case 16: // True resurrection
                if(i==16)
                {
                    Ring(32,32,27,3,Gold);
                    Star(32,32,31,Gold);
                    Wings();
                }
                Ring(32,15,12,3,Gold);
                Ring(32,18,6,6,Light);
                Shape(Mint,5,16,26,26,38,26,59,16,39,35,32,61,25,35);
                Shape(Light,5,16,32,29,59,16,36,34,32,53,28,34);
                Star(14,44,9);
                Star(50,44,9);
                break;
            case 17: // Guiding bolt
                Ring(43,21,16,3,Gold);
                Shape(Gold,3,60,24,31,39,22,33,39);
                Shape(Light,3,60,32,26,40,24,33,35);
                Star(43,21,21);
                Star(13,26,7,Sky);
                Star(40,51,7,Sky);
                break;
            case 18: // Inflict wounds
                for(int x=5;x<=31;x+=13)
                {
                    Shape(Ink,x,58,x+6,28,x+29,5,x+15,34);
                    Shape(Rose,x,58,x+9,29,x+29,5,x+13,33);
                }
                Shape(Ruby,46,33,55,48,54,55,46,59,38,55,37,48);
                Shape(Rose,46,33,52,48,46,54,40,48);
                break;
            case 19: // Silence
                Ring(32,32,25,3,Sky);
                Shape(Light,7,32,24,22,32,25,40,22,57,32,42,42,22,42);
                Shape(Ink,7,32,32,30,57,32,32,36);
                Shape(Ink,7,51,50,6,58,13,14,58);
                Shape(Rose,9,51,51,8,56,13,14,56);
                break;
            case 20: // Spirit guardians
                Ring(32,32,23,3,Gold);
                Spirit(32,12,Light);
                Spirit(13,36,Sky);
                Spirit(51,36,Mint);
                Star(32,42,12);
                break;
            case 21: // Flame strike
                Shape(Flame,18,4,46,4,43,38,59,25,51,48,32,61,13,48,5,25,21,38);
                Shape(Gold,23,4,41,4,38,46,52,39,32,59,12,39,26,46);
                Shape(Light,28,4,36,4,32,54);
                Star(32,45,16);
                break;
            case 22: // Blade barrier
                for(int x=14;x<=50;x+=18)
                {
                    int y=x==32?3:11;
                    Shape(Sky,x,y,x+6,y+12,x+5,y+36,x-5,y+36,x-6,y+12);
                    Shape(Light,x,y,x,y+36,x-5,y+36,x-6,y+12);
                    Cross(x,y+40,9,Gold);
                }
                break;
            case 23: // Sunburst
                Shape(Gold,8,8,32,19,56,8,45,32,56,56,32,45,8,56,19,32);
                Star(32,32,32,Gold);
                Ring(32,32,17,17,Bronze);
                Ring(32,32,14,14,Light);
                break;
            case 24: // Prayer of healing
                Cross(32,16,13,Gold);
                Cross(32,16,9,Light);
                for(int s=-1;s<=1;s+=2)
                {
                    int X(int d)=>32+s*d;
                    Shape(Mint,X(2),22,X(8),26,X(13),41,X(18),38,X(29),51,X(20),60,X(2),47);
                    Shape(Light,X(2),22,X(5),26,X(9),43,X(20),60,X(2),47);
                }
                break;
            case 25: // Scorching light
                Ring(16,16,13,13,Gold);
                Shape(Gold,15,15,60,43,46,57);
                Shape(Light,15,15,56,47,50,53);
                Star(16,16,16);
                Star(50,50,13);
                break;
            case 26: // Mirror image
                Spirit(14,21,Violet);
                Spirit(50,21,Violet);
                Spirit(32,31,Sky);
                Star(32,10,9);
                Star(13,49,6);
                Star(51,49,6);
                break;
            case 28: // Guiding star above a hand
                Ring(32,21,16,2,Gold);
                Star(32,21,20,Gold);
                Star(32,21,13);
                Shape(Sky,5,38,16,35,31,42,41,41,39,46,28,47,40,49,57,35,60,40,43,56,24,55,9,60);
                Shape(Light,16,35,31,42,41,41,38,44,30,45);
                break;
            case 29: // Bread and water
                Shape(Sky,35,20,59,20,54,47,40,47);
                Shape(Light,35,18,60,18,59,23,36,23);
                Shape(Bronze,4,44,9,32,21,28,38,30,48,40,48,52,5,52);
                Shape(Gold,4,43,9,32,21,28,38,30,47,40,43,46,8,46);
                Shape(Light,14,30,20,29,15,40,11,40);
                Shape(Light,26,28,32,29,27,39,23,39);
                Star(26,14,9);
                break;
            case 30: // Sand held between two stars
                Ring(32,32,26,2,Violet);
                Shape(Sky,15,11,49,11,47,21,36,32,47,43,49,53,15,53,17,43,28,32,17,21);
                Shape(Ink,19,15,45,15,43,21,32,31,21,21);
                Shape(Ink,19,49,45,49,43,43,32,33,21,43);
                Shape(Gold,21,20,43,20,32,30);
                Shape(Gold,19,49,45,49,32,40);
                Shape(Light,11,8,53,8,53,13,11,13);
                Shape(Light,11,51,53,51,53,56,11,56);
                Star(32,33,5);
                Star(10,29,7);
                Star(53,36,6);
                break;
            case 31: // Greater restoration
                Wings();
                Ring(32,26,17,3,Gold);
                Shape(Mint,32,7,45,27,32,50,19,27);
                Shape(Teal,32,7,45,27,32,50);
                Star(32,27,15);
                Star(32,54,6);
                break;
            case 32: // Ward and venom
                Shape(Gold,6,11,32,4,58,11,54,38,45,51,32,61,19,51,10,38);
                Shape(Ink,11,15,32,9,53,15,49,37,41,48,32,55,23,48,15,37);
                Shape(Mint,32,13,45,34,43,42,32,48,21,42,19,34);
                Shape(Teal,32,13,45,34,43,42,32,48);
                Cross(32,34,9,Light);
                break;
            case 33: // Chill touch
                Shape(Sky,23,60,25,48,8,30,10,24,21,31,16,12,21,9,28,28,
                    28,5,34,4,35,27,41,8,46,11,42,30,51,18,55,22,47,41,38,49,40,60);
                Shape(Teal,23,33,42,31,35,46,29,46);
                Star(32,37,13);
                Star(13,44,7,Mint);
                Star(51,48,8,Mint);
                break;
            case 34: // False life
                Ring(32,32,26,3,Mint);
                Shape(Ink,32,55,10,33,10,19,21,10,32,17,43,10,54,19,54,33);
                Shape(Mint,32,49,15,31,15,21,22,16,32,23,42,16,49,21,49,31);
                Shape(Teal,32,23,42,16,49,21,49,31,32,49,37,34,29,34);
                Shape(Ink,7,29,23,29,29,23,34,36,38,29,57,29,57,33,41,33,34,44,28,31,25,33,7,33);
                break;
            case 35: // Ray of enfeeblement
                Shape(Mint,5,19,17,6,44,37);
                Shape(Light,8,15,13,10,44,37);
                Shape(Violet,5,29,28,36,21,39);
                Shape(Violet,27,6,36,26,31,21);
                Shape(Ink,31,16,53,16,53,33,63,33,42,60,19,33,31,33);
                Shape(Rose,36,20,48,20,48,37,55,37,42,53,28,37,36,37);
                Star(34,31,10);
                break;
            case 36: // Animate dead
                Shape(Teal,14,44,5,23,16,30,14,8,24,18,32,2,40,18,50,8,48,30,59,23,50,44);
                Ring(32,31,17,17,Light);
                Shape(Light,21,39,43,39,41,53,23,53);
                for(int x=29;x<=35;x+=6)
                    Shape(Ink,x-1,47,x+1,47,x+1,54,x-1,54);
                for(int x=24;x<=40;x+=16)
                {
                    Ring(x,33,6,6,Ink);
                    Ring(x,33,3,3,Mint);
                }
                Shape(Ink,32,36,36,43,28,43);
                break;
            case 37: // Vampiric touch
                Shape(Ruby,9,14,32,8,55,14,49,28,15,28);
                Shape(Ink,11,18,32,14,53,18,46,31,18,31);
                Shape(Light,13,18,26,16,20,40);
                Shape(Light,51,18,38,16,44,40);
                Shape(Rose,32,25,43,45,41,54,32,59,23,54,21,45);
                Shape(Light,31,37,28,49,25,46);
                break;
            case 38: // Blight
                Shape(Gold,7,59,15,37,13,25,24,16,25,24,34,10,55,6,53,24,
                    44,28,52,30,45,43,30,49,32,41,19,49);
                Shape(Bronze,7,59,55,6,53,24,44,28,52,30,45,43,30,49,32,41,19,49);
                Shape(Ink,10,56,25,34,23,25,29,31,47,14,36,30,45,34,32,34);
                Ring(41,20,5,5,Ink);
                Ring(39,41,4,4,Ink);
                Star(12,16,8,Mint);
                Star(52,47,7,Mint);
                break;
            case 39: // Unseen Servant
                Ring(32,32,24,2,Violet);
                Shape(Teal,9,49,19,34,31,34,34,41,28,57,17,55);
                Shape(Gold,22,36,48,6,52,9,29,41);
                Shape(Light,10,49,20,35,24,36,16,52);
                Shape(Mint,21,54,28,39,32,41,28,56);
                Shape(Bronze,17,33,21,29,37,39,34,44);
                Star(13,20,9,Sky);
                Star(43,29,12,Light);
                Star(48,48,7,Mint);
                break;
            case 40: // Find Familiar
                Ring(32,31,26,2,Violet);
                Shape(Bronze,9,5,24,16,40,16,55,5,53,40,32,55,11,40);
                Shape(Gold,13,12,24,19,40,19,51,12,49,38,32,51,15,38);
                foreach(int eye in new[]{22,42})
                {
                    Ring(eye,29,10,10,Light);
                    Ring(eye,29,7,7,Ink);
                    Ring(eye-2,27,2,2,Mint);
                }
                Shape(Ink,28,36,36,36,32,40);
                foreach(int y in new[]{36,41}){
                    Shape(Light,22,y,3,y-3,3,y-1,22,y+2);
                    Shape(Light,42,y,61,y-3,61,y-1,42,y+2);
                }
                Star(32,11,7,Mint);
                break;
            case 41: // Grease
                Shape(Bronze,3,46,14,39,45,39,61,47,52,55,20,58,5,53);
                Shape(Gold,5,46,14,40,44,40,57,46,44,51,19,53);
                Shape(Ink,14,46,32,42,49,46,32,49);
                Shape(Gold,30,4,44,28,42,37,36,42,25,42,18,35,18,27);
                Shape(Light,29,13,25,30,27,36,21,32,21,27);
                Ring(49,20,5,5,Gold);
                break;
            case 42: // Misty Step
                Shape(Violet,3,43,30,37,17,49,48,39,29,55,7,58,17,47);
                Shape(Sky,4,32,30,26,39,15,33,31);
                Ring(45,14,8,8,Light);
                Shape(Sky,37,22,50,24,46,34,49,45,32,45,27,34);
                Shape(Light,37,22,42,23,34,37,27,34);
                Shape(Mint,12,58,31,42,60,35,37,48);
                Star(19,16,9);
                Star(50,51,8,Sky);
                break;
            case 43: // Web
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int X(int d)=>32+sign*d;
                    Shape(Light,32,35,X(28),7,X(27),4,32,30);
                    Shape(Light,32,30,X(28),57,X(27),60,32,35);
                    foreach(int r in new[]{12,24})
                    {
                        Shape(Sky,32,32-r,X(r-4),36-r,X(r),32,X(r-4),28+r,32,32+r,
                            32,29+r,X(r-7),25+r,X(r-3),32,X(r-7),39-r,32,35-r);
                    }
                }
                Shape(Light,30,3,34,3,34,61,30,61);
                Shape(Light,3,30,61,30,61,34,3,34);
                Star(32,32,9);
                break;
            case 44: // Cloud of Daggers
                Ring(32,32,24,3,Violet);
                foreach(int blade in new[]{16,32,48})
                {
                    int y=blade==32?4:12;
                    Shape(Gold,blade-2,y,blade+2,y,blade+2,y+10,blade+7,y+10,
                        blade+7,y+14,blade-7,y+14,blade-7,y+10,blade-2,y+10);
                    Shape(Sky,blade-5,y+14,blade+5,y+14,blade+5,y+30,blade,y+44,blade-5,y+30);
                    Shape(Light,blade-5,y+14,blade,y+14,blade,y+44,blade-5,y+30);
                }
                Star(32,55,6,Gold);
                break;
            case 45: // Dimension Door
                Ring(32,25,20,5,Violet);
                Shape(Violet,12,25,17,25,17,53,47,53,47,25,52,25,52,58,12,58);
                Shape(Sky,17,23,36,11,36,48,17,54);
                Shape(Teal,20,25,33,17,33,46,20,50);
                Ring(29,34,3,3,Gold);
                Star(47,21,11);
                Shape(Light,37,53,47,53,61,60,24,60);
                break;
            case 46: // Black Tentacles
                Shape(Violet,4,56,13,45,4,28,9,17,19,14,12,24,24,39,24,56);
                Shape(Violet,34,56,43,34,56,28,53,17,61,24,60,34,51,42,49,56);
                Shape(Mint,17,57,28,36,21,20,26,7,40,4,48,12,46,22,39,24,43,14,
                    34,12,31,20,42,35,40,57);
                Shape(Ink,21,57,31,36,24,20,28,9,39,6,46,13,44,20,45,14,
                    39,9,32,10,28,20,39,36,37,57);
                Ring(33,48,3,3,Violet);
                Ring(34,39,2,2,Violet);
                break;
            case 47: // Cloudkill
                Ring(17,33,14,14,Teal);
                Ring(46,36,15,15,Teal);
                Ring(33,24,19,19,Mint);
                Shape(Mint,17,30,47,30,44,43,41,44,41,55,23,55,23,44,18,41);
                Ring(25,30,6,6,Ink);
                Ring(41,30,6,6,Ink);
                Shape(Ink,33,35,37,42,29,42);
                Shape(Ink,28,47,31,47,31,56,28,56);
                Shape(Ink,34,47,37,47,37,56,34,56);
                Ring(10,13,4,4,Mint);
                Ring(54,10,3,3,Teal);
                break;
            case 48: // Fog Cloud
                Ring(31,28,17,17,Sky);
                Ring(18,34,12,12,Light);
                Ring(45,33,13,13,Light);
                Shape(Teal,4,35,55,32,50,38,10,41);
                Shape(Sky,3,46,61,41,57,47,14,51);
                Shape(Light,20,55,50,51,42,56);
                break;
            case 49: // Summon Fey
                foreach(int d in new[]{1,-1}){
                    int X(int x)=>32+x*d;
                    Shape(Teal,32,38,X(13),14,X(28),9,X(23),30,X(8),39,X(24),42,X(19),54,X(5),49);
                    Shape(Mint,32,38,X(13),18,X(24),13,X(7),34);
                    Shape(Mint,32,38,X(20),44,X(18),50);
                }
                Star(32,35,18,Gold);
                Ring(32,15,6,6,Light);
                break;
            case 50: // Steel Wind Strike
                Ring(32,33,24,3,Sky);
                Shape(Light,9,48,41,13,59,4,49,23,17,55);
                Shape(Teal,14,53,58,6,46,23,19,54);
                Shape(Gold,5,34,31,57,28,61,2,38);
                Shape(Gold,11,46,18,52,8,61,2,56);
                Star(45,38,11);
                Star(22,15,8,Sky);
                break;
            case 51: // Hold Person
                Ring(32,13,7,7,Light);
                Shape(Gold,17,25,25,21,39,21,47,25,51,43,45,43,40,31,40,58,34,58,32,40,30,58,24,58,24,31,19,43,13,43);
                foreach(int y in new[]{27,39}){
                    Shape(Violet,5,y+3,32,y-4,59,y+3,32,y+9);
                    Shape(Ink,9,y+3,32,y,55,y+3,32,y+5);
                    Star(32,y+2,7,Sky);
                }
                break;
            case 52: // Mage Hand
                Shape(Sky,23,59,24,48,8,31,9,26,14,26,21,32,16,12,21,9,28,28,
                    27,5,33,4,35,27,40,8,46,10,42,30,51,18,56,22,47,42,40,49,43,59);
                Shape(Violet,23,59,24,48,16,39,32,47,46,39,40,49,43,59,33,54);
                Star(33,36,11);
                Star(10,15,6,Gold);
                Star(54,45,7,Gold);
                break;
            case 53: // Summon Elemental
                Shape(Bronze,15,27,32,21,49,27,45,45,32,57,19,45);
                Shape(Gold,19,13,30,5,43,9,46,22,37,32,24,29);
                Shape(Bronze,19,15,32,19,45,14,43,23,36,30,25,27);
                Shape(Mint,23,18,30,21,29,25,24,23);
                Shape(Mint,34,21,42,18,40,23,34,25);
                foreach(int side in new[]{-1,1}){
                    int x=32+side*22;
                    Shape(Bronze,x-8,27,x+3,22,x+8,29,x+7,45,x,51,x-8,46);
                    Shape(Gold,x-8,27,x+3,22,x+8,29,x-2,34);
                    Shape(Gold,x-8,38,x,41,x+7,37,x,46);
                }
                Star(32,41,10,Mint);
                break;
            case 54: // Arcane Gate
                Shape(Violet,4,54,4,21,15,8,26,21,26,54);
                Shape(Sky,38,54,38,21,49,8,60,21,60,54);
                foreach(int x in new[]{15,49}){
                    Shape(Ink,x-6,54,x-6,23,x,16,x+6,23,x+6,54);
                    Star(x,10,7,Gold);
                }
                Shape(Light,12,36,24,25,24,33,40,33,40,25,52,36,40,47,40,39,24,39,24,47);
                break;
            case 56: // Teleportation Circle
                Ring(32,32,30,3,Gold);
                Ring(32,32,23,2,Sky);
                Shape(Teal,32,8,53,44,11,44);
                Shape(Ink,32,14,48,41,16,41);
                Shape(Sky,32,56,11,20,53,20);
                Shape(Ink,32,50,16,23,48,23);
                Star(32,32,11);
                Star(32,6,6,Gold);
                Star(32,58,6,Gold);
                break;
            case 55: // Teleport
                Ring(17,46,13,4,Violet);
                Ring(47,18,13,4,Sky);
                Shape(Gold,9,54,29,28,32,32,49,13,37,38,33,35);
                Star(47,17,16);
                Star(17,45,8);
                Star(19,17,7,Sky);
                Star(47,47,8,Violet);
                break;
            case 57: // Alter Self: two faces in profile
                Shape(Violet,8,46,5,24,15,11,30,9,35,20,31,37,22,49,13,58);
                Shape(Mint,23,55,31,39,23,25,28,11,39,6,51,14,51,25,59,33,52,35,50,44,40,45,41,56);
                Shape(Ink,39,24,49,24,45,29);
                Star(20,25,13);
                break;
            case 58: // Gaseous Form
                Ring(24,29,13,13,Sky);
                Ring(37,22,14,14,Sky);
                Ring(48,31,10,10,Sky);
                Shape(Sky,2,40,21,29,48,31,52,40);
                Shape(Ink,13,34,32,27,46,34,33,32);
                Shape(Mint,11,46,56,44,37,50,14,50);
                Shape(Light,20,56,51,53,36,59);
                Star(34,21,11);
                break;
            case 59: // Polymorph: paw
            case 61: // True Polymorph: crowned paw
                int dy=i==61?5:0;
                if(i==61)Shape(Gold,12,5,25,12,32,2,39,12,52,5,47,19,17,19);
                Shape(i==61?Gold:Mint,10,45+dy,24,28+dy,40,28+dy,54,45+dy,49,54+dy,32,50+dy,15,54+dy);
                foreach(int x in new[]{11,24,40,53})
                    Ring(x,(x==11 || x==53?26:16)+dy,6,6,i==61?Gold:Mint);
                Star(32,40+dy,10,Ink);
                if(i==59)Star(32,10,8);
                break;
            case 60: // Shapechange: antlers and a masked face
                foreach(int side in new[]{-1,1}){
                    int X(int d)=>32+side*d;
                    Shape(Gold,X(7),30,X(26),20,X(29),5,X(22),16,X(15),17,X(16),4,X(10),16,X(10),22);
                    Shape(Mint,32,23,X(20),26,X(14),43,32,60);
                    Shape(Ink,X(4),39,X(15),30,X(11),40);
                }
                Star(32,22,11);
                Shape(Ink,26,48,38,48,32,55);
                break;
            case 65: // Summon Beast
                foreach(int side in new[]{-1,1}){
                    int X(int d)=>32+side*d;
                    Shape(Mint,32,16,X(10),19,X(24),5,X(21),26,X(28),39,X(17),36,X(20),46,32,58);
                    Shape(Teal,X(13),22,X(21),12,X(18),26);
                    Shape(Light,32,50,X(5),39,X(17),36,X(9),49,32,58);
                    Shape(Ink,X(3),35,X(6),29,X(19),26,X(12),35);
                    Shape(Gold,X(6),32,X(14),29,X(11),33);
                }
                Shape(Ink,25,47,39,47,32,55);
                break;
            case 66: // Summon Construct
                for(int k=0;k<8;k++){
                    float a=k*Mathf.PI/4;
                    int X(int r,int d)=>32+Mathf.RoundToInt(r*Mathf.Cos(a)-d*Mathf.Sin(a));
                    int Y(int r,int d)=>32+Mathf.RoundToInt(r*Mathf.Sin(a)+d*Mathf.Cos(a));
                    Shape(Gold,X(20,-6),Y(20,-6),X(29,-4),Y(29,-4),X(29,4),Y(29,4),X(20,6),Y(20,6));
                }
                Ring(32,32,24,24,Gold);
                Ring(32,32,19,19,Ink);
                Shape(Bronze,18,27,32,15,46,27,43,42,32,51,21,42);
                Shape(Gold,18,27,32,15,46,27,32,31);
                Shape(Ink,18,28,32,31,46,28,44,37,32,40,20,37);
                Shape(Light,21,30,32,33,43,30,40,35,32,37,24,35);
                break;
            case 67: // Summon Celestial
                Wings();
                Ring(32,16,12,12,Ink);
                Ring(32,16,11,4,Light);
                Shape(Ink,32,17,39,33,54,37,39,43,32,61,25,43,10,37,25,33);
                Shape(Light,32,22,36,35,48,37,36,41,32,56,28,41,16,37,28,35);
                break;
            case 68: // Summon Fiend
                foreach(int side in new[]{-1,1}){
                    int X(int d)=>32+side*d;
                    Shape(Gold,X(10),24,X(21),17,X(24),4,X(29),18,X(25),28,X(12),36);
                    Shape(Rose,32,25,X(13),15,X(18),32,X(25),29,X(16),42,32,59);
                    Shape(Ruby,32,27,X(13),15,X(9),29,32,37);
                    Shape(Ink,X(2),40,X(3),31,X(17),26,X(11),39);
                    Shape(Light,X(5),36,X(13),31,X(10),36);
                }
                Shape(Ink,22,41,32,45,42,41,32,53);
                Shape(Light,25,43,29,44,28,49);
                Shape(Light,39,43,35,44,36,49);
                break;
            case 70: // Thunderwave
                for(int r=0;r<3;r++){
                    int x=11+13*r;
                    Shape(r==2?Light:Sky,x,24-8*r,x+7,21-8*r,x+16,32,x+7,43+8*r,x,40+8*r,x+8,32);
                }
                Star(10,32,7);
                break;
            case 71: // Shatter
                Shape(Sky,9,24,25,6,28,23,19,33,25,55,11,43);
                Shape(Light,32,5,49,15,40,30,30,25,35,18);
                Shape(Mint,53,19,58,37,40,56,43,40);
                Shape(Gold,26,42,35,37,36,59);
                Star(31,32,13);
                break;
            case 72: // Fireball
                Shape(Flame,6,32,14,35,11,15,25,25,33,3,40,21,54,10,50,30,59,26,49,50,34,59,15,52);
                Ring(32,38,17,17,Gold);
                Shape(Light,17,40,27,43,34,20,38,38,48,34,38,50,26,51);
                Star(32,40,8);
                break;
            case 73: // Lightning Bolt
                Shape(Sky,35,5,55,5,34,27,51,24,13,60,25,35,10,39);
                Shape(Light,38,8,48,8,26,31,42,28,21,50,31,30,17,35);
                Star(48,42,7);
                Star(15,16,6);
                break;
            case 74: // Ice Storm
                for(int n=0;n<3;n++){
                    int x=16+n*16,y=n==1?5:14;
                    Shape(Sky,x,y,x+11,y+10,x-8,y+33,x-6,y+9);
                    Shape(Light,x,y,x+3,y+11,x-8,y+33);
                }
                Star(32,49,11);
                break;
            case 69: // Summon Aberration
                foreach(int side in new[]{-1,1}){
                    int X(int d)=>32+side*d;
                    Shape(Violet,X(8),32,X(19),29,X(28),43,X(24),54,X(16),51,X(22),49,X(21),43);
                    Shape(Sky,X(2),34,X(12),36,X(16),51,X(6),60,X(10),49);
                    Shape(Violet,X(8),19,X(16),6,X(25),9,X(17),12,X(16),23);
                }
                Shape(Ink,3,26,18,13,32,10,46,13,61,26,46,39,32,43,18,39);
                Shape(Light,9,26,23,16,41,16,55,26,41,36,23,36);
                Ring(32,26,11,11,Violet);
                Shape(Ink,32,15,38,26,32,37,26,26);
                Ring(36,22,3,3,Light);
                break;
            case 63: // Power Word Heal
                foreach(int side in new[]{-1,1}){
                    int X(int d)=>32+side*d;
                    Shape(Mint,X(22),11,X(30),24,X(30),39,X(22),52,X(25),32);
                }
                Shape(Mint,11,29,13,18,23,14,32,20,41,14,51,18,53,29,48,37,32,53,16,37);
                Shape(Ink,28,22,36,22,36,28,43,28,43,36,36,36,36,43,28,43,28,36,21,36,21,28,28,28);
                Shape(Light,30,24,34,24,34,30,41,30,41,34,34,34,34,41,30,41,30,34,23,34,23,30,30,30);
                break;
            case 64: // Power Word Stun
                foreach(int side in new[]{-1,1}){
                    int X(int d)=>32+side*d;
                    Shape(Violet,X(22),11,X(30),24,X(30),39,X(22),52,X(25),32);
                }
                Ring(32,32,19,3,Sky);
                Shape(Gold,33,7,45,7,35,27,47,27,23,57,29,36,18,36);
                Star(17,17,7);
                Star(47,47,7);
                break;
            case 62: // Power Word Kill: a skull and sound waves
                foreach(int side in new[]{-1,1}){
                    int X(int d)=>32+side*d;
                    Shape(Rose,X(23),12,X(30),24,X(30),39,X(23),51,X(25),32);
                }
                Ring(32,26,19,19,Light);
                Shape(Light,22,34,42,34,42,49,22,49);
                Shape(Ink,17,22,29,26,28,33,20,32);
                Shape(Ink,47,22,35,26,36,33,44,32);
                Shape(Ink,32,33,36,40,28,40);
                Shape(Rose,21,53,43,53,38,59,26,59);
                break;
            case 27: // Spiritual weapon
                Ring(39,24,20,3,Sky);
                Shape(Gold,5,53,36,22,43,29,12,60);
                Shape(Light,8,54,36,26,39,29,11,57);
                Shape(Sky,17,16,32,2,62,32,48,47);
                Shape(Light,17,16,32,2,36,6,22,21);
                Shape(Teal,24,23,38,9,56,27,42,41);
                Star(40,25,13);
                break;
        }
    }

    Color32[] Bevel()
    {
        // A fine bevel along the lit edge of each inset, with a deeper lower rim.
        var shaded=(Color32[])pixels.Clone();
        for(int row=1;row<N-1;row++)
        for(int col=1;col<N-1;col++)
        {
            int p=row*N+col;
            var c=pixels[p];
            if(c.a==0) continue;
            var light=pixels[p+N-1];
            var dark=pixels[p-N+1];
            if(light.a==0 || light.g+30<c.g)
                shaded[p]=new Color32((byte)((c.r*2+255)/3),(byte)((c.g*2+245)/3),(byte)((c.b*2+209)/3),c.a);
            else if(dark.a==0 || dark.g+30<c.g)
                shaded[p]=new Color32((byte)(c.r*3/4),(byte)(c.g*3/4),(byte)(c.b*3/4),c.a);
        }
        return shaded;
    }

    static Texture2D Texture(Color32[] shaded,int size)
    {
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        texture.SetPixels32(shaded);
        texture.Apply(true,true);
        return texture;
    }
}
