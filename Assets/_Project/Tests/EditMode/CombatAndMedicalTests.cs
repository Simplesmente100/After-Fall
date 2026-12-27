using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class CombatAndMedicalTests
    {
        [Test]
        public void ExpandedMedical_InfectionAndFracture_AffectHealthSpeedAndTreatments()
        {
            var model = new SurvivalModel(SurvivalConfigData.CreateDefault());
            model.SetCondition(MedicalCondition.Infected | MedicalCondition.Fracture, true);

            Assert.IsFalse(model.CanSprint());
            Assert.Less(model.GetMovementSpeedMultiplier(), 0.6f);

            float hpBefore = model.Health;
            model.Tick(5f, false, 22f, 0f);
            Assert.Less(model.Health, hpBefore);

            var antibiotics = new ItemData { Id = "antibiotics", IsConsumable = true, HealthRestore = 10f, CuresCondition = MedicalCondition.Infected };
            var splint = new ItemData { Id = "splint", IsConsumable = true, CuresCondition = MedicalCondition.Fracture };
            model.ApplyConsumable(antibiotics);
            model.ApplyConsumable(splint);

            Assert.IsTrue((model.Conditions & MedicalCondition.Infected) == 0);
            Assert.IsTrue((model.Conditions & MedicalCondition.Fracture) == 0);
            Assert.IsTrue(model.CanSprint());
        }

        [Test]
        public void CombatCalculator_ReducesDamageWhenExhaustedOrFractured()
        {
            var survival = new SurvivalModel(SurvivalConfigData.CreateDefault());
            var spear = new WeaponStatsData { ItemId = "stone_spear", BaseDamage = 28f };

            float healthyDmg = CombatCalculator.ComputeMeleeDamage(spear, survival);
            survival.SetCondition(MedicalCondition.Fracture, true);
            float injuredDmg = CombatCalculator.ComputeMeleeDamage(spear, survival);

            Assert.AreEqual(28f, healthyDmg, 0.01f);
            Assert.Less(injuredDmg, healthyDmg);
        }
    }
}
