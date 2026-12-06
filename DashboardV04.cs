using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace FT891Control;

public partial class MainWindow
{
    private readonly List<TextBlock> digitLabels = new();
    private readonly Dictionary<Field,(Button Button,string Name)> quick = new();
    // Points S du modèle FT-891 selon Hamlib; conversion indicative.
    private static readonly int[] MeterRaw = [0,12,27,40,55,65,80,95,112,130,150,172,190,220,240,255];
    private static readonly string[] MeterScale = ["S0","S1","S2","S3","S4","S5","S6","S7","S8","S9","+10 dB","+20 dB","+30 dB","+40 dB","+50 dB","+60 dB"];
    private static readonly (int Group,string Title,string Items)[] MenuReference =
    [
        (1, "AGC", "AGC FAST DELAY|AGC MID DELAY|AGC SLOW DELAY"),
        (2, "Affichage", "LCD CONTRAST|DIMMER BACKLIT|DIMMER LCD|DIMMER TX/BUSY|PEAK HOLD|ZIN LED|POP-UP MENU"),
        (3, "Mémoire vocale", "DVS RX OUT LVL|DVS TX OUT LVL"),
        (4, "Manipulateur CW", "KEYER TYPE|KEYER DOT/DASH|CW WEIGHT|BEACON INTERVAL|NUMBER STYLE|CONTEST NUMBER|CW MEMORY 1|CW MEMORY 2|CW MEMORY 3|CW MEMORY 4|CW MEMORY 5"),
        (5, "Général", "NB WIDTH|NB REJECTION|NB LEVEL|BEEP LEVEL|RF/SQL VR|CAT RATE|CAT TOT|CAT RTS|MEM GROUP|FM SETTING|REC SETTING|ATAS SETTING|QUICK SPL FREQ|TX TOT|MIC SCAN|MIC SCAN RESUME|REF FREQ ADJ|CLAR SELECT|APO|FAN CONTROL"),
        (6, "AM", "AM LCUT FREQ|AM LCUT SLOPE|AM HCUT FREQ|AM HCUT SLOPE|AM MIC SELECT|AM OUT LEVEL|AM PTT SELECT"),
        (7, "CW", "CW LCUT FREQ|CW LCUT SLOPE|CW HCUT FREQ|CW HCUT SLOPE|CW OUT LEVEL|CW AUTO MODE|CW BFO|CW BK-IN TYPE|CW BK-IN DELAY|CW WAVE SHAPE|CW FREQ DISPLAY|PC KEYING|QSK DELAY TIME"),
        (8, "DATA", "DATA MODE|PSK TONE|OTHER DISP|OTHER SHIFT|DATA LCUT FREQ|DATA LCUT SLOPE|DATA HCUT FREQ|DATA HCUT SLOPE|DATA IN SELECT|DATA PTT SELECT|DATA OUT LEVEL|DATA BFO"),
        (9, "FM", "FM MIC SELECT|FM OUT LEVEL|PKT PTT SELECT|RPT SHIFT 28MHz|RPT SHIFT 50MHz|DCS POLARITY"),
        (10, "RTTY", "RTTY LCUT FREQ|RTTY LCUT SLOPE|RTTY HCUT FREQ|RTTY HCUT SLOPE|RTTY SHIFT PORT|RTTY POLARITY-R|RTTY POLARITY-T|RTTY OUT LEVEL|RTTY SHIFT FREQ|RTTY MARK FREQ|RTTY BFO"),
        (11, "SSB", "SSB LCUT FREQ|SSB LCUT SLOPE|SSB HCUT FREQ|SSB HCUT SLOPE|SSB MIC SELECT|SSB OUT LEVEL|SSB BFO|SSB PTT SELECT|SSB TX BPF"),
        (12, "DSP réception", "APF WIDTH|CONTOUR LEVEL|CONTOUR WIDTH|IF NOTCH WIDTH"),
        (13, "Scope", "SCP START CYCLE|SCP SPAN FREQ"),
        (14, "Accord", "QUICK DIAL|SSB DIAL STEP|AM DIAL STEP|FM DIAL STEP|DIAL STEP|AM CH STEP|FM CH STEP"),
        (15, "Égaliseur TX", "EQ1 FREQ|EQ1 LEVEL|EQ1 BWTH|EQ2 FREQ|EQ2 LEVEL|EQ2 BWTH|EQ3 FREQ|EQ3 LEVEL|EQ3 BWTH|P-EQ1 FREQ|P-EQ1 LEVEL|P-EQ1 BWTH|P-EQ2 FREQ|P-EQ2 LEVEL|P-EQ2 BWTH|P-EQ3 FREQ|P-EQ3 LEVEL|P-EQ3 BWTH"),
        (16, "Émission", "HF SSB PWR|HF AM PWR|HF PWR|50M SSB PWR|50M AM PWR|50M PWR|SSB MIC GAIN|AM MIC GAIN|FM MIC GAIN|DATA MIC GAIN|SSB DATA GAIN|AM DATA GAIN|FM DATA GAIN|DATA DATA GAIN|TUNER SELECT|VOX SELECT|VOX GAIN|VOX DELAY|ANTI VOX GAIN|DATA VOX GAIN|DATA VOX DELAY|ANTI DVOX GAIN|EMERGENCY FREQ"),
        (17, "Réinitialisation", "RESET"),
        (18, "Versions", "MAIN VERSION|DSP VERSION|LCD VERSION"),
    ];

    private void InitV04()
    {
        InitAnalogPanel();
        for (int i=0, step=100_000_000; i<9; i++,step/=10)
        {
            if (i is 3 or 6) Digits.Children.Add(new TextBlock { Text=".", FontSize=34, Foreground=Brushes.Turquoise, VerticalAlignment=VerticalAlignment.Center });
            int position=step;
            var column=new StackPanel { Width=29 };
            // Chiffre des 100 MHz : visible seulement si le poste couvre au-delà de 99,999999 MHz (FT-991A : 144 / 430 MHz).
            if (i==0 && Catalog.A.Max<100_000_000) column.Visibility=Visibility.Collapsed;
            var up=DigitButton("▲",position); var down=DigitButton("▼",-position);
            var number=new TextBlock { Text="–",FontFamily=new FontFamily("Consolas"),FontSize=38,Foreground=Brushes.Turquoise,TextAlignment=TextAlignment.Center,LineHeight=43,Height=46 };
            digitLabels.Add(number);
            column.Children.Add(up);column.Children.Add(number);column.Children.Add(down);Digits.Children.Add(column);
        }
        BuildFilterBoard016();
        foreach (var group in MenuReference)
        {
            if (!Catalog.Spec.HasMenus) break;   // les menus EX des autres postes ont une autre numérotation : non portés
            var stack=new StackPanel { Margin=new Thickness(6,3,6,8) };
            var expander=new Expander { Header=$"{group.Group:00} · {group.Title}", Foreground=Brushes.White, Content=stack, Margin=new Thickness(0,3,0,3),IsExpanded=false };
            MenuList.Children.Add(expander);
            int index=0;
            foreach(string item in group.Items.Split('|'))
            {
                string key=$"{group.Group:00}{++index:00}";
                string id=key.Insert(2,"-");
                var f=Catalog.Menus.FirstOrDefault(x=>x.Prefix=="EX"+key);
                if(f is not null)
                {
                    var wrap=new StackPanel(); MakeRow(f,wrap); stack.Children.Add(wrap);
                }
                else
                {
                    AddMenuValueRow(stack,key,id,item);
                }
            }
        }
    }

    private Button DigitButton(string symbol,int delta)
    {
        var b=new Button { Content=symbol, ToolTip=$"{delta:+#,0;-#,0} Hz sur le VFO A", Padding=new Thickness(0), Margin=new Thickness(2,0,2,0),Height=18, FontSize=10 };
        b.Click+=async (_,_)=>await ShiftDigit(delta);
        return b;
    }
    private Task ShiftDigit(int delta)=>Work(async (link,log)=>{
        int v=await Task.Run(()=>link.Read(Catalog.A,log));
        if(closePending)return;
        if(!Catalog.A.Valid(v+delta)){Feedback.Text="Hors plage de fréquence.";return;}
        int actual=await Task.Run(()=>link.Write(Catalog.A,v+delta,log));
        Put(Catalog.A,actual);Feedback.Text=$"VFO A : {Format(Catalog.A,actual)} · relu";
    });
    private void PaintDigits()
    {
        Highlight051();
        string number=readings.TryGetValue(Catalog.A,out int value)?value.ToString("D9",CultureInfo.InvariantCulture):"–––––––––";
        for(int i=0;i<digitLabels.Count;i++)ShowText(digitLabels[i],number[i].ToString());
    }
    private async void CopyReverse_Click(object sender,RoutedEventArgs e)=>await Work(async (link,log)=>{
        int b=await Task.Run(()=>link.Read(Catalog.B,log));
        if(closePending)return;
        int a=await Task.Run(()=>link.Write(Catalog.A,b,log));Put(Catalog.A,a);Put(Catalog.B,b);
        Feedback.Text="Fréquence B copiée dans A et relue.";
    });
    private async void Swap_Click(object sender,RoutedEventArgs e)=>await Work(async (link,log)=>{
        int a=await Task.Run(()=>link.Read(Catalog.A,log));
        int b=await Task.Run(()=>link.Read(Catalog.B,log));
        if(closePending)return;
        if(a==b){Feedback.Text="Les deux VFO ont déjà la même fréquence.";return;}
        try
        {
            await Task.Run(()=>link.Write(Catalog.A,b,log));
            await Task.Run(()=>link.Write(Catalog.B,a,log));
            int ra=await Task.Run(()=>link.Read(Catalog.A,log));
            int rb=await Task.Run(()=>link.Read(Catalog.B,log));
            Put(Catalog.A,ra);Put(Catalog.B,rb);
            if(ra!=b||rb!=a)throw new InvalidDataException("Échange non confirmé.");
            Feedback.Text="Fréquences A et B échangées et relues.";
        }
        catch(Exception ex)
        {
            foreach(var field in new[]{Catalog.A,Catalog.B})
            {
                try{Put(field,await Task.Run(()=>link.Read(field,log)));}
                catch{ClearReading(field);}
            }
            throw new InvalidDataException("Échange possiblement partiel : contrôle les deux VFO. "+ex.Message,ex);
        }
    });
    private readonly Dictionary<string,int> filterSaved015=new();
    // Étiquettes par identifiant logique (Field.K) : identiques d'un modèle à l'autre.
    private static string FilterLabel015(Field f,bool english)
    {
        string k=f.K;
        if(k.StartsWith("LCUT.",StringComparison.Ordinal))return k[5..]+" LCUT";
        if(k.StartsWith("HCUT.",StringComparison.Ordinal))return k[5..]+" HCUT";
        return k switch
        {
            "NB0"=>"NB", "NR0"=>"DNR", "BC0"=>english?"Auto notch":"Notch auto",
            "BP00"=>english?"Manual notch":"Notch manuel", "NA0"=>"NARROW",
            "PA0"=>f.States is null?(english?"Preamp / IPO":"Préampli / IPO"):(english?"Preamp":"Préampli"),
            "RA0"=>english?"Attenuator":"Atténuateur",
            "CO00"=>"CONTOUR", "APF"=>"CW APF", "SH0F"=>"DSP WIDTH", _=>k
        };
    }
    private static bool IsCut016(Field f)=>f.K.StartsWith("LCUT.",StringComparison.Ordinal)||f.K.StartsWith("HCUT.",StringComparison.Ordinal);
    private static string StateText016(Field f,int value)
    {
        if(f.States is not null){var names=f.StateNames;return value>=0&&value<names.Length?names[value]:value.ToString();}
        return f.IsOn(value)?"activé":"désactivé";
    }
    private Task ToggleFilter(Field f)=>Work(async (link,log)=>{
        try
        {
            int before=await Task.Run(()=>link.Read(f,log));
            if(closePending)return;
            int target;
            if(f.States is not null&&f.Max>1)target=(before+1)%(f.Max+1);        // plusieurs états : IPO → AMP 1 → AMP 2 → IPO…
            else if(f.IsOn(before))target=0;
            else target=f.OnValue>=0?f.OnValue:(filterSaved015.TryGetValue(f.Prefix,out int saved)?saved:1);
            if(f.IsOn(before)&&f.OnValue<0)filterSaved015[f.Prefix]=before;
            int after=await Task.Run(()=>link.Write(f,target,log));
            Put(f,after);
            // Même registre CAT pour deux boutons (FTDX3000 : CONTOUR et APF partagent CO00) : on met l'autre à jour aussi.
            foreach(var sibling in quick.Keys.Where(x=>x!=f&&x.Prefix==f.Prefix).ToList())Put(sibling,after);
            Feedback.Text=$"{quick[f].Name} : {StateText016(f,after)} · relu";
        }
        catch {ClearReading(f);throw;}
    });
    private static readonly SolidColorBrush FilterOn016=new(Color.FromRgb(0x1F,0x8A,0x5B));
    private static readonly SolidColorBrush FilterOff016=new(Color.FromRgb(0x2C,0x35,0x3D));
    private readonly List<(TextBlock Text,string Fr,string En)> filterHeaders016=new();
    private void RefreshFilterHeaders016()
    {
        foreach(var (text,fr,en) in filterHeaders016)text.Text=english071?en:fr;
    }
    private void PaintQuick(Field f)
    {
        if(!quick.TryGetValue(f,out var badge))return;
        bool possible=!readings.TryGetValue(Catalog.Mode,out int mode)||FilterAvailable(f,mode);
        bool valid=possible&&readings.TryGetValue(f,out _);
        int value=valid?readings.GetValueOrDefault(f):0;
        bool on=valid&&f.IsOn(value);
        string state=valid?(on?"ON":"OFF"):(possible&&!skipped.Contains(f)?"?":"N/D");
        bool cut=IsCut016(f);
        string text;
        if(cut)text=valid?(on?value.ToString("00"):"OFF"):state;                  // coupe-bas / coupe-haut : 00 = OFF, 01+ = fréquence
        else if(f.States is not null)
        {
            var names=f.StateNames;
            string shown=valid?(value>=0&&value<names.Length?names[value]:value.ToString()):state;
            text=FilterLabel015(f,english071)+" · "+shown;
        }
        else text=FilterLabel015(f,english071)+" · "+state;
        if(!Equals(badge.Button.Content,text))badge.Button.Content=text;
        Brush color=on?FilterOn016:FilterOff016;
        if(!ReferenceEquals(badge.Button.Background,color))badge.Button.Background=color;
        string? tip=null;
        if(cut)
        {
            string menu=f.Prefix.Length==6?f.Prefix[2..4]+"-"+f.Prefix[4..]:f.Prefix[2..];
            tip=english071?"Cut-off code: 00 = OFF, 01 or more = cut-off frequency (radio menu "+menu+")":"Code de coupure : 00 = OFF, 01 et plus = fréquence de coupure (menu radio "+menu+")";
        }
        else if(f.States is not null)tip=english071?"Click to cycle through: "+string.Join(" → ",f.StateNames):"Clic = état suivant : "+string.Join(" → ",f.StateNames);
        badge.Button.ToolTip=tip;
        badge.Button.IsEnabled=ready&&!busy&&!closePending&&!txVisible&&possible&&valid;
    }
    private Button FilterButton016(Field f,double height)
    {
        string name=FilterLabel015(f,false);
        var b=new Button{Content=name+" · ?",Height=height,Margin=new Thickness(2),Padding=new Thickness(4,0,4,0),
            FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,Background=FilterOff016,
            HorizontalAlignment=HorizontalAlignment.Stretch};
        b.Click+=async (_,_)=>await ToggleFilter(f);
        quick.Add(f,(b,name));
        return b;
    }
    private Border FilterCard016(string fr,string en,string accent,UIElement body,out TextBlock header)
    {
        header=new TextBlock{FontSize=11,FontWeight=FontWeights.Bold,Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString(accent)),
            Margin=new Thickness(2,0,0,3),Text=fr};
        filterHeaders016.Add((header,fr,en));
        var stack=new StackPanel();stack.Children.Add(header);stack.Children.Add(body);
        return new Border{Child=stack,CornerRadius=new CornerRadius(6),BorderThickness=new Thickness(1),Margin=new Thickness(3,0,3,0),Padding=new Thickness(6,5,6,4),
            BorderBrush=new SolidColorBrush(Color.FromRgb(0x2F,0x46,0x59)),
            Background=new LinearGradientBrush(Color.FromRgb(0x1B,0x2A,0x37),Color.FromRgb(0x0B,0x12,0x19),90)};
    }
    private void BuildFilterBoard016()
    {
        var spec=Catalog.Spec;
        Field F(string key)=>spec.FilterField(key) ?? throw new InvalidOperationException("Filtre inconnu pour "+spec.Id+" : "+key);
        // 4 familles côte à côte : bruit | DSP | entrée RF | coupe-bas / coupe-haut
        double[] weights={2.0,2.0,1.4,4.6};
        foreach(double w in weights)QuickFilters.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});
        UniformGrid Grid2(string[] keys)
        {
            var g=new UniformGrid{Columns=2};
            foreach(var key in keys)g.Children.Add(FilterButton016(F(key),32));
            return g;
        }
        var noise=FilterCard016("RÉDUCTION DE BRUIT","NOISE REDUCTION","#4BE08A",Grid2(spec.NoiseKeys),out _);
        var dsp  =FilterCard016("FILTRES DSP","DSP FILTERS","#4BE08A",Grid2(spec.DspKeys),out _);
        var rfIn=new UniformGrid{Columns=1};
        foreach(var key in spec.InputKeys)rfIn.Children.Add(FilterButton016(F(key),32));
        var input=FilterCard016("ENTRÉE RF","RF INPUT","#35C2FF",rfIn,out _);
        // coupe-bas / coupe-haut : tableau (modes en colonnes, LCUT / HCUT en lignes)
        var cuts=new Grid();
        cuts.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        string[] modes={"AM","CW","DATA","RTTY","SSB"};
        for(int i=0;i<modes.Length;i++)cuts.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        cuts.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        cuts.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        cuts.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        TextBlock CutTag(string t,HorizontalAlignment ha)=>new(){Text=t,FontSize=10,FontWeight=FontWeights.Bold,Foreground=new SolidColorBrush(Color.FromRgb(0xB7,0xCA,0xD8)),HorizontalAlignment=ha,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,6,0)};
        for(int i=0;i<modes.Length;i++)
        {
            var h=CutTag(modes[i],HorizontalAlignment.Center);Grid.SetColumn(h,i+1);Grid.SetRow(h,0);cuts.Children.Add(h);
            var low=FilterButton016(F("LCUT."+modes[i]),30);Grid.SetColumn(low,i+1);Grid.SetRow(low,1);cuts.Children.Add(low);
            var high=FilterButton016(F("HCUT."+modes[i]),30);Grid.SetColumn(high,i+1);Grid.SetRow(high,2);cuts.Children.Add(high);
        }
        var lcut=CutTag("LCUT",HorizontalAlignment.Right);Grid.SetRow(lcut,1);cuts.Children.Add(lcut);
        var hcut=CutTag("HCUT",HorizontalAlignment.Right);Grid.SetRow(hcut,2);cuts.Children.Add(hcut);
        var cutCard=FilterCard016("COUPE-BAS / COUPE-HAUT (par mode)","LOW-CUT / HIGH-CUT (per mode)","#B07CFF",cuts,out _);
        var cards=new[]{noise,dsp,input,cutCard};
        for(int i=0;i<cards.Length;i++){Grid.SetColumn(cards[i],i);QuickFilters.Children.Add(cards[i]);}
    }
    // Les numéros de mode sont communs aux trois postes ; 10 = DATA-FM et 14 = C4FM n'existent que sur FT-991A / FTDX3000.
    private static bool FilterAvailable(Field f,int mode) => f.K switch
    {
        "NA0"=>true,
        "NB0" or "BP00" or "NR0" or "BC0"=>mode is not (4 or 10 or 11 or 14),
        "APF"=>mode is 3 or 7,
        "LCUT.AM" or "HCUT.AM"=>mode is 5 or 13,
        "LCUT.CW" or "HCUT.CW"=>mode is 3 or 7,
        "LCUT.DATA" or "HCUT.DATA"=>mode is 8 or 12,
        "LCUT.RTTY" or "HCUT.RTTY"=>mode is 6 or 9,
        "LCUT.SSB" or "HCUT.SSB"=>mode is 1 or 2,
        _=>true
    };
}
