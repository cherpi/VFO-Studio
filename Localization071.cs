using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;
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
        ["MODÈLE INCORRECT"]="WRONG MODEL",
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
        ["Filtres"]="Filters",
        ["CONSOLE DE RÉGLAGES"]="CONTROL FADERS",
        ["Recharger tous les paramètres"]="Reload all settings",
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
    // ---- Ligne d'état (Feedback) : messages composés dynamiquement, traduits à l'affichage ----
    private static readonly (string Fr,string En)[] FeedbackPhrases017=
    {
        ("Consigne annulée : mode ou bande modifié.","Power setpoint cancelled: mode or band changed."),
        ("Hors plage de fréquence.","Frequency out of range."),
        ("Fréquence B copiée dans A et relue.","Frequency B copied to A and read back."),
        ("Les deux VFO ont déjà la même fréquence.","Both VFOs already have the same frequency."),
        ("Fréquences A et B échangées et relues.","Frequencies A and B swapped and read back."),
        ("Le pas dépasse la plage de fréquence.","The step exceeds the frequency range."),
        ("Saisis une fréquence en MHz entre 0,030 et 56, avec au plus six décimales.","Enter a frequency in MHz between 0.030 and 56, with at most six decimals."),
        ("Fréquence A copiée dans B et relue. Le mode n’a pas été copié.","Frequency A copied to B and read back. The mode was not copied."),
        ("Valeurs lues. Saisis une nouvelle valeur puis clique sur Appliquer.","Values read. Enter a new value, then click Apply."),
        ("Profil exporté.","Profile exported."),
        ("Comparaison prête. Rien n’a été écrit.","Comparison ready. Nothing was written."),
        ("Aucun port COM détecté. Tu peux essayer le mode démo.","No COM port detected. You can try demo mode."),
        ("Choisis le port Enhanced du FT-891 ou lance le mode démo.","Choose the FT-891 Enhanced port or start demo mode."),
        ("VFO simulé modifié. Clique sur Lire maintenant pour le voir.","Simulated VFO changed. Click Read now to see it."),
        ("Données simulées. Aucun poste connecté.","Simulated data. No radio connected."),
        ("Fréquence lue sur le poste.","Frequency read from the radio."),
        ("Puissance non lue. Utilise Lire la puissance ou consulte le journal CAT.","Power not read. Use Read power or check the CAT log."),
        ("Puissance non lue. Consulte le journal CAT (PC;).","Power not read. Check the CAT log (PC;)."),
        (" Clique sur Lire maintenant pour réessayer."," Click Read now to retry."),
        ("Session terminée.","Session ended."),
        ("Presse-papiers occupé. Réessaie dans un instant.","Clipboard busy. Try again in a moment."),
        ("Liaison CAT potentiellement modifiée. Reconnecte avec les nouveaux réglages. ","CAT link possibly changed. Reconnect with the new settings. "),
        ("Impossible de lister les ports : ","Unable to list ports: "),
        ("Poste en émission : modification bloquée.","Radio is transmitting: change blocked."),
        ("Poste en émission : changement de bande bloqué.","Radio is transmitting: band change blocked."),
        ("Lecture seule.","Read-only."),
        ("Port CAT indisponible.","CAT port unavailable."),
        ("Écriture CAT refusée pour ce menu.","CAT write rejected for this menu."),
        ("Valeur modifiée sur le poste. Recharge les paramètres avant d'écrire.","Value changed on the radio. Reload the settings before writing."),
        ("Largeur DSP : lis d'abord la valeur avant de basculer l'état.","DSP width: read the value first before toggling the state."),
        ("Trame CAT trop longue.","CAT frame too long."),
        ("Consigne non confirmée : ","Power setpoint not confirmed: "),
        ("Mode confirmé : ","Mode confirmed: "),
        ("Consigne confirmée : ","Power setpoint confirmed: "),
        ("Puissance lue : ","Power read: "),
        ("puissance non lue","power not read"),
        (" · Mode : "," · Mode: "),
        (" · Consigne : "," · Setpoint: "),
        ("non lue","not read"),
        (" : désactivé",": disabled"),
        (" : activé",": enabled"),
        (" : déjà à cette valeur.",": already at this value."),
        (" · Confirmé par relecture"," · Confirmed by read-back"),
        (" · Démo"," · Demo"),
        ("Démo · ","Demo · "),
        ("Menus EX : disponibles pour le FT-891 uniquement dans cette version.","EX menus: available for the FT-891 only in this version."),
        ("Choisis le port Enhanced du poste ou lance le mode démo.","Choose the radio's Enhanced port or start demo mode."),
        ("Identification non lue : ","Identification not read: "),
        ("Gain RF (valeur CAT)","RF gain (CAT value)"),
        ("Niveau DNR","DNR level"),
        ("Volume AF","AF volume"),
        ("Puissance d’émission (W)","Transmit power (W)"),
        ("Mode principal","Main mode"),
        ("Sortie RF","RF output"),
        ("Préampli (0 IPO / 1 AMP)","Preamp (0 IPO / 1 AMP)"),
        ("État TX","TX state"),
        ("S-mètre","S-meter"),
        (" · relu"," · read back"),
    };
    private static readonly (Regex Pattern,string Replacement)[] FeedbackPatterns017=
    {
        (new Regex(@"^Saisis une valeur entre (.+) et (.+), pas (.+)\.$",RegexOptions.CultureInvariant),"Enter a value between $1 and $2, step $3."),
        (new Regex(@"^(\d+) valeur\(s\) indisponible\(s\)\. Voir le Journal CAT\.$",RegexOptions.CultureInvariant),"$1 value(s) unavailable. See the CAT log."),
        (new Regex(@"^Profil appliqué et relu \((\d+) modification\(s\)\)\.$",RegexOptions.CultureInvariant),"Profile applied and read back ($1 change(s))."),
        (new Regex(@"^Bande demandée : (.+?)\. VFO A relu : (.+)\.$",RegexOptions.CultureInvariant),"Requested band: $1. VFO A read back: $2."),
        (new Regex(@"^Bande (.+) : fréquence relue\.$",RegexOptions.CultureInvariant),"Band $1: frequency read back."),
        (new Regex(@"^Ouverture de (.+)…$",RegexOptions.CultureInvariant),"Opening $1…"),
        (new Regex(@"^Menu (.+) : valeur confirmée (.+)\.$",RegexOptions.CultureInvariant),"Menu $1: value confirmed $2."),
        (new Regex(@"^(.+) : demandé (\d+), relu (\d+)\.$",RegexOptions.CultureInvariant),"$1: requested $2, read back $3."),
        (new Regex(@"Le poste a refusé la commande (.+)\.$",RegexOptions.CultureInvariant),"The radio rejected the command $1."),
        (new Regex(@"^Le poste répond (ID\d{4}) \((.+)\) mais le modèle choisi est (.+)\. Choisis le bon modèle dans la liste\.$",RegexOptions.CultureInvariant),"The radio answers $1 ($2) but the selected model is $3. Choose the correct model in the list."),
        (new Regex(@"^Les réglages enregistrés sont pour le (.+), le modèle actif est (.+)\. Choisis le port et connecte-toi\.$",RegexOptions.CultureInvariant),"Saved settings are for the $1; the active model is $2. Choose the port and connect."),
        (new Regex(@"^Identité reçue : (ID\d{4}) \((.+)\) ; attendue : (ID\d{4}) \((.+)\)\.$",RegexOptions.CultureInvariant),"Identity received: $1 ($2); expected: $3 ($4)."),
        (new Regex(@"Pas de réponse CAT pour (.+)\.$",RegexOptions.CultureInvariant),"No CAT response for $1."),
    };
    private static string FeedbackToEnglish017(string text)
    {
        foreach(var (pattern,replacement) in FeedbackPatterns017)text=pattern.Replace(text,replacement);
        foreach(var (fr,en) in FeedbackPhrases017)text=text.Replace(fr,en,StringComparison.Ordinal);
        return text;
    }
    private string? feedbackFrench017,feedbackEnglish017;
    private void InitFeedbackLanguage017()
    {
        var descriptor=DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock));
        descriptor.AddValueChanged(Feedback,(_,_)=>SyncFeedbackLanguage017());
    }
    private void SyncFeedbackLanguage017()
    {
        string current=Feedback.Text;
        if(english071)
        {
            if(current==feedbackEnglish017)return;
            string translated=FeedbackToEnglish017(current);
            if(translated==current)return;
            feedbackFrench017=current;feedbackEnglish017=translated;
            Feedback.Text=translated;
        }
        else if(feedbackEnglish017 is not null&&feedbackFrench017 is not null&&current==feedbackEnglish017)
        {
            string french=feedbackFrench017;feedbackEnglish017=null;feedbackFrench017=null;
            Feedback.Text=french;
        }
    }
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
        RefreshDialLanguage017();
        SyncFeedbackLanguage017();
        RefreshFilterHeaders016();
        foreach(var filter in Catalog.Filters.Concat(Catalog.FilterExtra015))PaintQuick(filter);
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
