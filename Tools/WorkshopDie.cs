// Render with Windows PowerShell Add-Type, System.Drawing. All motion loops at 4 seconds.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;


public class WorkshopDie {
    static Graphics g;
    static double t;
    const double tau=2*Math.PI;
    static Color C(int rgb,double a=255){return Color.FromArgb((int)Math.Min(255,Math.Max(0,a)),Color.FromArgb(rgb));}
    static PointF P(double x,double y){return new PointF((float)x,(float)y);}
    static void Glow(double x,double y,double size,int col,double power){
        float r=(float)size;
        using(var p=new GraphicsPath()){
            p.AddEllipse((float)x-r,(float)y-r,2*r,2*r);
            using(var b=new PathGradientBrush(p)){
                b.CenterColor=C(col,power);b.SurroundColors=new[]{C(col,0)};
                g.FillPath(b,p);
            }
        }
    }
    static void Star(double x,double y,double k,int color){
        Glow(x,y,k*2.5,color,138);
        using(var b=new SolidBrush(C(0xffffec)))g.FillPolygon(b,new[]{P(x-k*.77,y),P(x-k*.15,y-k*.17),P(x,y-k),P(x+k*.15,y-k*.17),P(x+k*.77,y),P(x+k*.15,y+k*.17),P(x,y+k),P(x-k*.15,y+k*.17)});
    }
    static void Die(){
        double u=Math.Min(1,Math.Max(0,(t-.07)/.62));
        double a=u*u*(3-2*u)*tau, bounce=Math.Pow(Math.Sin(Math.PI*u),2);
        double x=267.5,y=96-1*bounce, r=18+8*bounce+1.3*Math.Sin(t*tau);
        Glow(x,y,r*2.6,0xff9400,165+60*Math.Cos(t*tau));
        var state=g.Save();g.TranslateTransform((float)x,(float)y);g.RotateTransform((float)(360*bounce*.13+360*a/tau));
        using(var b=new SolidBrush(C(0x341529)))g.FillEllipse(b,-16,-16,32,32);
        // Icosahedron oriented face-on, generated from a pair of staggered triangular rings.
        double h=.79465447,l=.18759247;
        var v=new PointF[12];var z=new double[12];
        for(int i=0;i<12;i++){
            double lat=new[]{h,l,-l,-h}[i/3], rad=Math.Sqrt(1-lat*lat);
            double angle=tau*(i%3)/3+(i/3==0||i/3==2?Math.PI/2:-Math.PI/2);
            double X=rad*Math.Cos(angle),Y=rad*Math.Sin(angle);
            double j=2*a,k=.65*Math.Sin(a);
            double Q=lat*Math.Cos(j)-X*Math.Sin(j);
            z[i]=Q*Math.Cos(k)+Y*Math.Sin(k);
            v[i]=P(r*(X*Math.Cos(j)+lat*Math.Sin(j)),r*(Y*Math.Cos(k)-Q*Math.Sin(k)));
        }
        Func<int,int,bool> edge=(i,j)=>Math.Abs(Math.Pow((v[i].X-v[j].X)/r,2)+Math.Pow((v[i].Y-v[j].Y)/r,2)+Math.Pow(z[i]-z[j],2)-1.105573)<.001;
        for(int i=0;i<12;i++)for(int j=i+1;j<12;j++)for(int m=j+1;m<12;m++){
            if(!edge(i,j)||!edge(i,m)||!edge(m,j)||z[i]+z[j]+z[m]<0)continue;
            var pts=new[]{v[i],v[j],v[m]};
            double light=(z[i]+z[j]+z[m])/3-(v[i].Y+v[j].Y+v[m].Y)/r*.23;
            using(var b=new SolidBrush(Color.FromArgb((int)(63+110*light),(int)(22+45*light),37)))g.FillPolygon(b,pts);
            using(var pen=new Pen(C(0xffcf52),1.25f)){pen.LineJoin=LineJoin.Round;g.DrawPolygon(pen,pts);}
        }
        g.Restore(state);
        if(bounce<.11){
            using(var font=new Font("Arial",14,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(C(0xfffadd,255*(1-bounce/.11))))
            using(var f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
                g.DrawString("20",font,b,P(x,y),f);
            }
        }
        if(t>.66){
            double d=(t-.66)/.34;
            Glow(x,y,56,0xffdf78,190*Math.Pow(1-d,3));
            using(var pen=new Pen(C(0xffe693,215*Math.Pow(1-d,3)),1.2f)){
                float R=(float)(18+69*d);g.DrawEllipse(pen,(float)x-R,(float)y-R,2*R,2*R);
            }
            for(int i=0;i<16;i++)Star(x+(26+61*d)*Math.Cos(i*2.4),y+(17+38*d)*Math.Sin(i*2.4),3.4*(1-d)+.03,0xffce45);
        }
    }
    static void Magic(){
        double a=t*tau;
        Glow(312,183,44+8*Math.Sin(a*4),0x00edff,138+49*Math.Cos(a*5));
        for(int k=0;k<3;k++){
            double end=a*2+tau*k/3;
            PointF last=P(0,0);
            for(int i=0;i<=68;i++){
                double s=i/68.0,b=end-2.9*(1-s),radius=63+10*Math.Sin(3*b+a);
                var pt=P(270+radius*Math.Cos(b),204+32*Math.Sin(b)-28*Math.Cos(b)+9*Math.Sin(2*b+a));
                int c=k==1?0xffba27:0x00edff;
                if(i>0 && !(pt.X>234&&pt.X<293&&pt.Y<198)){
                    using(var pen=new Pen(C(c,100*s),(float)(5*s+.1)))g.DrawLine(pen,last,pt);
                    using(var pen=new Pen(C(k==1?0xffef80:0xa2ffff,255*s),(float)(1.8*s+.1)))g.DrawLine(pen,last,pt);
                }
                last=pt;
                if(i==68 && !(pt.X>235 && pt.X<292 && pt.Y<196))Star(pt.X,pt.Y,6,c);
            }
        }
        for(int i=0;i<14;i++){
            double d=(t*3+i*.381966)%1;
            Star(312+Math.Sin(7*d+i*3)*d*21,190-66*d,3.8*Math.Sin(Math.PI*d)+.08,0x00eeff);
        }
        Glow(268,265,49,0xffb02c,81+32*Math.Sin(3*a));
        for(int i=0;i<64;i++){
            double d=(t*(1+i%2)+i*.618)%1;
            Star((i*107.35+i*i*5.37)%535+11*Math.Sin(a+2*i)+20*d,309-d*(44+i%9*9),(.9+i%4*.58)*Math.Sin(Math.PI*d)+.08,0xffaa10);
        }
    }
    public static void Render(string input,string dir){
        using(var img=Image.FromFile(input))
        for(int i=0;i<64;i++){
            t=i/64.0;
            using(var bm=new Bitmap(1605,903))
            using(g=Graphics.FromImage(bm)){
                g.ScaleTransform(3,3);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(img,-.25f,-.25f,535.5f,301.5f);
                Glow(475,90,40+10*Math.Sin(t*tau),0xffedac,63);
                for(int j=0;j<26;j++)Star(j%2==0?10+(j*19)%98:427+(j*31)%103,10+j*41%126,.15+3*Math.Pow(.5+.5*Math.Sin(t*tau*2+j),5),0xa4ddff);
                double u=(t+.07)%1;
                if(u<.55){
                    double x=614-401*u,y=23+225*u;
                    for(int j=1;j<=65;j++)using(var pen=new Pen(C(0x97e3ff,165*(1-j/65.0)),1.35f))g.DrawLine(pen,P(x+j-1,y-.56*(j-1)),P(x+j,y-.56*j));
                    Star(x,y,6*Math.Sin(Math.PI*u/.55),0x91ddff);
                }
                Die();Magic();
                double w=129+t*290;
                Glow(w,39,35,0xffce70,77*Math.Sin(t*Math.PI));
                Star(w,54,5*Math.Pow(Math.Sin(t*Math.PI),2)+.03,0xffc428);
                bm.Save(System.IO.Path.Combine(dir,"f"+i.ToString("000")+".png"));
            }
        }
    }
}
