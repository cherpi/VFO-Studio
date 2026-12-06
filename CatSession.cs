using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;

namespace VFOStudio;

// Couche CAT : seules les commandes du catalogue sont admises.
internal sealed class CatSession : IDisposable
{

    private readonly SerialPort? port;
    private readonly IRadioProfile074 profile;
    private readonly Dictionary<Field,int> state = Catalog.All.ToDictionary(x=>x,x=>x.Demo);

    private CatSession(SerialPort? port,IRadioProfile074 profile)
    { this.port=port; this.profile=profile; }
    public bool IsDemo => port is null;
    public static CatSession Simulation(IRadioProfile074 profile) => new(null,profile);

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

    public void TurnDemoDial() { if (IsDemo && state[Catalog.A]<Catalog.A.Max-1000) state[Catalog.A]+=1000; }
    public int ReadFrequency(Action<string> log) => Read(Catalog.A,log);
    // Formats composites. Ils dépendent du modèle (voir CAT-MODELES-v0.9.2.md) :
    //   IS  FT-891 : IS0 P2 ±xxxx;  (P2 = 0 OFF / 1 ON)      FT-991A, FTDX3000 : IS0±xxxx;  (pas de P2)
    //   SH  FT-891 : SH0 P2 nn;     (P2 = 0 OFF / 1 ON)      FT-991A, FTDX3000 : SH0nn;     (pas de P2)
    //   AN  FTDX3000 : écriture AN0 n; (n = 1-3), réponse AN0 P3 P4; (P3 = antenne, P4 = 0 fixe)
    // « SH0F » = interrupteur ON/OFF de la largeur DSP : FT-891 uniquement ; le code de largeur nn est conservé tel que lu.
    private int shCode013=-1;
    private static bool Composite(Field f) => f.Prefix is "IS0" or "SH0" or "SH0F" or "AN0";
    private static string WirePrefix(Field f) => f.Prefix=="SH0F" ? "SH0" : f.Prefix;
    private static string FaderQuery(Field f) => f.Prefix switch { "IS0" => "IS0;", "SH0" or "SH0F" => "SH0;", _ => f.Query };
    private string FaderSet(Field f,int v)
    {
        switch(f.Prefix)
        {
            case "IS0":
            {
                string head=profile.Spec.ShiftSelector ? "IS01" : "IS0";
                return $"{head}{(v<0?'-':'+')}{Math.Abs(v):D4};";
            }
            case "SH0":
            {
                string head=profile.Spec.WidthSwitch ? "SH01" : "SH0";
                return $"{head}{v:D2};";
            }
            case "SH0F":
                if(shCode013<0)throw new InvalidOperationException("Largeur DSP : lis d'abord la valeur avant de basculer l'état.");
                return $"SH0{v}{shCode013:D2};";
            default:
                return f.Frame(v);
        }
    }
    private int FaderParse(Field f,string frame)
    {
        if(!frame.StartsWith(WirePrefix(f),StringComparison.Ordinal)||!frame.EndsWith(';'))
            throw new InvalidDataException($"Réponse CAT invalide pour {f.Label}: {frame}");
        int v;
        if(f.Prefix=="IS0")
        {
            bool selector=profile.Spec.ShiftSelector;
            int at=selector ? 4 : 3;                                  // position du signe
            if(frame.Length!=at+6 || frame[at] is not ('+' or '-') || (selector && frame[3] is not ('0' or '1')) ||
                !int.TryParse(frame.AsSpan(at+1,4),NumberStyles.None,CultureInfo.InvariantCulture,out v))throw new InvalidDataException(frame);
            v=(frame[at]=='-'?-1:1)*v;
        }
        else if(f.Prefix=="AN0")
        {
            // Réponse « AN0 P3 P4; » (6 caractères) : P3 = antenne 1-3, P4 = 0 fixe (accepté tel quel s'il est un chiffre).
            if(frame.Length!=6 || !char.IsAsciiDigit(frame[3]) || !char.IsAsciiDigit(frame[4]))throw new InvalidDataException($"Réponse CAT invalide pour {f.Label}: {frame}");
            v=frame[3]-'0';
        }
        else if(f.Prefix=="SH0")
        {
            bool selector=profile.Spec.WidthSwitch;
            int at=selector ? 4 : 3;                                  // début du code de largeur
            if(frame.Length!=at+3 || (selector && frame[3] is not ('0' or '1')) ||
                !int.TryParse(frame.AsSpan(at,2),NumberStyles.None,CultureInfo.InvariantCulture,out v))throw new InvalidDataException(frame);
            shCode013=v;
        }
        else
        {
            if(frame.Length!=7 || frame[3] is not ('0' or '1') || !int.TryParse(frame.AsSpan(4,2),NumberStyles.None,CultureInfo.InvariantCulture,out int code))
                throw new InvalidDataException(frame);
            shCode013=code;v=frame[3]-'0';
        }
        if(!f.Valid(v))throw new InvalidDataException($"Valeur CAT hors plage: {frame}");
        return v;
    }
    // Contrôle d'identité : ID; → ID0650 (FT-891), ID0670 (FT-991A), ID0462 (FTDX3000).
    // Évite d'envoyer les commandes d'un modèle à un autre poste. Renvoie null si le poste ne répond pas.
    public string? ReadIdentification090(Action<string> log)
    {
        if(port is null)return profile.IdCode;
        log("PC > ID;");
        port.DiscardInBuffer();port.Write("ID;");
        string? answer=Receive("ID","identification",log,900,refusalIsFrame:true);
        if(answer is null||answer=="?;"||answer.Length!=7)return null;
        return answer.Substring(2,4);
    }
    public int Read(Field field,Action<string> log)
    {
        if (!profile.Commands.Contains(field)) throw new InvalidOperationException("Commande hors catalogue.");
        log("PC > " + (Composite(field)?FaderQuery(field):field.Query));
        if (port is null) { string reply=Composite(field)?FaderSet(field,state[field]):field.Frame(state[field]); log("Démo < "+reply); return state[field]; }
        port.DiscardInBuffer(); port.Write(Composite(field)?FaderQuery(field):field.Query);
        string answer=Receive(WirePrefix(field),field.Label,log,1600) ?? throw new TimeoutException($"Pas de réponse CAT pour {field.Label}.");
        return Composite(field)?FaderParse(field,answer):field.Parse(answer);
    }
    // Lecture des curseurs : un refus "?;" du poste (réglage indisponible dans le mode courant,
    // par exemple le gain micro en CW) n'est pas une erreur. Aucune exception n'est levée ;
    // le curseur correspondant reste simplement grisé jusqu'au prochain changement de mode.
    public int? TryReadFader013(Field field,Action<string> log)
    {
        if (!profile.Commands.Contains(field)) throw new InvalidOperationException("Commande hors catalogue.");
        string query=Composite(field)?FaderQuery(field):field.Query;
        log("PC > "+query);
        if (port is null) return state[field];
        port.DiscardInBuffer(); port.Write(query);
        string? answer=Receive(WirePrefix(field),field.Label,log,1600,refusalIsFrame:true);
        if (answer is null) { log($"{field.Label} : pas de réponse du poste."); return null; }
        if (answer=="?;") { log($"{field.Label} : indisponible dans l'état actuel du poste (réponse ?;)."); return null; }
        try { return Composite(field)?FaderParse(field,answer):field.Parse(answer); }
        catch (InvalidDataException ex) { log(ex.Message); return null; }
    }
    // ---- Accord du tuner interne (v0.9.2) : AC002; ------------------------------------------------------------------
    // Pas de Write() ici : après AC002 le poste émet une porteuse, puis revient à AC001 ; la règle « relu = demandé » ne s'applique pas.
    // On attend la fin de l'émission (TX; revient à 0) avec un délai maximal. Les lectures de TX; pendant l'attente ne sont pas journalisées.
    public enum TuneOutcome092 { Done, NoTransmission, Timeout }
    public TuneOutcome092 StartTuning092(Field atu,Action<string> log,Func<bool> stop)
    {
        if (!profile.Commands.Contains(atu) || atu.Prefix!="AC00") throw new InvalidOperationException("Commande hors catalogue.");
        if (Read(Catalog.Tx,log)!=0) throw new InvalidOperationException("Poste en émission : accord bloqué.");
        string frame=atu.Frame(2);
        log("PC > "+frame);
        if (port is null) { state[atu]=1; log("Démo < "+atu.Frame(1)); return TuneOutcome092.Done; }
        port.DiscardInBuffer(); port.Write(frame);
        // Aucune réponse n'est prévue ; un « ?; » (accord impossible : tuner non sélectionné, mode refusé…) lève une exception dans Receive.
        _=Receive(atu.Prefix,atu.Label,log,250);
        const int maxMs=20000, noStartMs=2500;
        var clock=Stopwatch.StartNew();
        bool transmitted=false;
        while (clock.ElapsedMilliseconds<maxMs && !stop())
        {
            Thread.Sleep(400);
            int tx;
            try { tx=Read(Catalog.Tx,_=>{}); }
            catch (Exception) { continue; }
            if (tx!=0) transmitted=true;
            else if (transmitted) return TuneOutcome092.Done;
            else if (clock.ElapsedMilliseconds>noStartMs) return TuneOutcome092.NoTransmission;
        }
        return TuneOutcome092.Timeout;
    }
    public int Write(Field field,int wanted,Action<string> log)
    {
        if (!profile.Commands.Contains(field) || !Catalog.Writable.Contains(field)) throw new InvalidOperationException("Lecture seule.");
        string frame=Composite(field)?FaderSet(field,wanted):field.Frame(wanted);
        if (Read(Catalog.Tx,log)!=0) throw new InvalidOperationException("Poste en émission : modification bloquée.");
        log("PC > "+frame);
        if (port is null) state[field]=wanted;
        else { port.DiscardInBuffer(); port.Write(frame); var echo=Receive(WirePrefix(field),field.Label,log,250); if(echo is not null) _=Composite(field)?FaderParse(field,echo):field.Parse(echo); }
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
        if(port is null || !profile.Spec.HasMenus || !MainWindow.IsReadableMenu(menuId)) throw new InvalidOperationException("Menu non disponible en lecture CAT.");
        string prefix="EX"+menuId;
        string query=prefix+";";
        log("PC > "+query);
        port.DiscardInBuffer(); port.Write(query);
        string reply=Receive(prefix,"menu "+menuId,log,900) ?? throw new TimeoutException($"Pas de réponse à {query}");
        return reply.Substring(prefix.Length,reply.Length-prefix.Length-1);
    }
    private string? Receive(string prefix,string label,Action<string> log,int maxMs,bool refusalIsFrame=false)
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
            if(frame=="?;"){ if(refusalIsFrame) return frame; throw new InvalidDataException($"Le poste a refusé la commande {label}."); }
            if(frame.Length>prefix.Length+1 && frame.StartsWith(prefix,StringComparison.Ordinal)) return frame;
        }
        if(buffer.Length>0) log("Trame incomplète < "+buffer);
        return null;
    }
    internal void SelectBand053(string code,Action<string> log)
    {
        if(!profile.Spec.Bands.Any(b=>b.Code==code))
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
