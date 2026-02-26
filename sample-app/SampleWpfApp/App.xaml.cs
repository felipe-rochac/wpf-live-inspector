using System.Windows;
using LiveWpfInspector;

namespace SampleWpfApp;

public partial class App : Application
{
    private InspectorServer? _server;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
#if DEBUG
        _server = ServiceCollectionExtensions.StartLiveInspector();
#endif
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _server?.Dispose();
        base.OnExit(e);
    }
}
