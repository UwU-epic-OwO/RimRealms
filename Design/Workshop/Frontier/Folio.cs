// Render original Workshop layouts from the shipping sprites and staged gameplay captures.
// Run Build-Gallery.ps1 from the repository root. No drawing libraries ship with Core.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
public class Folio {
 const string captures="Tests/Profile/Frontier/", book="Design/Workshop/Frontier/", tmp="Tests/Profile/WPBuild/";
 const string gold="F1BC66", ink="0A1423", light="FCEDCA", paper="D1DEE3", teal="89DACE";
 Bitmap page;
 Graphics g;
 bool zh;
 string T(string a,string b)=>zh?b:a;
 Color C(string hex,int a=255)=>Color.FromArgb(a,ColorTranslator.FromHtml("#"+hex));
 SolidBrush B(string hex,int a=255)=>new SolidBrush(C(hex,a));
 void Line(int x,int y,int r,int b,string color=gold,float width=2,int alpha=190){
    using var p=new Pen(C(color,alpha),width);g.DrawLine(p,x,y,r,b);
 }
 void Text(string str,int x,int y,int w,int h,int size,string col,bool title=false,bool mid=false){
    using var fam=new FontFamily(zh?(title?"SimSun":"Microsoft YaHei"):(title?"Georgia":"Bahnschrift"));
    var style=title?FontStyle.Bold:FontStyle.Regular;
    using var format=new StringFormat{Alignment=mid?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
    using var brush=B(col);
    using var f=new Font(fam,size,style,GraphicsUnit.Pixel);
    float scale=Math.Min(1,(w-4)/g.MeasureString(str,f,int.MaxValue,format).Width);
    using var final=new Font(fam,size*scale,style,GraphicsUnit.Pixel);
    g.DrawString(str,final,brush,new RectangleF(x,y,w,h),format);
 }
 void Star(int x,int y,int radius){
    int h=radius/4;
    g.FillPolygon(B(gold),new[]{new Point(x,y-radius),new Point(x+h,y-h),new Point(x+radius,y),new Point(x+h,y+h),new Point(x,y+radius),new Point(x-h,y+h),new Point(x-radius,y),new Point(x-h,y-h)});
 }
 void Start(string tag,string title,string sub,bool forest=false){
    page=new Bitmap(1600,900);
    g=Graphics.FromImage(page);g.SmoothingMode=SmoothingMode.AntiAlias;
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    var rect=new Rectangle(0,0,1600,900);
    using var sky=new LinearGradientBrush(rect,C("080F20"),C(forest?"204F53":"203E5A"),65f);
    g.FillRectangle(sky,rect);
    var rnd=new Random(17);
    for(int i=0;i<430;i++){
        int n=rnd.Next(1,4);using var star=B(light,rnd.Next(25,155));g.FillEllipse(star,rnd.Next(1600),rnd.Next(850),n,n);
    }
    for(int i=0;i<3;i++){
        int y=620+i*85;
        var pts=new Point[35];pts[33]=new Point(1600,900);pts[34]=new Point(0,900);
        for(int x=0;x<33;x++)pts[x]=new Point(x*50,y+rnd.Next(-50,45)+(int)(50*Math.Sin(x*.51+i*2)));
        g.FillPolygon(B(i==2?"081421":"11273B",100+i*59),pts);
    }
    using var edge=new Pen(C(gold,155),2);
    g.DrawRectangle(edge,26,26,1548,848);
    foreach(int x in new[]{26,1574})foreach(int y in new[]{26,874})Star(x,y,14);
    Text("R I M R E A L M S     /     "+tag,72,51,1390,44,25,gold);
    Text(title,68,93,1460,98,73,light,true);
    Text(sub,73,192,1440,50,32,paper);
    Line(74,265,1508,265,gold,1,150);Star(1518,265,10);
 }
 void Save(string id,bool frame=false){
    var filename=frame?tmp+id+".png":book+(zh?"Gallery-ZH/":"Gallery/")+id+".jpg";
    if(frame)page.Save(filename,ImageFormat.Png);
    else{
        using var enc=new EncoderParameters(1);
        enc.Param[0]=new EncoderParameter(Encoder.Quality,93L);
        page.Save(filename,Array.Find(ImageCodecInfo.GetImageEncoders(),x=>x.MimeType=="image/jpeg"),enc);
    }
    if(!frame)page.Save(tmp+(zh?"zh":"en")+id+".png",ImageFormat.Png);
    g.Dispose();page.Dispose();
 }
 void Badge(int cx,int cy,int r,string color){
    for(int i=9;i>0;i--)g.FillEllipse(B(color,6),cx-r-i*4,cy-r-i*4,r*2+i*8,r*2+i*8);
    g.FillEllipse(B("0A1729",199),cx-r,cy-r,r*2,r*2);
    using var ring=new Pen(C(color,185),2);
    g.DrawEllipse(ring,cx-r,cy-r,r*2,r*2);Star(cx,cy-r,8);
 }
 void Sprite(string id,int x,int y,int size,string dir="south"){
    string path=id=="skywyrm"?"Textures/Things/RimRealms/Spirits/":"Bestiary/Textures/Things/RimRealms/Bestiary/";
    using var img=new Bitmap(path+id+(id=="Chest"?"":"_"+dir)+".png");
    g.DrawImage(img,x-size/2,y-size/2,size,size);
 }
 void Photo(string id,int x,int y,int width,int height,int sx,int sy,int sw,int sh){
    using var src=new Bitmap(id=="Lightning"?"Design/Workshop/Gallery/01-Lightning.jpg":captures+id+".png");
    g.DrawImage(src,new Rectangle(x,y,width,height),sx,sy,sw,sh,GraphicsUnit.Pixel);
    using var pen=new Pen(C(gold,186),2);
    g.DrawRectangle(pen,x,y,width,height);
 }
 void Beasts(int turn){
    Start(T("FIELD NOTES     /     BESTIARY","野外手记     /     怪物图鉴"),T("Eight reasons to scout ahead","先派斥候探路的八个理由"),T("Look for tracks in the Bestiary. A treasure chest might be watching you.","在怪物图鉴里查找栖息地。小心，有只宝箱也在盯着你。"),true);
    var ids=new[]{"Owlbear","WinterWolf","Basilisk","DisplacerBeast","Hydra","Troll","GelatinousCube","Mimic"};
    var names=zh?new[]{"枭熊","冬狼","蛇蜥","移位兽","多头蛇","巨魔","凝胶怪","拟形怪"}:new[]{"Owlbear","Winter wolf","Basilisk","Displacer beast","Hydra","Troll","Gelatinous cube","Mimic"};
    for(int i=0;i<8;i++){
        int x=239+i%4*374,y=397+i/4*278;
        Badge(x,y,97,i%3==0?gold:teal);
        bool shut=i==7 && turn==1;
        Sprite(shut?"Chest":ids[i],x,y,i==4?262:216,turn==2?"east":"south");
        Text(shut?T("Treasure?","宝箱？"):names[i],x-170,y+104,340,53,34,light,true,true);
    }
    Save(turn==0?"03-Bestiary":(zh?"zh":"en")+"beast"+turn,turn!=0);
 }
 void Face(Bitmap atlas,int i,int x,int y,float scale=1f){
    int w=(int)(262*scale);
    int shift=i<6?(int)(scale*12):0;
    var dest=new Rectangle(x-w/2,y-w/2+shift,w,w-shift);
    using var matte=new ImageAttributes();
    matte.SetColorKey(Color.FromArgb(55,65,76),Color.FromArgb(57,67,78));
    var state=g.Save();
    if(i==5)g.ExcludeClip(new Rectangle(x+(int)(64*scale),y-w/2,(int)(71*scale),(int)(34*scale)));
    g.DrawImage(atlas,dest,15+265*(i%6),(i<6?156:471),262,(i<6?250:262),GraphicsUnit.Pixel,matte);
    g.Restore(state);
 }
 void People(int phase){
    Start(T("FAMILY ALBUM     /     BIOTECH","家族相册     /     生物科技"),T("Who steps out of the pod?","走出空投舱的会是谁？"),T("A Baseliner and eleven inheritable xenotypes. Portraits use [NL] Facial Animation and UNAGI.","基准人与十一种可遗传异种。肖像使用了 [NL] Facial Animation 和 UNAGI。"));
    var names=zh?new[]{"基准人","精灵","矮人","半身人","侏儒","兽人","地精","狗头人","龙裔","提夫林","阿斯莫","歌利亚"}:new[]{"Baseliner","Elf","Dwarf","Halfling","Gnome","Orc","Goblin","Kobold","Dragonborn","Tiefling","Aasimar","Goliath"};
    using var atlas=new Bitmap(captures+"WPCast/Faces"+phase+".png");
    for(int i=0;i<12;i++){
        int x=193+i%6*243,y=400+i/6*272;
        Badge(x,y,96,i<6?gold:teal);
        Face(atlas,i,x,y,.82f);
        Line(x-92,y+107,x+92,y+107);
        Text(names[i],x-120,y+110,240,54,29,light,true,true);
    }
    Save(phase==32?"02-Lineages":(zh?"zh":"en")+"face"+phase,phase!=32);
 }
 void Sites(){
    Start(T("GUILD CONTRACTS     /     PORTAL TRAVEL","公会委托     /     传送门出行"),T("Choose your next fight","挑一场硬仗"),T("Read the briefing at the notice board. Take the portal beside it. Bring a survivor home.","在公告板查看敌情，从旁边的传送门出发。记得带幸存者回来。"),true);
    string[] names=zh?new[]{"巨魔过路费","会吃人的金库","双哨火线"}:new[]{"Bridge Toll","The Hungry Vault","Two Gunposts"};
    string[] hints=zh?new[]{"别让伤口长好。带上火或强酸。","三只宝箱，只有两只是真的。","先找掩体，再接近射手。"}:new[]{"Bring fire or acid for the troll.","Two chests hold loot. One bites.","Find cover before closing in."};
    var scenes=zh?new[]{"WPZBridge","WPVaultB","WPZGun"}:new[]{"WPBridgeB","WPEVault","WPGun"};
    for(int i=0;i<3;i++){
        int x=75+i*493;
        Photo(scenes[i]+"/formation",x,306,462,375,i==1?445:436,171,782,635);
        Text(names[i],x,702,461,65,43,light,true);
        Text(hints[i],x,770,461,43,27,teal);
    }
    Save("04-Contracts");
 }
 void Hero(){
    Start(T("DUNGEONS & DROP PODS","地下城与空投舱"),"RimRealms",T("Build a party. Take a contract. Try to get everyone back alive.","集结队伍，接下委托。争取让每个人都活着回来。"));
    Photo("Lightning",75,305,1450,461,0,94,1920,610);
    Text(T("13 CLASSES      /      20 LEVELS      /      364 SPELLS","13 个职业      /      20 级成长      /      364 项法术"),60,781,1480,68,33,gold,false,true);
    Save("01-Party");
 }
 void Ranks(){
    Start(T("FIELD NOTES     /     SKYWYRMS","野外手记     /     天穹龙"),T("Watch the wings","留意它的双翼"),T("A cornered skywyrm can sweep its tail, beat its wings and take flight.","围住天穹龙时，小心它扫尾、振翅，把人击退后飞离。"));
    Photo("WPBeast/ranks",72,300,900,526,266,100,1260,737);
    Text(T("From left to right","从左到右"),1030,326,510,72,41,light,true);
    Text(T("Ordinary   /   Elite   /   Boss","普通   /   精英   /   首领"),1030,412,495,48,33,gold);
    Line(1030,502,1500,502);
    Text(T("After taming","驯服之后"),1030,543,485,70,41,light,true);
    Text(T("Guard unlocks drafting.","守卫训练解锁征召。"),1030,629,488,50,32,paper);
    Text(T("Adults can fly outdoors.","成年后可在露天飞行。"),1030,687,488,50,32,paper);
    Text(T("Attack unlocks breath.","攻击训练解锁吐息。"),1030,745,488,50,32,paper);
    Save("05-Skywyrms");
 }
 void Feats(){
    Start(T("CHARACTER SHEET     /     FEATS","角色卡     /     专长"),T("A fighter with a plan","为战士挑选专长"),T("Filter your choices and preview a feat before committing.","按用途筛选，查看专长效果，再确认选择。"));
    Photo((zh?"WPfeatZH":"WPfeat")+"/Filter",364,290,870,557,256,14,1408,902);
    Sprite("Owlbear",193,579,272);
    Sprite("DisplacerBeast",1404,579,272);
    Save("06-Feats");
 }
 void Cover(int phase){
    Start("","","");
    using var dusk=new LinearGradientBrush(new Rectangle(0,0,1600,900),C("081326"),C("375772"),90f);
    g.FillRectangle(dusk,0,0,1600,900);
    var rnd=new Random(700);
    for(int i=0;i<760;i++){
        int n=rnd.Next(1,4);using var dot=B(light,rnd.Next(45,205));g.FillEllipse(dot,rnd.Next(1600),rnd.Next(780),n,n);
    }
    for(int j=0;j<3;j++){
        int x=145+j*654,y=387-j*75;
        for(int k=1;k<150;k++)Line(x+k,y-k/2,x+k+1,y-k/2,light,2,152-k);
        Star(x,y,10);
    }
    for(int a=0;a<3;a++){
        int y=575+a*84;
        var pts=new Point[43];pts[41]=new Point(1600,900);pts[42]=new Point(0,900);
        for(int j=0;j<=40;j++)pts[j]=new Point(j*40,y+rnd.Next(-30,30)+(int)(62*Math.Cos(.46*j+a)));
        g.FillPolygon(B(new[]{"294359","142E42","08192A"}[a]),pts);
    }
    for(int i=0;i<110;i++){
        int x=rnd.Next(1600),h=rnd.Next(80,209);
        for(int k=0;k<4;k++){
            int y=787-h+k*h/6,rad=h*(3+k)/20;
            g.FillPolygon(B("08192A"),new[]{new Point(x,y),new Point(x-rad,y+h/2),new Point(x+rad,y+h/2)});
        }
    }
    g.FillRectangle(B("071525"),0,740,1600,160);
    using var ring=new Pen(C(gold,144),2);
    g.DrawRectangle(ring,27,27,1546,846);
    Line(340,94,551,94);Line(1049,94,1260,94);Star(550,94,10);Star(1050,94,10);
    Text("D U N G E O N S   &   D R O P   P O D S",500,58,600,74,24,gold,false,true);
    Text("RimRealms",70,117,1460,202,163,light,true,true);
    Text(T("Your colony is an adventuring party.","让整个殖民地成为你的冒险队。"),70,318,1460,74,46,light,false,true);
    using var faces=new Bitmap(captures+"WPCast/Faces"+phase+".png");
    var party=new[]{5,4,1,8,2,9,6};
    for(int i=0;i<7;i++){
      int x=800+(i-3)*197;
      float scale=i==3?1.26f:1.02f;
      Face(faces,party[i],x,740-(int)(scale*262)/2,scale);
    }
    Line(118,740,1482,740);Star(118,740,10);Star(1482,740,10);
    Text(T("13 CLASSES       /       20 LEVELS       /       364 SPELLS","13 个职业       /       20 级成长       /       364 项法术"),70,762,1460,82,38,gold,false,true);
    Save(phase==32?"00-Frontier":(zh?"zh":"en")+"cover"+phase,phase!=32);
 }
 void Vault(){
    Start(T("GUILD CONTRACTS     /     THE HUNGRY VAULT","公会委托     /     会吃人的金库"),T("Who opens the chest?","谁来开箱？"),T("Clearing the guards is the easy part.","解决守卫只是第一步。"),true);
    Photo((zh?"WPVaultB":"WPEVault")+"/formation",75,310,800,507,334,165,988,626);
    Sprite("Chest",1060,511,260);
    Star(1205,517,12);
    Sprite("Mimic",1360,511,280);
    Text(T("A chest or a mimic?","宝箱，还是拟形怪？"),908,674,644,59,42,light,true,true);
    Text(T("Decide who takes the risk.","派谁去冒这个险，由你决定。"),905,743,650,60,30,teal,false,true);
    Save("07-Mimic");
 }
 public static void Main(){
    Directory.CreateDirectory(tmp);
    foreach(bool z in new[]{false,true}){
      var f=new Folio{zh=z};
      foreach(int p in new[]{32,45,18})f.Cover(p);f.Vault();f.Hero();f.Sites();f.Ranks();f.Feats();
      for(int i=0;i<3;i++)f.Beasts(i);
      foreach(int p in new[]{32,18,45})f.People(p);
    }
 }
}
