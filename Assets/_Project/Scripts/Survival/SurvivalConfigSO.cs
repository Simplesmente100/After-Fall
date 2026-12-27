using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Survival
{
    [CreateAssetMenu(fileName = "SurvivalConfig", menuName = "Afterfall/Config/Survival Config")]
    public sealed class SurvivalConfigSO : ScriptableObject
    {
        [Header("Capacities")]
        public float maxHealth = 100f;
        public float maxHunger = 100f;
        public float maxThirst = 100f;
        public float maxStamina = 100f;
        public float maxSleep = 100f;
        public float maxRadiation = 100f;

        [Header("Decay & Regeneration (per second)")]
        public float hungerDecayPerSecond = 0.08f;
        public float thirstDecayPerSecond = 0.12f;
        public float sleepDecayPerSecond = 0.04f;
        public float staminaSprintCostPerSecond = 18f;
        public float staminaRegenPerSecond = 12f;
        public float naturalRadiationDecayPerSecond = 0.15f;

        [Header("Penalties (damage per second)")]
        public float starvationDamagePerSecond = 1.5f;
        public float dehydrationDamagePerSecond = 2.2f;
        public float radiationDamagePerSecond = 1.8f;
        public float temperatureDamagePerSecond = 1.2f;
        public float bleedingDamagePerSecond = 2.5f;
        public float infectionDamagePerSecond = 1.1f;
        public float poisonDamagePerSecond = 1.6f;
        public float burnDamagePerSecond = 1.4f;

        [Header("Body Temperature (Celsius)")]
        public float idealBodyTemperature = 36.8f;
        public float hypothermiaThreshold = 35.0f;
        public float hyperthermiaThreshold = 38.5f;

        public SurvivalConfigData ToData()
        {
            return new SurvivalConfigData
            {
                MaxHealth = maxHealth,
                MaxHunger = maxHunger,
                MaxThirst = maxThirst,
                MaxStamina = maxStamina,
                MaxSleep = maxSleep,
                MaxRadiation = maxRadiation,
                HungerDecayPerSecond = hungerDecayPerSecond,
                ThirstDecayPerSecond = thirstDecayPerSecond,
                SleepDecayPerSecond = sleepDecayPerSecond,
                StaminaSprintCostPerSecond = staminaSprintCostPerSecond,
                StaminaRegenPerSecond = staminaRegenPerSecond,
                NaturalRadiationDecayPerSecond = naturalRadiationDecayPerSecond,
                StarvationDamagePerSecond = starvationDamagePerSecond,
                DehydrationDamagePerSecond = dehydrationDamagePerSecond,
                RadiationDamagePerSecond = radiationDamagePerSecond,
                TemperatureDamagePerSecond = temperatureDamagePerSecond,
                BleedingDamagePerSecond = bleedingDamagePerSecond,
                InfectionDamagePerSecond = infectionDamagePerSecond,
                PoisonDamagePerSecond = poisonDamagePerSecond,
                BurnDamagePerSecond = burnDamagePerSecond,
                IdealBodyTemperature = idealBodyTemperature,
                HypothermiaThreshold = hypothermiaThreshold,
                HyperthermiaThreshold = hyperthermiaThreshold
            };
        }
    }
}
