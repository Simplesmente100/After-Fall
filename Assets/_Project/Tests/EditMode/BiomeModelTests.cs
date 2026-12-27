using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class BiomeModelTests
    {
        [Test]
        public void BiomeModel_IsDeterministicBySeed_AndOriginChunkIsSafeDeadForest()
        {
            Assert.AreEqual(BiomeType.DeadForest, BiomeModel.GetBiomeForChunk(12345, 0, 0));

            var a = BiomeModel.GetBiomeForChunk(20260401, 3, -4);
            var b = BiomeModel.GetBiomeForChunk(20260401, 3, -4);
            Assert.AreEqual(a, b);

            var swamp = BiomeModel.GetProfile(BiomeType.IrradiatedSwamp);
            Assert.Greater(swamp.RadiationBaselinePerSecond, 0f);
        }
    }
}
