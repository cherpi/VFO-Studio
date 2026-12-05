using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace FT891Control;

public partial class MainWindow
{
    private const string ResetId="1701";
    private bool stopMenu;
    private readonly Dictionary<string,TextBlock> rawMenus=new(StringComparer.Ordinal);
    private readonly Dictionary<string,(TextBox Input,Button Apply)> rawEditors081=new(StringComparer.Ordinal);
    private static readonly Lazy<string[]> MenuIds=new(()=>MenuReference.SelectMany(g=>g.Items.Split('|')
        .Select((_,i)=>$"{g.Group:00}{i+1:00}")).Where(id=>id!=ResetId).ToArray());
    internal static bool IsReadableMenu(string id)=>Array.IndexOf(MenuIds.Value,id)>=0;

    private void AddMenuValueRow(Panel group,string key,string id,string item)
    {
        var row=new DockPanel { Margin=new Thickness(0,3,0,3) };
        var result=new TextBlock { Text=key==ResetId?"Action non exécutée":"—", Width=180, Foreground=Brushes.LightSkyBlue,
            TextTrimming=TextTrimming.CharacterEllipsis };
        DockPanel.SetDock(result,Dock.Right);
        row.Children.Add(result);
        row.Children.Add(new TextBlock{Text=$"{id}   {item}",Foreground=Brushes.LightSteelBlue,TextWrapping=TextWrapping.Wrap});
        group.Children.Add(row);
        if(key!=ResetId)
        {
            rawMenus.Add(key,result);
            // Only numeric, non-critical menus are eligible for raw CAT writes.
            if(!IsSafeRawWrite081(key))return;
            var editor=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(8,2,0,5)};
            var input=new TextBox{Width=100,Height=27,Background=Brushes.Black,Foreground=Brushes.White,
                ToolTip="Valeur CAT numérique brute : conserver le format lu (zéros initiaux compris)."};
            var apply=new Button{Content="Appliquer",Margin=new Thickness(8,0,0,0),Padding=new Thickness(10,3,10,3),IsEnabled=false};
            input.TextChanged+=(_,_)=>apply.IsEnabled=CanEditRaw081(key,input.Text);
            apply.Click+=async(_,_)=>await ApplyRawMenu081(key,input.Text);
            editor.Children.Add(input);editor.Children.Add(apply);group.Children.Add(editor);
            rawEditors081.Add(key,(input,apply));
        }
    }
    private void ResetMenuValues()
    {
        foreach(var cell in rawMenus.Values){cell.Text="—";cell.ToolTip=null;}
        foreach(var entry in rawEditors081.Values){entry.Input.Clear();entry.Apply.IsEnabled=false;}
        MenuProgress.Text="Aucune lecture pour cette session.";
    }
    private async Task<bool> TryReadField(CatSession link,Field field,Action<string> log)
    {
        try{Put(field,await Task.Run(()=>link.Read(field,log)));return true;}
        catch(Exception ex){ClearReading(field);log(ex.Message);return false;}
    }
    private async void ReadPower_Click(object sender,RoutedEventArgs e)=>await Work(async(link,log)=>{
        powerEdited=false;
        Feedback.Text=await TryReadField(link,Power,log)?$"Puissance lue : {Current(Power)} W.":"Puissance non lue. Consulte le journal CAT (PC;).";
    });
    private void CancelMenu_Click(object sender,RoutedEventArgs e){stopMenu=true;CancelMenu.IsEnabled=false;}
    private Task LoadAllMenus()=>Work(async(link,log)=>{
        stopMenu=false;
        CancelMenu.IsEnabled=true;
        try
        {
            ResetMenuValues();
            var known=Catalog.Menus.ToDictionary(x=>x.Prefix[2..],StringComparer.Ordinal);
            var ids=link.IsDemo?MenuIds.Value.Where(known.ContainsKey).ToArray():MenuIds.Value;
            foreach(var field in Catalog.Menus){ClearReading(field);if(rows.TryGetValue(field,out var row))row.Input.Clear();}
            if(link.IsDemo)foreach(var cell in rawMenus.Values)cell.Text="Non simulé";
            int ok=0, failed=0;
            foreach(string id in ids)
            {
                if(stopMenu || closePending)break;
                MenuProgress.Text=$"Lecture {id.Insert(2,"-")} · {ok+failed+1}/{ids.Length}…";
                if(known.TryGetValue(id,out var field))
                {
                    if(await TryReadField(link,field,log))ok++;
                    else {failed++;if(rows.TryGetValue(field,out var row))row.Current.Text="Non lu";}
                    continue;
                }
                var cell=rawMenus[id];
                try
                {
                    string raw=await Task.Run(()=>link.ReadMenu(id,log));
                    cell.Text=string.IsNullOrWhiteSpace(raw)?"(vide)":raw;
                    cell.ToolTip="Réponse CAT brute : "+raw;ok++;
                    if(rawEditors081.TryGetValue(id,out var editor))
                    {editor.Input.Text=raw;editor.Apply.IsEnabled=false;}
                }
                catch(Exception ex){cell.Text="Non lu";cell.ToolTip=ex.Message;log(ex.Message);failed++;}
            }
            string summary=$"{ok} valeur(s) lue(s), {failed} non lue(s), sur {ids.Length} prévues.";
            MenuProgress.Text=(stopMenu?"Lecture arrêtée. ":link.IsDemo?"Démo : seuls AGC et affichage sont simulés. ":"")+summary;
            Feedback.Text=MenuProgress.Text;
        }
        finally {CancelMenu.IsEnabled=false;}
    });
}
