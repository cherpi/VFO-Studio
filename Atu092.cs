using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VFOStudio;

// v0.9.2 : tuner d'antenne interne (ATU) et sélection d'antenne.
//   FT-991A  : ATU (AC00x;)                         — bouton « ATU · ON/OFF » + bouton « Lancer l'accord »
//   FTDX3000 : ATU (AC00x;) + antenne (AN0n;, 1-3)  — mêmes boutons + ANT 1 / ANT 2 / ANT 3
//   FT-891   : panneau masqué.
// Les valeurs sont lues à chaque scrutation (champs Atu / Antenna de RadioSpec, rangés dans FilterExtra) : un changement fait
// à la main sur le poste apparaît donc à l'écran. Les écritures passent par Work() : poste en émission = refus, valeur relue.
public partial class MainWindow
{
    private static readonly SolidColorBrush AntOn092=new(Color.FromRgb(0xB8,0x86,0x0B));      // DarkGoldenrod, comme la bande active
    private static readonly SolidColorBrush AntOff092=new(Color.FromRgb(0x2F,0x4F,0x4F));     // DarkSlateGray, comme les autres bandes
    private Field? AtuField092=>Catalog.Spec.Atu;
    private Field? AntField092=>Catalog.Spec.Antenna;

    private void InitAtu092()
    {
        if(AtuField092 is null)return;
        AtuPanel092.Visibility=Visibility.Visible;
        AntPanel092.Visibility=AntField092 is null?Visibility.Collapsed:Visibility.Visible;
        SetTip092(AtuToggle092,"Active ou désactive le tuner d’antenne interne (ATU) du poste");
        SetTip092(AtuTune092,"Lance l’accord d’antenne : le poste émet une porteuse pendant l’accord");
        foreach(var button in AntPanel092.Children.OfType<Button>())
            SetTip092(button,"Sélection de l’antenne {0}",button.Tag);
        PaintAtu092();
    }

    // Appelée à chaque nouvelle lecture de AC / AN, à chaque changement d'état de la session et à chaque changement de langue.
    private void PaintAtu092()
    {
        if(AtuField092 is not { } atu)return;
        bool available=ready&&!busy&&!closePending&&!txVisible;
        bool known=readings.TryGetValue(atu,out int state);
        bool on=known&&state!=0;                      // 1 = ATU actif ; 2 = accord signalé en cours par le poste
        string shown=known?(on?"ON":"OFF"):(skipped.Contains(atu)?Tr("N/D"):"?");
        string text="ATU · "+shown;
        if(!Equals(AtuToggle092.Content,text))AtuToggle092.Content=text;
        Brush color=on?FilterOn016:FilterOff016;
        if(!ReferenceEquals(AtuToggle092.Background,color))AtuToggle092.Background=color;
        AtuToggle092.IsEnabled=available&&known;
        AtuTune092.IsEnabled=available&&known;
        if(AntField092 is not { } antenna)return;
        int? current=readings.TryGetValue(antenna,out int number)?number:null;
        foreach(var button in AntPanel092.Children.OfType<Button>())
        {
            bool selected=current is int c&&Equals(button.Tag,c.ToString());
            Brush brush=selected?AntOn092:AntOff092;
            if(!ReferenceEquals(button.Background,brush))button.Background=brush;
            var weight=selected?FontWeights.Bold:FontWeights.Normal;
            if(button.FontWeight!=weight)button.FontWeight=weight;
            button.IsEnabled=available&&current is not null;
        }
    }

    private async void AtuToggle092_Click(object sender,RoutedEventArgs e)=>await ToggleAtu092();
    private async void AtuTune092_Click(object sender,RoutedEventArgs e)=>await TuneAtu092();
    private async void Antenna092_Click(object sender,RoutedEventArgs e)
    {
        if(sender is Button { Tag: string tag }&&int.TryParse(tag,out int number))await SelectAntenna092(number);
    }

    // ON ↔ OFF (AC001; / AC000;), valeur relue par Write().
    private Task ToggleAtu092()=>Work(async(link,log)=>{
        if(AtuField092 is not { } atu)return;
        try
        {
            int before=await Task.Run(()=>link.Read(atu,log));
            if(closePending)return;
            int target=before==0?1:0;
            int after=await Task.Run(()=>link.Write(atu,target,log));
            Put(atu,after);
            Feedback.Text="ATU : "+(after!=0?"activé":"désactivé")+(link.IsDemo?" · Démo":" · Confirmé par relecture");
        }
        catch{ClearReading(atu);throw;}
    });

    // AC002; : le poste émet une porteuse pendant l'accord. On attend la fin de l'émission, puis on relit l'état de l'ATU.
    private Task TuneAtu092()=>Work(async(link,log)=>{
        if(AtuField092 is not { } atu)return;
        Feedback.Text="Accord d’antenne en cours…";
        var outcome=await Task.Run(()=>link.StartTuning092(atu,log,()=>closePending));
        if(closePending)return;
        int? after=null;
        try{after=await Task.Run(()=>link.Read(atu,log));Put(atu,after.Value);}
        catch(Exception ex){ClearReading(atu);log("ATU non relu après l’accord : "+ex.Message);}
        string demo=link.IsDemo?" · Démo":"";
        string message=outcome switch
        {
            CatSession.TuneOutcome092.NoTransmission=>"Accord lancé, mais aucune émission détectée. Vérifie que le tuner interne est bien sélectionné dans les menus du poste.",
            CatSession.TuneOutcome092.Timeout=>"L’accord dure plus de 20 s : le poste est peut-être encore en train d’accorder. Contrôle l’antenne et le ROS.",
            _=>after==0?"Accord terminé, mais l’ATU est désactivé : l’accord n’a peut-être pas abouti (ROS trop élevé ?)."
                        :"Accord d’antenne terminé"+demo
        };
        Feedback.Text=message;
        log(message);     // la ligne d'état est masquée dans cette version : le résultat de l'accord reste visible dans l'aperçu du Journal CAT
    });

    // AN0n; (FTDX3000), valeur relue par Write().
    private Task SelectAntenna092(int number)=>Work(async(link,log)=>{
        if(AntField092 is not { } antenna)return;
        try
        {
            int before=await Task.Run(()=>link.Read(antenna,log));
            if(closePending)return;
            if(before==number){Put(antenna,before);Feedback.Text=$"Antenne {number} déjà sélectionnée.";return;}
            int after=await Task.Run(()=>link.Write(antenna,number,log));
            Put(antenna,after);
            Feedback.Text=$"Antenne {after} sélectionnée"+(link.IsDemo?" · Démo":" · Confirmé par relecture");
        }
        catch{ClearReading(antenna);throw;}
    });
}
