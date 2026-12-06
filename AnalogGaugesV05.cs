using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace FT891Control;
public partial class MainWindow
{
    private readonly Dictionary<int,Button> modeKeys=new();
    private static readonly Field RfOut=new("RM5","Sortie RF",3,0,255,0), Ros=new("RM6","SWR",3,0,255,0), Alc=new("RM4","ALC",3,0,255,0);
    internal static IEnumerable<Field> TxMeterFields=>new[]{RfOut,Ros,Alc};
    // Hamlib ft891.h: estimate derived from the FT-991 table, not a factory measurement.
    private static readonly (double X,double Y)[] watts=[(0,0),(10,.8),(50,8),(100,26),(150,54),(200,92),(250,140)];
    private static readonly (double X,double Y)[] swrScale=[(1,0),(1.5,.20),(2,.39),(3,.64),(5,.87),(5.01,1)];
    private static readonly (double X,double Y)[] swrCurve=[(0,1.0),(26,1.2),(52,1.5),(89,2.0),(126,3.0),(173,4.0),(236,5.0),(255,10.0)];
    private readonly Dial rx=new("S-mètre · RX",[(.04,"S1"),(.22,"3"),(.36,"5"),(.49,"7"),(.63,"S9"),(.77,"+20"),(.89,"+40"),(1,"+60")],.78,.91);
    private readonly Dial rf=new("Puissance de sortie · W estimés",[(0,"0"),(.1,"10"),(.25,"25"),(.5,"50"),(.75,"75"),(1,"100")],.83,.93);
    private readonly Dial swr=new("SWR / ROS",[(0,"1"),(.20,"1,5"),(.39,"2"),(.64,"3"),(.87,"5"),(1,"5+")],.39,.64);
    private readonly Dial alc=new("ALC · niveau relatif",[],.65,.80);
    private bool txVisible, txStatusFailed;
    private void RefreshDialLanguage017()
    {
        Dial.English=english071;
        foreach(var dial in new[]{rx,rf,swr,alc})dial.RefreshLanguage();
    }
    private void InitAnalogPanel()
    {
        foreach(var (code,name) in Catalog.Modes)
        {
            var button=new Button{Content=name,Padding=new Thickness(9,5,9,5),Margin=new Thickness(0,0,5,5)};
            button.Click+=async (_,_)=>await SelectMode051(code);
            modeKeys.Add(code,button);ModeButtons.Children.Add(button);
        }
        ModeButtons.Columns=Math.Max(6,(Catalog.Modes.Length+1)/2);ModeButtons.Rows=2;   // 12 modes : 6×2 ; 13-14 modes : 7×2
        foreach(var dial in new[]{rx,rf,swr,alc}) AllDials.Children.Add(dial);
        ClearTx();
        InitPower051();
    }
    private void SyncMode()
    {
        int selected=readings.GetValueOrDefault(Catalog.Mode,-1);
        if(pending051 is {} pending && pending.Mode!=selected)CancelPending051();
        foreach(var (code,button) in modeKeys)
        {
            Brush color=code==selected?Brushes.SteelBlue:Brushes.DarkSlateGray;
            if(!ReferenceEquals(button.Background,color))button.Background=color;
            var weight=code==selected?FontWeights.Bold:FontWeights.Normal;
            if(button.FontWeight!=weight)button.FontWeight=weight;
            var label=code==selected?button.Content+" · actif":button.Content.ToString();
            if(System.Windows.Automation.AutomationProperties.GetName(button)!=label)
                System.Windows.Automation.AutomationProperties.SetName(button,label);
        }
    }
    private void PaintSUnits()
    {
        if(txVisible){rx.Set(null,"En veille · TX");return;}
        if(!readings.TryGetValue(Catalog.Meter,out int raw)){rx.Set(null,"—");return;}
        int index=Math.Clamp(Array.FindLastIndex(MeterRaw,x=>x<=raw),0,MeterScale.Length-1);
        (double,double)[] points=[(0,0),(MeterRaw[1],.04),(MeterRaw[3],.22),(MeterRaw[5],.36),(MeterRaw[7],.49),
           (MeterRaw[9],.63),(MeterRaw[11],.77),(MeterRaw[13],.89),(MeterRaw[15],1)];
        rx.Set(Interpolate(raw,points),MeterScale[index],$"CAT {raw}/255 · échelle indicative");
    }
    private async Task<bool> ReadAnalogPanel(CatSession link,List<string> log)
    {
        if(link.IsDemo)return false;
        int state;
        try{state=await Task.Run(()=>link.Read(Catalog.Tx,log.Add));txStatusFailed=false;}
        catch(Exception ex){if(!txStatusFailed)AppendBatch(new[]{"Détection RX/TX : "+ex.Message});txStatusFailed=true;ShowTx(false);return false;}
        ShowTx(state!=0);
        if(state==0)return false;
        async Task<int?> Sample(Field field)
        {
            if(busy||closePending)return null;
            try{return await Task.Run(()=>link.Read(field,log.Add));}catch(Exception){return null;}
        }
        int? w=await Sample(RfOut), s=await Sample(Ros), a=await Sample(Alc);
        if(busy||closePending)return true;
        try{if(await Task.Run(()=>link.Read(Catalog.Tx,log.Add))==0){ShowTx(false);return false;}}
        catch(Exception){ClearTx();return true;}
        lcdPoRaw080=w;
        if(w is int rawW)
        {
            double estimate=Interpolate(rawW,watts);
            rf.Set(Math.Clamp(estimate/100,0,1),estimate>100?"≈ 100+ W":$"≈ {estimate:0} W",$"RM5 : {rawW}/255 · estimation non étalonnée");
        }
        else rf.Set(null,"Non lu");
        if(s is int rawS && w is >0)
        {
            double ratio=Interpolate(rawS,swrCurve);
            swr.Set(Interpolate(ratio,swrScale),ratio>5?"5+":$"≈ {ratio:0.0}:1",$"RM6 : {rawS}/255 · table communautaire");
        }
        else swr.Set(null,w is 0?"Sans RF détectée":"Non lu");
        if(a is int rawA)alc.Set(rawA/255.0,"",$"RM4 : {rawA}/255 · relatif, sans unité");else alc.Set(null,"Non lu");
        return true;
    }
    private void ShowTx(bool tx)
    {
        if(txVisible!=tx){txVisible=tx;ClearTx();} else if(txStatusFailed)ClearTx();
        if(tx) { if(pending051 is not null)CancelPending051(); rx.Set(null,"En veille · TX"); }
        else PaintSUnits();
        PowerSlider.IsEnabled=ready&&!busy&&!closePending&&(!tx||session is {IsDemo:true})&&readings.ContainsKey(Power)&&readings.ContainsKey(Catalog.Mode);
        ModeButtons.IsEnabled=ready&&!busy&&!closePending&&(!tx||session is {IsDemo:true});
        ShowText(GaugeTitle,tx?"Émission · TX":txStatusFailed?"État RX / TX indisponible":"Réception · RX");
        var interval=TimeSpan.FromMilliseconds(tx?300:650);
        if(timer.Interval!=interval)timer.Interval=interval;
    }
    private void ClearTx()
    {
        lcdPoRaw080=null;
        string state=txStatusFailed?"État TX non lu":txVisible?"En attente de mesure":"En veille · RX";
        rf.Set(null,state);swr.Set(null,state);alc.Set(null,state);
    }
    private static double Interpolate(double v,(double X,double Y)[] table)
    {
        if(v<=table[0].X)return table[0].Y;
        for(int i=1;i<table.Length;i++)if(v<=table[i].X)
            return table[i-1].Y+(v-table[i-1].X)/(table[i].X-table[i-1].X)*(table[i].Y-table[i-1].Y);
        return table[^1].Y;
    }
    private void PreviewGauges_Click(object sender,RoutedEventArgs e)
    {
        if(session is not {IsDemo:true})return;
        ShowTx(!txVisible);ShowText(GaugeTitle,txVisible?"Émission · aperçu sans mesure":"Réception · démo");
    }
}
internal sealed class Dial:FrameworkElement
{
    // Langue d'affichage (positionnée par MainWindow) : titre, "VEILLE", légendes et info-bulles suivent la langue choisie.
    internal static bool English;
    private static readonly (string Fr,string En)[] Phrases=
    {
        ("échelle indicative","indicative scale"),
        ("estimation non étalonnée","uncalibrated estimate"),
        ("table communautaire","community table"),
        ("relatif, sans unité","relative, unitless"),
        ("Sans RF détectée","No RF detected"),
        ("État TX non lu","TX state not read"),
        ("En attente de mesure","Waiting for measurement"),
        ("Non lu","Not read")
    };
    internal static string Tr(string text)
    {
        if(!English)return text;
        foreach(var (fr,en) in Phrases)text=text.Replace(fr,en,StringComparison.Ordinal);
        return text;
    }
    private string? rawHint;
    public void RefreshLanguage(){ToolTip=rawHint is null?null:Tr(rawHint);InvalidateVisual();}
    private readonly string title;
    private readonly (double Pos,string Label)[] marks;
    private readonly double warn,red;
    private double? needle;
    private string caption="—";
    public Dial(string title,(double Pos,string Label)[] marks,double warn,double red)
    {this.title=title;this.marks=marks;this.warn=warn;this.red=red;Height=112;Margin=new Thickness(0,2,0,4);}
    public void Set(double? pos,string value,string? hint=null)
    {
        rawHint=hint;
        string? shownHint=hint is null?null:Tr(hint);
        if(!Equals(ToolTip,shownHint))ToolTip=shownHint;
        if(needle==pos&&caption==value)return;needle=pos;caption=value;InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if(ActualWidth<20||ActualHeight<20)return;
        double scale=Math.Min(ActualWidth/365,ActualHeight/185);
        dc.PushTransform(new TranslateTransform((ActualWidth-365*scale)/2,(ActualHeight-185*scale)/2));
        dc.PushTransform(new ScaleTransform(scale,scale));
        var face=new RadialGradientBrush(Color.FromRgb(25,31,34),Color.FromRgb(4,7,8))
        { Center=new Point(.5,.63),GradientOrigin=new Point(.5,.57),RadiusX=.76,RadiusY=.68 };
        dc.DrawRoundedRectangle(Brushes.Black,new Pen(Brushes.DarkSlateGray,1),new Rect(0,0,364,184),5,5);
        dc.DrawRoundedRectangle(face,new Pen(Brushes.DimGray,.8),new Rect(4,4,356,176),4,4);
        bool receive=title.StartsWith("S-mètre",StringComparison.Ordinal);
        bool power=title.StartsWith("Puissance",StringComparison.Ordinal);
        bool isAlc=title.StartsWith("ALC",StringComparison.Ordinal);
        string name=receive?"SIGNAL RX":power?(English?"RF POWER (W)":"PUISSANCE RF (W)"):isAlc?"ALC":(English?"SWR":"SWR / ROS");
        var silver=new SolidColorBrush(Color.FromRgb(197,208,218));
        var cyan=new SolidColorBrush(Color.FromRgb(115,228,250));
        var green=new SolidColorBrush(Color.FromRgb(64,241,97));
        var yellow=new SolidColorBrush(Color.FromRgb(255,230,80));
        var redInk=new SolidColorBrush(Color.FromRgb(255,58,50));
        void Write(string text,double x,double y,double size,Brush ink,FontWeight weight)
        {
            var label=new FormattedText(text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,weight,FontStretches.Normal),size,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(label,new Point(x-label.Width/2,y));
        }
        static Point At063(double x) => new(35+295*x,102-36*(4*x*(1-x)));
        Write(name,182,10,17,silver,FontWeights.Bold);
        for(int i=0;i<80;i++)
        {
            double x=i/80.0;
            Brush color=isAlc?(x>=.5?redInk:cyan):x>=red?redInk:x>=warn?yellow:green;
            var p=At063(x);var q=At063((i+1)/80.0);
            dc.DrawLine(new Pen(color,5.4){StartLineCap=PenLineCap.Flat,EndLineCap=PenLineCap.Flat},p,q);
        }
        foreach(var (x,mark) in marks)
        {
            var p=At063(x);dc.DrawLine(new Pen(silver,1),new Point(p.X,p.Y-8),new Point(p.X,p.Y+10));
            Write(English?mark.Replace(',','.'):mark,p.X,p.Y-29,14,silver,FontWeights.SemiBold);
        }
        dc.DrawLine(new Pen(Brushes.DarkSlateGray,.75),new Point(53,139),new Point(315,139));
        if(needle.HasValue||!receive)
        {
            double t=Math.Clamp(needle??0,0,1);Point tip=At063(t);
            dc.DrawLine(new Pen(redInk,3.8){StartLineCap=PenLineCap.Round},new Point(tip.X+22-44*t,138),new Point(tip.X,tip.Y-3));
        }
        string standby=English?"STANDBY":"VEILLE";
        string display=caption.StartsWith("En veille",StringComparison.Ordinal)?(power?"— W  •  "+standby:isAlc?standby:"—  •  "+standby):Tr(caption);
        Write(display,182,receive?127:147,receive?37:16,receive?cyan:silver,FontWeights.SemiBold);
        dc.Pop();dc.Pop();
    }
}
