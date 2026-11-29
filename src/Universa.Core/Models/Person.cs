namespace Universa.Core.Models;

public sealed class Person
{
    public required int Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required Gender Gender { get; init; }
    public required int BirthYear { get; init; }
    public required EyeAllele[] EyeGenes { get; init; }   // Always two: one from each parent
    public int Generation { get; init; }
    public int? FatherId { get; init; }
    public int? MotherId { get; init; }

    public int CountryId { get; set; }
    public int? SpouseId { get; set; }
    public Job Job { get; set; }
    public int? DeathYear { get; private set; }
    public DeathCause? DeathCause { get; private set; }

    public string Name => $"{FirstName} {LastName}";
    public bool IsAlive => DeathYear is null;
    public bool IsMarried => SpouseId is not null;

    public int Age(int year) => (DeathYear ?? year) - BirthYear;

    public EyeColor EyeColor =>
        EyeGenes.Contains(EyeAllele.Brown) ? EyeColor.Brown
        : EyeGenes.Contains(EyeAllele.Green) ? EyeColor.Green
        : EyeColor.Blue;

    public void Die(int year, DeathCause cause)
    {
        DeathYear = year;
        DeathCause = cause;
    }

    public override string ToString() => $"#{Id} {Name}";
}
