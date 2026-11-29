using Universa.Core.Models;

namespace Universa.Core;

/// <summary>The whole game state. Rules that change it live in Simulation, WorldFactory and Ai.</summary>
public sealed class World
{
    public string Name { get; init; } = "Torentia";
    public int Year { get; internal set; } = Rules.StartYear;
    public Random Rng { get; }
    public Tile[,] Map { get; } = new Tile[Rules.MapWidth, Rules.MapHeight];
    public List<Country> Countries { get; } = [];
    public Dictionary<int, Person> People { get; } = [];      // Everybody who ever lived
    public List<LogEntry> Log { get; } = [];
    public List<WorldEvent> Events { get; } = [];              // Events of the current year
    public List<YearReport> Reports { get; } = [];             // Finished, not yet shown
    public int NextPersonId { get; private set; } = 1;

    public World(int? seed = null)
    {
        Rng = seed is null ? new Random() : new Random(seed.Value);
    }

    public Country Player => Countries.First(c => c.IsPlayer);
    public IEnumerable<Person> Living => Countries.SelectMany(c => c.People);
    public int Population => Countries.Sum(c => c.Population);

    public int TakePersonId() => NextPersonId++;

    public Country? CountryById(int id) => Countries.FirstOrDefault(c => c.Id == id);

    public Person? PersonById(int id) => People.GetValueOrDefault(id);

    public void AddLog(LogKind kind, string text, int? countryId = null) =>
        Log.Add(new LogEntry(Year, kind, text, countryId));

    // --- Map queries ---

    public IEnumerable<Tile> AllTiles()
    {
        for (var y = 0; y < Rules.MapHeight; y++)
            for (var x = 0; x < Rules.MapWidth; x++)
                yield return Map[x, y];
    }

    public Tile? TileAt(int x, int y) =>
        x is >= 0 and < Rules.MapWidth && y is >= 0 and < Rules.MapHeight ? Map[x, y] : null;

    public IEnumerable<Tile> TilesOf(Country country) => AllTiles().Where(t => t.OwnerId == country.Id);

    public int TileCount(Country country) => AllTiles().Count(t => t.OwnerId == country.Id);

    public IEnumerable<Tile> Neighbours(Tile tile)
    {
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            var next = TileAt(tile.X + dx, tile.Y + dy);
            if (next is not null)
                yield return next;
        }
    }

    public bool Borders(Country country, Tile tile) => Neighbours(tile).Any(n => n.OwnerId == country.Id);

    // --- Family tree ---

    public IEnumerable<Person> Parents(Person person)
    {
        if (person.FatherId is int f && PersonById(f) is { } father) yield return father;
        if (person.MotherId is int m && PersonById(m) is { } mother) yield return mother;
    }

    public IEnumerable<Person> Children(Person person) =>
        People.Values.Where(p => p.FatherId == person.Id || p.MotherId == person.Id);

    /// <summary>All known ancestors, nearest first, each person once.</summary>
    public List<Person> Ancestors(Person person, int maxDepth = int.MaxValue)
    {
        var result = new List<Person>();
        var seen = new HashSet<int> { person.Id };
        var level = new List<Person> { person };
        for (var depth = 0; depth < maxDepth && level.Count > 0; depth++)
        {
            level = level.SelectMany(Parents).Where(p => seen.Add(p.Id)).ToList();
            result.AddRange(level);
        }
        return result;
    }

    /// <summary>True for siblings, half-siblings, first cousins, parents/children and
    /// grandparents/grandchildren: anyone who shares a person within two generations.</summary>
    public bool AreCloseRelatives(Person a, Person b)
    {
        var familyA = Ancestors(a, 2).Select(p => p.Id).Append(a.Id).ToHashSet();
        var familyB = Ancestors(b, 2).Select(p => p.Id).Append(b.Id);
        return familyB.Any(familyA.Contains);
    }

    // --- Player and AI actions ---

    public double SettleCost(Country country) =>
        Math.Round(Rules.SettleBaseCost * (1 + TileCount(country) / 25.0));

    public ActionResult CanSettle(Country country, Tile tile)
    {
        if (!tile.CanBeOwned) return new(false, "Nobody can live on water.");
        if (!tile.IsWild) return new(false, "This land already has an owner.");
        if (!Borders(country, tile)) return new(false, "You can only settle land next to your borders.");
        var cost = SettleCost(country);
        if (country.Industry < cost) return new(false, $"Settling costs {cost:0} industry. You have {country.Industry:0}.");
        return new(true, $"Settle for {cost:0} industry.");
    }

    public ActionResult Settle(Country country, Tile tile)
    {
        var check = CanSettle(country, tile);
        if (!check.Success) return check;
        var cost = SettleCost(country);
        country.Industry -= cost;
        tile.OwnerId = country.Id;
        var text = $"{country.Name} settled new {tile.Type.ToString().ToLower()} land at ({tile.X},{tile.Y}).";
        AddLog(LogKind.Good, text, country.Id);
        return new(true, text);
    }

    public ActionResult CanAttack(Country attacker, Tile tile)
    {
        if (tile.IsWild || tile.OwnerId == attacker.Id) return new(false, "Choose a tile owned by another country.");
        if (!Borders(attacker, tile)) return new(false, "You can only attack tiles next to your borders.");
        if (attacker.Industry < Rules.AttackCost)
            return new(false, $"An attack costs {Rules.AttackCost:0} industry. You have {attacker.Industry:0}.");
        var defender = CountryById(tile.OwnerId)!;
        return new(true, $"Attack {defender.Name}: {AttackChance(attacker, defender):0%} chance, "
                         + $"costs {Rules.AttackCost:0} industry.");
    }

    public double AttackChance(Country attacker, Country defender)
    {
        double a = Workforce(attacker);
        var d = Workforce(defender) * (defender.Has(Tech.Fortifications) ? 1 + Rules.FortificationsBonus : 1);
        if (a + d <= 0) return 0.5;
        return Math.Clamp(0.5 + (a - d) / (a + d) * 0.4, 0.1, 0.9);
    }

    public ActionResult Attack(Country attacker, Tile tile)
    {
        var check = CanAttack(attacker, tile);
        if (!check.Success) return check;
        var defender = CountryById(tile.OwnerId)!;
        attacker.Industry -= Rules.AttackCost;
        var won = Rng.NextDouble() < AttackChance(attacker, defender);
        var lostA = KillSoldiers(attacker);
        var lostD = KillSoldiers(defender);
        string text;
        if (won)
        {
            tile.OwnerId = attacker.Id;
            text = $"WAR: {attacker.Name} took ({tile.X},{tile.Y}) from {defender.Name}. "
                   + $"Fallen: {lostA} vs {lostD}.";
        }
        else
        {
            text = $"WAR: {defender.Name} held ({tile.X},{tile.Y}) against {attacker.Name}. "
                   + $"Fallen: {lostA} vs {lostD}.";
        }
        AddLog(LogKind.War, text, attacker.Id);
        return new(won, text);
    }

    private int KillSoldiers(Country country)
    {
        var soldiers = country.People
            .Where(p => p.Gender == Gender.Male && p.Age(Year) is >= 18 and < Rules.RetireAge)
            .OrderBy(_ => Rng.Next())
            .Take(Rng.Next(1, Rules.WarCasualtiesMax + 1))
            .ToList();
        foreach (var person in soldiers)
            Simulation.Bury(this, country, person, DeathCause.War);
        return soldiers.Count;
    }

    public int Workforce(Country country) =>
        country.People.Count(p => p.Age(Year) is >= Rules.WorkAge and < Rules.RetireAge);

    public ActionResult ChooseResearch(Country country, Tech tech)
    {
        if (country.Has(tech)) return new(false, $"{country.Name} already knows {Technologies.Info(tech).Name}.");
        if (country.Research != tech)
        {
            country.Research = tech;
            country.ResearchProgress = 0;   // Switching research loses progress
        }
        return new(true, $"Researching {Technologies.Info(tech).Name}.");
    }
}
