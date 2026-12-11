using System.Windows;
using System.Windows.Threading;
using OptiPC.Core;

namespace OptiPC;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUnhandled;
        Log.Write($"--- OptiPC {typeof(App).Assembly.GetName().Version} iniciado ---");
        base.OnStartup(e);
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Write("ERROR no controlado: " + e.Exception);
        MessageBox.Show("Ocurrió un error inesperado. Está anotado en:\n" + Log.FilePath,
            "OptiPC", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
