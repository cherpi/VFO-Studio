using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace FT891Control;

public partial class MainWindow
{
    private static readonly Dictionary<string,string> Translations071=new(StringComparer.Ordinal)
    {
        ["Actualiser"]="Refresh",
        ["Aucune lecture pour cette session."]="No readings for this session.",
        ["Débit CAT (bauds)"]="CAT speed (baud)",
        ["Exemple : 14,250"]="Example: 14.250",
        ["Pas de fréquence"]="Frequency step",
        ["Tourner en glissant, à la molette ou avec les flèches du clavier"]="Drag to rotate, use the mouse wheel or arrow keys",
        ["VFO ciblé par la saisie et les raccourcis"]="VFO targeted by entry and shortcuts",
        ["Connexion USB"]="USB connection",
        ["Déconnecter"]="Disconnect",
        ["Connecter"]="Connect",
        ["HORS LIGNE"]="OFFLINE",
        ["CAT CONNECTÉ"]="CAT CONNECTED",
        ["PORT NON OUVERT"]="PORT NOT OPEN",
        ["CAT NON CONFIRMÉ"]="CAT NOT CONFIRMED",
        ["LECTURE EN PAUSE"]="READING PAUSED",
        ["DÉMONSTRATION"]="DEMO",
        ["OUVERTURE USB"]="OPENING USB",
        ["Port COM (Enhanced)"]="COM port (Enhanced)",
        ["Actualiser ports"]="Refresh ports",
        ["Suivi automatique"]="Auto refresh",
        ["Lire maintenant"]="Read now",
        ["Simuler VFO (+1 kHz)"]="Simulate VFO (+1 kHz)",
        ["Aperçu RX / TX"]="RX / TX preview",
        ["Lire les réglages radio"]="Read radio settings",
        ["Mode démo"]="Demo mode",
        ["Options et lectures manuelles"]="Options and manual readings",
        ["Pilotage"]="Control",
        ["Paramètres"]="Settings",
        ["Profils"]="Profiles",
        ["Journal CAT"]="CAT log",
        ["Copier"]="Copy",
        ["BANDES"]="BANDS",
        ["MODES"]="MODES",
        ["ACCORD"]="TUNING",
        ["PAS"]="STEP",
        ["Saisie"]="Frequency entry",
        ["Régler"]="Tune",
        ["FILTRES RÉCEPTION"]="RECEIVE FILTERS",
        ["CONSIGNE RF"]="TRANSMIT POWER",
        ["PUISSANCE D’ÉMISSION"]="TRANSMIT POWER",
        ["Puissance d’émission (W)"]="Transmit power (W)",
        ["Puissance d’émission"]="Transmit power",
        ["Application automatique après 2 s"]="Automatically apply after 2 seconds",
        ["Copier la fréquence uniquement"]="Copy frequency only",
        ["Échanger les deux fréquences, sans commande de changement de mode"]="Swap frequencies without changing modes",
        ["Charger tous les paramètres"]="Load all settings",
        ["Arrêter la lecture"]="Stop reading",
        ["Exporter profil…"]="Export profile…",
        ["Ouvrir et comparer…"]="Open and compare…",
        ["Appliquer les différences…"]="Apply differences…",
        ["Appliquer"]="Apply",
        ["Réception · RX"]="Reception · RX",
        ["VFO A · CIBLE"]="VFO A · TARGET",
        ["VFO B · CIBLE"]="VFO B · TARGET",
        ["VFO A · ACCORD"]="VFO A · TUNING",
        ["VFO B · ACCORD"]="VFO B · TUNING",
        ["Puissance de sortie · W estimés"]="Output power · estimated W",
        ["Consigne RF (W)"]="Transmit power (W)",
        ["Volume AF"]="AF volume",
        ["Gain RF (valeur CAT)"]="RF gain (CAT value)",
        ["Niveau DNR"]="DNR level",
        ["Préampli (0 IPO / 1 AMP)"]="Preamp (0 IPO / 1 AMP)",
        ["Menus 01 à 18. Le chargement lit la radio sans la modifier. Les lignes sans Appliquer affichent la réponse CAT brute."]="Menus 01 to 18. Loading reads the radio without changing it. Rows without Apply display the raw CAT response.",
        ["Lire la puissance"]="Read power",
        ["Puissance lue"]="Power read",
        ["Puissance non lue"]="Power unavailable",
        ["Réglages CAT"]="CAT settings",
        ["Lire"]="Read",
        ["Non lu"]="Not read",
        ["Non disponible"]="Unavailable",
        ["Fréquence"]="Frequency",
        ["Mode principal"]="Main mode",
        ["Aucune connexion"]="Not connected",
        ["Annuler"]="Cancel",
        ["Ouvrir"]="Open",
        ["Enregistrer"]="Save",
        ["Choisis un port COM ou lance le mode démo."]="Choose a COM port or start demo mode."
    };
    private readonly Dictionary<DependencyObject,string> sourceLabels071=new();
    private bool languageReady071;
    private bool english071;
    private DispatcherTimer? languageTimer071;
    private static string LanguageFile071()=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FT891Control","language.json");
    private static string Translate071(string value,bool english)
    {
        if(!english)return value;
        if(Translations071.TryGetValue(value,out string? t))return t;
        if(value.EndsWith(" W à appliquer",StringComparison.Ordinal))return value.Replace(" W à appliquer"," W pending");
        return value;
    }
    private void InitializeLanguage071()
    {
        string language="fr";
        try{if(File.Exists(LanguageFile071()))language=JsonSerializer.Deserialize<string>(File.ReadAllText(LanguageFile071()))??"fr";}catch{}
        english071=language=="en";
        languageReady071=true;
        LanguagePicker071.SelectedIndex=english071?1:0;
        languageTimer071=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
        languageTimer071.Tick+=(_,_)=>ApplyLanguage071();
        languageTimer071.Start();
        Closed+=(_,_)=>languageTimer071.Stop();
        ApplyLanguage071();
    }
    private void LanguagePicker071_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(!languageReady071)return;
        english071=LanguagePicker071.SelectedIndex==1;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LanguageFile071())!);
            File.WriteAllText(LanguageFile071(),JsonSerializer.Serialize(english071?"en":"fr"));
        }
        catch(Exception ex){Append("Language preference: "+ex.Message);}
        ApplyLanguage071();
    }
    private void ApplyLanguage071()
    {
        if(!languageReady071)return;
        Visit071(this);
        TranslateSettings089();
        RefreshFaders089();
    }
    private void Visit071(DependencyObject node)
    {
        if(node is TextBlock tb)UpdateLabel071(node,tb.Text,v=>tb.Text=v);
        else if(node is ContentControl cc && cc.Content is string content)UpdateLabel071(node,content,v=>cc.Content=v);
        else if(node is HeaderedContentControl hc && hc.Header is string header)UpdateLabel071(node,header,v=>hc.Header=v);
        else if(node is HeaderedItemsControl hi && hi.Header is string head)UpdateLabel071(node,head,v=>hi.Header=v);
        // Traverse both visual and logical children: TabItem content may be unrealized until selected.
        int count=VisualTreeHelper.GetChildrenCount(node);
        for(int i=0;i<count;i++)Visit071(VisualTreeHelper.GetChild(node,i));
        if(node is TabControl tabs)
            foreach(var item in tabs.Items)if(item is TabItem tab)
            {
                if(tab.Header is string title)UpdateLabel071(tab,title,v=>tab.Header=v);
                if(tab.Content is DependencyObject tabBody && tabBody is Visual && !IsVisualDescendant071(tab,tabBody))Visit071(tabBody);
            }
    }
    private static bool IsVisualDescendant071(DependencyObject parent,DependencyObject child)
    {
        for(DependencyObject? n=child;n!=null;n=VisualTreeHelper.GetParent(n))if(ReferenceEquals(n,parent))return true;
        return false;
    }
    private void UpdateLabel071(DependencyObject node,string current,Action<string> write)
    {
        if(!sourceLabels071.TryGetValue(node,out var source))
        {
            if(Translations071.ContainsKey(current))source=current;
            else
            {
                foreach(var kv in Translations071)if(kv.Value==current){source=kv.Key;break;}
                if(source is null)return;
            }
            sourceLabels071[node]=source;
        }
        string desired=Translate071(source,english071);
        if(current!=desired)
        {
            // Some labels are updated by CAT; do not overwrite live values.
            if(current!=source && current!=Translate071(source,true))
            {
                if(Translations071.ContainsKey(current)){sourceLabels071[node]=current;desired=Translate071(current,english071);}
                else return;
            }
            write(desired);
        }
    }
}
