using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;

namespace FT891Control;

// Couche CAT : seules les commandes du catalogue sont admises.
internal sealed class CatSession : IDisposable
{

    private readonly SerialPort? port;
    private readonly IRadioProfile074 profile;
    private readonly Dictionary<Field,int> state = Catalog.All.ToDictionary(x=>x,x=>x.Demo);

    private CatSession(SerialPort? port,IRadioProfile074 profile)
    { this.port=port; this.profile=profile; }
    public bool IsDemo => port is null;
    public static CatSession Simulation() => new(null,RadioProfiles074.Get("FT-891"));

    public static CatSession Open(string name, int baud, bool rts,IRadioProfile074 profile)
    {
        var serial = new SerialPort(name, baud, profile.Parity, 8, profile.StopBits)
        {
            Encoding = Encoding.ASCII,
            ReadTimeout = 150,
            WriteTimeout = 1200,
            DtrEnable = false,
            RtsEnable = false,
            Handshake = profile.HandshakeFor(rts)
        };
        try { serial.Open(); return new CatSession(serial,profile); }
        catch { serial.Dispose(); throw; }
    }

    public void TurnDemoDial() { if (IsDemo && state[Catalog.A]<55999000) state[Catalog.A]+=1000; }
    public int ReadFrequency(Action<string> log) => Read(Catalog.A,log);
    public int Read(Field field,Action<string> log)
    {
        if (!profile.Commands.Contains(field)) throw new InvalidOperationException("Commande hors catalogue.");
        log("PC > " + field.Query);
        if (port is null) { string reply=field.Frame(state[field]); log("Démo < "+reply); return field.Parse(reply); }
        port.DiscardInBuffer(); port.Write(field.Query);
        return field.Parse(Receive(field.Prefix,field.Label,log,1600) ?? throw new TimeoutException($"Pas de réponse CAT pour {field.Label} ({field.Query})."));
    }
    public int Write(Field field,int wanted,Action<string> log)
    {
        if (!profile.Commands.Contains(field) || !Catalog.Writable.Contains(field)) throw new InvalidOperationException("Lecture seule.");
        string frame=field.Frame(wanted);
        if (Read(Catalog.Tx,log)!=0) throw new InvalidOperationException("Poste en émission : modification bloquée.");
        log("PC > "+frame);
        if (port is null) state[field]=wanted;
        else { port.DiscardInBuffer(); port.Write(frame); var echo=Receive(field.Prefix,field.Label,log,250); if(echo is not null) _=field.Parse(echo); }
        int actual=Read(field,log);
        if (actual!=wanted) throw new InvalidDataException($"{field.Label} : demandé {wanted}, relu {actual}.");
        return actual;
    }
    internal string? ReadLcd080(string key,Action<string> log)
    {
        if(port is null || profile.ModelId!="FT-891" || !MainWindow.LcdQueries080.Contains(key))return null;
        try
        {
            log("PC > "+key+";");
            port.DiscardInBuffer();port.Write(key+";");
            return Receive(key,"LCD "+key,log,250);
        }
        catch(System.IO.InvalidDataException){return null;}
        catch(TimeoutException){return null;}
        catch(System.IO.IOException){return null;}
        catch(InvalidOperationException){return null;}
    }
    public string WriteMenu081(string menuId,string digits,Action<string> log)
    {
        if(port is null||profile.ModelId!="FT-891"||!MainWindow.IsReadableMenu(menuId)||
            menuId[..2] is "17" or "18" || digits.Length is <1 or >12 || !digits.All(c=>char.IsAsciiLetterOrDigit(c)||c is '+' or '-') || !MainWindow.ValidMenuChoice083(menuId,digits))
            throw new InvalidOperationException("Écriture CAT refusée pour ce menu.");
        string command="EX"+menuId+digits+";";
        log("PC > "+command);
        port.DiscardInBuffer();port.Write(command);
        // Re-read is authoritative. A refusal or a mismatch is never reported as success.
        string actual=ReadMenu(menuId,log);
        if(actual!=digits)throw new InvalidDataException($"Écriture non confirmée : attendu {digits}, relu {actual}.");
        return actual;
    }
    public string ReadMenu(string menuId,Action<string> log)
    {
        if(port is null || !MainWindow.IsReadableMenu(menuId)) throw new InvalidOperationException("Menu non disponible en lecture CAT.");
        string prefix="EX"+menuId;
        string query=prefix+";";
        log("PC > "+query);
        port.DiscardInBuffer(); port.Write(query);
        string reply=Receive(prefix,"menu "+menuId,log,900) ?? throw new TimeoutException($"Pas de réponse à {query}");
        return reply.Substring(prefix.Length,reply.Length-prefix.Length-1);
    }
    private string? Receive(string prefix,string label,Action<string> log,int maxMs)
    {
        var buffer=new StringBuilder(); var timer=Stopwatch.StartNew();
        while(timer.ElapsedMilliseconds<maxMs)
        {
            int b; try { b=port!.ReadByte(); } catch(TimeoutException) { continue; }
            if(b is <32 or >126) continue;
            buffer.Append((char)b);
            if(buffer.Length>256) throw new InvalidDataException("Trame CAT trop longue.");
            if(b!=';') continue;
            string frame=buffer.ToString(); buffer.Clear(); log("Radio < "+frame);
            if(frame=="?;") throw new InvalidDataException($"Le poste a refusé la commande {label}.");
            if(frame.Length>prefix.Length+1 && frame.StartsWith(prefix,StringComparison.Ordinal)) return frame;
        }
        if(buffer.Length>0) log("Trame incomplète < "+buffer);
        return null;
    }
    internal void SelectBand053(string code,Action<string> log)
    {
        if(code is not ("00" or "01" or "03" or "04" or "05" or "06" or "07" or "08" or "09" or "10"))
            throw new ArgumentOutOfRangeException(nameof(code));
        if(port is not { } link)throw new InvalidOperationException("Port CAT indisponible.");
        if(Read(Catalog.Tx,log)!=0)throw new InvalidOperationException("Poste en émission : changement de bande bloqué.");
        string command="BS"+code+";";
        log("PC > "+command);
        link.DiscardInBuffer();
        link.Write(command);
        // The protocol specifies no success reply for BS. Surface an explicit refusal if returned.
        _=Receive("BS","sélection de bande",log,150);
    }

    public void Dispose() => port?.Dispose();
}
