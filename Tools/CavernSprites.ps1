# Regenerate the original 256 px cave props and tileable terrain with PowerShell 7 on Windows.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore
. "$PSScriptRoot/SpriteDrawing.ps1"
$root=Join-Path $PSScriptRoot '../Textures/Things/Guild'
New-Item -ItemType Directory -Force -Path $root | Out-Null
$outline=$false
function Write-CaveProp($name,[scriptblock]$draw){
    $visual=[Windows.Media.DrawingVisual]::new()
    $ctx=$visual.RenderOpen()
    Oval '580E101A' 127 195 106 34
    & $draw
    $ctx.Close()
    SaveSprite $visual 256 256 "$root/$name.png"
}
function Draw-IceShard($x,$y,$scale,$angle){
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    $ctx.PushTransform([Windows.Media.RotateTransform]::new($angle))
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new($scale,$scale))
    Shape 'B7FCFF/3186D1' 'M-29,-8 L-34,-128 L-5,-177 L26,-140 L35,-14 L7,7Z' '192944' 7
    Shape 'F5FFFF' 'M-34,-128 L-5,-177 L-11,-117Z'
    Shape '58C7FF/22469E' 'M12,-121 L26,-140 L35,-14 L7,7Z'
    Shape '3EA7DF/185090' 'M-34,-128 L-11,-117 L-4,-9 L-29,-8Z'
    Shape 'DAFFFF' 'M-11,-117 L12,-121 L-4,-43Z'
    Seam 'FCFFFF' 'M-26,-129 L-11,-119 L10,-122 L24,-139 M-10,-119 L-5,-64' 4
    $ctx.Pop();$ctx.Pop();$ctx.Pop()
}
Write-CaveProp 'IceSpire' {
    Draw-IceShard 130 189 .84 28
    Draw-IceShard 116 197 1 -4
    Draw-IceShard 96 203 .68 -35
    Draw-IceShard 156 210 .60 44
    Draw-IceShard 129 222 .50 10
    Draw-IceShard 79 218 .27 -54
    Shape 'FFFFFF' 'M84,42 L89,61 L102,66 L89,70 L84,88 L80,70 L67,66 L80,61Z'
}
function Draw-VenomCap($x,$y,$scale,$angle){
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    $ctx.PushTransform([Windows.Media.RotateTransform]::new($angle))
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new($scale,$scale))
    Shape 'DDFF64/66826B' 'M-14,-94 Q-4,-49 -29,-9 Q-15,6 22,-1 Q10,-48 17,-97 Z' '212237' 7
    Seam 'F4FFC4' 'M-3,-62 Q-3,-35 -13,-16' 5
    Shape 'A4CA40/354A4D' 'M-77,-99 Q-57,-43 73,-87 Q48,-135 -77,-99Z' '1B2030' 6
    Seam '525638' 'M-49,-89 L-29,-71 M-16,-90 L-10,-70 M12,-88 L10,-69 M39,-84 L25,-72' 4
    Shape 'DDFE44/329943' 'M-79,-98 C-73,-133 -36,-174 -5,-169 C31,-171 61,-136 77,-93 Q68,-78 43,-89 Q22,-99 -4,-93 Q-64,-80 -79,-98Z' '192538' 7
    Seam 'CCFF4F' 'M-71,-101 Q-63,-92 -9,-100 Q21,-107 45,-96 L68,-93' 5
    Oval 'FAFFD3' -22 -144 14 9
    Oval 'ECFFA2' -47 -120 7 6
    Oval 'E5FF69' 29 -126 9 7
    $ctx.Pop();$ctx.Pop();$ctx.Pop()
}
Write-CaveProp 'SporeCaps' {
    Oval '31492A' 133 193 90 25
    Draw-VenomCap 110 197 1 -6
    Draw-VenomCap 166 212 .73 17
    Draw-VenomCap 72 216 .51 -22
    Draw-VenomCap 134 223 .39 4
    Oval 'EBFB71' 187 62 6 6
    Oval 'CBF413' 207 48 3 3
    Oval 'F7FFBA' 56 39 4 4
}
Write-CaveProp 'SmokeVent' {
    Shape '57323A/201D29' 'M17,167 L52,133 L69,93 L104,81 L170,82 L193,129 L236,167 L214,209 L145,226 L56,212 L20,191Z' '181322' 8
    Shape 'FFBA21/E6340B' 'M25,171 L81,145 L80,111 L171,109 L185,150 L225,168 L175,188 L117,197 L47,186Z'
    Shape 'FFF570/F38312' 'M50,169 L82,154 L74,166 L117,159 L110,104 L148,123 L153,162 L184,173 L146,181 L93,182Z'
    Shape '83413B/322536' 'M44,144 L69,95 L95,106 L122,119 L107,132 L95,161 L79,146 L68,154Z M138,122 L168,87 L193,128 L204,155 L168,164 L152,141Z' '291822' 6
    Shape 'FF6621/FFDB50' 'M65,97 Q82,70 136,74 L171,85 L152,110 L108,116Z' '2E1824' 7
    Shape 'FFF576' 'M93,98 Q110,90 111,62 L124,80 Q147,64 147,42 Q158,75 137,99Z'
    Shape '705160/352437' 'M17,168 L43,157 L70,184 L104,200 L93,219 L41,204Z M138,210 L168,187 L204,176 L230,190 L208,211 L169,221Z' '201A29' 6
    Seam 'F38337' 'M47,156 L72,183 L98,196 M158,196 L187,184 L203,181 M96,116 L83,140 M160,117 L173,146' 5
    Oval 'FFAC28' 88 48 6 8
    Oval 'FF5822' 154 23 5 6
    Oval 'FFE58A' 178 55 3 5
}

# Periodic cells give the underground ice its facets and the clinker its
# glowing seams. Warp the same field into tendrils beneath the fungi.
Add-Type -TypeDefinition @'
using System;
public static class CavernGround {
    static double Seed(int x,int y,int extent,int channel) {
        uint q=(uint)(((x+extent)%extent)*479+(y+extent)%extent+channel*83517);
        q=(q^(q>>16))*0x7feb352d;
        q=(q^(q>>15))*0x846ca68b;
        return (q^(q>>16))/4294967296.0;
    }
    static double Mix(double a,double b,double weight)=>a+(b-a)*weight;
    static double Noise(double x,double y,int n){
        double u=x*n,v=y*n;
        int i=(int)Math.Floor(u),j=(int)Math.Floor(v);
        u-=i;v-=j;
        u=u*u*(3-2*u);v=v*v*(3-2*v);
        return Mix(Mix(Seed(i,j,n,1),Seed(i+1,j,n,1),u),
                   Mix(Seed(i,j+1,n,1),Seed(i+1,j+1,n,1),u),v);
    }
    static byte Tone(double value)=>(byte)Math.Max(0,Math.Min(255,value));
    public static byte[] Draw(int style,int size) {
        byte[] data=new byte[size*size*3];
        int n=style==0?5:style==1?11:7;
        for(int j=0,k=0;j<size;j++)for(int i=0;i<size;i++){
            double x=(double)i/size,y=(double)j/size;
            double warp=style==0?.025:style==1?.35:.12;
            double u=n*(x+warp*(Noise(x,y,6)-.5)+.012*(Noise(x,y,47)-.5));
            double v=n*(y+warp*(Noise(y,x,7)-.5)+.012*(Noise(y,x,41)-.5));
            double first=9,second=9,hue=0;
            for(int a=(int)Math.Floor(u)-1;a<=(int)Math.Floor(u)+1;a++)
            for(int b=(int)Math.Floor(v)-1;b<=(int)Math.Floor(v)+1;b++){
                double dx=a+.15+.7*Seed(a,b,n,2)-u,dy=b+.15+.7*Seed(a,b,n,3)-v;
                double d=Math.Sqrt(dx*dx+dy*dy);
                if(d<first){second=first;first=d;hue=Seed(a,b,n,4);}
                else if(d<second)second=d;
            }
            double edge=second-first;
            double t=.50*Noise(x,y,4)+.28*Noise(x,y,15)+.14*Noise(x,y,37)+.08*Noise(x,y,96);
            double grain=(Seed(i,j,size,1)-.5)*13;
            double r,g,bv;
            if(style==0){
                double glint=72*Math.Exp(-edge*45)+30*hue+grain;
                r=49+88*t+glint;g=114+96*t+glint;bv=160+72*t+glint;
            }else if(style==1){
                double thread=Math.Exp(-edge*13)*(15+53*t)+(first<.08?65:0);
                r=47+59*t+thread+grain;g=76+70*t+thread+grain;bv=41+31*t+grain;
            }else{
                double fire=Math.Exp(-edge*(8+20*t))*(.25+1.55*t);
                double coal=23*hue+17*t+grain;
                r=43+coal+213*fire;g=22+coal+84*fire*fire;bv=29+coal;
            }
            data[k++]=Tone(r);data[k++]=Tone(g);data[k++]=Tone(bv);
        }
        return data;
    }
}
'@
$ground=Join-Path $PSScriptRoot '../Textures/Terrain/Guild'
New-Item -ItemType Directory -Force -Path $ground | Out-Null
$n=256
foreach($name in 'Glacier','SporeBed','CinderCrust'){
    $style=@('Glacier','SporeBed','CinderCrust').IndexOf($name)
    $rgb=[CavernGround]::Draw($style,$n)
    $img=[Windows.Media.Imaging.BitmapSource]::Create($n,$n,96,96,[Windows.Media.PixelFormats]::Rgb24,$null,$rgb,$n*3)
    $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($img))
    $file=[IO.File]::Create("$ground/$name.png")
    try{$png.Save($file)}finally{$file.Dispose()}
}
