using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;

namespace LiveWpfInspector;

public static class HighlightAdornerService
{
    private static Adorner? _active;
    private static DispatcherTimer? _timer;

    public static void Highlight(FrameworkElement element, int durationMs = 1500)
    {
        Clear();

        var layer = AdornerLayer.GetAdornerLayer(element);
        if (layer is null)
            return;

        _active = new HighlightAdorner(element);
        layer.Add(_active);

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(durationMs)
        };
        _timer.Tick += (_, _) => Clear();
        _timer.Start();
    }

    public static void Clear()
    {
        _timer?.Stop();
        _timer = null;

        if (_active?.AdornedElement is UIElement element)
        {
            var layer = AdornerLayer.GetAdornerLayer(element);
            layer?.Remove(_active);
        }

        _active = null;
    }
}
