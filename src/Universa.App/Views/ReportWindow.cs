using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Universa.Core.Models;

namespace Universa.App.Views;

/// <summary>Year-end report in the style of the SimCity budget window. Built in code.</summary>
public sealed class ReportWindow : Window
{
    private static readonly IBrush Accent = new SolidColorBrush(Color.Parse("#7FD1FF"));
    private static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#8090B0"));
    private static readonly IBrush Good = new SolidColorBrush(Color.Parse("#7CE38B"));
    private static readonly IBrush Bad = new SolidColorBrush(Color.Parse("#FF7A7A"));

    private readonly StackPanel body = new() { Spacing = 4 };

    private ReportWindow(string title)
    {
        Title = title;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#121A2F"));
        var close = new Button { Content = "Continue  [Enter]", HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        close.Click += (_, _) => Close();
        Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 12,
            Children = { body, close },
        };
        KeyDown += (_, e) => { if (e.Key is Key.Escape) Close(); };
    }

    public ReportWindow(YearReport r) : this($"Year {r.Year} report")
    {
        var s = r.Player;
        Heading($"YEAR {r.Year}  ·  {r.PlayerName.ToUpper()}");
        Line("Rank", $"#{r.Rank} of {r.Ranking.Count} by population");

        Section("PEOPLE");
        Line("Population", $"{s.Population}");
        Line("Born / died / married", $"{s.Births} / {s.TotalDeaths} / {s.Marriages}");
        if (s.Deaths.Count > 0)
            Line("Causes of death", string.Join(", ", s.Deaths.Select(d => $"{d.Key} {d.Value}")));
        Line("Jobs", $"{s.Farmers} farmers, {s.Workers} workers, {s.Scientists} scientists");

        Section("ECONOMY");
        Line("Food made / needed", $"{s.FoodProduced:0} / {s.FoodNeeded:0}",
            s.FoodShortage > 0 ? Bad : s.FoodProduced >= s.FoodNeeded ? Good : null);
        if (s.FoodShortage > 0)
            Line("Famine", $"{s.FoodShortage:0%} of the food was missing", Bad);
        Line("Food in store", $"{s.FoodStock:0}");
        Line("Industry made / in store", $"{s.IndustryProduced:0} / {s.IndustryStock:0}");
        Line("Science made", $"{s.ScienceProduced:0}");
        Line("Houses built / room for", $"{s.HousesBuilt} / {s.HousingCapacity} people");
        Line("Land", $"{s.Tiles} tiles, {s.FarmSlots} farm slots");
        if (s.TechsLearned.Count > 0)
            Line("Discovered", string.Join(", ", s.TechsLearned.Select(t => Technologies.Info(t).Name)), Good);

        Section("ADVISORS");
        foreach (var tip in r.Advice)
            Text("› " + tip);

        if (r.News.Count > 0)
        {
            Section("WORLD NEWS");
            foreach (var news in r.News)
                Text("› " + news, Muted);
        }

        Section("RANKING");
        foreach (var (name, population, tiles, color) in r.Ranking)
            Line(name, $"{population} people, {tiles} tiles", new SolidColorBrush(Color.Parse(color)));
    }

    public static ReportWindow Message(string title, string text)
    {
        var window = new ReportWindow(title);
        window.Heading(title.ToUpper());
        window.Text(text);
        return window;
    }

    private void Heading(string text) =>
        body.Children.Add(new TextBlock { Text = text, FontSize = 20, FontWeight = FontWeight.Bold, Foreground = Accent });

    private void Section(string text) =>
        body.Children.Add(new TextBlock
        {
            Text = text, FontWeight = FontWeight.SemiBold, Foreground = Accent, Margin = new Thickness(0, 10, 0, 2),
        });

    private void Line(string label, string value, IBrush? brush = null)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("190,*") };
        grid.Children.Add(new TextBlock { Text = label, Foreground = Muted });
        var valueText = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap };
        if (brush is not null) valueText.Foreground = brush;
        Grid.SetColumn(valueText, 1);
        grid.Children.Add(valueText);
        body.Children.Add(grid);
    }

    private void Text(string text, IBrush? brush = null)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        if (brush is not null) block.Foreground = brush;
        body.Children.Add(block);
    }
}
