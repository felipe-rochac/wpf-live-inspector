using System.Net;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace LiveWpfInspector;

public sealed class InspectorServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly TreeSerializer _serializer = new();
    private readonly CancellationTokenSource _cancellation = new();
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private bool _started;

    public InspectorServer(string prefix = "http://127.0.0.1:47831/")
    {
        _listener.Prefixes.Add(prefix);
    }

    public void Start()
    {
        if (_started)
            return;

        _listener.Start();
        _started = true;
        _ = Task.Run(ListenLoopAsync);
    }

    private async Task ListenLoopAsync()
    {
        while (!_cancellation.IsCancellationRequested)
        {
            HttpListenerContext? context = null;
            try
            {
                context = await _listener.GetContextAsync();
                _ = Task.Run(() => HandleAsync(context));
            }
            catch (HttpListenerException) when (_cancellation.IsCancellationRequested)
            {
                return;
            }
            catch (ObjectDisposedException) when (_cancellation.IsCancellationRequested)
            {
                return;
            }
            catch
            {
                if (context is not null)
                {
                    TryClose(context.Response, 500);
                }
            }
        }
    }

    private async Task HandleAsync(HttpListenerContext context)
    {
        try
        {
            var method = context.Request.HttpMethod.ToUpperInvariant();
            var path = context.Request.Url?.AbsolutePath?.Trim('/') ?? string.Empty;

            if (method == "GET" && path == "health")
            {
                await WriteJsonAsync(context.Response, new { ok = true });
                return;
            }

            if (method == "GET" && path == "tree")
            {
                var tree = await Application.Current.Dispatcher.InvokeAsync(
                    () => _serializer.SnapshotAllWindows(),
                    DispatcherPriority.Background);
                await WriteJsonAsync(context.Response, tree);
                return;
            }

            if (method == "GET" && path.StartsWith("node/", StringComparison.OrdinalIgnoreCase))
            {
                var id = Uri.UnescapeDataString(path[5..]);
                var node = await Application.Current.Dispatcher.InvokeAsync(
                    () => _serializer.GetNode(id),
                    DispatcherPriority.Background);

                if (node is null)
                {
                    TryClose(context.Response, 404);
                    return;
                }

                await WriteJsonAsync(context.Response, node);
                return;
            }

            if (method == "POST" && path.StartsWith("highlight/", StringComparison.OrdinalIgnoreCase))
            {
                var id = Uri.UnescapeDataString(path[10..]);
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    var obj = _serializer.ResolveObject(id);
                    if (obj is FrameworkElement fe)
                    {
                        HighlightAdornerService.Highlight(fe);
                    }
                }, DispatcherPriority.Background);

                TryClose(context.Response, 204);
                return;
            }

            TryClose(context.Response, 404);
        }
        catch (Exception ex)
        {
            await WriteTextAsync(context.Response, 500, ex.ToString());
        }
    }

    private async Task WriteJsonAsync(HttpListenerResponse response, object payload)
    {
        response.StatusCode = 200;
        response.ContentType = "application/json; charset=utf-8";
        var json = JsonSerializer.Serialize(payload, _jsonOptions);
        var buffer = Encoding.UTF8.GetBytes(json);
        response.ContentLength64 = buffer.Length;
        await response.OutputStream.WriteAsync(buffer);
        response.Close();
    }

    private static async Task WriteTextAsync(HttpListenerResponse response, int statusCode, string text)
    {
        response.StatusCode = statusCode;
        response.ContentType = "text/plain; charset=utf-8";
        var buffer = Encoding.UTF8.GetBytes(text);
        response.ContentLength64 = buffer.Length;
        await response.OutputStream.WriteAsync(buffer);
        response.Close();
    }

    private static void TryClose(HttpListenerResponse response, int statusCode)
    {
        try
        {
            response.StatusCode = statusCode;
            response.Close();
        }
        catch
        {
            // Ignore shutdown races.
        }
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        if (_listener.IsListening)
        {
            _listener.Stop();
        }
        _listener.Close();
        _cancellation.Dispose();
    }
}
