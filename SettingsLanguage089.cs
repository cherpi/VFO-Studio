using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace VFOStudio;
public partial class MainWindow
{
    private readonly Dictionary<TextBlock,string> settingsLabels089=new();
    private readonly Dictionary<Expander,string> settingsGroups089=new();
    // Titre de groupe « 02 · Affichage » : le numéro est conservé, seul le titre est traduit.
    // Les noms de menus eux-mêmes (« AGC FAST DELAY »…) sont ceux affichés par le poste : ils ne sont pas traduits.
    private string TranslateGroupHeader092(string header)
    {
        int i=header.IndexOf(" · ",StringComparison.Ordinal);
        return i<0?Tr(header):header[..(i+3)]+Tr(header[(i+3)..]);
    }
    private void TranslateSettings089()
    {
        foreach(var group in MenuList.Children.OfType<Expander>())
        {
            if(group.Header is string h && !settingsGroups089.ContainsKey(group))settingsGroups089[group]=h;
            if(settingsGroups089.TryGetValue(group,out var original))
            {
                string translated=TranslateGroupHeader092(original);
                if(!Equals(group.Header,translated))group.Header=translated;
            }
            if(group.Content is not Panel panel)continue;
            foreach(var row in panel.Children.OfType<WrapPanel>())
            foreach(var label in row.Children.OfType<TextBlock>().Take(1))
            {
                if(!settingsLabels089.ContainsKey(label))settingsLabels089[label]=label.Text;
                string shown=Tr(settingsLabels089[label]);
                if(label.Text!=shown)label.Text=shown;
            }
        }
    }
}
