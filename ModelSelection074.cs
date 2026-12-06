using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace FT891Control;

public partial class MainWindow
{
    private bool radioModelReady074;
    private void InitRadioModel074()
    {
        SelectModelItem074(Catalog.Spec.Id);
        radioModelReady074=true;
        UpdateRadioModel074();
    }
    private void SelectModelItem074(string id)
    {
        foreach(var item in RadioModel074.Items.OfType<ComboBoxItem>())
            if(string.Equals(item.Tag as string,id,StringComparison.OrdinalIgnoreCase)){RadioModel074.SelectedItem=item;return;}
        RadioModel074.SelectedIndex=0;
    }
    private string SelectedRadioModel074 => (RadioModel074.SelectedItem as ComboBoxItem)?.Tag as string ?? Catalog.Spec.Id;
    private IRadioProfile074 SelectedRadioProfile074 => RadioProfiles074.Get(SelectedRadioModel074);
    private void UpdateRadioModel074()
    {
        if(!radioModelReady074)return;
        RadioModelBadge074.Text=Catalog.Spec.DisplayName;
        RadioModel074.IsEnabled=!busy && session is null && !closePending;
    }
    private void RevertRadioModel074()
    {
        radioModelReady074=false;
        SelectModelItem074(Catalog.Spec.Id);
        radioModelReady074=true;
    }
    private void RadioModel074_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(!radioModelReady074)return;
        // Changer de protocole pendant une connexion est interdit.
        if(session is not null || busy){RevertRadioModel074();return;}
        string id=SelectedRadioModel074;
        if(string.Equals(id,Catalog.Spec.Id,StringComparison.OrdinalIgnoreCase)){UpdateRadioModel074();return;}
        // Les commandes, les plages et les boutons dépendent du modèle : l'application redémarre pour reconstruire
        // toute l'interface proprement (aucune reconstruction partielle, aucun mélange de commandes).
        string text=english071
            ? $"VFO Studio must restart to use the {id} command set.\n\nRestart now?"
            : $"VFO Studio doit redémarrer pour utiliser les commandes du {id}.\n\nRedémarrer maintenant ?";
        if(MessageBox.Show(this,text,"VFO Studio",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.Yes)!=MessageBoxResult.Yes)
        {RevertRadioModel074();return;}
        try{RadioSpecs090.SaveSelected(id);}
        catch(Exception ex)
        {
            Feedback.Text=(english071?"Model choice not saved: ":"Choix du modèle non enregistré : ")+ex.Message;
            RevertRadioModel074();return;
        }
        RestartApplication090();
    }
    private void RestartApplication090()
    {
        try
        {
            string? exe=Environment.ProcessPath;
            if(exe is null)throw new InvalidOperationException("exécutable introuvable");
            Process.Start(new ProcessStartInfo(exe){UseShellExecute=true});
        }
        catch(Exception ex)
        {
            Feedback.Text=(english071?"Automatic restart failed, please relaunch the application: ":"Redémarrage automatique impossible, relance l'application : ")+ex.Message;
            return;
        }
        Close();
    }
}
