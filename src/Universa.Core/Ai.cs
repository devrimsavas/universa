using Universa.Core.Models;

namespace Universa.Core;

/// <summary>Simple rules for the countries the player doesn't control.
/// They also serve as a hint of sensible play.</summary>
public static class Ai
{
    public static void Decide(World world, Country country)
    {
        SetLabor(world, country);
        ChooseResearch(world, country);
        Expand(world, country);
    }

    /// <summary>Enough farmers for next year plus a 15% margin; 10% scientists; the rest industry.</summary>
    public static void SetLabor(World world, Country country)
    {
        var workforce = world.Workforce(country);
        if (workforce == 0)
            return;
        var need = Simulation.FoodNeed(world, country) * 1.15 - country.Food * 0.5;
        var perFarmer = Simulation.FoodPerFarmer(country);
        var slots = Simulation.FarmSlots(world, country);
        // Invert Simulation.Effective: farmers needed to grow `need` food on `slots` slots
        var fullSpeed = need / perFarmer;
        var farmers = fullSpeed <= slots ? fullSpeed : slots + (fullSpeed - slots) / Rules.OverflowEfficiency;
        var farmShare = Math.Clamp(farmers / workforce, 0.3, 0.9);
        var scienceShare = Math.Min(0.1, 1 - farmShare);
        country.SetLabor(farmShare, 1 - farmShare - scienceShare, scienceShare);
    }

    private static void ChooseResearch(World world, Country country)
    {
        if (country.Research is not null)
            return;
        var hungry = country.LastYear?.FoodShortage > 0;
        var next = Technologies.All
            .Where(t => !country.Has(t.Tech))
            .OrderBy(t => hungry && t.Tech is Tech.Irrigation or Tech.IronPlough or Tech.Granaries ? 0 : 1)
            .ThenBy(t => t.Cost)
            .FirstOrDefault();
        if (next is not null)
            world.ChooseResearch(country, next.Tech);
    }

    /// <summary>Settle wild land when farms get crowded; attack a weaker neighbour
    /// when there is no wild land left and industry is plentiful.</summary>
    private static void Expand(World world, Country country)
    {
        var crowded = (country.LastYear?.Farmers ?? 0) > Simulation.FarmSlots(world, country) * 0.7;
        if (!crowded)
            return;
        var settled = false;
        for (var i = 0; i < 2; i++)     // Up to two new tiles a year
        {
            var wild = world.AllTiles()
                .Where(t => t.IsWild && t.CanBeOwned && world.Borders(country, t))
                .OrderByDescending(t => t.FarmSlots)
                .FirstOrDefault();
            if (wild is null || country.Industry < world.SettleCost(country) * 1.1)
                break;
            world.Settle(country, wild);
            settled = true;
        }
        if (settled || world.AllTiles().Any(t => t.IsWild && t.CanBeOwned && world.Borders(country, t)))
            return;
        if (country.Industry < Rules.AttackCost * 2 || world.Rng.NextDouble() > 0.25)
            return;
        var target = world.AllTiles()
            .Where(t => !t.IsWild && t.OwnerId != country.Id && world.Borders(country, t))
            .Select(t => (Tile: t, Chance: world.AttackChance(country, world.CountryById(t.OwnerId)!)))
            .Where(x => x.Chance >= 0.6)
            .OrderByDescending(x => x.Chance)
            .ThenByDescending(x => x.Tile.FarmSlots)
            .FirstOrDefault();
        if (target.Tile is not null)
            world.Attack(country, target.Tile);
    }
}
