using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Universa.App;
using Universa.App.ViewModels;
using Universa.App.Views;
using Universa.Core;
using Universa.Core.Models;

[assembly: AvaloniaTestApplication(typeof(Universa.App.Tests.TestAppBuilder))]

namespace Universa.App.Tests;

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public class MainWindowTests
{
    private static (MainWindow Window, MainViewModel Vm) Open(int seed = 42)
    {
        var vm = new MainViewModel(seed);
        var window = new MainWindow { DataContext = vm };
        window.Show();
        vm.Stop();
        return (window, vm);
    }

    [AvaloniaFact]
    public void Window_opens_and_shows_the_player_country()
    {
        var (window, vm) = Open();
        Assert.True(window.IsVisible);
        Assert.Equal("Northania", vm.PlayerName);
        Assert.Equal(8, vm.Techs.Count);
        Assert.Equal(5, vm.Countries.Count);
        Assert.Contains("YEAR 1", vm.Clock);
    }

    [AvaloniaFact]
    public void Labor_sliders_always_add_up_to_100()
    {
        var (_, vm) = Open();
        vm.FarmPercent = 80;
        Assert.Equal(100, vm.FarmPercent + vm.IndustryPercent + vm.SciencePercent, 6);
        vm.SciencePercent = 30;
        Assert.Equal(100, vm.FarmPercent + vm.IndustryPercent + vm.SciencePercent, 6);
        Assert.Equal(0.30, vm.World.Player.ScienceShare, 6);
    }

    [AvaloniaFact]
    public void Next_year_only_works_when_paused()
    {
        var (_, vm) = Open();
        vm.NextYearCommand.Execute(null);
        Assert.Equal(Rules.StartYear + 1, vm.World.Year);
        vm.Start();
        vm.NextYearCommand.Execute(null);
        Assert.Equal(Rules.StartYear + 1, vm.World.Year);
        Assert.True(vm.IsRunning);
        vm.TogglePauseCommand.Execute(null);
        Assert.False(vm.IsRunning);
        Assert.Contains("PAUSED", vm.Clock);
    }

    [AvaloniaFact]
    public void Reports_follow_the_chosen_frequency()
    {
        var (_, vm) = Open();
        var shown = new List<int>();
        vm.ReportReady += r => shown.Add(r.Year);
        vm.SelectedReportMode = vm.ReportModes.First(m => m.EveryYears == 10);
        for (var i = 0; i < 25; i++) vm.AdvanceYear();
        Assert.Equal([Rules.StartYear + 10, Rules.StartYear + 20], shown);
        vm.SelectedReportMode = vm.ReportModes.First(m => m.EveryYears == 0);
        for (var i = 0; i < 10; i++) vm.AdvanceYear();
        Assert.Equal(2, shown.Count);
    }

    [AvaloniaFact]
    public void Selecting_a_border_tile_allows_settling()
    {
        var (_, vm) = Open();
        var world = vm.World;
        world.Player.Industry = 1000;
        var tile = world.AllTiles().First(t => t.IsWild && t.CanBeOwned && world.Borders(world.Player, t));
        vm.SelectedTile = tile;
        Assert.True(vm.CanSettle);
        Assert.False(vm.CanAttack);
        vm.SettleCommand.Execute(null);
        Assert.Equal(world.Player.Id, tile.OwnerId);
        Assert.Contains(vm.Log, l => l.Text.Contains("settled"));
    }

    [AvaloniaFact]
    public void Choosing_research_updates_the_tech_list()
    {
        var (_, vm) = Open();
        var row = vm.Techs.First(t => t.Tech == Tech.Medicine);
        vm.ResearchCommand.Execute(row);
        Assert.Equal(Tech.Medicine, vm.World.Player.Research);
        Assert.Equal("researching", row.Status);
        Assert.False(row.CanChoose);
    }

    [AvaloniaFact]
    public void People_tab_lists_citizens_and_builds_a_family_tree()
    {
        var (_, vm) = Open();
        for (var i = 0; i < 30; i++) vm.AdvanceYear();
        vm.PeopleTabActive = true;
        Assert.Equal(vm.World.Player.Population, vm.People.Count);
        var child = vm.People.First(p => p.Generation > 0);
        vm.SelectedPerson = child;
        var root = Assert.Single(vm.FamilyTree);
        Assert.Equal(2, root.Children.Count);           // Father and mother
    }

    [AvaloniaFact]
    public void New_game_lets_the_player_pick_a_country()
    {
        var (_, vm) = Open();
        vm.NewGameCommand.Execute("3");
        vm.Stop();
        Assert.Equal("Westmark", vm.PlayerName);
        Assert.Equal(Rules.StartYear, vm.World.Year);
    }

    [AvaloniaFact]
    public void Game_over_is_reported_when_everyone_dies()
    {
        var (_, vm) = Open();
        string? message = null;
        vm.GameOver += m => message = m;
        var player = vm.World.Player;
        foreach (var person in player.People.ToList())
            Simulation.Bury(vm.World, player, person, DeathCause.Famine);
        vm.AdvanceYear();
        Assert.NotNull(message);
        Assert.False(vm.IsRunning);
    }
}
