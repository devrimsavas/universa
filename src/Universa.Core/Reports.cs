using Universa.Core.Models;

namespace Universa.Core;

public static class Reports
{
    public static YearReport Make(World world)
    {
        var player = world.Player;
        var stats = player.LastYear!;
        var ranking = world.Countries
            .OrderByDescending(c => c.Population)
            .Select(c => (c.Name, c.Population, world.TileCount(c), c.Color))
            .ToList();
        return new YearReport
        {
            Year = world.Year,
            Player = stats,
            PlayerName = player.Name,
            Rank = ranking.FindIndex(r => r.Name == player.Name) + 1,
            Ranking = ranking,
            Advice = Advise(world, player, stats),
            News = world.Log.Where(l => l.Year == world.Year && l.Kind is LogKind.News or LogKind.War
                                        or LogKind.Research && l.CountryId != player.Id)
                .Select(l => l.Text).Take(6).ToList(),
        };
    }

    /// <summary>SimCity-style advisors: short tips based on what happened this year.</summary>
    public static List<string> Advise(World world, Country country, CountryYear s)
    {
        var tips = new List<string>();
        if (country.Population == 0)
        {
            tips.Add("Your people are gone. Start a new world.");
            return tips;
        }
        var nextNeed = Simulation.FoodNeed(world, country);
        if (s.FoodShortage > 0)
            tips.Add($"FOOD: Famine! {s.FoodShortage:0%} of the food was missing. Move people to the farms.");
        else if (s.FoodProduced < nextNeed && country.Food < nextNeed * 0.5)
            tips.Add($"FOOD: Farms made {s.FoodProduced:0} food but we need about {nextNeed:0} next year.");
        else if (s.FoodProduced > s.FoodNeeded * 1.6)
            tips.Add("FOOD: Big surplus. Some farmers could work in industry or science instead.");
        if (s.Farmers > s.FarmSlots)
            tips.Add($"LAND: {s.Farmers} farmers but only {s.FarmSlots} farm slots. "
                     + "Extra farmers produce 25%. Settle more plains.");
        if (country.Population >= s.HousingCapacity)
            tips.Add("HOUSING: Houses are full, so few children are born. More industry builds houses.");
        var wild = world.AllTiles().Count(t => t.IsWild && t.CanBeOwned && world.Borders(country, t));
        if (wild > 0 && country.Industry >= world.SettleCost(country))
            tips.Add($"LAND: {wild} wild tiles border us and we can afford to settle "
                     + $"({world.SettleCost(country):0} industry).");
        if (country.Research is null && Technologies.All.Any(t => !country.Has(t.Tech)))
            tips.Add("SCIENCE: Nobody is researching anything. Choose a technology.");
        var old = country.People.Count(p => p.Age(world.Year) >= Rules.RetireAge);
        if (old > country.Population * 0.3)
            tips.Add("PEOPLE: Many elderly and few workers. The country is getting old.");
        foreach (var e in world.Events.Where(e => e.CountryId == country.Id))
            tips.Add($"NEWS: {e.Text}");
        if (tips.Count == 0)
            tips.Add("All is well. The people are content.");
        return tips;
    }
}
