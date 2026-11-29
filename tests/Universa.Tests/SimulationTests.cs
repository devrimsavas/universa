using Universa.Core;
using Universa.Core.Models;

namespace Universa.Tests;

public class SimulationTests
{
    private static World Run(int years, int seed = 1, bool playerUsesAi = true)
    {
        var world = WorldFactory.Create(0, seed);
        for (var i = 0; i < years; i++)
        {
            if (playerUsesAi)
                Ai.Decide(world, world.Player);
            Simulation.AdvanceYear(world);
        }
        return world;
    }

    [Fact]
    public void New_world_has_five_countries_with_land_and_people()
    {
        var world = WorldFactory.Create(2, seed: 7);
        Assert.Equal(5, world.Countries.Count);
        Assert.Equal("Eastfold", world.Player.Name);
        Assert.Single(world.Countries, c => c.IsPlayer);
        foreach (var country in world.Countries)
        {
            Assert.Equal(Rules.StartPeoplePerCountry, country.Population);
            Assert.True(world.TileCount(country) >= Rules.StartTilesPerCountry / 2);
            Assert.Contains(country.People, p => p.IsMarried);
        }
        Assert.DoesNotContain(world.AllTiles(), t => t.Type == TileType.Water && !t.IsWild);
    }

    [Fact]
    public void Person_ids_are_unique_across_countries_and_never_reused()
    {
        var world = Run(60);
        var ids = world.People.Keys.ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(world.NextPersonId - 1, world.People.Count);
        Assert.All(world.Living, p => Assert.Same(p, world.People[p.Id]));
    }

    [Fact]
    public void Nobody_is_immortal()
    {
        var world = Run(150, seed: 3);
        Assert.All(world.Living, p => Assert.True(p.Age(world.Year) < 115));
        Assert.Equal(1.0, Simulation.MortalityRate(130));
        Assert.True(world.People.Values.Count(p => !p.IsAlive && p.DeathCause == DeathCause.OldAge) > 0);
    }

    [Fact]
    public void Births_counter_matches_new_people()
    {
        var world = WorldFactory.Create(0, seed: 5);
        var before = world.People.Count;
        Simulation.AdvanceYear(world);
        var born = world.Countries.Sum(c => c.LastYear!.Births);
        Assert.Equal(before + born, world.People.Count);
        Assert.Equal(born, world.People.Values.Count(p => p.BirthYear == world.Year));
    }

    [Fact]
    public void Widowed_people_are_free_to_marry_again()
    {
        var world = WorldFactory.Create(0, seed: 2);
        var country = world.Player;
        var husband = country.People.First(p => p.IsMarried && p.Gender == Gender.Male);
        var wife = world.PersonById(husband.SpouseId!.Value)!;
        Simulation.Bury(world, country, husband, DeathCause.Illness);
        Assert.False(wife.IsMarried);
        Assert.False(husband.IsAlive);
        Assert.DoesNotContain(husband, country.People);
        Assert.Same(husband, world.PersonById(husband.Id));    // Still in the family tree
    }

    [Fact]
    public void Close_relatives_never_marry()
    {
        var world = Run(80, seed: 4);
        foreach (var person in world.People.Values.Where(p => p.Gender == Gender.Female))
        {
            var husbands = world.People.Values.Where(p => p.SpouseId == person.Id);
            foreach (var husband in husbands)
                Assert.False(world.AreCloseRelatives(person, husband));
        }
    }

    [Fact]
    public void Close_relative_check_finds_siblings_and_cousins()
    {
        var world = WorldFactory.Create(0, seed: 9);
        var men = world.Player.People.Where(p => p.Gender == Gender.Male).ToList();
        var women = world.Player.People.Where(p => p.Gender == Gender.Female).ToList();
        var child1 = Simulation.MakeChild(world, men[0], women[0]);
        var child2 = Simulation.MakeChild(world, men[0], women[0]);
        var other = Simulation.MakeChild(world, men[1], women[1]);
        foreach (var c in new[] { child1, child2, other }) world.People[c.Id] = c;
        var cousin1 = Simulation.MakeChild(world, child1, other);
        world.People[cousin1.Id] = cousin1;

        Assert.True(world.AreCloseRelatives(child1, child2));      // Siblings
        Assert.True(world.AreCloseRelatives(child1, men[0]));      // Parent
        Assert.True(world.AreCloseRelatives(cousin1, child2));     // Aunt
        Assert.False(world.AreCloseRelatives(child1, other));      // Unrelated
    }

    [Fact]
    public void Eye_color_follows_dominant_and_recessive_genes()
    {
        var world = WorldFactory.Create(0, seed: 1);
        Person Make(Gender g, EyeAllele a, EyeAllele b) => new()
        {
            Id = world.TakePersonId(), FirstName = "T", LastName = "T", Gender = g, BirthYear = 0,
            EyeGenes = [a, b],
        };
        var blueDad = Make(Gender.Male, EyeAllele.Blue, EyeAllele.Blue);
        var blueMum = Make(Gender.Female, EyeAllele.Blue, EyeAllele.Blue);
        for (var i = 0; i < 20; i++)
            Assert.Equal(EyeColor.Blue, Simulation.MakeChild(world, blueDad, blueMum).EyeColor);
        Assert.Equal(EyeColor.Brown, Make(Gender.Male, EyeAllele.Blue, EyeAllele.Brown).EyeColor);
        Assert.Equal(EyeColor.Green, Make(Gender.Male, EyeAllele.Green, EyeAllele.Blue).EyeColor);
    }

    [Fact]
    public void Without_farmers_there_is_famine_and_people_die()
    {
        var world = WorldFactory.Create(0, seed: 6);
        world.Player.SetLabor(0, 1, 0);
        world.Player.Food = 0;
        Simulation.AdvanceYear(world);
        var stats = world.Player.LastYear!;
        Assert.Equal(0, stats.Farmers);
        Assert.True(stats.FoodShortage > 0.9);
        Assert.Contains(world.Log, l => l.Text.Contains("FAMINE in " + world.Player.Name));
    }

    [Fact]
    public void Farmers_beyond_land_slots_produce_less()
    {
        Assert.Equal(10, Simulation.Effective(10, 20));
        Assert.Equal(20 + 10 * Rules.OverflowEfficiency, Simulation.Effective(30, 20));
    }

    [Fact]
    public void Labor_shares_are_normalized()
    {
        var country = new Country { Id = 1, Name = "X", Color = "#fff" };
        country.SetLabor(2, 1, 1);
        Assert.Equal(0.5, country.FarmShare, 6);
        Assert.Equal(1.0, country.FarmShare + country.IndustryShare + country.ScienceShare, 6);
        country.SetLabor(0, 0, 0);
        Assert.Equal(1.0, country.FarmShare);
    }

    [Fact]
    public void Research_completes_and_unlocks_the_tech()
    {
        var world = WorldFactory.Create(0, seed: 8);
        var player = world.Player;
        world.ChooseResearch(player, Tech.Irrigation);
        player.ResearchProgress = Technologies.Info(Tech.Irrigation).Cost - 0.5;
        Simulation.AdvanceYear(world);
        Assert.True(player.Has(Tech.Irrigation));
        Assert.Null(player.Research);
        Assert.Contains(Tech.Irrigation, player.LastYear!.TechsLearned);
        Assert.False(world.ChooseResearch(player, Tech.Irrigation).Success);
    }

    [Fact]
    public void Settling_needs_a_border_and_industry()
    {
        var world = WorldFactory.Create(0, seed: 10);
        var player = world.Player;
        var border = world.AllTiles().First(t => t.IsWild && t.CanBeOwned && world.Borders(player, t));
        var far = world.AllTiles().First(t => t.IsWild && t.CanBeOwned && !world.Borders(player, t));

        player.Industry = 0;
        Assert.False(world.Settle(player, border).Success);
        player.Industry = 1000;
        Assert.False(world.Settle(player, far).Success);
        var cost = world.SettleCost(player);
        Assert.True(world.Settle(player, border).Success);
        Assert.Equal(player.Id, border.OwnerId);
        Assert.Equal(1000 - cost, player.Industry);
    }

    [Fact]
    public void Attacks_cost_industry_and_cause_casualties()
    {
        var world = WorldFactory.Create(0, seed: 12);
        var player = world.Player;
        var target = world.AllTiles().FirstOrDefault(t => !t.IsWild && t.OwnerId != player.Id && world.Borders(player, t));
        if (target is null)
        {
            // Make one neighbouring tile foreign for the test
            target = world.AllTiles().First(t => t.CanBeOwned && t.OwnerId != player.Id && world.Borders(player, t));
            target.OwnerId = world.Countries.First(c => !c.IsPlayer).Id;
        }
        var defender = world.CountryById(target.OwnerId)!;
        var peopleBefore = player.Population + defender.Population;
        player.Industry = Rules.AttackCost;
        var result = world.Attack(player, target);
        Assert.Equal(0, player.Industry);
        Assert.True(player.Population + defender.Population < peopleBefore);
        Assert.Equal(result.Success, target.OwnerId == player.Id);
        Assert.False(world.CanAttack(player, target).Success);     // No industry left (or own tile)
    }

    [Fact]
    public void Every_year_makes_a_report_with_advice()
    {
        var world = Run(5, playerUsesAi: false);
        Assert.Equal(5, world.Reports.Count);
        Assert.All(world.Reports, r => Assert.NotEmpty(r.Advice));
        Assert.Equal(Enumerable.Range(Rules.StartYear + 1, 5), world.Reports.Select(r => r.Year));
    }

    [Fact]
    public void Same_seed_gives_the_same_history()
    {
        var a = Run(40, seed: 21);
        var b = Run(40, seed: 21);
        Assert.Equal(a.Countries.Select(c => c.Population), b.Countries.Select(c => c.Population));
    }

    [Fact]
    public void Sensible_play_beats_doing_nothing()
    {
        var active = Enumerable.Range(1, 4).Average(s => Run(100, s, playerUsesAi: true).Player.Population);
        var passive = Enumerable.Range(1, 4).Average(s => Run(100, s, playerUsesAi: false).Player.Population);
        Assert.True(active > passive * 1.3, $"active {active}, passive {passive}");
    }
}
