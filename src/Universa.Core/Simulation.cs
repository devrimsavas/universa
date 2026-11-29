using Universa.Core.Models;

namespace Universa.Core;

/// <summary>Moves the world forward one year. Order: events, jobs, production and food,
/// housing, research, deaths, marriages, births, AI decisions, report.</summary>
public static class Simulation
{
    public static void AdvanceYear(World world)
    {
        world.Year++;
        world.Events.Clear();
        RollEvent(world);

        foreach (var country in world.Countries)
        {
            var stats = new YearStats();
            AssignJobs(world, country, stats);
            Produce(world, country, stats);
            BuildHouses(country, stats);
            DoResearch(world, country, stats);
            Deaths(world, country, stats);
            Marriages(world, country, stats);
            Births(world, country, stats);
            Finish(world, country, stats);
        }

        foreach (var country in world.Countries.Where(c => !c.IsPlayer && c.Population > 0))
            Ai.Decide(world, country);

        world.Reports.Add(Reports.Make(world));
    }

    // --- Jobs ---

    public static void AssignJobs(World world, Country country) => AssignJobs(world, country, new YearStats());

    private static void AssignJobs(World world, Country country, YearStats stats)
    {
        var workers = new List<Person>();
        foreach (var person in country.People)
        {
            var age = person.Age(world.Year);
            person.Job = age < Rules.StudentAge ? Job.Child
                : age < Rules.WorkAge ? Job.Student
                : age >= Rules.RetireAge ? Job.Retired
                : Job.Worker;
            if (person.Job == Job.Worker)
                workers.Add(person);
        }
        // Keep people in the job they already had when possible: sort by id for stability
        workers.Sort((a, b) => a.Id.CompareTo(b.Id));
        var farmers = (int)Math.Round(workers.Count * country.FarmShare);
        var scientists = (int)Math.Round(workers.Count * country.ScienceShare);
        scientists = Math.Min(scientists, workers.Count - farmers);
        for (var i = 0; i < workers.Count; i++)
            workers[i].Job = i < farmers ? Job.Farmer : i < farmers + scientists ? Job.Scientist : Job.Worker;
        stats.Farmers = farmers;
        stats.Scientists = scientists;
        stats.Workers = workers.Count - farmers - scientists;
    }

    // --- Food, industry, science ---

    public static double FoodPerFarmer(Country country)
    {
        var bonus = 1.0;
        if (country.Has(Tech.Irrigation)) bonus += Rules.FoodTechBonus;
        if (country.Has(Tech.IronPlough)) bonus += Rules.FoodTechBonus;
        return Rules.FoodPerFarmer * bonus;
    }

    /// <summary>Workers up to the land's slots work at full speed, the rest at 25%.</summary>
    public static double Effective(int people, int slots) =>
        people <= slots ? people : slots + (people - slots) * Rules.OverflowEfficiency;

    public static double FoodNeed(World world, Country country) => country.People.Sum(p =>
    {
        var age = p.Age(world.Year);
        return age < Rules.WorkAge ? Rules.FoodNeedChild
            : age >= Rules.RetireAge ? Rules.FoodNeedRetired
            : Rules.FoodNeedAdult;
    });

    public static int FarmSlots(World world, Country country) => world.TilesOf(country).Sum(t => t.FarmSlots);

    public static int WorkSlots(World world, Country country) => world.TilesOf(country).Sum(t => t.WorkSlots);

    private static void Produce(World world, Country country, YearStats stats)
    {
        stats.FarmSlots = FarmSlots(world, country);
        var food = Effective(stats.Farmers, stats.FarmSlots) * FoodPerFarmer(country);
        food *= EventFactor(world, country, WorldEventType.Drought, Rules.DroughtEffect);
        food *= EventFactor(world, country, WorldEventType.BountifulHarvest, Rules.HarvestEffect);

        var industry = Effective(stats.Workers, WorkSlots(world, country)) * Rules.IndustryPerWorker
                       * (country.Has(Tech.Machinery) ? 1 + Rules.MachineryBonus : 1);

        var science = (Rules.BaseScience + stats.Scientists * Rules.SciencePerScientist)
                      * (country.Has(Tech.Universities) ? 1 + Rules.UniversitiesBonus : 1)
                      * EventFactor(world, country, WorldEventType.ScienceGoldenAge, Rules.ScienceAgeEffect);

        var need = FoodNeed(world, country);
        var available = country.Food + food;
        stats.Shortage = need > 0 && available < need ? (need - available) / need : 0;
        country.Food = Math.Max(0, available - need);
        country.Food *= 1 - (country.Has(Tech.Granaries) ? Rules.SpoilageWithGranaries : Rules.Spoilage);
        country.Industry += industry;

        stats.FoodProduced = food;
        stats.FoodNeeded = need;
        stats.IndustryProduced = industry;
        stats.ScienceProduced = science;
        if (stats.Shortage > 0)
            world.AddLog(LogKind.Bad, $"FAMINE in {country.Name}: {stats.Shortage:0%} of the food is missing.",
                country.Id);
    }

    private static double EventFactor(World world, Country country, WorldEventType type, double factor) =>
        world.Events.Any(e => e.Type == type && e.CountryId == country.Id) ? factor : 1.0;

    // --- Housing ---

    public static int HouseSize(Country country) =>
        country.Has(Tech.Architecture) ? Rules.HouseSizeWithArchitecture : Rules.HouseSize;

    public static double HouseCost(Country country) =>
        country.Has(Tech.Architecture) ? Rules.HouseCostWithArchitecture : Rules.HouseCost;

    public static int HousingCapacity(Country country) => country.Houses * HouseSize(country);

    /// <summary>Builders keep a little room for growth, but spend at most half the industry,
    /// so the rest stays available for settling and wars.</summary>
    private static void BuildHouses(Country country, YearStats stats)
    {
        var wanted = (int)Math.Ceiling((country.Population * 1.1 - HousingCapacity(country)) / HouseSize(country));
        var budget = country.Industry * Rules.MaxHousingSpendShare;
        var affordable = (int)(budget / HouseCost(country));
        var build = Math.Max(0, Math.Min(wanted, affordable));
        country.Houses += build;
        country.Industry -= build * HouseCost(country);
        stats.HousesBuilt = build;
    }

    // --- Research ---

    private static void DoResearch(World world, Country country, YearStats stats)
    {
        if (country.Research is not Tech tech)
            return;
        country.ResearchProgress += stats.ScienceProduced;
        var info = Technologies.Info(tech);
        if (country.ResearchProgress < info.Cost)
            return;
        country.Techs.Add(tech);
        country.ResearchProgress = 0;
        country.Research = null;
        stats.TechsLearned.Add(tech);
        world.AddLog(LogKind.Research, $"{country.Name} discovered {info.Name}: {info.Effect}.", country.Id);
    }

    // --- People ---

    public static double MortalityRate(int age)
    {
        if (age == 0) return Rules.InfantMortality;
        if (age < 5) return Rules.ChildMortality;
        if (age < 15) return Rules.YouthMortality;
        return Math.Min(1.0, Rules.AdultMortalityBase * Math.Exp(Rules.AdultMortalityGrowth * (age - 15)));
    }

    private static void Deaths(World world, Country country, YearStats stats)
    {
        var plague = world.Events.Any(e => e.Type == WorldEventType.Plague && e.CountryId == country.Id);
        foreach (var person in country.People.ToList())
        {
            var age = person.Age(world.Year);
            var natural = MortalityRate(age) * (country.Has(Tech.Medicine) ? Rules.MedicineFactor : 1);
            var vulnerable = age < Rules.StudentAge || age >= Rules.RetireAge;
            var famine = stats.Shortage * (vulnerable ? Rules.FamineDeathVulnerable : Rules.FamineDeathOthers);
            var plagueRisk = plague ? natural * (Rules.PlagueFactor - 1) + Rules.PlagueExtra : 0;

            var roll = world.Rng.NextDouble();
            DeathCause? cause = roll < natural ? (age >= 60 ? DeathCause.OldAge : DeathCause.Illness)
                : roll < natural + famine ? DeathCause.Famine
                : roll < natural + famine + plagueRisk ? DeathCause.Plague
                : null;
            if (cause is { } c)
            {
                Bury(world, country, person, c);
                stats.Deaths[c] = stats.Deaths.GetValueOrDefault(c) + 1;
            }
        }
    }

    /// <summary>Removes a person from the living. The widow(er) becomes free to marry again;
    /// the dead stay in world.People so family trees keep working.</summary>
    public static void Bury(World world, Country country, Person person, DeathCause cause)
    {
        person.Die(world.Year, cause);
        country.People.Remove(person);
        if (person.SpouseId is int spouseId && world.PersonById(spouseId) is { } spouse)
            spouse.SpouseId = null;
        person.SpouseId = null;
    }

    private static void Marriages(World world, Country country, YearStats stats)
    {
        bool Eligible(Person p) => !p.IsMarried && p.Age(world.Year) is >= Rules.MarryMinAge and <= Rules.MarryMaxAge;
        var men = country.People.Where(p => p.Gender == Gender.Male && Eligible(p))
            .OrderBy(_ => world.Rng.Next()).ToList();
        var women = country.People.Where(p => p.Gender == Gender.Female && Eligible(p))
            .OrderBy(_ => world.Rng.Next()).ToList();
        foreach (var woman in women)
        {
            if (world.Rng.NextDouble() > Rules.MarriageChance)
                continue;
            var man = men.FirstOrDefault(m => !world.AreCloseRelatives(m, woman));
            if (man is null)
                continue;
            men.Remove(man);
            man.SpouseId = woman.Id;
            woman.SpouseId = man.Id;
            stats.Marriages++;
        }
    }

    private static void Births(World world, Country country, YearStats stats)
    {
        var crowded = country.Population >= HousingCapacity(country);
        var chance = stats.Shortage > 0 ? Rules.BirthChanceInFamine
            : crowded ? Rules.BirthChanceCrowded
            : Rules.BirthChance;
        chance *= EventFactor(world, country, WorldEventType.BabyBoom, Rules.BabyBoomEffect);

        var mothers = country.People
            .Where(p => p.Gender == Gender.Female && p.IsMarried
                        && p.Age(world.Year) is >= Rules.MarryMinAge and <= Rules.FertileMaxAge)
            .ToList();
        foreach (var mother in mothers)
        {
            if (world.Rng.NextDouble() > chance)
                continue;
            var father = world.PersonById(mother.SpouseId!.Value)!;
            var child = MakeChild(world, father, mother);
            world.People[child.Id] = child;
            country.People.Add(child);
            stats.Births++;
        }
    }

    public static Person MakeChild(World world, Person father, Person mother)
    {
        var rng = world.Rng;
        var gender = rng.Next(2) == 0 ? Gender.Male : Gender.Female;
        return new Person
        {
            Id = world.TakePersonId(),
            FirstName = Names.First(rng, gender),
            LastName = father.LastName,
            Gender = gender,
            BirthYear = world.Year,
            EyeGenes = [father.EyeGenes[rng.Next(2)], mother.EyeGenes[rng.Next(2)]],
            Generation = Math.Max(father.Generation, mother.Generation) + 1,
            FatherId = father.Id,
            MotherId = mother.Id,
            CountryId = mother.CountryId,
            Job = Job.Child,
        };
    }

    // --- Events ---

    private static void RollEvent(World world)
    {
        var rng = world.Rng;
        var alive = world.Countries.Where(c => c.Population > 0).ToList();
        if (alive.Count == 0 || rng.NextDouble() > Rules.EventChance)
            return;
        var country = alive[rng.Next(alive.Count)];
        var type = (WorldEventType)rng.Next(Enum.GetValues<WorldEventType>().Length);
        var text = type switch
        {
            WorldEventType.Drought => $"DROUGHT in {country.Name}: harvests fall by 40% this year.",
            WorldEventType.Plague => $"PLAGUE in {country.Name}: a deadly illness spreads.",
            WorldEventType.BountifulHarvest => $"BOUNTIFUL HARVEST in {country.Name}: +30% food this year.",
            WorldEventType.BabyBoom => $"BABY BOOM in {country.Name}: many more children are born.",
            _ => $"GOLDEN AGE OF SCIENCE in {country.Name}: +50% science this year.",
        };
        world.Events.Add(new WorldEvent(type, country.Id, world.Year, text));
        world.AddLog(LogKind.News, text, country.Id);
    }

    // --- Year end ---

    private static void Finish(World world, Country country, YearStats stats)
    {
        var year = new CountryYear
        {
            Year = world.Year,
            Population = country.Population,
            Births = stats.Births,
            Deaths = stats.Deaths,
            Marriages = stats.Marriages,
            Farmers = stats.Farmers,
            Workers = stats.Workers,
            Scientists = stats.Scientists,
            FoodProduced = stats.FoodProduced,
            FoodNeeded = stats.FoodNeeded,
            FoodStock = country.Food,
            FoodShortage = stats.Shortage,
            IndustryProduced = stats.IndustryProduced,
            IndustryStock = country.Industry,
            ScienceProduced = stats.ScienceProduced,
            HousesBuilt = stats.HousesBuilt,
            HousingCapacity = HousingCapacity(country),
            Tiles = world.TileCount(country),
            FarmSlots = stats.FarmSlots,
            TechsLearned = stats.TechsLearned,
        };
        country.LastYear = year;
        country.History.Add(year);
        if (country.Population == 0 && country.History.Count > 1 && country.History[^2].Population > 0)
            world.AddLog(LogKind.Bad, $"The last citizen of {country.Name} has died. The country is gone.",
                country.Id);
    }

    private sealed class YearStats
    {
        public int Farmers, Workers, Scientists, FarmSlots, Births, Marriages, HousesBuilt;
        public double FoodProduced, FoodNeeded, Shortage, IndustryProduced, ScienceProduced;
        public Dictionary<DeathCause, int> Deaths { get; } = [];
        public List<Tech> TechsLearned { get; } = [];
    }
}
