using System.Windows.Input;

namespace FT891Control;

public partial class MainWindow
{
    private async void ConsoleWheel060(object sender, MouseWheelEventArgs e)
    {
        if (e.Delta == 0) return;
        e.Handled = true;
        await Step(e.Delta > 0 ? 1 : -1);
    }
}
