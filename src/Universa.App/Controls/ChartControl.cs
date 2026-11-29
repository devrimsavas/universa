using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Universa.Core;

namespace Universa.App.Controls;

/// <summary>Population of every country over time, one line per country.</summary>
public sealed class ChartControl : Control
{
    public static readonly StyledProperty<World?> WorldProperty =
        AvaloniaProperty.Register<ChartControl, World?>(nameof(World));

    public static readonly StyledProperty<int> VersionProperty =
        AvaloniaProperty.Register<ChartControl, int>(nameof(Version));

    static ChartControl()
    {
        AffectsRender<ChartControl>(WorldProperty, VersionProperty);
    }

    public World? World { get => GetValue(WorldProperty); set => SetValue(WorldProperty, value); }
    public int Version { get => GetValue(VersionProperty); set => SetValue(VersionProperty, value); }

    private static readonly Typeface Face = new("Inter, Arial");

    public override void Render(DrawingContext context)
    {
        var world = World;
        var bounds = new Rect(Bounds.Size);
        context.DrawRectangle(new SolidColorBrush(Color.Parse("#0B1020")), null, bounds);
        if (world is null || world.Countries.All(c => c.History.Count < 2))
        {
            DrawLabel(context, "The chart starts after the first year.", new Point(10, 10));
            return;
        }

        var plot = new Rect(40, 10, Math.Max(10, bounds.Width - 50), Math.Max(10, bounds.Height - 30));
        var years = world.Countries.Max(c => c.History.Count);
        var maxPop = Math.Max(10, world.Countries.SelectMany(c => c.History).Max(h => h.Population));
        var axisPen = new Pen(new SolidColorBrush(Color.Parse("#26345A")), 1);
        for (var i = 0; i <= 4; i++)
        {
            var y = plot.Bottom - plot.Height * i / 4;
            context.DrawLine(axisPen, new Point(plot.Left, y), new Point(plot.Right, y));
            DrawLabel(context, $"{maxPop * i / 4}", new Point(2, y - 8));
        }
        DrawLabel(context, $"year {world.Countries[0].History.FirstOrDefault()?.Year}", new Point(plot.Left, plot.Bottom + 4));
        DrawLabel(context, $"year {world.Year}", new Point(plot.Right - 60, plot.Bottom + 4));

        foreach (var country in world.Countries)
        {
            var history = country.History;
            if (history.Count < 2)
                continue;
            var geometry = new StreamGeometry();
            using (var g = geometry.Open())
            {
                for (var i = 0; i < history.Count; i++)
                {
                    var point = new Point(plot.Left + plot.Width * i / Math.Max(1, years - 1),
                        plot.Bottom - plot.Height * history[i].Population / maxPop);
                    if (i == 0) g.BeginFigure(point, false);
                    else g.LineTo(point);
                }
                g.EndFigure(false);
            }
            context.DrawGeometry(null, new Pen(new SolidColorBrush(Color.Parse(country.Color)),
                country.IsPlayer ? 3 : 1.5), geometry);
        }
    }

    private static void DrawLabel(DrawingContext context, string text, Point at) =>
        context.DrawText(new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face,
            11, new SolidColorBrush(Color.Parse("#8090B0"))), at);
}
