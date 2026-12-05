using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace FT891Control;
public partial class MainWindow
{
    private readonly Dictionary<TextBlock,string> settingsLabels089=new();
    private readonly Dictionary<Expander,string> settingsGroups089=new();
    private static readonly Dictionary<string,string> GroupsEn089=new()
    { ["AGC"]="AGC",["Affichage"]="Display",["Mémoire vocale"]="Voice memory",
      ["Manipulateur CW"]="CW keyer",["Général"]="General",["Puissance"]="Power",
      ["Réglages"]="Settings",["Divers"]="Miscellaneous",["Égaliseur"]="Equalizer" };
    private static readonly Dictionary<string,string> NamesEn089=new()
    { ["Délai"]="Delay",["Rétroéclairage"]="Backlight",["Luminosité"]="Brightness",
      ["Contraste"]="Contrast",["Niveau"]="Level",["Mémoire"]="Memory",["Fréquence"]="Frequency",
      ["Largeur"]="Width",["Vitesse"]="Speed",["Gain"]="Gain",["Sélection"]="Selection",
      ["Réduction"]="Reduction",["Puissance"]="Power",["d'émission"]="transmit",
      ["d’émission"]="transmit",["Réglage"]="Setting",["Sortie"]="Output",["Entrée"]="Input" };
    private static string English089(string s)
    {
        foreach(var pair in NamesEn089)s=s.Replace(pair.Key,pair.Value,StringComparison.OrdinalIgnoreCase);
        return s;
    }
    private void TranslateSettings089()
    {
        foreach(var group in MenuList.Children.OfType<Expander>())
        {
            if(group.Header is string h && !settingsGroups089.ContainsKey(group))settingsGroups089[group]=h;
            if(settingsGroups089.TryGetValue(group,out var original))
            {
                string translated=original;
                foreach(var pair in GroupsEn089)translated=translated.Replace(pair.Key,pair.Value,StringComparison.OrdinalIgnoreCase);
                group.Header=english071?translated:original;
            }
            if(group.Content is not Panel panel)continue;
            foreach(var row in panel.Children.OfType<WrapPanel>())
            foreach(var label in row.Children.OfType<TextBlock>().Take(1))
            {
                if(!settingsLabels089.ContainsKey(label))settingsLabels089[label]=label.Text;
                label.Text=english071?English089(settingsLabels089[label]):settingsLabels089[label];
            }
        }
    }
}
