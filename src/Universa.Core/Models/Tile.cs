namespace Universa.Core.Models;

public sealed class Tile
{
    public required int X { get; init; }
    public required int Y { get; init; }
    public required TileType Type { get; init; }

    /// <summary>0 = wilderness, nobody owns it.</summary>
    public int OwnerId { get; set; }

    public bool IsWild => OwnerId == 0;
    public bool CanBeOwned => Type != TileType.Water;

    /// <summary>How many farmers this tile can keep busy at full efficiency.</summary>
    public int FarmSlots => Type switch
    {
        TileType.Plains => 6,
        TileType.Forest => 2,
        TileType.Hills => 3,
        TileType.Mountains => 0,
        _ => 0,
    };

    /// <summary>How many workers this tile can keep busy at full efficiency.</summary>
    public int WorkSlots => Type switch
    {
        TileType.Plains => 1,
        TileType.Forest => 3,
        TileType.Hills => 4,
        TileType.Mountains => 5,
        _ => 0,
    };
}
