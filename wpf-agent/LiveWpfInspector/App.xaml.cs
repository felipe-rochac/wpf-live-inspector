public partial class App : Application
{
    private LiveWpfInspector.InspectorServer? _inspector;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

#if DEBUG
        _inspector = new LiveWpfInspector.InspectorServer();
        _inspector.Start();
#endif
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _inspector?.Dispose();
        base.OnExit(e);
    }
}
