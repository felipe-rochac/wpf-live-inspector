using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace LiveWpfInspector;

internal sealed class HighlightAdorner : Adorner
{
    public HighlightAdorner(UIElement adornedElement) : base(adornedElement)
    {
        IsHitTestVisible = false;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var rect = new Rect(this.AdornedElement.RenderSize);
        var borderPen = new Pen(Brushes.Red, 2);
        var fillBrush = new SolidColorBrush(Color.FromArgb(40, 255, 0, 0));
        drawingContext.DrawRectangle(fillBrush, borderPen, rect);
    }
}
