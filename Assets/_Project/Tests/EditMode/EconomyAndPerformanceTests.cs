using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests.EditMode
{
    public sealed class EconomyAndPerformanceTests
    {
        [Test]
        public void EconomyModel_EnforcesZeroPayToWinInvariant()
        {
            var econ = new EconomyModel(150);
            foreach (var item in econ.GetCatalog())
            {
                Assert.IsFalse(item.HasGameplayStatBonus, $"Cosmetic {item.Id} must never grant gameplay stats.");
            }
        }

        [Test]
        public void EconomyModel_PurchaseAndEquipFlow()
        {
            var econ = new EconomyModel(120);
            Assert.IsFalse(econ.IsOwned("outfit_wasteland_ranger"));
            Assert.IsTrue(econ.TryPurchase("outfit_wasteland_ranger", out _));
            Assert.AreEqual(20, econ.CosmeticTokens);
            Assert.IsTrue(econ.TryEquip("outfit_wasteland_ranger"));
            Assert.AreEqual("outfit_wasteland_ranger", econ.EquippedOutfitId);

            // Cannot purchase item above remaining tokens
            Assert.IsFalse(econ.TryPurchase("outfit_night_stalker", out _));
        }

        [Test]
        public void ObjectPool_ReusesReturnedInstancesWithoutExtraAllocations()
        {
            int created = 0;
            var pool = new ObjectPool<object>(() => { created++; return new object(); }, maxCapacity: 4);

            var a = pool.Rent();
            var b = pool.Rent();
            Assert.AreEqual(2, created);

            pool.Return(a);
            pool.Return(b);
            Assert.AreEqual(2, pool.AvailableCount);

            var c = pool.Rent();
            Assert.AreSame(b, c);
            Assert.AreEqual(2, created);
        }

        [Test]
        public void PerformanceModel_StepsDownOnLowFpsAndRespectsHysteresis()
        {
            var perf = new PerformanceModel(AdaptiveThermalTier.High, windowSize: 10, cooldownSeconds: 1.0f);
            bool steppedDown = false;
            AdaptiveThermalTier tier = perf.CurrentTier;

            // Feed 40 slow frames (100ms each = 10 FPS)
            for (int i = 0; i < 40; i++)
            {
                if (perf.RecordFrame(0.10f, out var next))
                {
                    steppedDown = true;
                    tier = next;
                    break;
                }
            }

            Assert.IsTrue(steppedDown);
            Assert.AreEqual(AdaptiveThermalTier.Medium, tier);
        }

        [Test]
        public void AudioSettingsSnapshot_ResolvesMuteAndChannelVolumes()
        {
            var settings = new AudioSettingsSnapshot { MasterVolume = 0.5f, SfxVolume = 0.8f, AmbientVolume = 0.4f, IsMuted = false };
            Assert.AreEqual(0.4f, settings.ResolveEffectiveVolume(AudioChannel.Sfx), 0.001f);
            Assert.AreEqual(0.2f, settings.ResolveEffectiveVolume(AudioChannel.Ambient), 0.001f);

            settings.IsMuted = true;
            Assert.AreEqual(0f, settings.ResolveEffectiveVolume(AudioChannel.Sfx), 0.001f);
        }
    }
}
