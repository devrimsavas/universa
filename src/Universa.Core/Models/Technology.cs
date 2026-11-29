namespace Universa.Core.Models;

public enum Tech
{
    Irrigation, IronPlough, Granaries, Medicine, Architecture, Machinery, Universities, Fortifications
}

public sealed record TechInfo(Tech Tech, string Name, int Cost, string Effect);

public static class Technologies
{
    public static readonly IReadOnlyList<TechInfo> All =
    [
        new(Tech.Irrigation, "Irrigation", 100, "+25% food per farmer"),
        new(Tech.Granaries, "Granaries", 130, "Food spoils 10% a year instead of 25%"),
        new(Tech.Medicine, "Medicine", 200, "30% fewer deaths from illness"),
        new(Tech.Architecture, "Architecture", 170, "Houses are cheaper and hold 7 people"),
        new(Tech.IronPlough, "Iron Plough", 260, "+25% food per farmer"),
        new(Tech.Machinery, "Machinery", 280, "+35% industry per worker"),
        new(Tech.Universities, "Universities", 250, "+40% science per scientist"),
        new(Tech.Fortifications, "Fortifications", 220, "Defence +50% against attacks"),
    ];

    public static TechInfo Info(Tech tech) => All.First(t => t.Tech == tech);
}
