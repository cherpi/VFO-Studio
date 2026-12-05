using System;
using System.Windows;
using System.Windows.Controls;

namespace FT891Control;

public partial class MainWindow
{
    private bool radioModelReady074;
    private void InitRadioModel074()
    {
        RadioModel074.SelectedIndex=0;
        radioModelReady074=true;
        UpdateRadioModel074();
    }
    private string SelectedRadioModel074 => (RadioModel074.SelectedItem as ComboBoxItem)?.Tag as string ?? "FT-891";
    private IRadioProfile074 SelectedRadioProfile074 => RadioProfiles074.Get(SelectedRadioModel074);
    private void UpdateRadioModel074()
    {
        if(!radioModelReady074)return;
        RadioModelBadge074.Text=SelectedRadioProfile074.DisplayName;
        RadioModel074.IsEnabled=!busy && session is null && !closePending;
    }
    private void RadioModel074_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(!radioModelReady074)return;
        if(session is not null || busy)
        {
            // Changing radio protocol while connected is intentionally forbidden.
            e.Handled=true;
            return;
        }
        UpdateRadioModel074();
    }
}
