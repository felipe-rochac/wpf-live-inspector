namespace LiveWpfInspector;

public static class ServiceCollectionExtensions
{
    public static InspectorServer StartLiveInspector(string endpoint = "http://127.0.0.1:47831/")
    {
        var server = new InspectorServer(endpoint);
        server.Start();
        return server;
    }
}
