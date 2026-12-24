using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace CsgoLegacyWorkshop.Controls;

/// <summary>
/// Skia ile çizilen dairesel ilerleme göstergesi (indirme yüzdesi).
/// Value 0-100 arası; yay saat 12'den başlayarak saat yönünde menekşe gradyanla dolar.
/// </summary>
public class ProgressRing : Control
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<ProgressRing, double>(nameof(Value), 0);

    public static readonly StyledProperty<string> CaptionProperty =
        AvaloniaProperty.Register<ProgressRing, string>(nameof(Caption), "İNDİRME");

    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<ProgressRing, bool>(nameof(IsActive), false);

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    static ProgressRing()
    {
        AffectsRender<ProgressRing>(ValueProperty, CaptionProperty, IsActiveProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var side = Math.Min(Bounds.Width, Bounds.Height);
        if (side <= 8) return;

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var thickness = Math.Max(5, side * 0.09);
        var radius = side / 2 - thickness / 2 - 2;

        var trackPen = new Pen(new SolidColorBrush(Color.Parse("#26304A")), thickness);
        context.DrawEllipse(null, trackPen, center, radius, radius);

        var value = Math.Clamp(Value, 0, 100);
        var sweep = value / 100.0 * 359.9;

        var accent = IsActive
            ? (IBrush)new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#8B6BFF"), 0),
                    new GradientStop(Color.Parse("#37E5C4"), 1)
                }
            }
            : new SolidColorBrush(Color.Parse("#37E5C4"));

        if (sweep > 0.5)
        {
            var start = new Point(center.X, center.Y - radius);
            var endAngle = -Math.PI / 2 + sweep * Math.PI / 180.0;
            var end = new Point(center.X + radius * Math.Cos(endAngle), center.Y + radius * Math.Sin(endAngle));

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(start, false);
                ctx.ArcTo(end, new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise);
            }

            var progressPen = new Pen(accent, thickness) { LineCap = PenLineCap.Round };
            context.DrawGeometry(null, progressPen, geometry);
        }

        var percentText = new FormattedText(
            $"{value:0}",
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI", FontStyle.Normal, FontWeight.Bold),
            side * 0.25,
            new SolidColorBrush(Color.Parse("#F3F6FF")));

        context.DrawText(percentText, new Point(center.X - percentText.Width / 2, center.Y - percentText.Height / 2 - side * 0.03));

        var captionText = new FormattedText(
            Caption,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI", FontStyle.Normal, FontWeight.SemiBold),
            Math.Max(8, side * 0.075),
            new SolidColorBrush(Color.Parse("#8895AF")));

        context.DrawText(captionText, new Point(center.X - captionText.Width / 2, center.Y + side * 0.12));
    }
}
