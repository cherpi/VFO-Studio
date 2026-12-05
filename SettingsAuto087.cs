using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
namespace FT891Control;
public partial class MainWindow
{
    private CatSession? settingsLoadedFor087;
    private bool settingsOpening087;
    private async Task OpenSettings087()
    {
        if(settingsOpening087)return;
        settingsOpening087=true;
        try
        {
            // Collapse every group whenever the user enters the Settings tab.
            foreach(var group in MenuList.Children.OfType<Expander>())group.IsExpanded=false;
            if(session is null || !SettingsTab087.IsSelected)return;
            var selectedSession=session;
            if(ReferenceEquals(settingsLoadedFor087,selectedSession))return;
            // Connection initialization and normal polling may still be completing.
            // Wait without blocking the WPF UI, then use the existing serialized CAT workflow.
            for(int attempt=0;attempt<40;attempt++)
            {
                if(!SettingsTab087.IsSelected || closePending || !ReferenceEquals(session,selectedSession))return;
                if(ready&&!busy)
                {
                    settingsLoadedFor087=selectedSession;
                    await LoadAllMenus();
                    return;
                }
                await Task.Delay(250);
            }
            MenuProgress.Text="Lecture automatique indisponible : reconnecte le poste ou utilise Recharger tous les paramètres.";
        }
        finally {settingsOpening087=false;}
    }
}
