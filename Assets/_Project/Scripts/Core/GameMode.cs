namespace Afterfall.Core
{
    /// <summary>
    /// Official game modes defined by the Afterfall GDD.
    /// </summary>
    public enum GameMode
    {
        SoloLastSurvivor = 0,
        CompetitiveLawOfSurvival = 1,
        CooperativeNewHope = 2
    }

    public enum WeatherType
    {
        Clear = 0,
        Overcast = 1,
        Rain = 2,
        AcidRain = 3,
        Heatwave = 4,
        ColdSnap = 5,
        RadiationStorm = 6
    }

    public enum ItemCategory
    {
        Material = 0,
        Food = 1,
        Water = 2,
        Medical = 3,
        Tool = 4,
        Weapon = 5,
        Equipment = 6,
        Building = 7,
        Electrical = 8
    }

    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3
    }

    [System.Flags]
    public enum MedicalCondition
    {
        None = 0,
        Bleeding = 1 << 0,
        Infected = 1 << 1,
        Poisoned = 1 << 2,
        Hypothermia = 1 << 3,
        Hyperthermia = 1 << 4,
        Dehydrated = 1 << 5,
        RadiationSickness = 1 << 6,
        Fracture = 1 << 7,
        Burn = 1 << 8
    }
}
