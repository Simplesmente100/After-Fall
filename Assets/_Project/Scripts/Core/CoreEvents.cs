namespace Afterfall.Core
{
    public readonly struct SurvivalStatsChangedEvent
    {
        public readonly SurvivalSnapshot Snapshot;
        public SurvivalStatsChangedEvent(SurvivalSnapshot snapshot) { Snapshot = snapshot; }
    }

    public readonly struct PlayerDiedEvent
    {
        public readonly string CauseOfDeath;
        public readonly float SurvivalSeconds;
        public readonly bool PermadeathWorldPreserved;
        public PlayerDiedEvent(string causeOfDeath, float survivalSeconds, bool permadeathWorldPreserved)
        {
            CauseOfDeath = causeOfDeath;
            SurvivalSeconds = survivalSeconds;
            PermadeathWorldPreserved = permadeathWorldPreserved;
        }
    }

    public readonly struct InventoryChangedEvent
    {
        public readonly float CurrentWeight;
        public readonly float MaxWeight;
        public readonly int OccupiedSlots;
        public InventoryChangedEvent(float currentWeight, float maxWeight, int occupiedSlots)
        {
            CurrentWeight = currentWeight;
            MaxWeight = maxWeight;
            OccupiedSlots = occupiedSlots;
        }
    }

    public readonly struct ItemCollectedEvent
    {
        public readonly string ItemId;
        public readonly string DisplayName;
        public readonly int Quantity;
        public ItemCollectedEvent(string itemId, string displayName, int quantity)
        {
            ItemId = itemId;
            DisplayName = displayName;
            Quantity = quantity;
        }
    }

    public readonly struct ItemCraftedEvent
    {
        public readonly string RecipeId;
        public readonly string OutputItemId;
        public readonly int OutputQuantity;
        public ItemCraftedEvent(string recipeId, string outputItemId, int outputQuantity)
        {
            RecipeId = recipeId;
            OutputItemId = outputItemId;
            OutputQuantity = outputQuantity;
        }
    }

    public readonly struct InteractionPromptEvent
    {
        public readonly bool HasTarget;
        public readonly string PromptText;
        public InteractionPromptEvent(bool hasTarget, string promptText)
        {
            HasTarget = hasTarget;
            PromptText = promptText ?? string.Empty;
        }
    }

    public readonly struct RadiationZoneChangedEvent
    {
        public readonly bool InZone;
        public readonly float IntensityPerSecond;
        public readonly string ZoneName;
        public RadiationZoneChangedEvent(bool inZone, float intensityPerSecond, string zoneName)
        {
            InZone = inZone;
            IntensityPerSecond = intensityPerSecond;
            ZoneName = zoneName ?? string.Empty;
        }
    }

    public readonly struct WeatherChangedEvent
    {
        public readonly WeatherType Weather;
        public readonly float TemperatureOffsetCelsius;
        public WeatherChangedEvent(WeatherType weather, float temperatureOffsetCelsius)
        {
            Weather = weather;
            TemperatureOffsetCelsius = temperatureOffsetCelsius;
        }
    }

    public readonly struct TimeOfDayChangedEvent
    {
        public readonly int DayNumber;
        public readonly float HourOfDay;
        public TimeOfDayChangedEvent(int dayNumber, float hourOfDay)
        {
            DayNumber = dayNumber;
            HourOfDay = hourOfDay;
        }
    }

    public readonly struct GameSavedEvent
    {
        public readonly string FilePath;
        public readonly bool Success;
        public GameSavedEvent(string filePath, bool success)
        {
            FilePath = filePath;
            Success = success;
        }
    }

    // --- Stage 2 Events ---

    public readonly struct BuildingModeChangedEvent
    {
        public readonly bool IsActive;
        public readonly string SelectedPieceName;
        public BuildingModeChangedEvent(bool isActive, string selectedPieceName)
        {
            IsActive = isActive;
            SelectedPieceName = selectedPieceName ?? string.Empty;
        }
    }

    public readonly struct StructurePlacedEvent
    {
        public readonly string PieceId;
        public readonly string DisplayName;
        public StructurePlacedEvent(string pieceId, string displayName)
        {
            PieceId = pieceId;
            DisplayName = displayName ?? pieceId;
        }
    }

    public readonly struct StructureDestroyedEvent
    {
        public readonly string InstanceId;
        public readonly string PieceId;
        public StructureDestroyedEvent(string instanceId, string pieceId)
        {
            InstanceId = instanceId;
            PieceId = pieceId;
        }
    }

    public readonly struct CropStateChangedEvent
    {
        public readonly string PlotId;
        public readonly string Message;
        public CropStateChangedEvent(string plotId, string message)
        {
            PlotId = plotId;
            Message = message ?? string.Empty;
        }
    }

    public readonly struct CreatureKilledEvent
    {
        public readonly string CreatureId;
        public readonly string DisplayName;
        public CreatureKilledEvent(string creatureId, string displayName)
        {
            CreatureId = creatureId;
            DisplayName = displayName ?? creatureId;
        }
    }

    public readonly struct NoiseEmittedEvent
    {
        public readonly Vector3Dto Position;
        public readonly float Radius;
        public NoiseEmittedEvent(Vector3Dto position, float radius)
        {
            Position = position;
            Radius = radius;
        }
    }

    public readonly struct CombatHitEvent
    {
        public readonly string TargetName;
        public readonly float DamageDealt;
        public CombatHitEvent(string targetName, float damageDealt)
        {
            TargetName = targetName ?? string.Empty;
            DamageDealt = damageDealt;
        }
    }

    public readonly struct FishingResultEvent
    {
        public readonly bool CaughtFish;
        public readonly string Message;
        public FishingResultEvent(bool caughtFish, string message)
        {
            CaughtFish = caughtFish;
            Message = message ?? string.Empty;
        }
    }
}
