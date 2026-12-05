using System.Globalization;
using System.IO;
namespace FT891Control;
internal sealed record Field(string Prefix,string Label,int Width,int Min,int Max,int Demo,int Step=1,string? Codes=null)
{
    public string Query => Prefix + ";";
    public bool Valid(int v) => Codes is null ? v>=Min && v<=Max && (v-Min)%Step==0 : v>=0 && v<=15 && Codes.Contains(v.ToString("X",CultureInfo.InvariantCulture),StringComparison.Ordinal);
    public string Frame(int v) => Valid(v) ? Prefix+v.ToString(Codes is null ? "D"+Width : "X",CultureInfo.InvariantCulture)+";" : throw new ArgumentOutOfRangeException(nameof(v),Label);
    public int Parse(string frame) => frame.Length==Prefix.Length+Width+1 && frame.StartsWith(Prefix,StringComparison.Ordinal) && frame[^1]==';' && int.TryParse(frame.AsSpan(Prefix.Length,Width), Codes is null ? NumberStyles.None : NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out int v) && Valid(v) ? v : throw new InvalidDataException($"Réponse invalide pour {Label} : {frame}");
}
internal static class Catalog
{
    internal static readonly Field A = new("FA","VFO A",9,30000,56000000,14250000);
    internal static readonly Field B = new("FB","VFO B",9,30000,56000000,14195000);
    internal static readonly Field Mode = new("MD0","Mode principal",1,0,0,2,Codes:"123456789BCD");
    internal static readonly Field Meter = new("SM0","S-mètre",3,0,255,108);
    internal static readonly Field Tx = new("RIA","État TX",1,0,1,0);
    internal static readonly (int Code,string Name)[] Modes = [(1,"LSB"),(2,"USB"),(3,"CW"),(4,"FM"),(5,"AM"),(6,"RTTY-LSB"),(7,"CW-R"),(8,"DATA-LSB"),(9,"RTTY-USB"),(11,"FM-N"),(12,"DATA-USB"),(13,"AM-N")];
    internal static readonly Field[] Rx = [new("PC","Puissance d’émission (W)",3,5,100,50),new("AG0","Volume AF",3,0,255,60),new("RG0","Gain RF (valeur CAT)",3,0,30,20),new("NR0","DNR (0 / 1)",1,0,1,1),new("RL0","Niveau DNR",2,1,15,5),new("NB0","Noise blanker (0 / 1)",1,0,1,0),new("PA0","Préampli (0 IPO / 1 AMP)",1,0,1,0)];
    internal static readonly Field[] Menus = [new("EX0101","01-01 · Délai AGC FAST (ms)",4,20,4000,300,20),new("EX0102","01-02 · Délai AGC MID (ms)",4,20,4000,800,20),new("EX0103","01-03 · Délai AGC SLOW (ms)",4,20,4000,2000,20),new("EX0201","02-01 · Contraste LCD",2,1,15,8),new("EX0202","02-02 · Rétroéclairage",2,1,15,10),new("EX0203","02-03 · Luminosité LCD",2,1,15,10),new("EX0204","02-04 · Luminosité TX/BUSY",2,1,15,10),new("EX0205","02-05 · Peak hold (0–3)",1,0,3,0),new("EX0206","02-06 · LED ZIN (0 / 1)",1,0,1,1),new("EX0207","02-07 · Menu pop-up (0 haut / 1 bas)",1,0,1,0)];
    internal static IEnumerable<Field> Profile => new[] { A,B,Mode }.Concat(Rx);
    internal static readonly Field[] Filters = [Rx.Single(f=>f.Prefix=="NB0"),Rx.Single(f=>f.Prefix=="NR0"),
        new("BC0","DNF",1,0,1,0),new("BP00","NOTCH",3,0,1,0),new("NA0","NAR",1,0,1,0)];
    internal static IEnumerable<Field> Writable => Profile.Concat(Menus).Concat(Filters).Distinct();
    internal static IEnumerable<Field> All => Writable.Concat(new[]{ Meter,Tx }).Concat(MainWindow.TxMeterFields);
}
