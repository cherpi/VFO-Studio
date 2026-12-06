using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace FT891Control;
public partial class MainWindow
{
    internal static readonly string[] LcdQueries080=["CO00","CO01","BP01","SH0","IS0","GT0","IF","RA0","PR0","ML0","KR","BI","AC","RI0","PR1","RI3","RI4"];
    private static readonly string[] demo080=["CO000001;","CO011480;","BP01160;","SH0114;","IS01+0120;","GT05;","IF000014250000+00201;","RA00;","PR00;","ML0001;","KR0;","BI0;","AC000;","RI00;","PR10;","RI30;","RI40;"];
    private readonly Dictionary<string,string> lcdFrames080=new();
    private CatSession? lcdSession080;
    private int lcdIndex080;
    private int? lcdPoRaw080;
    private static readonly Brush cyan080=B080(0x87,0xDB,0xF5),green080=B080(0xBC,0xE7,0x68),orange080=B080(0xF3,0x80,0x31),off080=B080(0x1B,0x23,0x27),dim080=B080(0x68,0x76,0x7B);
    private static Brush B080(byte r,byte g,byte b){var brush=new SolidColorBrush(Color.FromRgb(r,g,b));brush.Freeze();return brush;}
    private async Task ReadLcd080(CatSession link,Action<string> log)
    {
        if(!ReferenceEquals(link,lcdSession080)){lcdFrames080.Clear();lcdIndex080=0;lcdSession080=link;}
        if(link.IsDemo){for(int i=0;i<demo080.Length;i++)lcdFrames080[LcdQueries080[i]]=demo080[i];return;}
        string key=LcdQueries080[lcdIndex080];lcdIndex080=(lcdIndex080+1)%LcdQueries080.Length;
        var reply=await Task.Run(()=>link.ReadLcd080(key,log));
        if(!ReferenceEquals(link,session)||closePending)return;
        if(reply is null)lcdFrames080.Remove(key);else lcdFrames080[key]=reply;
    }
    private int? Cached080(Field f)=>ready&&readings.TryGetValue(f,out int v)?v:null;
    private string? Payload080(string key)=>ready&&session is not null&&ReferenceEquals(lcdSession080,session)&&lcdFrames080.TryGetValue(key,out var s)&&s.Length>key.Length+1?s[key.Length..^1]:null;
    private int? N080(string key,int len)=>Payload080(key) is string s&&s.Length==len&&int.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out int v)?v:null;
    private static bool? On080(int? v)=>v.HasValue?v.Value!=0:null;
    private static void Lamp080(TextBlock t,bool? on,Brush color)
    {
        t.Foreground=on==true?Brushes.Black:dim080;t.Opacity=on is null ? 0.55 : 1;
        if(t.Parent is Border b)b.Background=on==true?color:off080;
    }
    private sealed record Track080(Rectangle[] Bars,TextBlock Value);
    private Track080? signal080,po080;
    private Track080[]? dsp080;
    private static void Add080(Canvas c,UIElement e,double x,double y){Canvas.SetLeft(e,x);Canvas.SetTop(e,y);c.Children.Add(e);}
    private static TextBlock Text080(string s,Brush color,int size=11)=>new(){Text=s,Foreground=color,FontFamily=new FontFamily("Consolas"),FontSize=size,FontWeight=FontWeights.Bold};
    private static Track080 Make080(Canvas c,int n,double x,double y,double width,double height,double valueX)
    {
        var bars=new Rectangle[n];double step=width/n;
        for(int i=0;i<n;i++)Add080(c,bars[i]=new Rectangle{Width=step-1.6,Height=height,Fill=off080},x+i*step,y);
        var value=Text080("—",green080);Add080(c,value,valueX,0);return new(bars,value);
    }
    private void InitLcd080()
    {
        if(signal080 is not null)return;
        signal080=Make080(LcdS080,34,18,24,198,12,164);
        Add080(LcdS080,Text080("S",Brushes.White,15),0,0);
        foreach(var (x,s) in new (int,string)[]{(22,"1"),(44,"3"),(67,"5"),(91,"7"),(114,"9"),(138,"+20"),(173,"+40"),(201,"+60")})Add080(LcdS080,Text080(s,x>=139?orange080:Brushes.White,9),x,12);
        po080=Make080(LcdPo080,34,18,24,198,11,151);Add080(LcdPo080,Text080("PO",Brushes.White,13),0,0);
        foreach(var (x,s) in new (int,string)[]{(18,"0"),(65,"25"),(112,"50"),(161,"75"),(193,"100 W")})Add080(LcdPo080,Text080(s,Brushes.White,9),x,12);
        dsp080=new[]{LcdDsp0,LcdDsp1,LcdDsp2,LcdDsp3}.Select(c=>{Add080(c,new Border{Width=141,Height=15,BorderBrush=cyan080,BorderThickness=new Thickness(1)},0,1);return Make080(c,24,3,7,135,5,146);}).ToArray();
    }
    private static void Fill080(Track080 t,string value,Func<int,Brush> color)
    {for(int i=0;i<t.Bars.Length;i++)t.Bars[i].Fill=color(i);if(t.Value.Text!=value)t.Value.Text=value;}
    private static void Dsp080(Track080 t,int? value,int min,int max,bool width=false,string absent="—")
    {
        int p=value is int v?Math.Clamp((int)Math.Round((v-min)*23.0/(max-min)),0,23):-1;
        int half=p<0?0:Math.Max(1,(p+1)/2);
        Fill080(t,value is int hz?$"{(min<0&&hz>0?"+":"")}{hz} Hz":absent,i=>width?(i>=12-half&&i<12+half?green080:off080):i==p?(min<0?green080:orange080):off080);
    }
    private int? Width080(int? mode,int? nar)
    {
        var s=Payload080("SH0");
        if(s is not {Length:3}||s[0]!='1'||!int.TryParse(s.AsSpan(1),NumberStyles.None,CultureInfo.InvariantCulture,out int i)||nar is null)return null;
        int[]? table=(mode,nar!=0) switch{
            (1 or 2,true)=>[1500,200,400,600,850,1100,1350,1500,1650,1800],
            (1 or 2,false)=>[2400,0,0,0,0,0,0,0,0,1800,1950,2100,2200,2300,2400,2500,2600,2700,2800,2900,3000,3200],
            (3 or 7,true)=>[500,50,100,150,200,250,300,350,400,450,500],
            (6 or 8 or 9 or 12,true)=>[300,50,100,150,200,250,300,350,400,450,500],
            (3 or 7,false)=>[2400,0,0,0,0,0,0,0,0,0,500,800,1200,1400,1700,2000,2400,3000],
            (6 or 8 or 9 or 12,false)=>[500,0,0,0,0,0,0,0,0,0,500,800,1200,1400,1700,2000,2400,3000],_=>null};
        return table is not null&&i<table.Length&&table[i]>0?table[i]:null;
    }
    private void PaintLcd080()
    {
        InitLcd080();
        bool tx=ready&&txVisible&&!txStatusFailed,rx=ready&&!txVisible&&!txStatusFailed;
        int? raw=rx?Cached080(Catalog.Meter):null;
        int si=raw is int r?Math.Clamp(Array.FindLastIndex(MeterRaw,x=>x<=r),0,MeterScale.Length-1):0;
        int n=raw is int sr?(int)Math.Round(Interpolate(sr,[(0,0),(12,1),(40,5),(65,9),(95,13),(130,17),(172,22),(220,28),(255,34)])):0;
        Fill080(signal080!,raw.HasValue?MeterScale[si]:"—",i=>i<n?(i>=18?orange080:Brushes.White):off080);
        double? power=tx&&lcdPoRaw080 is int po?Interpolate(po,watts):null;
        int pn=power is double w?(int)Math.Round(Math.Clamp(w,0,100)*.34):0;
        Fill080(po080!,power is double v?(v>100?"≈ 100+ W":$"≈ {v:0} W"):"—",i=>i<pn?green080:off080);
        int? nb=Cached080(Catalog.Filters[0]),dnr=Cached080(Catalog.Filters[1]),dnf=Cached080(Catalog.Filters[2]),notch=Cached080(Catalog.Filters[3]),nar=Cached080(Catalog.Filters[4]);
        int? contour=N080("CO00",4),mode=Cached080(Catalog.Mode),agc=N080("GT0",1),att=N080("RA0",1),ipo=Cached080(Catalog.Rx.Single(f=>f.Prefix=="PA0"));
        Lamp080(LcdFlag0,On080(N080("PR0",1)),orange080);Lamp080(LcdFlag1,On080(N080("ML0",3)),orange080);
        Lamp080(LcdFlag2,On080(N080("KR",1)),orange080);Lamp080(LcdFlag3,On080(N080("BI",1)),orange080);
        Lamp080(LcdFlag4,On080(nb),green080);Lamp080(LcdFlag5,On080(nar),green080);
        Lamp080(LcdAux0,On080(N080("AC",3)),green080);Lamp080(LcdAux1,On080(N080("RI0",1)),orange080);
        Lamp080(LcdAux2,On080(N080("PR1",1)),orange080);Lamp080(LcdAux3,On080(N080("RI3",1)),orange080);Lamp080(LcdAux4,On080(N080("RI4",1)),orange080);
        LcdRf1.Text=att switch{0=>"OFF",1=>"ON",_=>"—"};LcdRf2.Text=nar switch{0=>"WIDE",1=>"NAR",_=>"—"};LcdRf3.Text=ipo switch{0=>"IPO",1=>"AMP",2=>"AMP 2",_=>"—"};
        LcdRf5.Text=agc switch{0=>"OFF",1=>"FAST",2=>"MID",3=>"SLOW",4=>"A-FAST",5=>"A-MID",6=>"A-SLOW",_=>"—"};
        int? width=Width080(mode,nar);var shift=Payload080("IS0");
        int? hz=shift is {Length:6}&&shift[0]=='1'&&int.TryParse(shift.AsSpan(1),NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int sh)&&Math.Abs(sh)<=1200?sh:null;
        Dsp080(dsp080![0],contour==1?N080("CO01",4):null,0,3200,absent:contour==0?"OFF":"—");
        Dsp080(dsp080[1],notch==1&&N080("BP01",3) is int nt?nt*10:null,0,3200,absent:notch==0?"OFF":"—");
        Dsp080(dsp080[2],width,0,3200,width:true,absent:Payload080("SH0")?.StartsWith("0",StringComparison.Ordinal)==true?"OFF":"—");
        Dsp080(dsp080[3],hz,-1200,1200,absent:shift?.StartsWith("0",StringComparison.Ordinal)==true?"OFF":"—");
        Lamp080(LcdDf0,contour==1||notch==1||width.HasValue||hz.HasValue?true:null,cyan080);Lamp080(LcdDf1,On080(dnr),green080);Lamp080(LcdDf2,On080(dnf),green080);
        Lamp080(LcdMode0,tx?true:rx?false:null,orange080);
        var modes=new[]{LcdMode1,LcdMode2,LcdMode3,LcdMode4,LcdMode5,LcdMode6,LcdMode7};
        int group=mode switch{1=>0,2=>1,3 or 7=>2,5 or 13=>3,4 or 11=>4,6 or 9=>5,8 or 12=>6,_=>-1};
        for(int i=0;i<modes.Length;i++)Lamp080(modes[i],group<0?null:i==group,cyan080);
        FaceTx063.Text=tx?"TX":rx?"RX":"—";FaceTx063.Foreground=tx?orange080:rx?green080:dim080;
        var clar=Regex.Match(Payload080("IF")??"",@"^[A-Z0-9]{3}[0-9]{9}([+-][0-9]{4})([01])");
        LcdClar080.Text=!clar.Success?"—":clar.Groups[2].Value=="0"?"OFF":$"{int.Parse(clar.Groups[1].Value,CultureInfo.InvariantCulture):+0;-0;0} Hz";
    }
}
