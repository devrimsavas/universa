using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Universa.Core;
using Universa.Core.Models;

namespace Universa.App.Controls;

/// <summary>Draws the world map: terrain, country colors, borders and the selected tile.
/// Click a tile to select it.</summary>
public sealed class MapControl : Control
{
    public static readonly StyledProperty<World?> WorldProperty =
        AvaloniaProperty.Register<MapControl, World?>(nameof(World));

    public static readonly StyledProperty<Tile?> SelectedTileProperty =
        AvaloniaProperty.Register<MapControl, Tile?>(nameof(SelectedTile),
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<int> VersionProperty =
        AvaloniaProperty.Register<MapControl, int>(nameof(Version));

    static MapControl()
    {
        AffectsRender<MapControl>(WorldProperty, SelectedTileProperty, VersionProperty);
    }

    public World? World { get => GetValue(WorldProperty); set => SetValue(WorldProperty, value); }
    public Tile? SelectedTile { get => GetValue(SelectedTileProperty); set => SetValue(SelectedTileProperty, value); }

    /// <summary>Bump this number to redraw after the world changed.</summary>
    public int Version { get => GetValue(VersionProperty); set => SetValue(VersionProperty, value); }

    private static readonly Dictionary<TileType, Color> TerrainColors = new()
    {
        [TileType.Plains] = Color.Parse("#7A9A4A"),
        [TileType.Forest] = Color.Parse("#3E6B35"),
        [TileType.Hills] = Color.Parse("#8C7A4E"),
        [TileType.Mountains] = Color.Parse("#7D7D86"),
        [TileType.Water] = Color.Parse("#1E4C7A"),
    };

    private static readonly Dictionary<TileType, string> TerrainSymbols = new()
    {
        [TileType.Forest] = "♣",
        [TileType.Hills] = "∩",
        [TileType.Mountains] = "▲",
        [TileType.Water] = "≈",
    };

    private static readonly Typeface SymbolFace = new("Segoe UI Symbol, DejaVu Sans, Arial");

    private double TileSize => Math.Floor(Math.Min(Bounds.Width / Rules.MapWidth, Bounds.Height / Rules.MapHeight));

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = Math.Min(availableSize.Width, availableSize.Height);
        if (double.IsInfinity(size)) size = 640;
        return new Size(size, size);
    }

    public override void Render(DrawingContext context)
    {
        var world = World;
        if (world is null)
            return;
        var s = TileSize;
        var countryBrushes = world.Countries.ToDictionary(c => c.Id,
            c => new SolidColorBrush(Color.Parse(c.Color), 0.55));
        var countryPens = world.Countries.ToDictionary(c => c.Id,
            c => new Pen(new SolidColorBrush(Color.Parse(c.Color)), c.IsPlayer ? 3 : 2));
        var gridPen = new Pen(new SolidColorBrush(Colors.Black, 0.15), 1);

        foreach (var tile in world.AllTiles())
        {
            var rect = new Rect(tile.X * s, tile.Y * s, s, s);
            context.DrawRectangle(new SolidColorBrush(TerrainColors[tile.Type]), gridPen, rect);
            if (!tile.IsWild && countryBrushes.TryGetValue(tile.OwnerId, out var brush))
                context.DrawRectangle(brush, null, rect);
            if (TerrainSymbols.TryGetValue(tile.Type, out var symbol))
            {
                var text = new FormattedText(symbol, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    SymbolFace, s * 0.5, new SolidColorBrush(Colors.White, 0.55));
                context.DrawText(text, new Point(rect.X + (s - text.Width) / 2, rect.Y + (s - text.Height) / 2));
            }
        }

        // Country borders: a line wherever two neighbours have different owners
        foreach (var tile in world.AllTiles().Where(t => !t.IsWild))
        {
            var pen = countryPens[tile.OwnerId];
            double x = tile.X * s, y = tile.Y * s;
            if (world.TileAt(tile.X, tile.Y - 1)?.OwnerId != tile.OwnerId)
                context.DrawLine(pen, new Point(x, y), new Point(x + s, y));
            if (world.TileAt(tile.X, tile.Y + 1)?.OwnerId != tile.OwnerId)
                context.DrawLine(pen, new Point(x, y + s), new Point(x + s, y + s));
            if (world.TileAt(tile.X - 1, tile.Y)?.OwnerId != tile.OwnerId)
                context.DrawLine(pen, new Point(x, y), new Point(x, y + s));
            if (world.TileAt(tile.X + 1, tile.Y)?.OwnerId != tile.OwnerId)
                context.DrawLine(pen, new Point(x + s, y), new Point(x + s, y + s));
        }

        if (SelectedTile is { } selected)
        {
            var rect = new Rect(selected.X * s, selected.Y * s, s, s).Deflate(1.5);
            context.DrawRectangle(null, new Pen(Brushes.White, 3), rect);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (World is null)
            return;
        var p = e.GetPosition(this);
        var s = TileSize;
        SelectedTile = World.TileAt((int)(p.X / s), (int)(p.Y / s));
    }
}
