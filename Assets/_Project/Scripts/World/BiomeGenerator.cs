using UnityEngine;
using Afterfall.Core;

namespace Afterfall.World
{
    /// <summary>
    /// Deterministic seed-based procedural biome resolver for open-world chunks.
    /// </summary>
    public sealed class BiomeGenerator : MonoBehaviour
    {
        [SerializeField] private int worldSeed = 20260401;

        public int WorldSeed => worldSeed;

        public void SetSeed(int seed)
        {
            worldSeed = seed;
        }

        public BiomeProfile GetBiomeAtChunk(Vector2Int chunkCoord)
        {
            BiomeType type = BiomeModel.GetBiomeForChunk(worldSeed, chunkCoord.x, chunkCoord.y);
            return BiomeModel.GetProfile(type);
        }
    }
}
