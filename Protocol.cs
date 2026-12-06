using System.Globalization;
using System.IO;
namespace VFOStudio;

// Une commande CAT à largeur fixe : Prefix + valeur sur Width chiffres + ';'.
//   Key      : identifiant logique (indépendant du modèle) quand le préfixe CAT diffère d'un modèle à l'autre.
//   OnValue  : valeur comptée comme « actif » quand elle n'est pas simplement > 0 (ex. FTDX3000 : CONTOUR = 1, APF = 2).
//   States   : noms des états séparés par « | » pour les commandes à plus de deux valeurs (préampli, atténuateur…).
//   ReadCommand : trame de lecture si elle n'est pas « Prefix; » (v0.9.2 : tuner interne AC).
internal sealed record Field(string Prefix,string Label,int Width,int Min,int Max,int Demo,int Step=1,string? Codes=null,string? Key=null,int OnValue=-1,string? States=null,string? ReadCommand=null)
{
    public string K => Key ?? Prefix;
    // ReadCommand : trame de lecture quand elle diffère de « Prefix; » (ATU : écriture « AC00x; », lecture « AC; »).
    public string Query => ReadCommand ?? Prefix + ";";
    public bool IsOn(int v) => OnValue>=0 ? v==OnValue : v>0;
    public string[] StateNames => States is null ? Array.Empty<string>() : States.Split('|');
    public bool Valid(int v) => Codes is null ? v>=Min && v<=Max && (v-Min)%Step==0 : v>=0 && v<=15 && Codes.Contains(v.ToString("X",CultureInfo.InvariantCulture),StringComparison.Ordinal);
    public string Frame(int v) => Valid(v) ? Prefix+v.ToString(Codes is null ? "D"+Width : "X",CultureInfo.InvariantCulture)+";" : throw new ArgumentOutOfRangeException(nameof(v),Label);
    public int Parse(string frame)
    {
        int digits=frame.Length-Prefix.Length-1;
        // Fréquences : le manuel FTDX3000 donne 8 chiffres, FT-891 / FT-991A 9. On accepte un chiffre de plus en lecture
        // (zéro de tête) pour ne pas bloquer la connexion si un micrologiciel répond autrement.
        bool lengthOk=digits==Width || (Prefix is "FA" or "FB" && digits==Width+1);
        if(lengthOk && frame.StartsWith(Prefix,StringComparison.Ordinal) && frame[^1]==';' &&
           int.TryParse(frame.AsSpan(Prefix.Length,digits), Codes is null ? NumberStyles.None : NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out int v) && Valid(v))
            return v;
        throw new InvalidDataException($"Réponse invalide pour {Label} : {frame}");
    }
}

// Le catalogue actif. Il est fixé UNE FOIS au démarrage (Catalog.Use) d'après le modèle choisi ;
// changer de modèle relance l'application, ce qui évite toute reconstruction partielle de l'interface.
internal static class Catalog
{
    internal static RadioSpec Spec = null!;
    internal static Field A = null!, B = null!, Mode = null!, Meter = null!, Tx = null!;
    internal static (int Code,string Name)[] Modes = null!;
    internal static Field[] Rx = null!, Filters = null!, FilterExtra015 = null!, FaderExtra = null!, Menus = null!;
    static Catalog() => Use(RadioSpecs090.Ft891);
    internal static void Use(RadioSpec s)
    {
        Spec=s;A=s.A;B=s.B;Mode=s.Mode;Meter=s.Meter;Tx=s.Tx;Modes=s.Modes;
        Rx=s.Rx;Filters=s.Filters;FilterExtra015=s.FilterExtra;FaderExtra=s.FaderExtra;Menus=s.Menus;
    }
    internal static IEnumerable<Field> Profile => Spec.ProfileFields;
    internal static IEnumerable<Field> Writable => Spec.WritableFields;
    internal static IEnumerable<Field> All => Spec.AllFields;
}
