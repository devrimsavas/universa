namespace Universa.Core.Models;

public sealed record LogEntry(int Year, LogKind Kind, string Text, int? CountryId = null);

public sealed record WorldEvent(WorldEventType Type, int CountryId, int Year, string Text);

/// <summary>Result of a player action such as settling or attacking a tile.</summary>
public sealed record ActionResult(bool Success, string Message);

/// <summary>Year-end report for the player, shown like the SimCity budget window.</summary>
public sealed record YearReport
{
    public required int Year { get; init; }
    public required CountryYear Player { get; init; }
    public required string PlayerName { get; init; }
    public required int Rank { get; init; }
    public required List<(string Name, int Population, int Tiles, string Color)> Ranking { get; init; }
    public required List<string> Advice { get; init; }
    public required List<string> News { get; init; }
}
