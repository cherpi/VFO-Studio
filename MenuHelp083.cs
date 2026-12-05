using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FT891Control;
public partial class MainWindow
{
    private static readonly Dictionary<string,string> MenuHelpTexts083=new(StringComparer.Ordinal)
    {
        ["0501"]="NB WIDTH : largeur du Noise Blanker. Consulte le manuel du poste pour les positions autorisées.",
        ["0502"]="NB REJECTION : suppression des impulsions de bruit. Plage selon le manuel du poste.",
        ["0503"]="NB LEVEL : niveau du Noise Blanker. Valeurs : 0 à 10 (défaut 5).",
        ["0504"]="BEEP LEVEL : volume du bip. Valeurs : 0 à 100 (défaut 30).",
        ["0505"]="RF/SQL VR : RF = gain RF ; SQL = squelch.\nCodes CAT 0/1 : correspondance non vérifiée.",
        ["0506"]="CAT RATE : choix affichés par le FT-891 :\n0 → 4800 bauds\n1 → 9600 bauds\n2 → 19200 bauds\n3 → 38400 bauds\n\nATTENTION : 0–3 représentent ici l’ordre des choix du menu, PAS des codes CAT vérifiés. Ne pas saisir 0–3 sans validation.\nChanger le débit peut couper la connexion.",
        ["0507"]="CAT TOT : choix affichés par le FT-891 :\n0 → 10 ms\n1 → 100 ms\n2 → 1000 ms\n3 → 3000 ms\n\n0–3 = ordre des choix, pas codes CAT vérifiés. Ne pas saisir ces indices sans validation.",
        ["0508"]="CAT RTS : ENABLE = contrôle RTS actif ; DISABLE = contrôle RTS désactivé.\nCodes 0/1 CAT non confirmés : ne pas supposer leur ordre.\nChanger peut interrompre la connexion.",
        ["0509"]="MEM GROUP : ENABLE = groupes mémoire actifs ; DISABLE = inactifs.\nCodes CAT 0/1 à confirmer.",
        ["0510"]="FM SETTING : ENABLE = écran FM actif ; DISABLE = inactif.\nCodes CAT 0/1 à confirmer.",
        ["0511"]="REC SETTING : ENABLE = écran enregistrement actif ; DISABLE = inactif.\nCodes CAT 0/1 à confirmer.",
        ["0512"]="ATAS SETTING : ENABLE = écran ATAS actif ; DISABLE = inactif.\nCodes CAT 0/1 à confirmer.",
        ["0205"]="PEAK HOLD : valeurs 0 à 3.",
        ["0206"]="LED ZIN : 0 = désactivé ; 1 = activé.",
        ["0207"]="MENU POP-UP : 0 = en haut ; 1 = en bas."
    };
    internal static bool ValidMenuChoice083(string id,string value)
    {
        if(ExHelp088.TryGetValue(id,out var def) && value.Length!=def.Digits)return false;
        if(!value.All(c=>char.IsAsciiLetterOrDigit(c)||c is '+' or '-'))return false;
        // Values are checked only where the meaning of the CAT representation is known.
        if(id=="0506")return value.Length==1 && value[0]>='0' && value[0]<='3';
        if(id=="0507")return value.Length==1 && value[0]>='0' && value[0]<='3';
        if(id=="0503" && int.TryParse(value,out int level))return level is >=0 and <=10;
        if(id=="0504" && int.TryParse(value,out int beep))return beep is >=0 and <=100;
        if(ExHelp088.TryGetValue(id,out var known))
        {
            if(known.Description.Contains("=",StringComparison.Ordinal))
            {
                // Enumerations are exact CAT codes, not physical quantities.
                var codes=System.Text.RegularExpressions.Regex.Matches(known.Description,@"(?<!\d)(\d{1,2})=");
                if(codes.Count>0 && !System.Linq.Enumerable.Any(codes.Cast<System.Text.RegularExpressions.Match>(),m=>m.Groups[1].Value==value))return false;
            }
        }
        return true;
    }
    private static Button InfoButton083(string description)
    {
        // Transparent icon-only button: avoids the application's default rectangular button chrome.
        var circle=new System.Windows.Shapes.Ellipse
        {
            Width=17,Height=17,
            Fill=new System.Windows.Media.LinearGradientBrush(
                System.Windows.Media.Color.FromRgb(67,139,236),
                System.Windows.Media.Color.FromRgb(5,50,157),90),
            Stroke=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(96,175,255)),
            StrokeThickness=1
        };
        var mark=new TextBlock{Text="i",Foreground=Brushes.White,FontFamily=new System.Windows.Media.FontFamily("Segoe UI"),
            FontWeight=FontWeights.ExtraBold,FontSize=14,HorizontalAlignment=HorizontalAlignment.Center,
            VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,-1,0,0)};
        var grid=new Grid{Width=19,Height=19};
        grid.Children.Add(circle);grid.Children.Add(mark);
        var info=new Button{Content=grid,Width=23,Height=23,Margin=new Thickness(7,0,0,0),
            Padding=new Thickness(0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),
            Cursor=System.Windows.Input.Cursors.Arrow,
            HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        info.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>"+
            "<ContentPresenter Content='{TemplateBinding Content}' HorizontalAlignment='Center' VerticalAlignment='Center'/>"+
            "</ControlTemplate>");
        // Offset relative to the icon: about 2 cm (76 WPF device-independent pixels).
        // An explicit placement avoids covering the tooltip with the mouse pointer.
        info.ToolTip=new ToolTip
        {
            Content=description,
            PlacementTarget=info,
            Placement=System.Windows.Controls.Primitives.PlacementMode.Right,
            HorizontalOffset=76,
            VerticalOffset=0,
            Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(27,33,39)),
            Foreground=Brushes.White,
            BorderBrush=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(73,105,125)),
            BorderThickness=new Thickness(1),
            Padding=new Thickness(12,9,12,9),
            MaxWidth=480
        };
        ToolTipService.SetInitialShowDelay(info,150);
        ToolTipService.SetShowDuration(info,60000);
        return info;
    }
    private static string Help083(string key,string title,string? fallback=null)
    {
        if(ExHelp088.TryGetValue(key,out var exact))
            return title+"\n\n"+exact.Description+"\nFormat CAT : "+exact.Digits+" caractère(s).\nSource : manuel CAT Yaesu FT-891, tableau EX.";
        if(MenuHelpTexts083.TryGetValue(key,out var details))return title+"\n\n"+details;
        if(fallback is not null)return title+"\n\n"+fallback;
        return title+"\n\nValeurs possibles : non vérifiées pour ce menu.\nConserve le format CAT lu (longueur, zéros initiaux).\nNe modifie que des valeurs dont tu connais la signification.";
    }
}
