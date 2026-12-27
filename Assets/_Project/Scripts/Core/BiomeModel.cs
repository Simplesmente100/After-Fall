using System;

namespace Afterfall.Core
{
    public enum BiomeType
    {
        DeadForest = 0,
        Farmland = 1,
        AbandonedCity = 2,
        IndustrialRuins = 3,
        Wasteland = 4,
        IrradiatedSwamp = 5
    }

    public readonly struct BiomeProfile
    {
        public readonly BiomeType Type;
        public readonly string DisplayNamePtBr;
        public readonly float TemperatureOffsetCelsius;
        public readonly float RadiationBaselinePerSecond;
        public readonly float ResourceDensityMultiplier;
        public readonly float HostileSpawnWeight;

        public BiomeProfile(
            BiomeType type,
            string displayNamePtBr,
            float tempOffset,
            float radBaseline,
            float resourceDensity,
            float hostileWeight)
        {
            Type = type;
            DisplayNamePtBr = displayNamePtBr;
            TemperatureOffsetCelsius = tempOffset;
            RadiationBaselinePerSecond = radBaseline;
            ResourceDensityMultiplier = resourceDensity;
            HostileSpawnWeight = hostileWeight;
        }
    }

    /// <summary>
    /// Deterministic seed-based biome assignment for open-world chunks (2x2 km expandable to 8x8 km+).
    /// Chunk (0,0) is always DeadForest so new survivors spawn in a playable starting zone.
    /// </summary>
    public static class BiomeModel
    {
        public static BiomeType GetBiomeForChunk(int worldSeed, int chunkX, int chunkZ)
        {
            if (chunkX == 0 && chunkZ == 0) return BiomeType.DeadForest;

            unchecked
            {
                int h = worldSeed;
                h = (h * 397) ^ (chunkX * 73856093);
                h = (h * 397) ^ (chunkZ * 19349663);
                h ^= (h >> 16);
                int idx = Math.Abs(h) % 6;
                return (BiomeType)idx;
            }
        }

        public static BiomeProfile GetProfile(BiomeType type)
        {
            return type switch
            {
                BiomeType.DeadForest => new BiomeProfile(type, "Floresta Morta", -1f, 0f, 1.25f, 0.8f),
                BiomeType.Farmland => new BiomeProfile(type, "Zona Rural", 1f, 0f, 1.15f, 0.6f),
                BiomeType.AbandonedCity => new BiomeProfile(type, "Cidade Abandonada", 2f, 0.1f, 1.40f, 1.3f),
                BiomeType.IndustrialRuins => new BiomeProfile(type, "Ruínas Industriais", 3f, 0.6f, 1.50f, 1.4f),
                BiomeType.Wasteland => new BiomeProfile(type, "Ermo Árido", 7f, 0.2f, 0.70f, 1.1f),
                BiomeType.IrradiatedSwamp => new BiomeProfile(type, "Pântano Irradiado", -2f, 1.2f, 1.10f, 1.6f),
                _ => new BiomeProfile(BiomeType.DeadForest, "Floresta Morta", 0f, 0f, 1.0f, 1.0f)
            };
        }
    }
}
