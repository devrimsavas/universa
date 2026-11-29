using Universa.Core.Models;

namespace Universa.Core;

public static class Names
{
    private static readonly string[] Male =
    [
        "Arin", "Bram", "Cael", "Dorin", "Eskil", "Faron", "Garret", "Halvar", "Ilan", "Joren",
        "Kael", "Loran", "Matth", "Niko", "Orin", "Pell", "Quill", "Rurik", "Soren", "Taren",
        "Ulf", "Varo", "Wendel", "Yaro", "Zeph", "Aldo", "Brennic", "Corvin", "Dathan", "Emrys",
    ];

    private static readonly string[] Female =
    [
        "Aela", "Brina", "Cira", "Dalia", "Elin", "Freya", "Gwen", "Hessa", "Isra", "Juna",
        "Kira", "Liora", "Mirel", "Nessa", "Orla", "Pia", "Quessa", "Runa", "Sela", "Tova",
        "Una", "Vela", "Wren", "Ylva", "Zara", "Asha", "Brielle", "Cassia", "Dove", "Esme",
    ];

    private static readonly string[] Family =
    [
        "Ashford", "Brightwater", "Coldbrook", "Dunmore", "Eastwood", "Fairhill", "Greystone",
        "Hollow", "Ironwood", "Juniper", "Kestrel", "Longmere", "Marsh", "Northcott", "Oakheart",
        "Pinecrest", "Quarry", "Redfern", "Stonebridge", "Thornfield", "Underhill", "Valemont",
        "Westbrook", "Yarrow", "Amberly", "Blackwood", "Crowley", "Driftwood", "Elmsworth",
        "Foxglove", "Goldmoor", "Hawthorne", "Ivybrook", "Larkspur", "Millstone", "Nightingale",
    ];

    public static string First(Random rng, Gender gender) =>
        gender == Gender.Male ? Male[rng.Next(Male.Length)] : Female[rng.Next(Female.Length)];

    public static string Last(Random rng) => Family[rng.Next(Family.Length)];
}
