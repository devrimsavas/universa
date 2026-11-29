using Universa.Core.Models;

namespace Universa.Core;

public static class WorldFactory
{
    public static readonly (string Name, string Color)[] CountryDefinitions =
    [
        ("Northania", "#4FC3F7"),
        ("Southara", "#EF5350"),
        ("Eastfold", "#66BB6A"),
        ("Westmark", "#FFCA28"),
        ("Centralis", "#AB47BC"),
    ];

    public static World Create(int playerIndex = 0, int? seed = null)
    {
        var world = new World(seed);
        GenerateTerrain(world);
        for (var i = 0; i < CountryDefinitions.Length; i++)
        {
            var (name, color) = CountryDefinitions[i];
            world.Countries.Add(new Country { Id = i + 1, Name = name, Color = color, IsPlayer = i == playerIndex });
        }
        ClaimStartLand(world);
        foreach (var country in world.Countries)
            Populate(world, country);
        world.AddLog(LogKind.Info, $"Year {world.Year}: the people of {world.Name} begin their history. "
                                   + $"You lead {world.Player.Name}.");
        return world;
    }

    /// <summary>Smoothed random noise: a height map gives water, plains, hills and mountains,
    /// a second noise map adds forests.</summary>
    private static void GenerateTerrain(World world)
    {
        var height = SmoothNoise(world.Rng, 3);
        var moisture = SmoothNoise(world.Rng, 2);
        for (var y = 0; y < Rules.MapHeight; y++)
        {
            for (var x = 0; x < Rules.MapWidth; x++)
            {
                var h = height[x, y];
                var type = h < 0.30 ? TileType.Water
                    : h > 0.80 ? TileType.Mountains
                    : h > 0.66 ? TileType.Hills
                    : moisture[x, y] > 0.62 ? TileType.Forest
                    : TileType.Plains;
                world.Map[x, y] = new Tile { X = x, Y = y, Type = type };
            }
        }
    }

    private static double[,] SmoothNoise(Random rng, int passes)
    {
        int w = Rules.MapWidth, h = Rules.MapHeight;
        var grid = new double[w, h];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                grid[x, y] = rng.NextDouble();
        for (var pass = 0; pass < passes; pass++)
        {
            var next = new double[w, h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    double sum = 0;
                    var count = 0;
                    for (var dy = -1; dy <= 1; dy++)
                        for (var dx = -1; dx <= 1; dx++)
                            if (x + dx is >= 0 and < Rules.MapWidth && y + dy is >= 0 and < Rules.MapHeight)
                            {
                                sum += grid[x + dx, y + dy];
                                count++;
                            }
                    next[x, y] = sum / count;
                }
            }
            grid = next;
        }
        // Stretch back to 0..1
        double min = double.MaxValue, max = double.MinValue;
        foreach (var v in grid) { min = Math.Min(min, v); max = Math.Max(max, v); }
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                grid[x, y] = (grid[x, y] - min) / Math.Max(1e-9, max - min);
        return grid;
    }

    /// <summary>Each country starts from a spot near its compass point and grows outwards.</summary>
    private static void ClaimStartLand(World world)
    {
        (int X, int Y)[] anchors = [(10, 2), (10, 17), (17, 10), (2, 10), (10, 10)];
        var frontiers = new List<Queue<Tile>>();
        for (var i = 0; i < world.Countries.Count; i++)
        {
            var start = NearestLand(world, anchors[i].X, anchors[i].Y);
            start.OwnerId = world.Countries[i].Id;
            frontiers.Add(new Queue<Tile>([start]));
        }
        // Grow all countries in turns so nobody takes everything
        for (var round = 1; round < Rules.StartTilesPerCountry; round++)
        {
            for (var i = 0; i < world.Countries.Count; i++)
            {
                var queue = frontiers[i];
                while (queue.Count > 0)
                {
                    var candidates = world.Neighbours(queue.Peek())
                        .Where(n => n.IsWild && n.CanBeOwned).ToList();
                    if (candidates.Count == 0) { queue.Dequeue(); continue; }
                    var next = candidates[world.Rng.Next(candidates.Count)];
                    next.OwnerId = world.Countries[i].Id;
                    queue.Enqueue(next);
                    break;
                }
            }
        }
    }

    private static Tile NearestLand(World world, int x, int y) =>
        world.AllTiles()
            .Where(t => t.CanBeOwned && t.IsWild)
            .OrderBy(t => Math.Abs(t.X - x) + Math.Abs(t.Y - y))
            .ThenBy(t => t.Type == TileType.Plains ? 0 : 1)
            .First();

    private static void Populate(World world, Country country)
    {
        var rng = world.Rng;
        var singles = new List<Person>();
        for (var i = 0; i < Rules.StartPeoplePerCountry; i++)
        {
            var gender = rng.Next(2) == 0 ? Gender.Male : Gender.Female;
            var person = new Person
            {
                Id = world.TakePersonId(),
                FirstName = Names.First(rng, gender),
                LastName = Names.Last(rng),
                Gender = gender,
                BirthYear = world.Year - rng.Next(0, 45),
                EyeGenes = [RandomAllele(rng), RandomAllele(rng)],
                CountryId = country.Id,
            };
            world.People[person.Id] = person;
            country.People.Add(person);
            singles.Add(person);
        }
        // Some adults start out married so the first births come early
        var men = singles.Where(p => p.Gender == Gender.Male && p.Age(world.Year) >= Rules.MarryMinAge).ToList();
        var women = singles.Where(p => p.Gender == Gender.Female && p.Age(world.Year) >= Rules.MarryMinAge).ToList();
        for (var i = 0; i < Math.Min(men.Count, women.Count) * 2 / 3; i++)
        {
            men[i].SpouseId = women[i].Id;
            women[i].SpouseId = men[i].Id;
        }
        country.Food = country.Population * 1.5;
        country.Industry = 60;
        country.Houses = country.Population / Rules.HouseSize + Rules.StartHousesSpare;
        country.Research = Tech.Irrigation;
        Simulation.AssignJobs(world, country);
    }

    /// <summary>Roughly 50% brown, 20% green, 30% blue genes in the first generation.</summary>
    private static EyeAllele RandomAllele(Random rng) => rng.NextDouble() switch
    {
        < 0.5 => EyeAllele.Brown,
        < 0.7 => EyeAllele.Green,
        _ => EyeAllele.Blue,
    };
}
