using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace FT891Control;
public partial class MainWindow
{
    private sealed record Fader089(string Fr,string En,Field? Field,int Min,int Max,string Unit);
    private readonly Dictionary<Slider,Fader089> faderDefinitions089=new();
    private readonly Dictionary<Slider,TextBlock> values089=new();
    private readonly Dictionary<Slider,TextBlock> captions089=new();
    private readonly Dictionary<Slider,DispatcherTimer> delays089=new();
    private bool updatingFaders089;
    private bool initializedFaders089;
    private void InitFaders089()
    {
        if(initializedFaders089)return;initializedFaders089=true;
        Field? F(string prefix)=>Catalog.Rx.FirstOrDefault(f=>f.Prefix==prefix);
        var definitions=new Fader089[]{
            new("RF PWR","RF PWR",F("PC"),5,100,"W"),
            new("MIC","MIC",null,0,100,""),
            new("PROC","PROC",null,0,100,""),
            new("VOX","VOX",null,0,100,""),
            new("DELAY","DELAY",null,30,3000,"ms"),
            new("MONI","MONI",null,0,100,""),
            new("SPEED","SPEED",null,4,60,"WPM"),
            new("PITCH","PITCH",null,300,1050,"Hz"),
            new("SQL","SQL",null,0,100,""),
            new("RF GAIN","RF GAIN",F("RG0"),0,30,""),
            new("AF GAIN","AF GAIN",F("AG0"),0,255,""),
            new("SHIFT","SHIFT",null,-1200,1200,"Hz"),
            new("WIDTH","WIDTH",null,0,3200,"Hz"),
            new("CONTOUR","CONTOUR",null,10,3200,"Hz"),
            new("NB LEVEL","NB LEVEL",null,0,10,""),
            new("DNR LEVEL","DNR LEVEL",F("RL0"),1,15,"")
        };
        foreach(var def in definitions)
        {
            var panel=new StackPanel{Margin=new Thickness(2),HorizontalAlignment=HorizontalAlignment.Stretch};
            var caption=new TextBlock{Text=def.Fr,FontSize=10,TextAlignment=TextAlignment.Center,Foreground=Brushes.LightSkyBlue};
            var slider=new Slider{Orientation=Orientation.Vertical,Minimum=def.Min,Maximum=def.Max,Height=115,Width=38,
                TickFrequency=1,IsSnapToTickEnabled=true,IsEnabled=false,Margin=new Thickness(0,5,0,0),
                ToolTip=def.Field is null?"Lecture/écriture CAT à intégrer pour ce réglage":"Réglage CAT avec confirmation après 600 ms"};
            var value=new TextBlock{Text="—",FontSize=10,TextAlignment=TextAlignment.Center,Foreground=Brushes.White};
            panel.Children.Add(caption);panel.Children.Add(slider);panel.Children.Add(value);Faders089.Children.Add(panel);
            faderDefinitions089.Add(slider,def);values089.Add(slider,value);captions089.Add(slider,caption);
            var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};
            delay.Tick+=async (_,_)=>{delay.Stop();await WriteFader089(slider);};
            delays089.Add(slider,delay);
            slider.ValueChanged+=(_,_)=>{
                if(updatingFaders089 || !slider.IsEnabled)return;
                value.Text=$"{slider.Value:0} {def.Unit}".Trim();delay.Stop();delay.Start();
            };
        }
    }
    private void RefreshFaders089()
    {
        if(!initializedFaders089)return;
        updatingFaders089=true;
        try
        {
            foreach(var (slider,def) in faderDefinitions089)
            {
                captions089[slider].Text=english071?def.En:def.Fr;
                bool available=ready&&session is not null&&def.Field is not null&&readings.TryGetValue(def.Field,out int current);
                slider.IsEnabled=available&&!busy&&!txVisible;
                if(!delays089[slider].IsEnabled)
                {
                    if(available){slider.Value=readings[def.Field!];values089[slider].Text=$"{slider.Value:0} {def.Unit}".Trim();}
                    else values089[slider].Text="—";
                }
            }
        }
        finally{updatingFaders089=false;}
    }
    private async Task WriteFader089(Slider slider)
    {
        var def=faderDefinitions089[slider];if(def.Field is null||!ready||session is null||txVisible)return;
        int requested=(int)Math.Round(slider.Value);
        await Work(async(link,log)=>{
            int actual=await Task.Run(()=>link.Write(def.Field,requested,log));
            Put(def.Field,actual);
        });
        RefreshFaders089();
    }
}
