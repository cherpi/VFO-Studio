using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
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
        for (int i=0, step=10_000_000; i<8; i++,step/=10)
        {
            if (i is 2 or 5) Digits.Children.Add(new TextBlock { Text=".", FontSize=34, Foreground=Brushes.Turquoise, VerticalAlignment=VerticalAlignment.Center });
            int position=step;
            var column=new StackPanel { Width=29 };
            var up=DigitButton("▲",position); var down=DigitButton("▼",-position);
            var number=new TextBlock { Text="–",FontFamily=new FontFamily("Consolas"),FontSize=38,Foreground=Brushes.Turquoise,TextAlignment=TextAlignment.Center,LineHeight=43,Height=46 };
            digitLabels.Add(number);
            column.Children.Add(up);column.Children.Add(number);column.Children.Add(down);Digits.Children.Add(column);
        }
        foreach (Field f in Catalog.Filters)
        {
            string name=f.Prefix switch {"NB0"=>"NB","NR0"=>"DNR","BC0"=>"DNF","BP00"=>"NOTCH",_=>"NAR"};
            var b=new Button { Content=name+" · ?", Padding=new Thickness(9,5,9,5), Margin=new Thickness(0,0,6,4), MinWidth=68 };
            b.Click+=async (_,_)=>await ToggleFilter(f);
            quick.Add(f,(b,name)); QuickFilters.Children.Add(b);
        }
        foreach (var group in MenuReference)
        {
            var stack=new StackPanel { Margin=new Thickness(6,3,6,8) };
            var expander=new Expander { Header=$"{group.Group:00} · {group.Title}", Foreground=Brushes.White, Content=stack, Margin=new Thickness(0,3,0,3),IsExpanded=group.Group<=2 };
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
        string number=readings.TryGetValue(Catalog.A,out int value)?value.ToString("D8",CultureInfo.InvariantCulture):"––––––––";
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
    private Task ToggleFilter(Field f)=>Work(async (link,log)=>{
        try
        {
            int before=await Task.Run(()=>link.Read(f,log));
            if(closePending)return;
            int after=await Task.Run(()=>link.Write(f,1-before,log));
            Put(f,after);Feedback.Text=$"{quick[f].Name} : {(after==1?"activé":"désactivé")} · relu";
        }
        catch {ClearReading(f);throw;}
    });
    private void PaintQuick(Field f)
    {
        if(!quick.TryGetValue(f,out var badge))return;
        bool possible=!readings.TryGetValue(Catalog.Mode,out int mode)||FilterAvailable(f,mode);
        bool valid=possible&&readings.TryGetValue(f,out _);
        bool on=valid&&readings.GetValueOrDefault(f)==1;
        string text=badge.Name+(valid?(on?" · ON":" · OFF"):(possible?" · ?":" · N/D"));
        if(!Equals(badge.Button.Content,text))badge.Button.Content=text;
        Brush color=on?Brushes.DarkGreen:Brushes.DarkSlateGray;
        if(!ReferenceEquals(badge.Button.Background,color))badge.Button.Background=color;
        badge.Button.IsEnabled=ready&&!busy&&!closePending&&possible;
    }
    private static bool FilterAvailable(Field f,int mode) => f.Prefix switch
    {
        "NA0"=>true,
        "NB0" or "BP00"=>mode is not (4 or 11),
        "NR0" or "BC0"=>mode is not (4 or 11),
        _=>true
    };
}
