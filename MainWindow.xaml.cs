using System.ComponentModel;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace FT891Control;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Queue<string> lines = new();
    private CatSession? session;
    private bool busy;
    private bool autoPaused;
    private bool closePending;
    private TaskCompletionSource<bool>? pollDone;
    private bool journalDirty;

    public MainWindow()
    {
        Catalog.Use(RadioSpecs090.LoadSelected());   // modèle de radio : fixé au démarrage, avant la construction de l'interface
        InitializeComponent();
        // Version unique : lue depuis le projet (FT891Control.csproj <Version>) pour le titre ET le bandeau.
        var asmVersion=typeof(MainWindow).Assembly.GetName().Version;
        string versionText=asmVersion is null?"?":$"{asmVersion.Major}.{asmVersion.Minor}.{asmVersion.Build}";
        Title=$"VFO Studio | HB9VIV | v{versionText} | {Catalog.Spec.Id}";
        VersionText016.Text=$"  |  RADIO CONTROL CONSOLE  ·  HB9VIV  ·  V{versionText}";
        InitFeedbackLanguage017();
        InitRadioModel074();
        Rates.ItemsSource = new[] { 4800, 9600, 19200, 38400 };
        Rates.SelectedIndex = 0;
        timer.Tick += async (_, _) =>
        {
            if (AutoRead.IsChecked == true && !autoPaused) await ReadAsync(background: true);
        };
        InitFeatures();
        if(!Catalog.Spec.HasMenus)
        {
            // Les menus EX (onglet Paramètres) ont une autre numérotation sur FT-991A / FTDX3000 : non portés dans cette version.
            SettingsTab087.IsEnabled=false;
            SettingsTab087.ToolTip="Menus EX : disponibles pour le FT-891 uniquement dans cette version. / EX menus: FT-891 only in this version.";
        }
        MainTabs.SelectionChanged += (_, e) =>
        {
            if(!ReferenceEquals(e.Source,MainTabs))return;
            if(JournalTab.IsSelected)RenderJournal();
            if(SettingsTab087.IsSelected) _=OpenSettings087();
        };
        LoadPorts();
        UpdateControls();
        InitFaders089();
        Loaded+=RestoreConnection064;
        Loaded+=(_,_)=>InitializeLanguage071();
    }

    private void LoadPorts()
    {
        var selected = Ports.SelectedItem as string;
        try
        {
            var names = SerialPort.GetPortNames().Distinct().OrderBy(x => x.Length).ThenBy(x => x).ToArray();
            Ports.ItemsSource = names;
            if (selected is not null && names.Contains(selected)) Ports.SelectedItem = selected;
            else Ports.SelectedIndex = -1; // Ne pas deviner quel port est le port Enhanced.
            if (names.Length == 0) Feedback.Text = "Aucun port COM détecté. Tu peux essayer le mode démo.";
            else Feedback.Text = "Choisis le port Enhanced du poste ou lance le mode démo.";
        }
        catch (Exception ex) { Feedback.Text = "Impossible de lister les ports : " + ex.Message; }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadPorts();

    private async void Connect_Click(object sender,RoutedEventArgs e)
    {
        if(!busy && session is not null)await DisconnectAsync();
    }
    private async void ConnectUsbClick064(object sender,RoutedEventArgs e)=>await ConnectUsb064();
    private async Task ConnectUsb064()
    {
        if(busy||closePending||session is not null)return;
        if(Ports.SelectedItem is not string name||Rates.SelectedItem is not int baud)
        {OpenConnection064("Choisis le port COM Enhanced et le débit CAT.");return;}
        bool rts=UseRts.IsChecked==true;
        IRadioProfile074 profile;
        try{profile=SelectedRadioProfile074;}
        catch(Exception ex){OpenConnection064(ex.Message);return;}
        busy=true;
        SetStatus("OUVERTURE USB", "#F6CB82");
        Feedback.Text=$"Ouverture de {name}…";
        UpdateControls();
        try
        {
            session=await Task.Run(()=>CatSession.Open(name,baud,rts,profile));
            Append($"{name} ouvert : {baud} bauds, 8N2, CAT RTS {(rts?"ON":"OFF")}.");
        }
        catch(Exception ex)
        {
            SetStatus("PORT NON OUVERT", "#F6CB82");
            OpenConnection064($"Impossible d’ouvrir {name} : {ex.Message}");
            Append(ex.Message);
        }
        finally { FinishOperation(); }
        if(session is null||closePending)return;
        if(!await VerifyRadioId090(profile))return;     // refuse d'envoyer les commandes d'un modèle à un autre poste
        autoPaused=false;
        await ReadAsync();
        if(closePending||session is null||busy)return;
        if(!ready)
        {
            string message=Feedback.Text;
            await DisconnectAsync();
            if(closePending)return;
            SetStatus("CAT NON CONFIRMÉ", "#F6CB82");
            OpenConnection064($"{name} ne répond pas au CAT. Vérifie le débit et CAT RTS. {message}");
            return;
        }
        try{SaveConnection064(name,baud,rts,profile.ModelId);}
        catch(Exception ex){Append("Réglages de connexion non enregistrés : "+ex.Message);}
        ConnectionOptions064.IsExpanded=false;
        timer.Start();
    }

    // Contrôle d'identité (ID;) : ID0650 = FT-891, ID0670 = FT-991A, ID0462 = FTDX3000.
    // Une réponse absente ou illisible n'empêche pas la connexion ; une identité DIFFÉRENTE l'interrompt.
    private async Task<bool> VerifyRadioId090(IRadioProfile074 profile)
    {
        if(session is not { } link)return false;
        busy=true;UpdateControls();
        string? id=null;var lines=new List<string>();
        try{id=await Task.Run(()=>link.ReadIdentification090(lines.Add));}
        catch(Exception ex){lines.Add("Identification non lue : "+ex.Message);}
        finally{AppendBatch(lines);FinishOperation();}
        if(closePending||session is null)return false;
        if(id is null||id==profile.IdCode)return true;
        string detected=RadioSpecs090.NameFromIdCode(id);
        Append($"Identité reçue : ID{id} ({detected}) ; attendue : ID{profile.IdCode} ({profile.ModelId}).");
        await DisconnectAsync();
        if(closePending)return false;
        SetStatus("MODÈLE INCORRECT","#F6CB82");
        OpenConnection064($"Le poste répond ID{id} ({detected}) mais le modèle choisi est {profile.ModelId}. Choisis le bon modèle dans la liste.");
        return false;
    }

    private async void Demo_Click(object sender, RoutedEventArgs e)
    {
        if (busy || session is not null) return;
        session = CatSession.Simulation(SelectedRadioProfile074);
        autoPaused = false;
        Append("Mode démo : aucun port ouvert, aucune donnée envoyée au poste.");
        UpdateControls();
        timer.Start();
        await ReadAsync();
    }

    private async void Read_Click(object sender, RoutedEventArgs e)
    {
        if (busy || closePending || session is null) return;
        if (pollDone is { } pending)
        {
            busy = true;
            await pending.Task;
            busy = false;
            if (closePending) { FinishOperation(); return; }
        }
        skipped.Clear();
        await ReadAsync();
    }
    private async void DemoKnob_Click(object sender, RoutedEventArgs e) => await Work((link, trace) =>
    {
        if (!link.IsDemo) return Task.CompletedTask;
        link.TurnDemoDial();
        if (AutoRead.IsChecked == true) Put(Catalog.A, link.ReadFrequency(trace));
        else Feedback.Text = "VFO simulé modifié. Clique sur Lire maintenant pour le voir.";
        return Task.CompletedTask;
    });
    private async Task ReadAsync(bool background = false)
    {
        if (session is not { } link || busy || pollDone is not null || closePending) return;
        var completed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        pollDone = completed;
        var trace = new List<string>();
        bool wasReady = ready;
        int skippedBefore = skipped.Count;
        try
        {
            Put(Catalog.A, await Task.Run(() => link.ReadFrequency(trace.Add)));
            ready = true; autoPaused = false;
            if (!wasReady)
            {
                SetStatus(link.IsDemo ? "DÉMONSTRATION" : "CAT CONNECTÉ", "#79E1B5");
                Feedback.Text = link.IsDemo ? "Données simulées. Aucun poste connecté." : "Fréquence lue sur le poste.";
            }
            if (!wasReady && !busy && !closePending)
            {
                foreach (var field in Catalog.Rx.OrderByDescending(f=>f==Power))
                {
                    if (busy || closePending) break;
                    await TryReadField(link,field,trace.Add);
                }
                if (!busy && !closePending)
                    Feedback.Text=(link.IsDemo?"Démo · ":"")+(readings.ContainsKey(Power)?$"Puissance lue : {Current(Power)} W.":"Puissance non lue. Utilise Lire la puissance ou consulte le journal CAT.");
            }
            if (!busy && !closePending && !(await ReadAnalogPanel(link,trace)))
            {
                bool bandReloaded=await ReloadBand052(link,trace.Add,background:true);
                await ReadExtra(link,trace,bandReloaded);
                if(!busy&&!closePending&&!bandReloaded) await RefreshPower051(link,trace.Add);
                if(!busy&&!closePending) await ReadLcd080(link,trace.Add);
            }
        }
        catch (Exception ex)
        {
            autoPaused = true;
            ResetFeatures();
            SetStatus("LECTURE EN PAUSE", "#F6CB82");
            Feedback.Text = ex.Message + " Clique sur Lire maintenant pour réessayer.";
            trace.Add("Erreur : " + ex.Message);
        }
        finally
        {
            if (!background || !wasReady || autoPaused || skipped.Count != skippedBefore || trace.Any(x=>x.StartsWith("Bande VFO A :",StringComparison.Ordinal))) AppendBatch(trace);
            pollDone = null;
            PaintLcd080();
            if (wasReady != ready && !busy && !closePending) UpdateControls();
            completed.TrySetResult(true);
            if (closePending && !busy) _ = Dispatcher.BeginInvoke(new Action(Close));
        }
    }

    private async Task DisconnectAsync()
    {
        if (busy || session is not { } link) return;
        timer.Stop();
        busy = true;
        if (pollDone is { } pending) await pending.Task;
        session = null;
        dialDelta064=0;
        dialTimer064.Stop();
        ResetFeatures();
        UpdateControls();
        try { await Task.Run(link.Dispose); }
        catch (Exception ex) { Append("Fermeture du port : " + ex.Message); }
        finally
        {
            PaintDigits();
            SetStatus("HORS LIGNE", "#BFD0E3");
            Feedback.Text = "Session terminée.";
            Append("Session terminée.");
            FinishOperation();
        }
    }

    private void FinishOperation()
    {
        busy = false;
        UpdateControls();
        if (closePending) _ = Dispatcher.BeginInvoke(new Action(Close));
    }

    private void UpdateControls()
    {
        UpdateRadioModel074();
        bool idle = !busy && !closePending;
        Ports.IsEnabled = Rates.IsEnabled = UseRts.IsEnabled = RefreshPorts.IsEnabled = idle && session is null;
        Demo.IsEnabled = idle && session is null;
        AdvancedDemo064.IsEnabled = idle && session is null;
        Connect.IsEnabled = idle && session is not null;
        ReadNow.IsEnabled = idle && session is not null;
        DemoKnob.Visibility = session?.IsDemo == true ? Visibility.Visible : Visibility.Collapsed;
        DemoKnob.IsEnabled = idle;
        UpdateFeatures();
    }

    private void SetStatus(string text, string color)
    {
        StatusBadge.Text = text;
        StatusBadge.Foreground = (Brush)new BrushConverter().ConvertFromString(color)!;
    }

    private void Append(string text) => AppendBatch(new[] { text });
    private void AppendBatch(IEnumerable<string> entries)
    {
        bool changed = false;
        foreach (var text in entries) { lines.Enqueue($"{DateTime.Now:HH:mm:ss.fff}   {text}"); changed = true; }
        if (!changed) return;
        while (lines.Count > 250) lines.Dequeue();
        LogPreview.Text = string.Join(Environment.NewLine, lines.TakeLast(2));
        journalDirty = true;
        if (JournalTab.IsSelected) RenderJournal();
    }
    private void RenderJournal()
    {
        if (!journalDirty || Log is null) return;
        Log.Text = string.Join(Environment.NewLine, lines);
        Log.ScrollToEnd();
        journalDirty = false;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (lines.Count == 0) return;
        try { Clipboard.SetText(string.Join(Environment.NewLine, lines)); }
        catch (ExternalException) { Feedback.Text = "Presse-papiers occupé. Réessaie dans un instant."; }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel) return;
        closePending = true;
        timer.Stop();
        if (busy || pollDone is not null) { e.Cancel = true; return; }
        if (session is not null) { e.Cancel = true; _ = DisconnectAsync(); }
    }
}
