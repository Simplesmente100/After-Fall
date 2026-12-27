using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    [Serializable]
    public struct Vector3Dto
    {
        public float X;
        public float Y;
        public float Z;

        public Vector3Dto(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    [Serializable]
    public sealed class LegacyDeathMarker
    {
        public int LifeNumber;
        public Vector3Dto Position;
        public string CauseOfDeath;
        public float SurvivedSeconds;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int SchemaVersion = 5;
        public int WorldSeed = 20260401;
        public GameMode Mode = GameMode.SoloLastSurvivor;
        public int CurrentLifeNumber = 1;
        public int DayNumber = 1;
        public float HourOfDay = 8.0f;
        public WeatherType CurrentWeather = WeatherType.Clear;
        public Vector3Dto PlayerPosition = new Vector3Dto(0f, 1.2f, 0f);
        public float PlayerYaw;
        public SurvivalSnapshot Survival;
        public List<InventorySlot> Inventory = new List<InventorySlot>();
        public List<LegacyDeathMarker> LegacyMarkers = new List<LegacyDeathMarker>();
        public List<PlacedBuildingRecord> Buildings = new List<PlacedBuildingRecord>();
        public List<CropPlotRecord> CropPlots = new List<CropPlotRecord>();

        // Stage 3 Persistence
        public List<PowerNodeRecord> PowerNodes = new List<PowerNodeRecord>();
        public List<string> UnlockedTechIds = new List<string>();
        public List<VehicleRecord> Vehicles = new List<VehicleRecord>();
        public List<FactionRecord> Factions = new List<FactionRecord>();
        public List<WorldEventRecord> ActiveWorldEvents = new List<WorldEventRecord>();

        // Stage 4 Persistence
        public string LastServerId = "solo_local";
        public string AllianceId = string.Empty;
        public long LastCloudBackupUtcTicks;

        // Stage 5 Persistence (Cosmetics)
        public List<string> OwnedCosmeticIds = new List<string>();
        public string EquippedOutfitId = "outfit_survivor_default";
        public string EquippedAccentId = "accent_pack_default";
        public int CosmeticTokens = 150;

        public long SavedAtUtcTicks;
        public string SavedAtUtc;
    }
}
