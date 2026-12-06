using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace VFOStudio;

// Langues : fr (langue source), en, de, it, es, pt. Les textes sont dans Languages092.cs.
public partial class MainWindow
{
    private readonly Dictionary<DependencyObject,string> sourceLabels071=new();
    private bool languageReady071;
    private string languageCode092="fr";
    private DispatcherTimer? languageTimer071;
    private static string LanguageFile071()=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VFO-Studio","language.json");

    // Colonne de Languages092 pour la langue active ; -1 = français (aucune traduction).
    private int LanguageIndex092=>languageCode092 switch{"en"=>0,"de"=>1,"it"=>2,"es"=>3,"pt"=>4,_=>-1};

    // Traduit un texte français complet ; sinon traduit les fragments / motifs connus ; sinon renvoie le texte tel quel.
    private string Translate092(string french)
    {
        int i=LanguageIndex092;
        if(i<0||string.IsNullOrEmpty(french))return french;
        if(Strings092.TryGetValue(french,out var t))return t[i];
        return TranslateText092(french,i);
    }
    private string Tr(string french)=>Translate092(french);
    // Texte à trous : le modèle français contient {0}, {1}… remplacés après traduction.
    private string TrF(string french,params object[] args)=>string.Format(CultureInfo.InvariantCulture,Translate092(french),args);
    private static string TranslateText092(string text,int i)
    {
        foreach(var (pattern,t) in Patterns092)text=pattern.Replace(text,t[i]);
        foreach(var (fr,t) in Phrases092)text=text.Replace(fr,t[i],StringComparison.Ordinal);
        return text;
    }

    // ---- Textes composés par le programme en français (ligne d'état, progression des menus) :
    //      traduits à l'affichage, et re-traduits (ou restaurés) quand on change de langue. ----
    private readonly List<TextBlock> trackedTexts092=new();
    private readonly Dictionary<TextBlock,(string Source,string Shown)> dynamicTexts092=new();
    private void TrackDynamicText092(TextBlock block)
    {
        trackedTexts092.Add(block);
        var descriptor=DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock));
        descriptor.AddValueChanged(block,(_,_)=>SyncDynamicText092(block));
    }
    private void InitFeedbackLanguage017()
    {
        TrackDynamicText092(Feedback);
        TrackDynamicText092(MenuProgress);
    }
    private void SyncDynamicText092(TextBlock block)
    {
        string current=block.Text;
        if(dynamicTexts092.TryGetValue(block,out var state)&&current==state.Shown)
        {
            // Texte produit par nous : on le re-traduit (ou on le restaure en français) si la langue a changé.
            string wanted=Translate092(state.Source);
            if(wanted==current)return;
            if(languageCode092=="fr")dynamicTexts092.Remove(block);
            else dynamicTexts092[block]=(state.Source,wanted);
            block.Text=wanted;
            return;
        }
        // Nouveau texte posé par le programme (en français).
        dynamicTexts092.Remove(block);
        if(languageCode092=="fr")return;
        string translated=Translate092(current);
        if(translated==current)return;
        dynamicTexts092[block]=(current,translated);
        block.Text=translated;
    }
    // Info-bulles posées par le code : le texte est recalculé à chaque changement de langue.
    private readonly Dictionary<FrameworkElement,Func<string>> tips092=new();
    private void SetTip092(FrameworkElement element,Func<string> text)
    {
        tips092[element]=text;
        element.ToolTip=text();
    }
    private void SetTip092(FrameworkElement element,string french,params object[] args)=>
        SetTip092(element,()=>args.Length==0?Translate092(french):TrF(french,args));
    // 14,250 en français, italien, espagnol… ; 14.250 en anglais.
    private string FormatMHz092(int hz)
    {
        string text=(hz/1e6).ToString("0.000",CultureInfo.InvariantCulture);
        return languageCode092=="en"?text:text.Replace('.',',');
    }

    // ---- Chargement / changement de langue ----
    private void InitializeLanguage071()
    {
        string language="fr";
        try{if(File.Exists(LanguageFile071()))language=JsonSerializer.Deserialize<string>(File.ReadAllText(LanguageFile071()))??"fr";}catch{}
        languageCode092=language is "fr" or "en" or "de" or "it" or "es" or "pt"?language:"fr";
        languageReady071=true;
        var options=LanguagePicker071.Items.OfType<ComboBoxItem>().ToArray();
        LanguagePicker071.SelectedItem=options.FirstOrDefault(o=>(o.Tag as string)==languageCode092)??options[0];
        languageTimer071=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
        languageTimer071.Tick+=(_,_)=>ApplyLanguage071();
        languageTimer071.Start();
        Closed+=(_,_)=>languageTimer071.Stop();
        ApplyLanguage071();
    }
    private void LanguagePicker071_Changed(object sender,SelectionChangedEventArgs e)
    {
        if(!languageReady071)return;
        languageCode092=(LanguagePicker071.SelectedItem as ComboBoxItem)?.Tag as string??"fr";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LanguageFile071())!);
            File.WriteAllText(LanguageFile071(),JsonSerializer.Serialize(languageCode092));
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
        foreach(var block in trackedTexts092)SyncDynamicText092(block);
        RefreshFilterHeaders016();
        foreach(var filter in Catalog.Filters.Concat(Catalog.FilterExtra015))PaintQuick(filter);
        PaintAtu092();
        // Info-bulles posées par le code (non visitées par Visit071).
        foreach(var (element,text) in tips092){string shown=text();if(!Equals(element.ToolTip,shown))element.ToolTip=shown;}
        AdvancedDemo064.ToolTip=Tr("Simule le poste choisi : aucune donnée n’est envoyée à la radio.");
        if(!Catalog.Spec.HasMenus)SettingsTab087.ToolTip=Tr("Menus EX : disponibles pour le FT-891 uniquement dans cette version.");
    }

    // ---- Parcours de l'interface : chaque texte français connu est remplacé par sa traduction ----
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
    // Traduction → texte français d'origine (pour reconnaître un texte déjà traduit).
    private static readonly Lazy<Dictionary<string,string>> ReverseStrings092=new(()=>
    {
        var map=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(var (fr,t) in Strings092)foreach(var x in t)if(x!=fr&&!Strings092.ContainsKey(x))map.TryAdd(x,fr);
        return map;
    });
    private void UpdateLabel071(DependencyObject node,string current,Action<string> write)
    {
        if(!sourceLabels071.TryGetValue(node,out var source))
        {
            if(Strings092.ContainsKey(current))source=current;
            else if(!ReverseStrings092.Value.TryGetValue(current,out source))return;
            sourceLabels071[node]=source;
        }
        string desired=Translate092(source);
        if(current==desired)return;
        // Some labels are updated by CAT; do not overwrite live values.
        bool recognized=current==source||(Strings092.TryGetValue(source,out var variants)&&variants.Contains(current));
        if(!recognized)
        {
            if(Strings092.ContainsKey(current)){sourceLabels071[node]=current;desired=Translate092(current);}
            else return;
        }
        write(desired);
    }
}
