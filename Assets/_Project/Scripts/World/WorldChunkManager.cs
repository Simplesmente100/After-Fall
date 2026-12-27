using System.Collections.Generic;
using UnityEngine;

namespace Afterfall.World
{
    public enum ChunkSimulationTier
    {
        ActiveFull = 0,
        InactiveSimplified = 1,
        DistantStored = 2
    }

    /// <summary>
    /// Seed-based open-world chunk streaming foundation (2x2 km initial grid, expandable to 8x8 km+).
    /// Tracks active, simplified, and distant simulation tiers per GDD Section 18.
    /// </summary>
    public sealed class WorldChunkManager : MonoBehaviour
    {
        [Header("World Dimensions")]
        [SerializeField] private int worldSeed = 20260401;
        [SerializeField] private float chunkSizeMeters = 128f;
        [SerializeField] private int activeRadiusChunks = 1;
        [SerializeField] private int simplifiedRadiusChunks = 2;
        [SerializeField] private Transform trackedTarget;

        private Vector2Int _currentPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
        private readonly Dictionary<Vector2Int, ChunkSimulationTier> _chunkTiers = new Dictionary<Vector2Int, ChunkSimulationTier>();

        public int WorldSeed => worldSeed;
        public Vector2Int CurrentPlayerChunk => _currentPlayerChunk;

        public void Configure(int seed, Transform playerTransform)
        {
            worldSeed = seed;
            trackedTarget = playerTransform;
            RefreshChunkTiers();
        }

        private void Update()
        {
            if (trackedTarget == null) return;
            Vector2Int chunk = WorldToChunkCoord(trackedTarget.position);
            if (chunk != _currentPlayerChunk)
            {
                _currentPlayerChunk = chunk;
                RefreshChunkTiers();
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
