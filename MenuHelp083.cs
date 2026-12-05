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
        ["0505"]="RF/SQL VR : fonction du bouton RF/SQL. Modes : RF (gain RF) ou SQL (squelch). Le code CAT correspondant doit être confirmé par lecture.",
        ["0506"]="CAT RATE : 4800 / 9600 / 19200 / 38400 bauds (défaut 4800).\nChanger le débit peut couper la connexion. Le format CAT lu est conservé.",
        ["0507"]="CAT TOT : 10 / 100 / 1000 / 3000 ms (défaut 10 ms).\nTemporisation des commandes CAT.",
        ["0508"]="CAT RTS : ENABLE / DISABLE (défaut ENABLE).\nContrôle de flux RTS. Changer peut interrompre la connexion.",
        ["0509"]="MEM GROUP : ENABLE / DISABLE. Active les groupes de mémoires.",
        ["0510"]="FM SETTING : ENABLE / DISABLE. Active l'écran de réglage FM.",
        ["0511"]="REC SETTING : ENABLE / DISABLE. Active l'écran d'enregistrement.",
        ["0512"]="ATAS SETTING : ENABLE / DISABLE. Active l'écran de réglage ATAS.",
        ["0205"]="PEAK HOLD : valeurs 0 à 3.",
        ["0206"]="LED ZIN : 0 = désactivé ; 1 = activé.",
        ["0207"]="MENU POP-UP : 0 = en haut ; 1 = en bas."
    };
    internal static bool ValidMenuChoice083(string id,string value)
    {
        if(!value.All(char.IsAsciiLetterOrDigit))return false;
        // Values are checked only where the meaning of the CAT representation is known.
        if(id=="0506" && value.Length>=4)return new[]{"4800","9600","19200","38400"}.Contains(value.TrimStart('0'));
        if(id=="0507" && value.Length>=2)return new[]{"10","100","1000","3000"}.Contains(value.TrimStart('0'));
        if(id=="0503" && int.TryParse(value,out int level))return level is >=0 and <=10;
        if(id=="0504" && int.TryParse(value,out int beep))return beep is >=0 and <=100;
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
        if(MenuHelpTexts083.TryGetValue(key,out var details))return title+"\n\n"+details;
        if(fallback is not null)return title+"\n\n"+fallback;
        return title+"\n\nValeurs possibles : non vérifiées pour ce menu.\nConserve le format CAT lu (longueur, zéros initiaux).\nNe modifie que des valeurs dont tu connais la signification.";
    }
}
