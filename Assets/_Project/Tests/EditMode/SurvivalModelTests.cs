using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class SurvivalModelTests
    {
        [Test]
        public void Tick_DecaysHungerThirstAndSleep()
        {
            var model = new SurvivalModel(SurvivalConfigData.CreateDefault());
            model.Tick(10f, isSprinting: false, ambientTemperatureCelsius: 22f, radiationExposurePerSecond: 0f);

            Assert.Less(model.Hunger, 100f);
            Assert.Less(model.Thirst, 100f);
            Assert.Less(model.Sleep, 100f);
            Assert.IsFalse(model.IsDead);
        }

        [Test]
        public void ExtremeDehydration_CausesHealthLossAndPermadeath()
        {
            var cfg = SurvivalConfigData.CreateDefault();
            cfg.ThirstDecayPerSecond = 25f;
            cfg.DehydrationDamagePerSecond = 30f;

            var model = new SurvivalModel(cfg);
            bool diedRaised = false;
            string cause = null;
            model.OnDied += (c, _) =>
            {
                diedRaised = true;
                cause = c;
            };

            for (int i = 0; i < 20 && !model.IsDead; i++)
            {
                model.Tick(1f, false, 24f, 0f);
            }

            Assert.IsTrue(model.IsDead);
            Assert.IsTrue(diedRaised);
            Assert.AreEqual("Desidratação", cause);
        }

        [Test]
        public void RadiationExposure_TriggersRadiationSickness_AndAntiRadCuresIt()
        {
            var model = new SurvivalModel(SurvivalConfigData.CreateDefault());
            model.Tick(12f, false, 22f, radiationExposurePerSecond: 4f);

            Assert.GreaterOrEqual(model.Radiation, 35f);
            Assert.IsTrue((model.Conditions & MedicalCondition.RadiationSickness) != 0);

            var antiRad = new ItemData
            {
                Id = "antirad_pills",
                DisplayName = "Pílula Anti-Rad",
                IsConsumable = true,
                RadiationDelta = -40f,
                CuresCondition = MedicalCondition.RadiationSickness
            };

            model.ApplyConsumable(antiRad);
            Assert.Less(model.Radiation, 35f);
            Assert.IsTrue((model.Conditions & MedicalCondition.RadiationSickness) == 0);
        }
    }
}
