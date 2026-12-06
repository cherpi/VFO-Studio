using System.IO;
using System.Text.Json;
using System.Windows;

namespace FT891Control;

public partial class MainWindow
{
    private sealed record SerialSettings064(string Port,int Baud,bool Rts,string? Model=null);
    private static string SerialPath064()=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FT891Control","connection.json");
    private void OpenConnection064(string message)
    {
        if(closePending)return;
        ConnectionOptions064.IsExpanded=true;
        Feedback.Text=message;
    }
    private async void RestoreConnection064(object sender,RoutedEventArgs e)
    {
        Loaded-=RestoreConnection064;
        if(busy||session is not null||closePending)return;
        SerialSettings064? saved;
        try
        {
            var path=SerialPath064();
            if(!File.Exists(path)){ConnectionOptions064.IsExpanded=true;return;}
            saved=JsonSerializer.Deserialize<SerialSettings064>(File.ReadAllText(path));
            if(saved is null||string.IsNullOrWhiteSpace(saved.Port)||!Rates.Items.Contains(saved.Baud))
                throw new InvalidDataException("Réglages CAT invalides.");
        }
        catch(Exception ex){OpenConnection064("Réglages CAT non chargés : "+ex.Message);return;}
        string modelId=saved.Model ?? "FT-891"; // Legacy settings migrate to FT-891.
        try { _=RadioProfiles074.Get(modelId); }
        catch(Exception ex){OpenConnection064(ex.Message);return;}
        if(!string.Equals(modelId,Catalog.Spec.Id,StringComparison.OrdinalIgnoreCase))
        {
            // Réglages enregistrés pour un autre poste : pas de connexion automatique avec les mauvaises commandes.
            OpenConnection064($"Les réglages enregistrés sont pour le {modelId}, le modèle actif est {Catalog.Spec.Id}. Choisis le port et connecte-toi.");
            return;
        }
        Rates.SelectedItem=saved.Baud;
        UseRts.IsChecked=saved.Rts;
        string? port=Ports.Items.OfType<string>().FirstOrDefault(p=>String.Equals(p,saved.Port,StringComparison.OrdinalIgnoreCase));
        if(port is null){OpenConnection064($"Le port {saved.Port} est introuvable. Actualise la liste ou choisis le nouveau port du poste.");return;}
        Ports.SelectedItem=port;
        await ConnectUsb064();
    }
    private static void SaveConnection064(string port,int baud,bool rts,string model)
    {
        string path=SerialPath064();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            File.WriteAllText(temporary,JsonSerializer.Serialize(new SerialSettings064(port,baud,rts,model)));
            File.Move(temporary,path,overwrite:true);
        }
        finally { if(File.Exists(temporary))File.Delete(temporary); }
    }
}
