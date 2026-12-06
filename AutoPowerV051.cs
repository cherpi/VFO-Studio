using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace FT891Control;
public partial class MainWindow
{
    private static readonly (string Name,int Low,int High)[] Bands051=[("160 m",1810000,2000000),("80 m",3500000,3800000),("60 m",5351500,5366500),
        ("40 m",7000000,7200000),("30 m",10100000,10150000),("20 m",14000000,14350000),
        ("17 m",18068000,18168000),("15 m",21000000,21450000),("12 m",24890000,24990000),("10 m",28000000,29700000),("6 m",50000000,52000000),("2 m",144000000,146000000),("70 cm",430000000,440000000)];
    private readonly DispatcherTimer delay051=new(){Interval=TimeSpan.FromMilliseconds(100)};
    private (CatSession Link,int Mode,string? Band,int Watts,long Time)? pending051;
    private (int Mode,string? Band)? lastPower051;
    private static string? Band051(int hz)
    {
        foreach(var b in Bands051)if(hz>=b.Low&&hz<=b.High)return b.Name;
        return null;
    }
    private string? ActiveBand051()=>Band051(readings.GetValueOrDefault(Catalog.A));
    private void Highlight051()
    {
        string? active=ActiveBand051();
        foreach(var button in Bands.Children.OfType<Button>())
        {
            bool on=active is not null&&Equals(active,button.Content);
            Brush color=on?Brushes.DarkGoldenrod:Brushes.DarkSlateGray;
            if(!ReferenceEquals(button.Background,color))button.Background=color;
            var weight=on?FontWeights.Bold:FontWeights.Normal;
            if(button.FontWeight!=weight)button.FontWeight=weight;
        }
        if(pending051 is {} p&&p.Band!=active)CancelPending051();
    }
    private void InitPower051()
    {
        delay051.Tick+=async (_,_)=>await CommitPower051();
        Closed+=(_,_)=>delay051.Stop();
    }
    private void CancelPending051()
    {
        if(pending051 is null&&!powerEdited)return;
        pending051=null;delay051.Stop();powerEdited=false;Paint(Power);
    }
    private void QueuePower051(object sender,RoutedPropertyChangedEventArgs<double> e)
    {
        if(powerSync||!IsInitialized||PowerValue is null||!ready||busy||closePending||session is not {} link||
           (txVisible&&!link.IsDemo)||!readings.TryGetValue(Catalog.Mode,out int mode)||!readings.TryGetValue(Power,out int current))return;
        int watts=(int)Math.Round(e.NewValue);
        if(watts==current){CancelPending051();return;}
        if(!Power.Valid(watts))return;
        pending051=(link,mode,ActiveBand051(),watts,Stopwatch.GetTimestamp());
        powerEdited=true;ShowText(PowerValue,$"{watts} W · en attente");delay051.Start();
    }
    private async Task RefreshPower051(CatSession link,Action<string> log,bool force=false)
    {
        if(!readings.TryGetValue(Catalog.Mode,out int mode)||closePending)return;
        var context=(mode,ActiveBand051());
        var previous=lastPower051;
        if(!force&&previous==context)return;
        lastPower051=context;
        if(!force&&previous is null&&readings.ContainsKey(Power))return; // Connection already read PC.
        CancelPending051();
        PowerSlider.IsEnabled=false;
        await TryReadField(link,Power,log);
        PowerSlider.IsEnabled=ready&&!busy&&!closePending&&readings.ContainsKey(Power)&&(!txVisible||link.IsDemo);
    }
    private Task SelectMode051(int code)=>Work(async(link,log)=>{
        CancelPending051();
        int old=await Task.Run(()=>link.Read(Catalog.Mode,log));
        if(closePending)return;
        if(old!=code)
        {
            ClearReading(Power);lastPower051=null;
            try{Put(Catalog.Mode,await Task.Run(()=>link.Write(Catalog.Mode,code,log)));}
            catch{ClearReading(Catalog.Mode);throw;}
        }
        else Put(Catalog.Mode,old);
        await RefreshPower051(link,log,force:true);
        Feedback.Text=$"Mode confirmé : {Current(Catalog.Mode)} · "+(readings.ContainsKey(Power)?$"{Current(Power)} W":"puissance non lue");
    });
    private async Task CommitPower051()
    {
        if(pending051 is not {} request){delay051.Stop();return;}
        if(!ReferenceEquals(session,request.Link)||!ready||closePending||(txVisible&&!request.Link.IsDemo)){CancelPending051();return;}
        if(busy||Stopwatch.GetElapsedTime(request.Time)<TimeSpan.FromSeconds(2))return;
        pending051=null;delay051.Stop();
        await Work(async(link,log)=>{
            try
            {
                int mode=await Task.Run(()=>link.Read(Catalog.Mode,log));
                int freq=await Task.Run(()=>link.Read(Catalog.A,log));
                Put(Catalog.Mode,mode);Put(Catalog.A,freq);
                if(closePending||!ReferenceEquals(link,request.Link))return;
                if(mode!=request.Mode||Band051(freq)!=request.Band)
                {
                    await RefreshPower051(link,log,force:true);
                    Feedback.Text="Consigne annulée : mode ou bande modifié.";return;
                }
                int old=await Task.Run(()=>link.Read(Power,log));
                if(closePending)return;
                // Write keeps the existing verified RX check and readback.
                int actual=old==request.Watts?old:await Task.Run(()=>link.Write(Power,request.Watts,log));
                powerEdited=false;Put(Power,actual);Feedback.Text=$"Consigne confirmée : {actual} W.";
            }
            catch(Exception ex)
            {
                powerEdited=false;
                if(!closePending)await TryReadField(link,Power,log);
                throw new InvalidDataException("Consigne non confirmée : "+ex.Message,ex);
            }
            finally {powerEdited=false;Paint(Power);}
        });
    }
}
