using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Survival;

namespace Afterfall.World
{
    public enum ChunkSimulationTier
    {
        ActiveFull = 0,
        InactiveSimplified = 1,
        DistantStored = 2
    }

    /// <summary>
    /// Seed-based open-world chunk streaming & procedural biome coordinator (2x2 km expandable to 8x8 km+).
    /// Feeds biome baseline temperature & radiation cleanly into SurvivalController without overwriting weather or zones.
    /// </summary>
    public sealed class WorldChunkManager : MonoBehaviour
    {
        [Header("World Dimensions")]
        [SerializeField] private int worldSeed = 20260401;
        [SerializeField] private float chunkSizeMeters = 128f;
        [SerializeField] private int activeRadiusChunks = 1;
        [SerializeField] private int simplifiedRadiusChunks = 2;
        [SerializeField] private Transform trackedTarget;
        [SerializeField] private SurvivalController survivalController;
        [SerializeField] private BiomeGenerator biomeGenerator;

        private Vector2Int _currentPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
        private BiomeProfile _currentBiome;
        private readonly Dictionary<Vector2Int, ChunkSimulationTier> _chunkTiers = new Dictionary<Vector2Int, ChunkSimulationTier>();

        public int WorldSeed => worldSeed;
        public Vector2Int CurrentPlayerChunk => _currentPlayerChunk;
        public BiomeProfile CurrentBiome => _currentBiome;

        public void Configure(int seed, Transform playerTransform, SurvivalController survival = null, BiomeGenerator generator = null)
        {
            worldSeed = seed;
            trackedTarget = playerTransform;
            if (survival != null) survivalController = survival;
            if (generator != null) biomeGenerator = generator;
            if (biomeGenerator != null) biomeGenerator.SetSeed(worldSeed);

            if (trackedTarget != null)
            {
                _currentPlayerChunk = WorldToChunkCoord(trackedTarget.position);
                RefreshChunkTiers();
                ApplyCurrentChunkBiome();
            }
        }

        private void Update()
        {
            if (trackedTarget == null) return;
            Vector2Int chunk = WorldToChunkCoord(trackedTarget.position);
            if (chunk != _currentPlayerChunk)
            {
                _currentPlayerChunk = chunk;
                RefreshChunkTiers();
                ApplyCurrentChunkBiome();
            }
        }

        public Vector2Int WorldToChunkCoord(Vector3 worldPosition)
        {
            return new Vector2Int(
                Mathf.FloorToInt(worldPosition.x / chunkSizeMeters),
                Mathf.FloorToInt(worldPosition.z / chunkSizeMeters));
        }

        public ChunkSimulationTier GetChunkTier(Vector2Int coord)
        {
            return _chunkTiers.TryGetValue(coord, out var tier) ? tier : ChunkSimulationTier.DistantStored;
        }

        private void ApplyCurrentChunkBiome()
        {
            _currentBiome = biomeGenerator != null
                ? biomeGenerator.GetBiomeAtChunk(_currentPlayerChunk)
                : BiomeModel.GetProfile(BiomeModel.GetBiomeForChunk(worldSeed, _currentPlayerChunk.x, _currentPlayerChunk.y));

            if (survivalController != null)
            {
                survivalController.SetBiomeTemperatureOffset(_currentBiome.TemperatureOffsetCelsius);
                survivalController.SetBiomeRadiationExposure(_currentBiome.RadiationBaselinePerSecond);
            }

            EventBus.Publish(new BiomeChangedEvent(_currentBiome.Type, _currentBiome.DisplayNamePtBr));
        }

        private void RefreshChunkTiers()
        {
            _chunkTiers.Clear();
            for (int dx = -simplifiedRadiusChunks; dx <= simplifiedRadiusChunks; dx++)
            {
                for (int dz = -simplifiedRadiusChunks; dz <= simplifiedRadiusChunks; dz++)
                {
                    int chebyshev = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
                    var coord = new Vector2Int(_currentPlayerChunk.x + dx, _currentPlayerChunk.y + dz);
                    _chunkTiers[coord] = chebyshev <= activeRadiusChunks
                        ? ChunkSimulationTier.ActiveFull
                        : ChunkSimulationTier.InactiveSimplified;
                }
            }
        }
    }
}
