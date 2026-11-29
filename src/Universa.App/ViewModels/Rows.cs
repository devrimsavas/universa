using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Universa.Core.Models;

namespace Universa.App.ViewModels;

public sealed record CountryRow(string Name, IBrush Color, int Population, int Tiles, int Techs,
    string Food, string Status, bool IsPlayer)
{
    public FontWeight Weight => IsPlayer ? FontWeight.Bold : FontWeight.Normal;
}

public sealed record LogRow(string Year, string Text, IBrush Brush);

public sealed record PersonRow(int Id, string Name, int Age, string Gender, string Job, string Eyes,
    string Spouse, int Generation);

public sealed partial class TechRow : ObservableObject
{
    public required Tech Tech { get; init; }
    public required string Name { get; init; }
    public required int Cost { get; init; }
    public required string Effect { get; init; }

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    [ObservableProperty]
    public partial bool CanChoose { get; set; }

    [ObservableProperty]
    public partial IBrush StatusBrush { get; set; } = Brushes.Gray;
}

public sealed class TreeNode
{
    public required string Title { get; init; }
    public ObservableCollection<TreeNode> Children { get; } = [];
}

public sealed record ReportMode(string Name, int EveryYears);
