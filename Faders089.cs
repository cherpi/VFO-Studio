using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace FT891Control;
public partial class MainWindow
{
    private enum FaderGroup014 { Audio, Rf, Filters }
    private sealed record Fader089(string Fr,string En,Field? Field,int Min,int Max,string Unit,FaderGroup014 Group=FaderGroup014.Audio,int Scale=1);
    private readonly Dictionary<Slider,Fader089> faderDefinitions089=new();
    private readonly Dictionary<Slider,TextBlock> values089=new();
    private readonly Dictionary<Slider,TextBlock> captions089=new();
    private readonly Dictionary<Slider,Ellipse> leds089=new();
    private readonly Dictionary<Slider,DispatcherTimer> delays089=new();
    private bool updatingFaders089;
    private bool initializedFaders089;

    private static SolidColorBrush Hex014(string hex)=>new((Color)ColorConverter.ConvertFromString(hex));
    // Une couleur par catégorie : audio = ambre, HF = bleu, niveaux des filtres = vert.
    private static string AccentHex014(FaderGroup014 group)=>group switch
    {
        FaderGroup014.Audio=>"#FFB02E",
        FaderGroup014.Rf=>"#35C2FF",
        _=>"#4BE08A"
    };
    private static readonly (FaderGroup014 Group,string Fr,string En)[] GroupNames014=
    [
        (FaderGroup014.Audio,"AUDIO","AUDIO"),
        (FaderGroup014.Rf,"HF","RF"),
        (FaderGroup014.Filters,"NIVEAUX DES FILTRES","FILTER LEVELS")
    ];
    private readonly Dictionary<FaderGroup014,TextBlock> groupHeaders014=new();

    private void InitFaders089()
    {
        if(initializedFaders089)return;initializedFaders089=true;
        Field? F(string prefix)=>Catalog.Rx.Concat(Catalog.FaderExtra).FirstOrDefault(f=>f.Prefix==prefix);
        // Les bornes viennent du catalogue du modèle : RF GAIN 0-30 (FT-891) ou 0-255 ; SQL 0-100 ou 0-255 ; NB 0-10 ou 0-100 ; etc.
        Fader089 D(string name,string key,string unit,FaderGroup014 group,int scale=1)
        {
            var f=F(key);
            return new Fader089(name,name,f,f?.Min??0,f?.Max??0,unit,group,scale);
        }
        var definitions=new Fader089[]{
            D("MIC","MG","",FaderGroup014.Audio), D("PROC","PL","",FaderGroup014.Audio), D("VOX","VG","",FaderGroup014.Audio),
            D("DELAY","VD","ms",FaderGroup014.Audio), D("MONI","ML1","",FaderGroup014.Audio), D("PITCH","KP","Hz",FaderGroup014.Audio),
            D("AF GAIN","AG0","",FaderGroup014.Audio),
            D("RF PWR","PC","W",FaderGroup014.Rf), D("RF GAIN","RG0","",FaderGroup014.Rf), D("SQL","SQ0","",FaderGroup014.Rf),
            D("SPEED","KS","WPM",FaderGroup014.Rf),
            D("SHIFT","IS0","Hz",FaderGroup014.Filters), D("WIDTH","SH0","",FaderGroup014.Filters),
            D("CONTOUR","CO01","Hz",FaderGroup014.Filters,Catalog.Spec.ContourScale),
            D("NB LEVEL","NL0","",FaderGroup014.Filters), D("DNR LEVEL","RL0","",FaderGroup014.Filters)
        };
        // 3 blocs de catégorie côte à côte (largeur proportionnelle au nombre de curseurs)
        var groupBody=new Dictionary<FaderGroup014,UniformGrid>();
        int column=0;
        foreach(var (group,fr,en) in GroupNames014)
        {
            int count=definitions.Count(d=>d.Group==group);
            Faders089.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(count,GridUnitType.Star)});
            var accentBrush=Hex014(AccentHex014(group));
            var title=new TextBlock{Text=fr,FontSize=12,FontWeight=FontWeights.Bold,Foreground=accentBrush,Margin=new Thickness(4,0,0,0),VerticalAlignment=VerticalAlignment.Center};
            groupHeaders014[group]=title;
            var bar=new Rectangle{Height=2,Fill=accentBrush,Opacity=0.8,Margin=new Thickness(0,2,0,3),RadiusX=1,RadiusY=1};
            var cards=new UniformGrid{Rows=1,Columns=count};
            groupBody[group]=cards;
            var inner=new StackPanel();inner.Children.Add(title);inner.Children.Add(bar);inner.Children.Add(cards);
            var block=new Border{Child=inner,CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),Margin=new Thickness(3,0,3,0),Padding=new Thickness(4,3,4,3),
                BorderBrush=new SolidColorBrush(Color.FromArgb(0x90,((SolidColorBrush)accentBrush).Color.R,((SolidColorBrush)accentBrush).Color.G,((SolidColorBrush)accentBrush).Color.B)),
                Background=new SolidColorBrush(Color.FromArgb(0x30,((SolidColorBrush)accentBrush).Color.R,((SolidColorBrush)accentBrush).Color.G,((SolidColorBrush)accentBrush).Color.B))};
            Grid.SetColumn(block,column++);Faders089.Children.Add(block);
        }
        foreach(var def in definitions)
        {
            var accent=Hex014(AccentHex014(def.Group));
            var led=new Ellipse{Width=7,Height=7,Fill=Hex014("#3A4650"),Stroke=Hex014("#0A0F14"),StrokeThickness=1,Margin=new Thickness(0,0,5,0),VerticalAlignment=VerticalAlignment.Center};
            var caption=new TextBlock{Text=def.Fr,FontSize=11,FontWeight=FontWeights.Bold,Foreground=Hex014("#B7CAD8"),VerticalAlignment=VerticalAlignment.Center};
            var header=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,2)};
            header.Children.Add(led);header.Children.Add(caption);
            var slider=new Slider{Orientation=Orientation.Vertical,Minimum=def.Min,Maximum=def.Max,Height=96,Width=64,
                Style=(Style)FindResource("ConsoleFader0814"),Foreground=accent,HorizontalAlignment=HorizontalAlignment.Center,
                TickFrequency=def.Fr=="DELAY"?10:def.Fr=="SHIFT"?20:1,IsSnapToTickEnabled=true,IsEnabled=false,Margin=new Thickness(0,2,0,2),
                ToolTip="En attente de lecture CAT."};
            var value=new TextBlock{Text="—",FontFamily=new FontFamily("Consolas"),FontSize=12,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center,Foreground=accent};
            var readout=new Border{Child=value,Background=Hex014("#03070B"),BorderBrush=Hex014("#27465A"),BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(3),Margin=new Thickness(5,2,5,0),Padding=new Thickness(0,2,0,2)};
            var body=new StackPanel();
            body.Children.Add(header);body.Children.Add(slider);body.Children.Add(readout);
            var card=new Border{Child=body,CornerRadius=new CornerRadius(6),BorderThickness=new Thickness(1),BorderBrush=Hex014("#2F4659"),
                Margin=new Thickness(2,2,2,0),Padding=new Thickness(0,4,0,4),
                Background=new LinearGradientBrush(Color.FromRgb(0x1B,0x2A,0x37),Color.FromRgb(0x0B,0x12,0x19),90)};
            groupBody[def.Group].Children.Add(card);
            faderDefinitions089.Add(slider,def);values089.Add(slider,value);captions089.Add(slider,caption);leds089.Add(slider,led);
            var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};
            delay.Tick+=async (_,_)=>{delay.Stop();await WriteFader089(slider);};
            delays089.Add(slider,delay);
            slider.ValueChanged+=(_,_)=>{
                if(updatingFaders089 || !slider.IsEnabled)return;
                value.Text=FaderText014(def,(int)Math.Round(slider.Value));delay.Stop();delay.Start();
            };
        }
    }

    // ---- Largeur de bande (commande SH) : tables des manuels CAT. FT-891 et FT-991A sont identiques ;
    //      FTDX3000 : SSB large jusqu'au code 25 (4000 Hz), CW / RTTY large jusqu'au code 16 (voir RadioSpecs090). ----
    private static readonly int[] SsbNarrowHz014={0,200,400,600,850,1100,1350,1500,1650,1800};                 // codes 0-9
    private static readonly int[] CwNarrowHz014={0,50,100,150,200,250,300,350,400,450,500};                    // codes 0-10
    private static bool IsSsb014(int mode)=>mode is 1 or 2;
    private static bool IsNarrowCapable014(int mode)=>mode is 3 or 6 or 7 or 8 or 9 or 12;   // CW, RTTY, DATA
    private static (int Lo,int Hi)? WidthRange014(int mode,bool narrow)
    {
        var spec=Catalog.Spec;
        if(IsSsb014(mode))return narrow?(1,9):(9,9+spec.SsbWideHz.Length-1);
        if(IsNarrowCapable014(mode))return narrow?(1,10):(10,10+spec.CwWideHz.Length-1);
        return null;   // AM / FM : commande SH non utilisée
    }
    private static int WidthHz014(int mode,bool narrow,int code)
    {
        var range=WidthRange014(mode,narrow);
        if(range is not {} r||code<r.Lo||code>r.Hi)return 0;
        var spec=Catalog.Spec;
        if(IsSsb014(mode))return narrow?SsbNarrowHz014[code]:spec.SsbWideHz[code-9];
        return narrow?CwNarrowHz014[code]:spec.CwWideHz[code-10];
    }
    // Le code 00 du poste = largeur par défaut ; on le ramène au code équivalent du tableau.
    private static int EffectiveWidthCode014(int mode,bool narrow,int code)
    {
        if(code!=0)return code;
        var spec=Catalog.Spec;
        if(IsSsb014(mode))return narrow?7:9+Array.IndexOf(spec.SsbWideHz,2400);                 // SSB : 1500 Hz étroit, 2400 Hz large
        if(mode is 3 or 7)return narrow?10:10+Array.IndexOf(spec.CwWideHz,2400);               // CW : 500 Hz étroit, 2400 Hz large
        return narrow?spec.RttyNarrowDefault:spec.RttyWideDefault;                              // RTTY / DATA : dépend du modèle
    }

    private string FaderText014(Fader089 def,int value)
    {
        switch(def.Fr)
        {
            case "PITCH": return $"{300+value*10} Hz";
            case "WIDTH":
                if(readings.TryGetValue(Catalog.Mode,out int mode)&&readings.TryGetValue(Catalog.Filters.Single(f=>f.Prefix=="NA0"),out int nar))
                {int hz=WidthHz014(mode,nar==1,value);if(hz>0)return $"{hz} Hz";}
                return $"code {value}";
            case "SHIFT": return value==0?"0 Hz":$"{value:+0;-0} Hz";
            case "CONTOUR": return $"{value*def.Scale} Hz";
            default: return $"{value} {def.Unit}".Trim();
        }
    }

    private Field? ActiveField013(Fader089 def)
    {
        if(def.Fr!="DELAY")return def.Field;
        if(!readings.TryGetValue(Catalog.Mode,out int mode))return null;
        return Catalog.FaderExtra.FirstOrDefault(f=>f.Prefix==(mode is 3 or 7?"SD":"VD"));
    }

    private void RefreshFaders089()
    {
        if(!initializedFaders089)return;
        updatingFaders089=true;
        try
        {
            var narrowField=Catalog.Filters.Single(f=>f.Prefix=="NA0");
            bool hasMode=readings.TryGetValue(Catalog.Mode,out int mode);
            bool hasNarrow=readings.TryGetValue(narrowField,out int narrowValue);
            foreach(var (slider,def) in faderDefinitions089)
            {
                captions089[slider].Text=english071?def.En:def.Fr;
                foreach(var (grp,fr,en) in GroupNames014)groupHeaders014[grp].Text=english071?en:fr;
                Field? active=ActiveField013(def);
                bool refused=active is not null&&skipped.Contains(active);
                bool available=ready&&session is not null&&active is not null&&readings.ContainsKey(active);
                if(def.Fr=="WIDTH")
                {
                    var range=hasMode&&hasNarrow?WidthRange014(mode,narrowValue==1):null;
                    available=available&&range is not null;
                    if(range is {} r)
                    {
                        // Plage dépendante du mode et de NARROW : seuls les codes valides sont proposés.
                        if(r.Lo>slider.Maximum){slider.Maximum=r.Hi;slider.Minimum=r.Lo;}
                        else{slider.Minimum=r.Lo;slider.Maximum=r.Hi;}
                    }
                }
                if(def.Fr=="RF PWR"&&Catalog.Spec.PowerMaxForHz is {} powerCap&&readings.TryGetValue(Catalog.A,out int hzNow))
                    slider.Maximum=Math.Min(def.Max,powerCap(hzNow));
                slider.IsEnabled=available&&!busy&&!txVisible;
                leds089[slider].Fill=Hex014(available?AccentHex014(def.Group):refused?"#E5484D":"#3A4650");
                slider.ToolTip=available?(english071?"Drag to adjust. CAT write after 600 ms, then read-back check.":"Glisser pour régler. Écriture CAT après 600 ms, puis relecture de contrôle.")
                    :refused?(english071?"Not available in the radio's current state (CAT answer ?;). Change mode to retry the reading.":"Indisponible dans l'état actuel du poste (réponse ?; au CAT). Change de mode pour relancer la lecture.")
                    :(english071?"Waiting for CAT reading.":"En attente de lecture CAT.");
                if(!delays089[slider].IsEnabled)
                {
                    if(available)
                    {
                        int code=readings[active!];
                        if(def.Fr=="WIDTH"&&hasMode&&hasNarrow)code=EffectiveWidthCode014(mode,narrowValue==1,code);
                        slider.Value=Math.Clamp((double)code,slider.Minimum,slider.Maximum);
                        values089[slider].Text=FaderText014(def,(int)Math.Round(slider.Value));
                    }
                    else values089[slider].Text=refused?"N/D":"—";
                }
            }
        }
        finally{updatingFaders089=false;}
    }

    private async Task WriteFader089(Slider slider)
    {
        var def=faderDefinitions089[slider];Field? active=ActiveField013(def);if(active is null||!ready||session is null||txVisible)return;
        int requested=(int)Math.Round(slider.Value);
        await Work(async(link,log)=>{
            int actual=await Task.Run(()=>link.Write(active,requested,log));
            Put(active,actual);
        });
        RefreshFaders089();
    }
}
