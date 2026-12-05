using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace FT891Control;

public partial class MainWindow
{
    private bool faceReady063, turning063;
    private double angle063, remainder063;
    private readonly RotateTransform rotation063 = new();
    private static readonly Brush Cyan063 = new SolidColorBrush(Color.FromRgb(112,229,253));
    private static readonly Brush Ghost063 = new SolidColorBrush(Color.FromRgb(14,32,37));
    private static readonly string[] Masks063 = ["abcdef","bc","abdeg","abcdg","bcfg","acdfg","acdefg","abc","abcdefg","abcdfg"];
    private static readonly Geometry[] Seg063 =
    [Geometry.Parse("M8,3 L40,3 45,8 38,13 11,13 5,8 Z"),Geometry.Parse("M43,11 L48,6 49,36 43,43 38,37 38,17 Z"),
     Geometry.Parse("M42,48 L48,43 48,74 42,81 37,75 37,54 Z"),Geometry.Parse("M7,75 L36,75 42,81 36,86 7,86 1,81 Z"),
     Geometry.Parse("M5,44 L11,50 11,72 5,78 0,74 0,49 Z"),Geometry.Parse("M6,9 L12,15 12,36 6,42 1,37 1,15 Z"),
     Geometry.Parse("M9,39 L37,39 43,44 37,49 9,49 3,44 Z")];

    private static DrawingImage Seven063(string value)
    {
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            double x=0;
            foreach(char c in value)
            {
                bool dot=c=='.';double width=dot?15:55;
                dc.PushTransform(new TranslateTransform(x,0));
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,width,89));
                if(dot)dc.DrawRoundedRectangle(Cyan063,null,new Rect(3,76,10,10),1,1);
                else
                {
                    string mask=c is >= '0' and <= '9'?Masks063[c-'0']:"g";
                    dc.PushTransform(new SkewTransform(-7,0,24,44));
                    for(int i=0;i<7;i++)dc.DrawGeometry(mask.Contains((char)('a'+i))?Cyan063:Ghost063,null,Seg063[i]);
                    dc.Pop();
                }
                dc.Pop();x+=width;
            }
        }
        var image=new DrawingImage(group);if(image.CanFreeze)image.Freeze();return image;
    }

    private void FaceKnobLoaded063(object sender,RoutedEventArgs e)
    {
        if(faceReady063)return;
        faceReady063=true;
        PaintLcd080();
        dialTimer064.Tick+=async (_,_)=>await FlushDial064();
        Closed+=(_,_)=>dialTimer064.Stop();
        FaceKnobImage063.RenderTransform=rotation063;
        foreach(var dial in AllDials.Children.OfType<FrameworkElement>()){dial.Height=185;dial.Margin=new Thickness(3,0,3,0);}
        var style=(Style)FindResource("FaceKey063");
        void Keys(Panel p,double width,double height,string? tag=null)
        {
            foreach(var b in p.Children.OfType<Button>())
            {
                b.Style=style;b.Width=width;b.Height=height;b.FontSize=17;b.Padding=new Thickness(3);
                b.Margin=new Thickness(2,0,5,0);if(tag is not null)b.Tag=tag;
            }
        }
        Keys(ModeButtons,double.NaN,45);Keys(Bands,double.NaN,45);Keys(QuickFilters,121,79,"Filter063");
        foreach(var b in Bands.Children.OfType<Button>().Concat(ModeButtons.Children.OfType<Button>()))
        {
            b.MinWidth=0;b.Margin=new Thickness(3,2,3,2);b.FontSize=13;
            if(b.Content is string label)b.ContentTemplate=DialKeyText065();
        }
        Vfo.SelectionChanged+=(_,_)=>CancelPendingDial065();
        RefreshDial065();
        var styleBand=(Style)FindResource("FaceKey063");
        foreach(var key in new[]{CopyVfo,CopyReverse,Swap,Connect})key.Style=styleBand;
        // Observe the existing readout controls; no additional CAT query is issued.
        var descriptor=DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock));
        void Watch(TextBlock label,Action update)
        {
            EventHandler handler=(_,_)=>update();descriptor.AddValueChanged(label,handler);
            Closed+=(_,_)=>descriptor.RemoveValueChanged(label,handler);update();
        }
        foreach(var label in digitLabels)
        {
            if(label.Parent is not Panel column)continue;
            var display=new Image{Height=57,Width=28,Stretch=Stretch.Fill,IsHitTestVisible=false,Effect=new DropShadowEffect{Color=Colors.Cyan,BlurRadius=8,ShadowDepth=0,Opacity=.48}};
            var holder=new Grid{Height=57};int ix=column.Children.IndexOf(label);
            column.Children.Remove(label);label.Opacity=0;label.Height=57;holder.Children.Add(label);holder.Children.Add(display);column.Children.Insert(ix,holder);
            Watch(label,()=>display.Source=Seven063(string.IsNullOrEmpty(label.Text)?"–":label.Text));
        }
        Watch(FrequencyB,()=>{
            string n=new string(FrequencyB.Text.Where(c=>c is >= '0' and <= '9').ToArray());
            FaceB063.Source=Seven063(n.Length==0?"–.–––.–––":n.Length>6?n.Insert(n.Length-3,".").Insert(n.Length-6,"."):n.PadLeft(8,'0').Insert(5,".").Insert(2,"."));
        });
        void Badges()
        {
            FaceMode063.Text=Current(Catalog.Mode);
            string state=GaugeTitle.Text;
            bool valid=state.Contains(" · RX",StringComparison.Ordinal)||state.Contains(" · TX",StringComparison.Ordinal)||state.Contains(" · démo",StringComparison.Ordinal);
            FaceTx063.Text=ready&&valid?(txVisible?"TX":"RX"):"—";
            FaceTxLamp063.Background=FaceTx063.Text=="TX"?Brushes.DarkRed:FaceTx063.Text=="RX"?Brushes.DarkGreen:Brushes.DarkSlateGray;
        }
        Watch(GaugeTitle,Badges);Watch(StatusBadge,Badges);
        foreach(var b in ModeButtons.Children.OfType<Button>())
        {
            var dp=DependencyPropertyDescriptor.FromProperty(Control.BackgroundProperty,typeof(Button));
            EventHandler listener=(_,_)=>Badges();dp.AddValueChanged(b,listener);Closed+=(_,_)=>dp.RemoveValueChanged(b,listener);
        }
    }
    private double Angle063(MouseEventArgs e)
    {
        Point p=e.GetPosition(FaceKnob063);
        return Math.Atan2(p.Y-FaceKnob063.ActualHeight/2,p.X-FaceKnob063.ActualWidth/2)*180/Math.PI;
    }
    private static DataTemplate DialKeyText065()=> (DataTemplate)System.Windows.Markup.XamlReader.Parse(
        "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Viewbox StretchDirection='DownOnly'><TextBlock Text='{Binding}' TextAlignment='Center'/></Viewbox></DataTemplate>");
    private int? dialSending065;
    private void RefreshDial065()
    {
        if(!faceReady063)return;
        Field f=Selected;
        bool same=ReferenceEquals(dialLink064,session)&&dialField064==f;
        bool pending=same&&(dialDelta064!=0||dialSending065.HasValue);
        ShowText(DialCaption065,(f==Catalog.A?"VFO A":"VFO B")+(pending?" · CIBLE":" · ACCORD"));
        if(!ready||!readings.TryGetValue(f,out int last)){ShowText(DialReadout065,"—");return;}
        long hz=pending?Math.Clamp((long)(dialSending065??last)+dialDelta064,f.Min,f.Max):last;
        ShowText(DialReadout065,Format(f,(int)hz));
    }
    private void CancelPendingDial065()
    {
        dialDelta064=0;dialSending065=null;dialTimer064.Stop();RefreshDial065();
    }
    private long dialDelta064;
    private Field? dialField064;
    private CatSession? dialLink064;
    private readonly System.Windows.Threading.DispatcherTimer dialTimer064=new(){Interval=TimeSpan.FromMilliseconds(85)};
    private int StepSize064()=>new[]{10,100,1000,5000,10000}[Math.Clamp(StepSize.SelectedIndex,0,4)];
    private bool CanTurn063()=>ready&&!closePending&&session is not null&&(!txVisible||session is {IsDemo:true});
    private void QueueDial064(long delta)
    {
        if(!CanTurn063()||delta==0)return;
        var field=Selected;
        if(!ReferenceEquals(dialLink064,session)||dialField064!=field)dialDelta064=0;
        dialLink064=session;dialField064=field;
        dialDelta064=Math.Clamp(dialDelta064+delta,-1000000,1000000);
        RefreshDial065();
        dialTimer064.Start();
    }
    private async Task FlushDial064()
    {
        if(!CanTurn063()||!ReferenceEquals(dialLink064,session)||dialField064!=Selected)
        {CancelPendingDial065();return;}
        if(dialDelta064==0){dialTimer064.Stop();return;}
        if(busy)return;
        Field field=dialField064!;var linkAtInput=dialLink064;
        long delta=dialDelta064;dialDelta064=0;
        if(!readings.TryGetValue(field,out int last)){CancelPendingDial065();return;}
        dialSending065=(int)Math.Clamp((long)last+delta,field.Min,field.Max);
        RefreshDial065();
        try
        {
            await Work(async(link,log)=>{
                if(!ReferenceEquals(link,linkAtInput)||closePending||txVisible)return;
                try
                {
                    int current=await Task.Run(()=>link.Read(field,log));
                    int target=(int)Math.Clamp((long)current+delta,field.Min,field.Max);
                    if(closePending||!field.Valid(target))return;
                    dialSending065=target;RefreshDial065();
                    if(current!=target)Put(field,await Task.Run(()=>link.Write(field,target,log)));
                    else Put(field,current);
                }
                catch{dialDelta064=0;throw;}
            });
        }
        finally {dialSending065=null;RefreshDial065();}
    }
    private void FaceKnobDown063(object s,MouseButtonEventArgs e)
    {
        if(!CanTurn063())return;
        e.Handled=true;FaceKnob063.Focus();turning063=FaceKnob063.CaptureMouse();angle063=Angle063(e);remainder063=0;
    }
    private void FaceKnobMove063(object s,MouseEventArgs e)
    {
        if(!turning063||e.LeftButton!=MouseButtonState.Pressed||!CanTurn063())return;
        var p=e.GetPosition(FaceKnob063);
        double x=p.X-FaceKnob063.ActualWidth/2,y=p.Y-FaceKnob063.ActualHeight/2;
        if(x*x+y*y<64){angle063=double.NaN;return;}
        double next=Angle063(e);
        if(double.IsNaN(angle063)){angle063=next;return;}
        double d=Math.IEEERemainder(next-angle063,360);angle063=next;
        // The rotor follows the pointer, not the serial command completion.
        rotation063.Angle=(rotation063.Angle+d)%360;
        remainder063+=d;
        int steps=(int)(remainder063/12);remainder063-=steps*12;
        if(steps!=0)QueueDial064((long)steps*StepSize064());
    }
    private void FaceKnobUp063(object s,MouseButtonEventArgs e){turning063=false;remainder063=0;FaceKnob063.ReleaseMouseCapture();}
    private void FaceKnobLost063(object s,MouseEventArgs e){turning063=false;remainder063=0;}
    private void FaceKnobKey063(object s,KeyEventArgs e)
    {
        int dir=e.Key is Key.Right or Key.Up?1:e.Key is Key.Left or Key.Down?-1:0;
        if(dir==0||!CanTurn063())return;e.Handled=true;Nudge064(dir);
    }
    private void FaceWheel063(object s,MouseWheelEventArgs e){if(!CanTurn063()||e.Delta==0)return;e.Handled=true;Nudge064(Math.Sign(e.Delta));}
    private void Nudge064(int dir){rotation063.Angle=(rotation063.Angle+dir*12)%360;QueueDial064(dir*StepSize064());}
}
