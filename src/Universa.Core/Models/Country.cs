namespace Universa.Core.Models;

public sealed class Country
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }       // Hex, e.g. "#4FC3F7"
    public bool IsPlayer { get; set; }

    // Stocks
    public double Food { get; set; }
    public double Industry { get; set; }
    public int Houses { get; set; }

    // Labor policy: share of the workforce in each job (sums to 1)
    public double FarmShare { get; private set; } = 0.65;
    public double IndustryShare { get; private set; } = 0.25;
    public double ScienceShare { get; private set; } = 0.10;

    // Research
    public HashSet<Tech> Techs { get; } = [];
    public Tech? Research { get; set; }
    public double ResearchProgress { get; set; }

    public List<Person> People { get; } = [];          // Living citizens only
    public CountryYear? LastYear { get; set; }          // Numbers from the last finished year
    public List<CountryYear> History { get; } = [];

    public int Population => People.Count;
    public bool Has(Tech tech) => Techs.Contains(tech);

    /// <summary>Set the labor policy. Shares are normalized so they always add up to 1.</summary>
    public void SetLabor(double farm, double industry, double science)
    {
        farm = Math.Max(0, farm);
        industry = Math.Max(0, industry);
        science = Math.Max(0, science);
        var total = farm + industry + science;
        if (total <= 0)
        {
            (farm, industry, science, total) = (1, 0, 0, 1);
        }
        FarmShare = farm / total;
        IndustryShare = industry / total;
        ScienceShare = science / total;
    }

    public override string ToString() => Name;
}

/// <summary>What happened in one country during one year.</summary>
public sealed record CountryYear
{
    public int Year { get; init; }
    public int Population { get; init; }
    public int Births { get; init; }
    public Dictionary<DeathCause, int> Deaths { get; init; } = [];
    public int Marriages { get; init; }
    public int Farmers { get; init; }
    public int Workers { get; init; }
    public int Scientists { get; init; }
    public double FoodProduced { get; init; }
    public double FoodNeeded { get; init; }
    public double FoodStock { get; init; }
    public double FoodShortage { get; init; }          // 0 = enough, 0.3 = 30% missing
    public double IndustryProduced { get; init; }
    public double IndustryStock { get; init; }
    public double ScienceProduced { get; init; }
    public int HousesBuilt { get; init; }
    public int HousingCapacity { get; init; }
    public int Tiles { get; init; }
    public int FarmSlots { get; init; }
    public List<Tech> TechsLearned { get; init; } = [];

    public int TotalDeaths => Deaths.Values.Sum();
}
