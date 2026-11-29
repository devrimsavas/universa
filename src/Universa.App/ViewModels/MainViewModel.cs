using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Universa.Core;
using Universa.Core.Models;

namespace Universa.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    // Milliseconds per game year for speeds 1-4
    public static readonly int[] SpeedIntervals = [0, 3000, 1500, 600, 150];

    private readonly DispatcherTimer timer = new();
    private bool adjustingLabor;
    private int lastLogCount;

    public MainViewModel() : this(seed: null) { }

    public MainViewModel(int? seed)
    {
        timer.Tick += (_, _) => AdvanceYear();
        StartNewWorld(0, seed);
    }

    /// <summary>Raised when a report should be shown. The view pauses the clock while it is open.</summary>
    public event Action<YearReport>? ReportReady;

    /// <summary>Raised when the player's people are all gone.</summary>
    public event Action<string>? GameOver;

    // --- State ---

    [ObservableProperty] public partial World World { get; set; } = null!;
    [ObservableProperty] public partial int Version { get; set; }
    [ObservableProperty] public partial int Speed { get; set; } = 2;
    [ObservableProperty] public partial bool IsRunning { get; set; }
    [ObservableProperty] public partial string Title { get; set; } = "";
    [ObservableProperty] public partial string Clock { get; set; } = "";

    // Player country
    [ObservableProperty] public partial string PlayerName { get; set; } = "";
    [ObservableProperty] public partial IBrush PlayerColor { get; set; } = Brushes.White;
    [ObservableProperty] public partial string PopulationText { get; set; } = "";
    [ObservableProperty] public partial string FoodText { get; set; } = "";
    [ObservableProperty] public partial IBrush FoodBrush { get; set; } = Brushes.White;
    [ObservableProperty] public partial string IndustryText { get; set; } = "";
    [ObservableProperty] public partial string ScienceText { get; set; } = "";
    [ObservableProperty] public partial string HousingText { get; set; } = "";
    [ObservableProperty] public partial string LandText { get; set; } = "";
    [ObservableProperty] public partial string WorkforceText { get; set; } = "";
    [ObservableProperty] public partial string ResearchText { get; set; } = "";
    [ObservableProperty] public partial double ResearchProgress { get; set; }
    [ObservableProperty] public partial string LaborHint { get; set; } = "";

    // Labor sliders (0-100). Moving one rescales the other two so the total stays 100.
    [ObservableProperty] public partial double FarmPercent { get; set; }
    [ObservableProperty] public partial double IndustryPercent { get; set; }
    [ObservableProperty] public partial double SciencePercent { get; set; }

    // Map selection
    [ObservableProperty] public partial Tile? SelectedTile { get; set; }
    [ObservableProperty] public partial string TileText { get; set; } = "Click a tile on the map.";
    [ObservableProperty] public partial string SettleText { get; set; } = "";
    [ObservableProperty] public partial string AttackText { get; set; } = "";
    [ObservableProperty] public partial bool CanSettle { get; set; }
    [ObservableProperty] public partial bool CanAttack { get; set; }

    // People tab
    [ObservableProperty] public partial bool PeopleTabActive { get; set; }
    [ObservableProperty] public partial PersonRow? SelectedPerson { get; set; }
    [ObservableProperty] public partial string PersonText { get; set; } = "Select a person to see the family tree.";

    // Reports
    public IReadOnlyList<ReportMode> ReportModes { get; } =
    [
        new("Reports: yearly", 1), new("Reports: every 10 y", 10), new("Reports: off", 0),
    ];
    [ObservableProperty] public partial ReportMode SelectedReportMode { get; set; } = null!;

    public ObservableCollection<CountryRow> Countries { get; } = [];
    public ObservableCollection<TechRow> Techs { get; } = [];
    public ObservableCollection<LogRow> Log { get; } = [];
    public ObservableCollection<PersonRow> People { get; } = [];
    public ObservableCollection<TreeNode> FamilyTree { get; } = [];

    private Country Player => World.Player;

    // --- Game control ---

    public void StartNewWorld(int playerIndex, int? seed = null)
    {
        Stop();
        World = WorldFactory.Create(playerIndex, seed);
        SelectedReportMode ??= ReportModes[1];
        Techs.Clear();
        foreach (var t in Technologies.All)
            Techs.Add(new TechRow { Tech = t.Tech, Name = t.Name, Cost = t.Cost, Effect = t.Effect });
        Log.Clear();
        lastLogCount = 0;
        SelectedTile = null;
        SelectedPerson = null;
        LoadLaborFromCountry();
        Refresh();
    }

    [RelayCommand]
    private void NewGame(string? countryIndex)
    {
        StartNewWorld(int.TryParse(countryIndex, out var i) ? i : 0);
        Start();
    }

    [RelayCommand]
    private void TogglePause()
    {
        if (IsRunning) Stop();
        else Start();
    }

    [RelayCommand]
    private void SetSpeed(string speed)
    {
        Speed = int.Parse(speed);
        Start();
    }

    [RelayCommand]
    private void NextYear()
    {
        if (!IsRunning)
            AdvanceYear();
    }

    public void Start()
    {
        if (Player.Population == 0)
            return;
        timer.Interval = TimeSpan.FromMilliseconds(SpeedIntervals[Speed]);
        timer.Start();
        IsRunning = true;
        UpdateClock();
    }

    public void Stop()
    {
        timer.Stop();
        IsRunning = false;
        UpdateClock();
    }

    /// <summary>For dialogs: pause and remember whether the clock was running.</summary>
    public bool Pause()
    {
        var wasRunning = IsRunning;
        Stop();
        return wasRunning;
    }

    public void Resume(bool wasRunning)
    {
        if (wasRunning) Start();
    }

    public void AdvanceYear()
    {
        Simulation.AdvanceYear(World);
        var reports = World.Reports.ToList();
        World.Reports.Clear();
        Refresh();

        if (Player.Population == 0)
        {
            Stop();
            GameOver?.Invoke($"The last citizen of {Player.Name} has died in year {World.Year}.");
            return;
        }
        var every = SelectedReportMode.EveryYears;
        foreach (var report in reports.Where(r => every > 0 && (r.Year - Rules.StartYear) % every == 0))
            ReportReady?.Invoke(report);
    }

    // --- Player decisions ---

    partial void OnFarmPercentChanged(double value) => Rebalance(nameof(FarmPercent));
    partial void OnIndustryPercentChanged(double value) => Rebalance(nameof(IndustryPercent));
    partial void OnSciencePercentChanged(double value) => Rebalance(nameof(SciencePercent));

    /// <summary>Keep the three sliders at 100% in total: the two other sliders share
    /// the rest in the same ratio as before.</summary>
    private void Rebalance(string changed)
    {
        if (adjustingLabor || World is null)
            return;
        adjustingLabor = true;
        try
        {
            var (moved, a, b) = changed switch
            {
                nameof(FarmPercent) => (FarmPercent, IndustryPercent, SciencePercent),
                nameof(IndustryPercent) => (IndustryPercent, FarmPercent, SciencePercent),
                _ => (SciencePercent, FarmPercent, IndustryPercent),
            };
            var rest = 100 - moved;
            var (newA, newB) = a + b <= 0 ? (rest / 2, rest / 2) : (rest * a / (a + b), rest * b / (a + b));
            switch (changed)
            {
                case nameof(FarmPercent): IndustryPercent = newA; SciencePercent = newB; break;
                case nameof(IndustryPercent): FarmPercent = newA; SciencePercent = newB; break;
                default: FarmPercent = newA; IndustryPercent = newB; break;
            }
            Player.SetLabor(FarmPercent, IndustryPercent, SciencePercent);
            UpdateLaborHint();
        }
        finally
        {
            adjustingLabor = false;
        }
    }

    private void LoadLaborFromCountry()
    {
        adjustingLabor = true;
        FarmPercent = Math.Round(Player.FarmShare * 100);
        IndustryPercent = Math.Round(Player.IndustryShare * 100);
        SciencePercent = 100 - FarmPercent - IndustryPercent;
        adjustingLabor = false;
        UpdateLaborHint();
    }

    private void UpdateLaborHint()
    {
        var workforce = World.Workforce(Player);
        var farmers = (int)Math.Round(workforce * Player.FarmShare);
        var food = Simulation.Effective(farmers, Simulation.FarmSlots(World, Player)) * Simulation.FoodPerFarmer(Player);
        var need = Simulation.FoodNeed(World, Player);
        LaborHint = $"{farmers} farmers will grow about {food:0} food. The people need {need:0}.";
    }

    [RelayCommand]
    private void Research(TechRow row)
    {
        var result = World.ChooseResearch(Player, row.Tech);
        World.AddLog(result.Success ? LogKind.Research : LogKind.Info, result.Message, Player.Id);
        Refresh();
    }

    [RelayCommand]
    private void Settle()
    {
        if (SelectedTile is null) return;
        World.Settle(Player, SelectedTile);
        Refresh();
    }

    [RelayCommand]
    private void Attack()
    {
        if (SelectedTile is null) return;
        World.Attack(Player, SelectedTile);
        Refresh();
    }

    partial void OnSelectedTileChanged(Tile? value) => UpdateTile();

    partial void OnSelectedPersonChanged(PersonRow? value) => UpdateFamilyTree();

    partial void OnPeopleTabActiveChanged(bool value)
    {
        if (value) RefreshPeople();
    }

    // --- Refresh ---

    public void Refresh()
    {
        Version++;
        var p = Player;
        var s = p.LastYear;
        Title = $"UNIVERSA · {World.Name}";
        PlayerName = p.Name;
        PlayerColor = new SolidColorBrush(Color.Parse(p.Color));
        PopulationText = s is null ? $"{p.Population}"
            : $"{p.Population}   (+{s.Births} born, -{s.TotalDeaths} died)";
        var need = Simulation.FoodNeed(World, p);
        FoodText = s is null ? $"stock {p.Food:0}, need {need:0}/year"
            : $"made {s.FoodProduced:0} / needed {s.FoodNeeded:0}, stock {p.Food:0}";
        FoodBrush = s?.FoodShortage > 0 ? Brush("#FF7A7A") : s is not null && s.FoodProduced < s.FoodNeeded
            ? Brush("#FFC857") : Brush("#7CE38B");
        IndustryText = $"stock {p.Industry:0}" + (s is null ? "" : $", +{s.IndustryProduced:0}/year");
        ScienceText = s is null ? "-" : $"+{s.ScienceProduced:0}/year";
        HousingText = $"{p.Houses} houses for {Simulation.HousingCapacity(p)} people";
        LandText = $"{World.TileCount(p)} tiles, {Simulation.FarmSlots(World, p)} farm slots";
        WorkforceText = s is null ? $"{World.Workforce(p)} adults"
            : $"{s.Farmers} farmers, {s.Workers} workers, {s.Scientists} scientists";
        if (p.Research is Tech tech)
        {
            var info = Technologies.Info(tech);
            ResearchText = $"{info.Name}: {p.ResearchProgress:0} / {info.Cost}";
            ResearchProgress = p.ResearchProgress / info.Cost * 100;
        }
        else
        {
            ResearchText = p.Techs.Count == Technologies.All.Count ? "Everything is known." : "Nothing. Choose a technology.";
            ResearchProgress = 0;
        }
        UpdateLaborHint();

        foreach (var row in Techs)
        {
            var known = p.Has(row.Tech);
            var current = p.Research == row.Tech;
            row.Status = known ? "known" : current ? "researching" : "";
            row.StatusBrush = known ? Brush("#7CE38B") : current ? Brush("#7FD1FF") : Brushes.Gray;
            row.CanChoose = !known && !current;
        }

        Countries.Clear();
        foreach (var c in World.Countries.OrderByDescending(c => c.Population))
        {
            var status = c.Population == 0 ? "gone" : c.LastYear?.FoodShortage > 0 ? "famine" : "";
            Countries.Add(new CountryRow(c.Name, Brush(c.Color), c.Population, World.TileCount(c), c.Techs.Count,
                $"{c.Food:0}", status, c.IsPlayer));
        }

        foreach (var entry in World.Log.Skip(lastLogCount))
            Log.Insert(0, new LogRow($"Y{entry.Year}", entry.Text, LogBrush(entry)));
        lastLogCount = World.Log.Count;
        while (Log.Count > 300)
            Log.RemoveAt(Log.Count - 1);

        UpdateTile();
        if (PeopleTabActive && World.Year % 5 == 0)
            RefreshPeople();
        UpdateClock();
    }

    private static readonly string[] SpeedNames = ["", "SLOW", "NORMAL", "FAST", "TURBO"];

    private void UpdateClock() =>
        Clock = World is null ? "" : $"YEAR {World.Year}  ·  " + (IsRunning ? SpeedNames[Speed] : "PAUSED");

    private void UpdateTile()
    {
        var tile = SelectedTile;
        if (tile is null)
        {
            TileText = "Click a tile on the map.";
            CanSettle = CanAttack = false;
            SettleText = AttackText = "";
            return;
        }
        var owner = World.CountryById(tile.OwnerId);
        TileText = $"({tile.X},{tile.Y})  {tile.Type}  ·  {(owner is null ? "wild land" : owner.Name)}\n"
                   + $"Farm slots {tile.FarmSlots}, work slots {tile.WorkSlots}";
        var settle = World.CanSettle(Player, tile);
        var attack = World.CanAttack(Player, tile);
        CanSettle = settle.Success;
        CanAttack = attack.Success;
        SettleText = tile.IsWild && tile.CanBeOwned ? settle.Message : "";
        AttackText = owner is not null && owner != Player ? attack.Message : "";
    }

    public void RefreshPeople()
    {
        var selectedId = SelectedPerson?.Id;
        People.Clear();
        foreach (var person in Player.People.OrderBy(x => x.Id))
        {
            var spouse = person.SpouseId is int id ? World.PersonById(id)?.Name ?? "" : "";
            People.Add(new PersonRow(person.Id, person.Name, person.Age(World.Year),
                person.Gender == Gender.Male ? "M" : "F", person.Job.ToString(), person.EyeColor.ToString(),
                spouse, person.Generation));
        }
        SelectedPerson = People.FirstOrDefault(r => r.Id == selectedId);
    }

    private void UpdateFamilyTree()
    {
        FamilyTree.Clear();
        if (SelectedPerson is null || World.PersonById(SelectedPerson.Id) is not { } person)
        {
            PersonText = "Select a person to see the family tree.";
            return;
        }
        var children = World.Children(person).ToList();
        PersonText = $"{person.Name}, born year {person.BirthYear}, generation {person.Generation}, "
                     + $"{person.EyeColor} eyes (genes {person.EyeGenes[0]}/{person.EyeGenes[1]}).\n"
                     + (children.Count == 0 ? "No children." : "Children: " + string.Join(", ", children.Select(c => c.FirstName)));
        FamilyTree.Add(BuildNode(person, 0));
    }

    private TreeNode BuildNode(Person person, int depth)
    {
        var life = person.IsAlive ? $"age {person.Age(World.Year)}" : $"died year {person.DeathYear} ({person.DeathCause})";
        var node = new TreeNode { Title = $"{person.Name}  ·  {life}  ·  {person.EyeColor} eyes" };
        if (depth < 5)
            foreach (var parent in World.Parents(person))
                node.Children.Add(BuildNode(parent, depth + 1));
        return node;
    }

    private static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));

    private IBrush LogBrush(LogEntry entry) => entry.Kind switch
    {
        LogKind.Bad => Brush("#FF7A7A"),
        LogKind.War => Brush("#FF9F5A"),
        LogKind.News => Brush("#FFC857"),
        LogKind.Good => Brush("#7CE38B"),
        LogKind.Research => Brush("#7FD1FF"),
        _ => entry.CountryId == Player.Id || entry.CountryId is null ? Brush("#D0D8EA") : Brush("#8090B0"),
    };
}
