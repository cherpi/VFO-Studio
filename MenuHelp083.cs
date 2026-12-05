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
        var info=new Button{Content="ℹ",Width=26,Height=25,Margin=new Thickness(8,0,0,0),
            Foreground=Brushes.LightSkyBlue,FontSize=16,FontWeight=FontWeights.Bold,
            ToolTip=description};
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
