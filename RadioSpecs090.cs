using System.IO;
using System.Text.Json;
namespace VFOStudio;

// Tout ce qui change d'un poste Yaesu à l'autre. Sources : manuels CAT FT-891 (1909-C),
// FT-991A (1711-D) et FTDX3000 (2006-D). Voir CAT-MODELES-v0.9.2.md pour le tableau comparatif.
internal sealed class RadioSpec
{
    public string Id { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string IdCode { get; init; } = "";                 // réponse de ID; (4 chiffres)
    public Field A { get; init; } = null!;
    public Field B { get; init; } = null!;
    public Field Mode { get; init; } = null!;
    public Field Meter { get; init; } = null!;
    public Field Tx { get; init; } = null!;
    public (int Code,string Name)[] Modes { get; init; } = Array.Empty<(int Code,string Name)>();
    public Field[] Rx { get; init; } = Array.Empty<Field>();
    public Field[] Filters { get; init; } = Array.Empty<Field>();
    public Field[] FilterExtra { get; init; } = Array.Empty<Field>();
    public Field[] FaderExtra { get; init; } = Array.Empty<Field>();
    // v0.9.2 : tuner d'antenne interne (FT-991A, FTDX3000) et sélection d'antenne (FTDX3000). null = poste sans cette commande.
    // Ces deux champs figurent aussi dans FilterExtra : ils sont ainsi lus à chaque scrutation et admis en écriture.
    public Field? Atu { get; init; }
    public Field? Antenna { get; init; }
    public Field[] Menus { get; init; } = Array.Empty<Field>();   // menus EX : FT-891 uniquement dans cette version
    public (string Name,int DemoHz,string? Code)[] Bands { get; init; } = Array.Empty<(string Name,int DemoHz,string? Code)>();
    // Formats composites (voir CatSession) : seul le FT-891 ajoute un chiffre P2 (0/1) dans IS et SH.
    public bool ShiftSelector { get; init; }
    public bool WidthSwitch { get; init; }
    // Tables de largeur SH : SSB large à partir du code 9, CW / RTTY large à partir du code 10.
    public int[] SsbWideHz { get; init; } = Array.Empty<int>();
    public int[] CwWideHz { get; init; } = Array.Empty<int>();
    public int RttyNarrowDefault { get; init; } = 6;          // code correspondant à la valeur par défaut « 00 »
    public int RttyWideDefault { get; init; } = 10;
    public int ContourScale { get; init; } = 1;               // Hz par unité de CO01 (FTDX3000 : 100)
    public string[] NoiseKeys { get; init; } = Array.Empty<string>();
    public string[] DspKeys { get; init; } = Array.Empty<string>();
    public string[] InputKeys { get; init; } = Array.Empty<string>();
    public Func<int,int>? PowerMaxForHz { get; init; }        // limite de puissance selon la fréquence (FT-991A : 50 W en VHF/UHF)
    public bool HasMenus => Menus.Length>0;
    public IEnumerable<Field> ProfileFields => new[]{A,B,Mode}.Concat(Rx);
    public IEnumerable<Field> WritableFields => ProfileFields.Concat(Menus).Concat(Filters).Concat(FilterExtra).Concat(FaderExtra).Distinct();
    public IEnumerable<Field> AllFields => WritableFields.Concat(new[]{Meter,Tx}).Concat(MainWindow.TxMeterFields);
    public Field? FilterField(string key) => Filters.Concat(FilterExtra).FirstOrDefault(f=>f.K==key);
}

internal static class RadioSpecs090
{
    // ---- Champs identiques sur les trois postes (mêmes préfixes, mêmes plages) --------------------
    private static readonly Field Pc  = new("PC","Puissance d’émission (W)",3,5,100,50);
    private static readonly Field Ag0 = new("AG0","Volume AF",3,0,255,60);
    private static readonly Field Nr0 = new("NR0","DNR (0 / 1)",1,0,1,1);
    private static readonly Field Rl0 = new("RL0","Niveau DNR",2,1,15,5);
    private static readonly Field Bc0 = new("BC0","DNF",1,0,1,0);
    private static readonly Field Bp00 = new("BP00","NOTCH",3,0,1,0);
    private static readonly Field Na0 = new("NA0","NAR",1,0,1,0);
    private static readonly Field Meter0 = new("SM0","S-mètre",3,0,255,108);
    private static readonly Field Ra0Binary = new("RA0","RF attenuator",1,0,1,0);
    private static readonly string[] NoiseKeys = ["NB0","NR0","BC0","BP00"];
    private static readonly string[] InputKeys = ["RA0","PA0"];
    // Largeur SH : tables communes FT-891 / FT-991A (manuels p.17 / p.17).
    private static readonly int[] SsbWide21 = [1800,1950,2100,2200,2300,2400,2500,2600,2700,2800,2900,3000,3200];
    private static readonly int[] CwWide17  = [500,800,1200,1400,1700,2000,2400,3000];

    // ---- Tuner d'antenne interne : FT-991A et FTDX3000 (manuels CAT FT-991A 1711-D, FTDX3000 2006-D) -----------
    //   AC P1 P2 P3;  P1 = 0 fixe, P2 = 0 fixe, P3 = 0 tuner OFF / 1 tuner ON / 2 lancer l'accord.
    //   Écriture « AC00x; » ; lecture « AC; » → réponse « AC00x; » (d'où le préfixe « AC00 » et la lecture personnalisée).
    private static readonly Field AtuField=new("AC00","Tuner d’antenne interne (ATU)",1,0,2,0,Key:"ATU",ReadCommand:"AC;");
    // ---- Sélection d'antenne : FTDX3000 seulement ----------------------------------------------------------------
    //   AN P1 P2;  P1 = 0 fixe, P2 = 1-3 (ANT 1 à ANT 3) ; lecture « AN0; » → réponse « AN0 P3 P4; » (P3 = antenne, P4 = 0 fixe).
    private static readonly Field AntennaField=new("AN0","Antenne (ANT 1 à 3)",1,1,3,1,Key:"ANT");

    // ================================ FT-891 ================================================================
    private static readonly Field Ft891Nb0 = new("NB0","Noise blanker (0 / 1)",1,0,1,0);
    private static readonly Field Ft891Pa0 = new("PA0","Préampli (0 IPO / 1 AMP)",1,0,1,0);
    public static readonly RadioSpec Ft891 = new()
    {
        Id="FT-891", DisplayName="YAESU FT-891", IdCode="0650",
        A=new("FA","VFO A",9,30000,56000000,14250000), B=new("FB","VFO B",9,30000,56000000,14195000),
        Mode=new("MD0","Mode principal",1,0,0,2,Codes:"123456789BCD"), Meter=Meter0,
        Tx=new("RIA","État TX",1,0,1,0),                        // RI P1=A : voyant TX
        Modes=[(1,"LSB"),(2,"USB"),(3,"CW"),(4,"FM"),(5,"AM"),(6,"RTTY-LSB"),(7,"CW-R"),(8,"DATA-LSB"),(9,"RTTY-USB"),(11,"FM-N"),(12,"DATA-USB"),(13,"AM-N")],
        Rx=[Pc,Ag0,new("RG0","Gain RF (valeur CAT)",3,0,30,20),Nr0,Rl0,Ft891Nb0,Ft891Pa0],
        Filters=[Ft891Nb0,Nr0,Bc0,Bp00,Na0,Ft891Pa0],
        FilterExtra=
        [
            Ra0Binary,
            new("CO00","Contour ON/OFF",4,0,1,0),
            new("CO02","CW APF ON/OFF",4,0,1,0,Key:"APF"),          // CO P1=0 P2=2 (corrigé : v0.8.15-0.8.17 écrivaient « CO20 »)
            new("SH0F","DSP width ON/OFF",1,0,1,0),
            new("EX0601","AM low cut",2,0,99,0,Key:"LCUT.AM"),   new("EX0603","AM high cut",2,0,99,0,Key:"HCUT.AM"),
            new("EX0701","CW low cut",2,0,99,0,Key:"LCUT.CW"),   new("EX0703","CW high cut",2,0,99,0,Key:"HCUT.CW"),
            new("EX0805","DATA low cut",2,0,99,0,Key:"LCUT.DATA"),new("EX0807","DATA high cut",2,0,99,0,Key:"HCUT.DATA"),
            new("EX1001","RTTY low cut",2,0,99,0,Key:"LCUT.RTTY"),new("EX1003","RTTY high cut",2,0,99,0,Key:"HCUT.RTTY"),
            new("EX1101","SSB low cut",2,0,99,0,Key:"LCUT.SSB"), new("EX1103","SSB high cut",2,0,99,0,Key:"HCUT.SSB")
        ],
        FaderExtra=
        [
            new("MG","Microphone gain",3,0,100,50), new("PL","Speech processor level",3,0,100,50),
            new("VG","VOX gain",3,0,100,50), new("ML1","Monitor level",3,0,100,50),
            new("KS","CW key speed",3,4,60,20), new("KP","CW pitch code",2,0,75,40),
            new("SQ0","Squelch",3,0,100,0), new("NL0","Noise blanker level",3,0,10,0),
            new("VD","VOX delay",4,30,3000,300,10), new("SD","CW break-in delay",4,30,3000,300,10),
            new("IS0","IF shift",6,-1200,1200,0,20), new("SH0","DSP width code",3,0,21,0),
            new("CO01","Contour frequency",4,10,3200,1500)
        ],
        Menus=
        [
            new("EX0101","01-01 · Délai AGC FAST (ms)",4,20,4000,300,20),new("EX0102","01-02 · Délai AGC MID (ms)",4,20,4000,800,20),
            new("EX0103","01-03 · Délai AGC SLOW (ms)",4,20,4000,2000,20),new("EX0201","02-01 · Contraste LCD",2,1,15,8),
            new("EX0202","02-02 · Rétroéclairage",2,1,15,10),new("EX0203","02-03 · Luminosité LCD",2,1,15,10),
            new("EX0204","02-04 · Luminosité TX/BUSY",2,1,15,10),new("EX0205","02-05 · Peak hold (0–3)",1,0,3,0),
            new("EX0206","02-06 · LED ZIN (0 / 1)",1,0,1,1),new("EX0207","02-07 · Menu pop-up (0 haut / 1 bas)",1,0,1,0)
        ],
        Bands=
        [
            ("160 m",1830000,"00"),("80 m",3700000,"01"),("60 m",5357000,null),("40 m",7100000,"03"),("30 m",10120000,"04"),
            ("20 m",14250000,"05"),("17 m",18130000,"06"),("15 m",21250000,"07"),("12 m",24950000,"08"),("10 m",28500000,"09"),("6 m",50125000,"10")
        ],
        ShiftSelector=true, WidthSwitch=true,
        SsbWideHz=SsbWide21, CwWideHz=CwWide17, RttyNarrowDefault=6, RttyWideDefault=10,
        NoiseKeys=NoiseKeys, DspKeys=["NA0","SH0F","CO00","APF"], InputKeys=InputKeys
    };

    // ================================ FT-991A ===============================================================
    private static readonly Field Ft991Pa0 = new("PA0","Préampli (0 IPO / 1 AMP1 / 2 AMP2)",1,0,2,0,States:"IPO|AMP 1|AMP 2");
    public static readonly RadioSpec Ft991A = new()
    {
        Id="FT-991A", DisplayName="YAESU FT-991A", IdCode="0670",
        A=new("FA","VFO A",9,30000,470000000,14250000), B=new("FB","VFO B",9,30000,470000000,14195000),
        Mode=new("MD0","Mode principal",1,0,0,2,Codes:"123456789ABCDE"), Meter=Meter0,
        Tx=new("TX","État TX",1,0,2,0),                         // TX; → 0 repos, 1 TX par CAT, 2 TX par le poste
        Modes=[(1,"LSB"),(2,"USB"),(3,"CW-U"),(4,"FM"),(5,"AM"),(6,"RTTY-LSB"),(7,"CW-L"),(8,"DATA-LSB"),(9,"RTTY-USB"),(10,"DATA-FM"),(11,"FM-N"),(12,"DATA-USB"),(13,"AM-N"),(14,"C4FM")],
        Rx=[Pc,Ag0,new("RG0","Gain RF (valeur CAT)",3,0,255,255),Nr0,Rl0,Ft891Nb0,Ft991Pa0],
        Filters=[Ft891Nb0,Nr0,Bc0,Bp00,Na0,Ft991Pa0],
        FilterExtra=
        [
            Ra0Binary,
            new("CO00","Contour ON/OFF",4,0,1,0),
            new("CO02","CW APF ON/OFF",4,0,1,0,Key:"APF"),
            new("EX041","AM low cut",2,0,19,0,Key:"LCUT.AM"),   new("EX043","AM high cut",2,0,67,0,Key:"HCUT.AM"),
            new("EX050","CW low cut",2,0,19,0,Key:"LCUT.CW"),   new("EX052","CW high cut",2,0,67,0,Key:"HCUT.CW"),
            new("EX066","DATA low cut",2,0,19,0,Key:"LCUT.DATA"),new("EX068","DATA high cut",2,0,67,0,Key:"HCUT.DATA"),
            new("EX092","RTTY low cut",2,0,19,0,Key:"LCUT.RTTY"),new("EX094","RTTY high cut",2,0,67,0,Key:"HCUT.RTTY"),
            new("EX102","SSB low cut",2,0,19,0,Key:"LCUT.SSB"), new("EX104","SSB high cut",2,0,67,0,Key:"HCUT.SSB"),
            AtuField
        ],
        FaderExtra=
        [
            new("MG","Microphone gain",3,0,100,50), new("PL","Speech processor level",3,0,100,50),
            new("VG","VOX gain",3,0,100,50), new("ML1","Monitor level",3,0,100,50),
            new("KS","CW key speed",3,4,60,20), new("KP","CW pitch code",2,0,75,40),
            new("SQ0","Squelch",3,0,100,0), new("NL0","Noise blanker level",3,0,10,0),
            new("VD","VOX delay",4,30,3000,300,10), new("SD","CW break-in delay",4,30,3000,300,10),
            new("IS0","IF shift",6,-1200,1200,0,20), new("SH0","DSP width code",3,0,21,0),
            new("CO01","Contour frequency",4,10,3200,1500)
        ],
        Bands=
        [
            ("160 m",1830000,"00"),("80 m",3700000,"01"),("60 m",5357000,"02"),("40 m",7100000,"03"),("30 m",10120000,"04"),
            ("20 m",14250000,"05"),("17 m",18130000,"06"),("15 m",21250000,"07"),("12 m",24950000,"08"),("10 m",28500000,"09"),
            ("6 m",50125000,"10"),("2 m",144300000,"15"),("70 cm",432100000,"16")
        ],
        Atu=AtuField,
        ShiftSelector=false, WidthSwitch=false,
        SsbWideHz=SsbWide21, CwWideHz=CwWide17, RttyNarrowDefault=6, RttyWideDefault=10,
        PowerMaxForHz=hz=>hz>=100_000_000?50:100,               // menus 139 / 140 : 5-50 W en 144 et 430 MHz
        NoiseKeys=NoiseKeys, DspKeys=["NA0","CO00","APF"], InputKeys=InputKeys
    };

    // ================================ FTDX3000 ==============================================================
    private static readonly Field Dx3000Nb0 = new("NB0","Noise blanker (0 / 1 / 2)",1,0,2,0,States:"OFF|ON|WIDE");
    private static readonly Field Dx3000Pa0 = new("PA0","Préampli (0 IPO / 1 AMP1 / 2 AMP2)",1,0,2,0,States:"IPO|AMP 1|AMP 2");
    public static readonly RadioSpec Ftdx3000 = new()
    {
        Id="FTDX3000", DisplayName="YAESU FTDX3000", IdCode="0462",
        A=new("FA","VFO A",8,30000,60000000,14250000), B=new("FB","VFO B",8,30000,60000000,14195000),
        Mode=new("MD0","Mode principal",1,0,0,2,Codes:"123456789ABCD"), Meter=Meter0,
        Tx=new("TX","État TX",1,0,2,0),
        Modes=[(1,"LSB"),(2,"USB"),(3,"CW"),(4,"FM"),(5,"AM"),(6,"RTTY-LSB"),(7,"CW-R"),(8,"PKT-L"),(9,"RTTY-USB"),(10,"PKT-FM"),(11,"FM-N"),(12,"PKT-U"),(13,"AM-N")],
        Rx=[Pc,Ag0,new("RG0","Gain RF (valeur CAT)",3,0,255,255),Nr0,Rl0,Dx3000Nb0,Dx3000Pa0],
        Filters=[Dx3000Nb0,Nr0,Bc0,Bp00,Na0,Dx3000Pa0],
        FilterExtra=
        [
            new("RA0","RF attenuator",1,0,3,0,States:"OFF|6 dB|12 dB|18 dB"),
            // CO P1=0 P2=0 : un seul registre à 2 chiffres (00 OFF, 01 CONTOUR, 02 APF) → deux boutons, deux valeurs « actives ».
            new("CO00","Contour ON/OFF",2,0,2,0,Key:"CO00",OnValue:1),
            new("CO00","APF ON/OFF",2,0,2,0,Key:"APF",OnValue:2),
            new("EX048","AM low cut",2,0,19,0,Key:"LCUT.AM"),   new("EX050","AM high cut",2,0,67,0,Key:"HCUT.AM"),
            new("EX055","CW low cut",2,0,19,0,Key:"LCUT.CW"),   new("EX057","CW high cut",2,0,67,0,Key:"HCUT.CW"),
            new("EX071","DATA low cut",2,0,19,0,Key:"LCUT.DATA"),new("EX073","DATA high cut",2,0,67,0,Key:"HCUT.DATA"),
            new("EX089","RTTY low cut",2,0,19,0,Key:"LCUT.RTTY"),new("EX091","RTTY high cut",2,0,67,0,Key:"HCUT.RTTY"),
            new("EX099","SSB low cut",2,0,19,0,Key:"LCUT.SSB"), new("EX101","SSB high cut",2,0,67,0,Key:"HCUT.SSB"),
            AtuField, AntennaField
        ],
        FaderExtra=
        [
            new("MG","Microphone gain",3,0,100,50), new("PL","Speech processor level",3,0,100,50),
            new("VG","VOX gain",3,0,100,50), new("ML1","Monitor level",3,1,100,50),        // FTDX3000 : 001-100
            new("KS","CW key speed",3,4,60,20), new("KP","CW pitch code",2,0,75,40),
            new("SQ0","Squelch",3,0,255,0), new("NL0","Noise blanker level",3,0,100,0),   // SQ 000-255, NL 000-100
            new("VD","VOX delay",4,30,3000,300,10), new("SD","CW break-in delay",4,30,3000,300,10),
            new("IS0","IF shift",6,-1000,1000,0,20), new("SH0","DSP width code",3,0,25,0),
            new("CO01","Contour frequency",2,1,40,15)                                      // 01-40 = 100-4000 Hz
        ],
        Bands=
        [
            ("160 m",1830000,"00"),("80 m",3700000,"01"),("60 m",5357000,null),("40 m",7100000,"03"),("30 m",10120000,"04"),
            ("20 m",14250000,"05"),("17 m",18130000,"06"),("15 m",21250000,"07"),("12 m",24950000,"08"),("10 m",28500000,"09"),("6 m",50125000,"10")
        ],
        Atu=AtuField, Antenna=AntennaField,
        ShiftSelector=false, WidthSwitch=false,
        SsbWideHz=[1800,1950,2100,2200,2300,2400,2500,2600,2700,2800,2900,3000,3200,3400,3600,3800,4000],
        CwWideHz=[500,800,1200,1400,1700,2000,2400], RttyNarrowDefault=10, RttyWideDefault=16, ContourScale=100,
        NoiseKeys=NoiseKeys, DspKeys=["NA0","CO00","APF"], InputKeys=InputKeys
    };

    public static readonly RadioSpec[] All = [Ft891,Ft991A,Ftdx3000];
    public static RadioSpec ById(string? id)=>All.FirstOrDefault(s=>string.Equals(s.Id,id,StringComparison.OrdinalIgnoreCase)) ?? Ft891;
    public static bool Known(string? id)=>All.Any(s=>string.Equals(s.Id,id,StringComparison.OrdinalIgnoreCase));
    public static string NameFromIdCode(string idCode)=>All.FirstOrDefault(s=>s.IdCode==idCode)?.Id ?? "modèle inconnu";

    // ---- Modèle choisi : lu au démarrage, enregistré quand l'utilisateur change de modèle (puis redémarrage) ----
    private static string ModelFile()=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VFO-Studio","model.json");
    public static RadioSpec LoadSelected()
    {
        try
        {
            string path=ModelFile();
            if(File.Exists(path) && JsonSerializer.Deserialize<string>(File.ReadAllText(path)) is string id && Known(id))return ById(id);
        }
        catch(Exception){}
        return Ft891;
    }
    public static void SaveSelected(string id)
    {
        string path=ModelFile();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temporary,JsonSerializer.Serialize(id));File.Move(temporary,path,overwrite:true);}
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
}
