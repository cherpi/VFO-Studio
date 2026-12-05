using System.IO;
using System.Windows;
using System.Windows.Threading;
namespace FT891Control;
public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += OnUiException;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Record(e.ExceptionObject.ToString() ?? "Erreur fatale inconnue");
        TaskScheduler.UnobservedTaskException += (_, e) => { Record(e.Exception.ToString()); e.SetObserved(); };
    }
    private static void Record(string message)
    {
        try
        {
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FT891Control");
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder,"errors.log"),$"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { }
    }
    private void OnUiException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Record(e.Exception.ToString());
        MessageBox.Show("Une erreur a été enregistrée dans %LOCALAPPDATA%/FT891Control/errors.log.\n\n" + e.Exception.Message,
            "FT-891 Control · Diagnostic",MessageBoxButton.OK,MessageBoxImage.Error);
        // Do not swallow unknown exceptions. Preserve stack trace and normal Windows reporting.
    }
}
