using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace LiveWpfInspector;

public sealed class TreeSerializer
{
    private readonly ConcurrentDictionary<string, WeakReference<DependencyObject>> _index = new();

    public IReadOnlyList<InspectNodeDto> SnapshotAllWindows()
    {
        _index.Clear();
        var nodes = new List<InspectNodeDto>();

        foreach (Window window in Application.Current.Windows)
        {
            nodes.Add(BuildNode(window));
        }

        return nodes;
    }

    public InspectNodeDto? GetNode(string id)
    {
        if (!_index.TryGetValue(id, out var weakRef))
            return null;

        if (!weakRef.TryGetTarget(out var obj))
            return null;

        return BuildNode(obj, includeChildren: true, includeProperties: true, preserveIndex: true);
    }

    public DependencyObject? ResolveObject(string id)
    {
        if (!_index.TryGetValue(id, out var weakRef))
            return null;

        return weakRef.TryGetTarget(out var obj) ? obj : null;
    }

    private InspectNodeDto BuildNode(
        DependencyObject obj,
        bool includeChildren = true,
        bool includeProperties = false,
        bool preserveIndex = false)
    {
        var id = RuntimeHelpers.GetHashCode(obj).ToString();
        _index[id] = new WeakReference<DependencyObject>(obj);

        var node = new InspectNodeDto
        {
            Id = id,
            TypeName = obj.GetType().FullName ?? obj.GetType().Name,
            Name = TryGetName(obj),
            AutomationId = TryGetAutomationId(obj),
            DataContextType = TryGetDataContextType(obj),
            Bounds = TryGetBounds(obj),
            Properties = includeProperties ? ReadInterestingProperties(obj) : null
        };

        if (includeChildren)
        {
            foreach (var child in GetChildren(obj))
            {
                node.Children.Add(BuildNode(child, includeChildren: true, includeProperties: false, preserveIndex: preserveIndex));
            }
        }

        return node;
    }

    private static IEnumerable<DependencyObject> GetChildren(DependencyObject parent)
    {
        var visualCount = VisualTreeHelper.GetChildrenCount(parent);
        if (visualCount > 0)
        {
            for (var i = 0; i < visualCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is not null)
                    yield return child;
            }
            yield break;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(parent))
        {
            if (child is DependencyObject dependencyObject)
                yield return dependencyObject;
        }
    }

    private static string? TryGetName(DependencyObject obj) => obj switch
    {
        FrameworkElement fe when !string.IsNullOrWhiteSpace(fe.Name) => fe.Name,
        FrameworkContentElement fce when !string.IsNullOrWhiteSpace(fce.Name) => fce.Name,
        _ => null
    };

    private static string? TryGetAutomationId(DependencyObject obj)
    {
        if (obj is not UIElement element)
            return null;

        var id = AutomationProperties.GetAutomationId(element);
        return string.IsNullOrWhiteSpace(id) ? null : id;
    }

    private static string? TryGetDataContextType(DependencyObject obj) => obj switch
    {
        FrameworkElement fe when fe.DataContext is not null => fe.DataContext.GetType().FullName,
        FrameworkContentElement fce when fce.DataContext is not null => fce.DataContext.GetType().FullName,
        _ => null
    };

    private static RectDto? TryGetBounds(DependencyObject obj)
    {
        if (obj is not FrameworkElement fe || !fe.IsLoaded)
            return null;

        try
        {
            var topLeft = fe.PointToScreen(new Point(0, 0));
            return new RectDto
            {
                X = topLeft.X,
                Y = topLeft.Y,
                Width = fe.ActualWidth,
                Height = fe.ActualHeight
            };
        }
        catch
        {
            return null;
        }
    }

    private static Dictionary<string, string> ReadInterestingProperties(DependencyObject obj)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Type"] = obj.GetType().FullName ?? obj.GetType().Name,
            ["IsLoaded"] = (obj as FrameworkElement)?.IsLoaded.ToString() ?? string.Empty
        };

        if (obj is FrameworkElement fe)
        {
            result["Name"] = fe.Name;
            result["Width"] = fe.Width.ToString();
            result["Height"] = fe.Height.ToString();
            result["ActualWidth"] = fe.ActualWidth.ToString();
            result["ActualHeight"] = fe.ActualHeight.ToString();
            result["MinWidth"] = fe.MinWidth.ToString();
            result["MinHeight"] = fe.MinHeight.ToString();
            result["MaxWidth"] = fe.MaxWidth.ToString();
            result["MaxHeight"] = fe.MaxHeight.ToString();
            result["Margin"] = fe.Margin.ToString();
            result["HorizontalAlignment"] = fe.HorizontalAlignment.ToString();
            result["VerticalAlignment"] = fe.VerticalAlignment.ToString();
            result["Visibility"] = fe.Visibility.ToString();
            result["DataContext"] = fe.DataContext?.ToString() ?? string.Empty;
            result["DataContextType"] = fe.DataContext?.GetType().FullName ?? string.Empty;
            result["ToolTip"] = fe.ToolTip?.ToString() ?? string.Empty;
        }

        if (obj is Control control)
        {
            result["IsEnabled"] = control.IsEnabled.ToString();
            result["IsKeyboardFocused"] = control.IsKeyboardFocused.ToString();
            result["Focusable"] = control.Focusable.ToString();
            result["FontFamily"] = control.FontFamily.ToString();
            result["FontSize"] = control.FontSize.ToString();
            result["Padding"] = control.Padding.ToString();
        }

        if (obj is TextBlock textBlock)
        {
            result["Text"] = textBlock.Text;
        }

        if (obj is TextBox textBox)
        {
            result["Text"] = textBox.Text;
        }

        if (obj is ContentControl contentControl)
        {
            result["Content"] = contentControl.Content?.ToString() ?? string.Empty;
        }

        if (obj is HeaderedContentControl headeredContentControl)
        {
            result["Header"] = headeredContentControl.Header?.ToString() ?? string.Empty;
        }

        if (obj is ItemsControl itemsControl)
        {
            result["ItemsCount"] = itemsControl.Items.Count.ToString();
        }

        if (obj is Selector selector)
        {
            result["SelectedIndex"] = selector.SelectedIndex.ToString();
            result["SelectedItem"] = selector.SelectedItem?.ToString() ?? string.Empty;
        }

        if (obj is ToggleButton toggle)
        {
            result["IsChecked"] = toggle.IsChecked?.ToString() ?? string.Empty;
        }

        if (obj is RangeBase range)
        {
            result["Minimum"] = range.Minimum.ToString();
            result["Maximum"] = range.Maximum.ToString();
            result["Value"] = range.Value.ToString();
        }

        if (obj is Panel panel)
        {
            result["ChildrenCount"] = panel.Children.Count.ToString();
        }

        return result;
    }
}
