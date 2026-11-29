namespace Universa.Core;

/// <summary>All game balance numbers in one place.</summary>
public static class Rules
{
    // Map
    public const int MapWidth = 20;
    public const int MapHeight = 20;
    public const int StartTilesPerCountry = 22;
    public const int StartPeoplePerCountry = 40;
    public const int StartYear = 1;

    // Age groups
    public const int StudentAge = 6;
    public const int WorkAge = 16;
    public const int RetireAge = 65;
    public const int MarryMinAge = 18;
    public const int MarryMaxAge = 45;
    public const int FertileMaxAge = 45;

    // Food (per year)
    public const double FoodPerFarmer = 2.2;
    public const double OverflowEfficiency = 0.25;     // Farmers/workers beyond tile slots
    public const double FoodNeedAdult = 1.0;
    public const double FoodNeedChild = 0.6;           // Under 16
    public const double FoodNeedRetired = 0.8;
    public const double Spoilage = 0.25;
    public const double SpoilageWithGranaries = 0.10;
    public const double FoodTechBonus = 0.25;          // Irrigation and Iron Plough each

    // Industry and science (per year)
    public const double IndustryPerWorker = 1.0;
    public const double MachineryBonus = 0.35;
    public const double SciencePerScientist = 1.0;
    public const double UniversitiesBonus = 0.40;
    public const double BaseScience = 2.0;             // Every country makes a little science

    // Housing
    public const int HouseSize = 5;
    public const int HouseSizeWithArchitecture = 7;
    public const double HouseCost = 18;
    public const double HouseCostWithArchitecture = 11;
    public const double MaxHousingSpendShare = 0.5;    // Of the industry stock per year
    public const int StartHousesSpare = 3;

    // Births and marriages
    public const double BirthChance = 0.24;            // Per fertile married woman per year
    public const double BirthChanceInFamine = 0.08;
    public const double BirthChanceCrowded = 0.08;     // When housing is full
    public const double MarriageChance = 0.5;          // Per eligible single woman per year

    // Deaths
    public const double InfantMortality = 0.04;        // Age 0
    public const double ChildMortality = 0.01;         // Age 1-4
    public const double YouthMortality = 0.002;        // Age 5-14
    public const double AdultMortalityBase = 0.0008;   // At age 15, grows exponentially
    public const double AdultMortalityGrowth = 0.075;
    public const double MedicineFactor = 0.7;
    public const double FamineDeathVulnerable = 0.5;   // x shortage, children and elderly
    public const double FamineDeathOthers = 0.15;      // x shortage
    public const double PlagueFactor = 3.0;
    public const double PlagueExtra = 0.02;

    // Territory
    public const double SettleBaseCost = 40;           // Grows with the size of the country
    public const double AttackCost = 120;
    public const double FortificationsBonus = 0.5;
    public const int WarCasualtiesMax = 3;

    // Events
    public const double EventChance = 0.3;             // Per year
    public const double DroughtEffect = 0.6;
    public const double HarvestEffect = 1.3;
    public const double BabyBoomEffect = 1.5;
    public const double ScienceAgeEffect = 1.5;
}
