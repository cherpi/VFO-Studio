using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace VFOStudio;
public partial class MainWindow
{
    public sealed record SavedProfile(int Version,string Model,bool Demo,Dictionary<string,int> Values);
    private readonly Dictionary<Field,(TextBlock Current,TextBox Input,Button Apply)> rows=new();
    private readonly Dictionary<Field,int> readings=new();
    private readonly HashSet<Field> skipped=new();
    private bool ready, powerSync, powerEdited;
    private readonly Dictionary<Field,Slider> sliders = new();
    private static readonly Field Power = Catalog.Rx.Single(x => x.Prefix == "PC");
    private SavedProfile? candidate;
    private void InitFeatures()
    {
        Vfo.ItemsSource=new[]{"VFO A","VFO B"}; Vfo.SelectedIndex=0;
        StepSize.ItemsSource = new[] { "10 Hz", "100 Hz", "1 kHz", "5 kHz", "10 kHz" };
        StepSize.SelectedIndex = 1;
        foreach (var (name,hz,code) in Catalog.Spec.Bands)
        {
            var button=new Button{Content=name,Padding=new Thickness(8,6,8,6),Margin=new Thickness(0,0,5,4)};
            if(code is null)SetTip092(button,()=>TrF("Accord VFO A à {0} MHz (sans commande BS)",FormatMHz092(hz)));
            else SetTip092(button,"Sélection de la bande {0}",name);
            button.Click+=async (_,_)=>await SelectRadioBand053(name,hz); Bands.Children.Add(button);
        }
        Bands.Columns=Math.Max(6,(Catalog.Spec.Bands.Length+1)/2);Bands.Rows=2;
        foreach(var field in Catalog.Rx.Where(x=>x!=Power)) MakeRow(field,RxList);
        InitV04();
        InitAtu092();
    }
    private void MakeRow(Field f,Panel panel)
    {
        var row=new WrapPanel{Margin=new Thickness(0,6,0,0)};
        var label=new TextBlock{Text=f.Label,Foreground=Brushes.White,Width=(panel==RxList?162:290),VerticalAlignment=VerticalAlignment.Center};
        var now=new TextBlock{Text="—",Foreground=Brushes.LightSkyBlue,Width=65,VerticalAlignment=VerticalAlignment.Center};
        var input=new TextBox{Width=70,Margin=new Thickness(0,0,8,0),VerticalContentAlignment=VerticalAlignment.Center};
        var button=new Button{Content="Appliquer"};
        SetTip092(button,"{0} à {1}, pas {2}",f.Min,f.Max,f.Step);
        button.Click+=async (_,_)=>{
            if(!int.TryParse(input.Text.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out int v)||!f.Valid(v))
            {Feedback.Text=$"Saisis une valeur entre {f.Min} et {f.Max}, pas {f.Step}.";return;}
            await Set(f,v);
        };
        row.Children.Add(label);row.Children.Add(now);
        if(panel==RxList)
        {
            var slider=new Slider{Minimum=f.Min,Maximum=f.Max,Value=f.Min,TickFrequency=f.Step,IsSnapToTickEnabled=true, Width=95, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,8,0)};
            slider.ValueChanged+=(_,e)=>input.Text=((int)e.NewValue).ToString(CultureInfo.InvariantCulture);
            sliders.Add(f,slider);row.Children.Add(slider);
        }
        row.Children.Add(input);row.Children.Add(button);
        row.Children.Add(InfoButton083(Help083(f.Prefix.StartsWith("EX")?f.Prefix[2..]:f.Prefix,f.Label,$"Plage : {f.Min} à {f.Max} ; pas : {f.Step}.")));
        rows.Add(f,(now,input,button));panel.Children.Add(row);
    }
    private async void StepUp_Click(object s,RoutedEventArgs e)=>await Step(1);
    private async void StepDown_Click(object s,RoutedEventArgs e)=>await Step(-1);
    private Task Step(int direction)
    {
        var f=Selected;
        int delta=direction*(new[]{10,100,1000,5000,10000})[Math.Clamp(StepSize.SelectedIndex,0,4)];
        return Work(async (link,log)=>{
            int current=await Task.Run(()=>link.Read(f,log));
            if(closePending)return;
            if(!f.Valid(current+delta)){Feedback.Text="Le pas dépasse la plage de fréquence.";return;}
            ClearReading(f);
            int actual=await Task.Run(()=>link.Write(f,current+delta,log));
            Put(f,actual);Feedback.Text=$"{f.Label} : {Format(f,actual)} · relu";
        });
    }
    private void PowerSlider_Changed(object s,RoutedPropertyChangedEventArgs<double> e)
    {
        if(powerSync||!IsInitialized||PowerValue is null||!readings.ContainsKey(Power))return;
        powerEdited=true;ShowText(PowerValue,$"{(int)e.NewValue} W à appliquer");
    }
    private async void Power_Click(object s,RoutedEventArgs e)
    {
        int value=(int)PowerSlider.Value;
        await Set(Power,value);
    }
    private Field Selected=>Vfo.SelectedIndex==1?Catalog.B:Catalog.A;
    private async void Tune_Click(object s,RoutedEventArgs e)
    {
        decimal low=Catalog.A.Min/1000000m,high=Catalog.A.Max/1000000m;       // limites du poste choisi (FT-891 : 56 MHz, FTDX3000 : 60 MHz, FT-991A : 470 MHz)
        if(!decimal.TryParse(MHz.Text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out decimal value)|| value<low||value>high||value*1000000m!=decimal.Truncate(value*1000000m))
        {Feedback.Text=$"Saisis une fréquence en MHz entre {low.ToString("0.000",CultureInfo.InvariantCulture).Replace('.',',')} et {high.ToString("0.######",CultureInfo.InvariantCulture).Replace('.',',')}, avec au plus six décimales.";return;}
        await Set(Selected,(int)(value*1000000m));
    }
    private async void CopyVfo_Click(object s,RoutedEventArgs e)=>await Work(async (link,log)=>{
        int v=await Task.Run(()=>link.Read(Catalog.A,log));
        if(closePending)return;
        Put(Catalog.B,await Task.Run(()=>link.Write(Catalog.B,v,log)));
        Feedback.Text="Fréquence A copiée dans B et relue. Le mode n’a pas été copié.";
    });
    private Task Set(Field f,int value)=>Work(async (link,log)=>{
        int before=await Task.Run(()=>link.Read(f,log)); if(f==Power)powerEdited=false; Put(f,before);
        if(closePending)return;
        if(before==value){Feedback.Text=f.Label+" : déjà à cette valeur.";return;}
        string update=$"{f.Label} : {Format(f,before)} → {Format(f,value)}";
        if(Catalog.Menus.Contains(f)&&!link.IsDemo&&!Confirm(update+"\n\nEnregistrer sur le poste ?"))return;
        ClearReading(f);
        Put(f,await Task.Run(()=>link.Write(f,value,log)));
        Feedback.Text=update+(link.IsDemo?" · Démo":" · Confirmé par relecture");
    });
    private async void ReadRx_Click(object s,RoutedEventArgs e)=>await ReadRows(Catalog.Rx);
    private async void ReadMenus_Click(object s,RoutedEventArgs e)=>await LoadAllMenus();
    private Task ReadRows(IEnumerable<Field> fields)=>Work(async (link,log)=>{
        int errors=0;
        if(ReferenceEquals(fields,Catalog.Rx))powerEdited=false;
        foreach(var f in fields){ if(closePending)break; try{Put(f,await Task.Run(()=>link.Read(f,log)));}catch(Exception ex){errors++;ClearReading(f);log(ex.Message);} }
        Feedback.Text=errors==0?"Valeurs lues. Saisis une nouvelle valeur puis clique sur Appliquer.":$"{errors} valeur(s) indisponible(s). Voir le Journal CAT.";
    });
    private async Task ReadExtra(CatSession link,List<string> log,bool bandReloaded=false)
    {
        foreach(var f in new[]{Catalog.B,Catalog.Mode,Catalog.Meter}.Concat(Catalog.Filters).Concat(Catalog.FilterExtra015).Concat(Catalog.FaderExtra))
        {
            if(closePending||busy||skipped.Contains(f)||(bandReloaded&&(f==Catalog.Mode||Catalog.Filters.Contains(f))))continue;
            if((Catalog.Filters.Contains(f)||Catalog.FilterExtra015.Contains(f))&&readings.TryGetValue(Catalog.Mode,out int mode)&&!FilterAvailable(f,mode))
            {if(readings.ContainsKey(f))ClearReading(f);continue;}
            if(Catalog.FaderExtra.Contains(f)||Catalog.FilterExtra015.Contains(f))
            {
                int? level=await Task.Run(()=>link.TryReadFader013(f,log.Add));
                if(level is int known)Put(f,known);
                else{skipped.Add(f);if(readings.ContainsKey(f))ClearReading(f);RefreshFaders089();}
                continue;
            }
            try{Put(f,await Task.Run(()=>link.Read(f,log.Add)));}
            catch(Exception ex){skipped.Add(f);ClearReading(f);log.Add(ex.Message+" Réessai via Lire maintenant.");}
        }
    }
    private async Task Work(Func<CatSession,Action<string>,Task> action)
    {
        if(busy||closePending||!ready||session is not {} link)return;
        busy=true;UpdateControls();var log=new List<string>();
        try{if(pollDone is { } pending)await pending.Task; if(!closePending && ready)
            {
                await action(link,log.Add);
                if(!closePending)await ReloadBand052(link,log.Add,background:false);
            }}catch(Exception ex){Feedback.Text=ex.Message;log.Add("Erreur : "+ex.Message);}
        finally{AppendBatch(log);FinishOperation();}
    }
    private static string Format(Field f,int v)=> f==Catalog.Mode?Catalog.Modes.First(m=>m.Code==v).Name:(f==Catalog.A||f==Catalog.B)?v.ToString("N0",CultureInfo.InvariantCulture).Replace(',','\u202f')+" Hz":v.ToString(CultureInfo.InvariantCulture);
    private static void ShowText(TextBlock control,string text){if(control.Text!=text)control.Text=text;}
    private string Current(Field f)=>readings.TryGetValue(f,out int v)?Format(f,v):"—";
    private void Paint(Field f)
    {
        PaintQuick(f);
        if(f==Catalog.Spec.Atu||f==Catalog.Spec.Antenna)PaintAtu092();
        if(f==Catalog.A||f==Catalog.B)RefreshDial065();
        if(f==Catalog.A)PaintDigits();
        else if(f==Catalog.B)ShowText(FrequencyB,Current(f));
        else if(f==Catalog.Mode)
        {
            SyncMode();
            foreach(var filter in Catalog.Filters.Concat(Catalog.FilterExtra015)) {skipped.Remove(filter);PaintQuick(filter);}
            foreach(var extra in Catalog.FaderExtra)skipped.Remove(extra);
        }
        else if(f==Catalog.Meter)PaintSUnits();
        else if(f==Power&&!powerEdited)
        {
            if(readings.TryGetValue(f,out int watts))
            {powerSync=true;PowerSlider.Value=watts;powerSync=false;ShowText(PowerValue,$"{watts} W");}
            else ShowText(PowerValue,"—");
        }
        else if(rows.TryGetValue(f,out var row))
        {
            bool first=row.Current.Text is "—" or "Non lu";
            ShowText(row.Current,Current(f));
            if(first&&readings.TryGetValue(f,out int value))
            {if(sliders.TryGetValue(f,out var slider))slider.Value=value;row.Input.Text=row.Current.Text;}
        }
    }
    private void Put(Field f,int value)
    {
        bool changed=!readings.TryGetValue(f,out int old)||old!=value;
        readings[f]=value;skipped.Remove(f);
        if(changed||f==Power)Paint(f);
        RefreshFaders089();
    }
    private void ClearReading(Field f){readings.Remove(f);Paint(f);}
    private void ResetFeatures()
    {
        ready=false;skipped.Clear();readings.Clear();powerEdited=false;
        lcdFrames080.Clear();lcdSession080=null;lcdPoRaw080=null;PaintLcd080();
        foreach(var f in Catalog.All)Paint(f);
        foreach(var row in rows.Values)row.Input.Clear();
        ResetMenuValues();
        txStatusFailed=false;lastPower051=null;ResetBand052();CancelPending051();Highlight051();ShowTx(false);ClearTx();SyncMode();
        candidate=null;Preview.Clear();MHz.Clear();
    }
    private void UpdateFeatures()
    {
        bool available=ready&&!closePending&&!busy;
        Tuning.IsEnabled=Bands.IsEnabled=RxList.IsEnabled=CopyVfo.IsEnabled=CopyReverse.IsEnabled=Swap.IsEnabled=available;
        Digits.IsEnabled=available;
        ModeButtons.IsEnabled=available&&(!txVisible||session is {IsDemo:true});
        PreviewGauges.Visibility=session is {IsDemo:true}?Visibility.Visible:Visibility.Collapsed;
        foreach(var filter in Catalog.Filters.Concat(Catalog.FilterExtra015))PaintQuick(filter);
        PaintAtu092();
        ReadRx.IsEnabled=ReadMenus.IsEnabled=ExportProfile.IsEnabled=ImportProfile.IsEnabled=available;
        ApplyProfile.IsEnabled=available&&candidate is not null;
        PowerSlider.IsEnabled=available&&readings.ContainsKey(Power)&&readings.ContainsKey(Catalog.Mode)&&(!txVisible||session is {IsDemo:true});
        foreach(var pair in rows)
        {
            bool loaded=readings.ContainsKey(pair.Key);
            pair.Value.Apply.IsEnabled=available&&loaded;
            pair.Value.Input.IsEnabled=available&&loaded;
            if(sliders.TryGetValue(pair.Key,out var slider))slider.IsEnabled=loaded;
        }
    }
    private bool Confirm(string message)=>!closePending&&MessageBox.Show(this,Translate092(message),"VFO Studio",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes&&!closePending;
    private static Dictionary<string,int> Capture(CatSession link,Action<string> log)=>Catalog.Profile.ToDictionary(f=>f.Prefix,f=>link.Read(f,log));
    private static string Diff(Dictionary<string,int> old,SavedProfile data)=>string.Join(Environment.NewLine,Catalog.Profile.Where(f=>old[f.Prefix]!=data.Values[f.Prefix]).Select(f=>$"{f.Label} : {Format(f,old[f.Prefix])} → {Format(f,data.Values[f.Prefix])}"));
    private async void Export_Click(object s,RoutedEventArgs e)=>await Work(async (link,log)=>{
        var data=new SavedProfile(1,Catalog.Spec.Id,link.IsDemo,await Task.Run(()=>Capture(link,log)));
        if(closePending)return;
        var dialog=new SaveFileDialog{Filter=$"Profil {Catalog.Spec.Id} (*.json)|*.json",DefaultExt=".json",FileName=link.IsDemo?$"{Catalog.Spec.Id}-demo.json":$"{Catalog.Spec.Id}-profil.json"};
        if(dialog.ShowDialog(this)!=true)return;
        await File.WriteAllTextAsync(dialog.FileName,JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true}));
        Feedback.Text="Profil exporté.";
    });
    private async void Import_Click(object s,RoutedEventArgs e)=>await Work(async (link,log)=>{
        var dialog=new OpenFileDialog{Filter=$"Profil {Catalog.Spec.Id} (*.json)|*.json"};if(dialog.ShowDialog(this)!=true)return;
        candidate=null;Preview.Clear();
        if(new FileInfo(dialog.FileName).Length>32768)throw new InvalidDataException("Profil trop volumineux.");
        var data=JsonSerializer.Deserialize<SavedProfile>(await File.ReadAllTextAsync(dialog.FileName));
        if(data is null||data.Version!=1||data.Model!=Catalog.Spec.Id||data.Demo!=link.IsDemo||data.Values is null||data.Values.Count!=Catalog.Profile.Count()||Catalog.Profile.Any(f=>!data.Values.TryGetValue(f.Prefix,out int v)||!f.Valid(v)))
            throw new InvalidDataException("Profil invalide ou incompatible. Les profils de démo ne s’appliquent pas au poste.");
        string diff=Diff(await Task.Run(()=>Capture(link,log)),data);
        Preview.Text=diff.Length==0?Tr("Aucune différence."):Translate092(diff);candidate=data;Feedback.Text="Comparaison prête. Rien n’a été écrit.";
    });
    private async void ApplyProfile_Click(object s,RoutedEventArgs e)=>await Work(async (link,log)=>{
        if(candidate is not {} data||data.Demo!=link.IsDemo)return;
        var before=await Task.Run(()=>Capture(link,log));string diff=Diff(before,data);
        Preview.Text=diff.Length==0?Tr("Aucune différence."):Translate092(diff);
        if(diff.Length==0||!Confirm(diff+"\n\nAppliquer ? Les changements déjà effectués restent en cas d’arrêt."))return;
        int confirmed=0;
        try
        {
            foreach(var f in Catalog.Profile)
            {
                if(closePending)return;
                int wanted=data.Values[f.Prefix];int now=await Task.Run(()=>link.Read(f,log));
                if(now==wanted)continue;
                if(before[f.Prefix]==wanted)throw new InvalidDataException(f.Label+" a changé depuis la comparaison. Compare à nouveau.");
                if(closePending)return;
                ClearReading(f);Put(f,await Task.Run(()=>link.Write(f,wanted,log)));confirmed++;
            }
            var final=await Task.Run(()=>Capture(link,log));foreach(var f in Catalog.Profile)Put(f,final[f.Prefix]);
            string remaining=Diff(final,data);Preview.Text=remaining.Length==0?Tr("Aucune différence."):Translate092(remaining);
            if(remaining.Length!=0)throw new InvalidDataException("Des réglages dépendants ont changé. Voir les différences restantes.");
            Feedback.Text=$"Profil appliqué et relu ({confirmed} modification(s)).";
        }
        catch(Exception ex){candidate=null;throw new InvalidDataException($"Profil arrêté après {confirmed} modification(s) confirmée(s). {ex.Message}",ex);}
    });
}
