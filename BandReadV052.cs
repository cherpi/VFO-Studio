namespace FT891Control;

public partial class MainWindow
{
    private bool band051Known;
    private string? loadedBand051;
    private bool bandRetry052;
    private long nextBandRetry052;

    private void ResetBand052()
    {
        band051Known=false;
        loadedBand051=null;
        bandRetry052=false;
        nextBandRetry052=0;
    }

    // Code BS de la bande selon le modèle (null = pas de code BS : accord direct de VFO A, ex. 60 m sur FT-891 / FTDX3000).
    private static string? BandCode053(string name)=>Catalog.Spec.Bands.FirstOrDefault(b=>b.Name==name).Code;

    private Task SelectRadioBand053(string name,int demoHz)=>Work(async(link,log)=>{
        CancelPendingDial065();
        CancelPending051();
        ResetBand052();
        try
        {
            if(link.IsDemo||BandCode053(name) is not string bandCode)Put(Catalog.A,await Task.Run(()=>link.Write(Catalog.A,demoHz,log)));
            else
            {
                await Task.Run(()=>link.SelectBand053(bandCode!,log));
                // BS has no acknowledgement; wait briefly before requesting the new context.
                await Task.Delay(150);
                if(closePending)return;
                Put(Catalog.A,await Task.Run(()=>link.Read(Catalog.A,log)));
            }
        }
        catch {ClearReading(Catalog.A);ClearReading(Catalog.Mode);ClearReading(Power);foreach(var f in Catalog.Filters)ClearReading(f);throw;}
        Feedback.Text=ActiveBand051()==name?$"Bande {name} : fréquence relue.":$"Bande demandée : {name}. VFO A relu : {Current(Catalog.A)}.";
        // Work invokes ReloadBand052 before releasing the CAT session.
    });

    private async Task<bool> ReloadBand052(CatSession link,Action<string> log,bool background)
    {
        if(closePending||(background&&busy)||!ready||!readings.ContainsKey(Catalog.A))return false;
        string? band=ActiveBand051();
        bool same=band051Known&&String.Equals(loadedBand051,band,StringComparison.Ordinal);
        if(same&&(!bandRetry052||Environment.TickCount64<nextBandRetry052))return false;
        bool Stopping()=>closePending||!ReferenceEquals(session,link)||(background&&busy);
        if(!background&&!link.IsDemo)
        {
            try{if(await Task.Run(()=>link.Read(Catalog.Tx,log))!=0)return false;}
            catch(Exception ex){log("Relecture de bande reportée : "+ex.Message);return false;}
        }
        if(Stopping())return false;
        CancelPending051();
        PowerSlider.IsEnabled=false;
        if(!same)
        {
            foreach(var filter in Catalog.Filters){ClearReading(filter);skipped.Remove(filter);}
            ClearReading(Catalog.Mode); ClearReading(Power);
        }
        skipped.Remove(Catalog.Mode);
        log("Bande VFO A : "+(band??"hors raccourcis")+" · relecture MD0, PC et filtres.");
        bool modeOk=await TryReadField(link,Catalog.Mode,log);
        if(Stopping())return false;
        // PC is read even if MD0 failed, and never taken from the previous band’s cache.
        bool powerOk=await TryReadField(link,Power,log);
        if(Stopping())return false;
        if(modeOk)
        {
            int mode=readings[Catalog.Mode];
            lastPower051=powerOk?(mode,band):null;
            foreach(var filter in Catalog.Filters)
            {
                if(Stopping())return false;
                if(!FilterAvailable(filter,mode)){ClearReading(filter);continue;}
                skipped.Remove(filter);
                if(!await TryReadField(link,filter,log))skipped.Add(filter);
            }
        }
        else {lastPower051=null;skipped.Add(Catalog.Mode);}
        if(Stopping())return false;
        band051Known=true;
        loadedBand051=band;
        bandRetry052=!modeOk||!powerOk;
        nextBandRetry052=Environment.TickCount64+2500;
        if(background)PowerSlider.IsEnabled=modeOk&&powerOk&&!txVisible;
        if(!same||!bandRetry052)
            Feedback.Text=$"{band??"VFO A"} · Mode : {Current(Catalog.Mode)} · Consigne : {(powerOk ? Current(Power)+" W" : "non lue")}.";
        return true;
    }
}
