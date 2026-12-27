using System;

namespace Afterfall.Core
{
    [Serializable]
    public struct SurvivalConfigData
    {
        public float MaxHealth;
        public float MaxHunger;
        public float MaxThirst;
        public float MaxStamina;
        public float MaxSleep;
        public float MaxRadiation;

        public float HungerDecayPerSecond;
        public float ThirstDecayPerSecond;
        public float SleepDecayPerSecond;
        public float StaminaSprintCostPerSecond;
        public float StaminaRegenPerSecond;
        public float NaturalRadiationDecayPerSecond;

        public float StarvationDamagePerSecond;
        public float DehydrationDamagePerSecond;
        public float RadiationDamagePerSecond;
        public float TemperatureDamagePerSecond;
        public float BleedingDamagePerSecond;
        public float InfectionDamagePerSecond;
        public float PoisonDamagePerSecond;
        public float BurnDamagePerSecond;

        public float IdealBodyTemperature;
        public float HypothermiaThreshold;
        public float HyperthermiaThreshold;

        public static SurvivalConfigData CreateDefault()
        {
            return new SurvivalConfigData
            {
                MaxHealth = 100f,
                MaxHunger = 100f,
                MaxThirst = 100f,
                MaxStamina = 100f,
                MaxSleep = 100f,
                MaxRadiation = 100f,
                HungerDecayPerSecond = 0.08f,
                ThirstDecayPerSecond = 0.12f,
                SleepDecayPerSecond = 0.04f,
                StaminaSprintCostPerSecond = 18f,
                StaminaRegenPerSecond = 12f,
                NaturalRadiationDecayPerSecond = 0.15f,
                StarvationDamagePerSecond = 1.5f,
                DehydrationDamagePerSecond = 2.2f,
                RadiationDamagePerSecond = 1.8f,
                TemperatureDamagePerSecond = 1.2f,
                BleedingDamagePerSecond = 2.5f,
                InfectionDamagePerSecond = 1.1f,
                PoisonDamagePerSecond = 1.6f,
                BurnDamagePerSecond = 1.4f,
                IdealBodyTemperature = 36.8f,
                HypothermiaThreshold = 35.0f,
                HyperthermiaThreshold = 38.5f
            };
        }
    }

    [Serializable]
    public struct SurvivalSnapshot
    {
        public float Health;
        public float Hunger;
        public float Thirst;
        public float Stamina;
        public float Sleep;
        public float BodyTemperature;
        public float Radiation;
        public MedicalCondition Conditions;
        public float SurvivalSeconds;
        public bool IsDead;
        public string LastCauseOfDeath;
    }

    /// <summary>
    /// Pure C# survival simulation model: interconnected needs, expanded medical status conditions, and permadeath.
    /// </summary>
    public sealed class SurvivalModel
    {
        private readonly SurvivalConfigData _config;

        public float Health { get; private set; }
        public float Hunger { get; private set; }
        public float Thirst { get; private set; }
        public float Stamina { get; private set; }
        public float Sleep { get; private set; }
        public float BodyTemperature { get; private set; }
        public float Radiation { get; private set; }
        public MedicalCondition Conditions { get; private set; }
        public float SurvivalSeconds { get; private set; }
        public bool IsDead { get; private set; }
        public string LastCauseOfDeath { get; private set; }

        public SurvivalConfigData Config => _config;

        public event Action<string, float> OnDied;

        public SurvivalModel(SurvivalConfigData config)
        {
            _config = config;
            ResetToNewLife();
        }

        public void ResetToNewLife()
        {
            Health = _config.MaxHealth;
            Hunger = _config.MaxHunger;
            Thirst = _config.MaxThirst;
            Stamina = _config.MaxStamina;
            Sleep = _config.MaxSleep;
            BodyTemperature = _config.IdealBodyTemperature;
            Radiation = 0f;
            Conditions = MedicalCondition.None;
            SurvivalSeconds = 0f;
            IsDead = false;
            LastCauseOfDeath = string.Empty;
        }

        public void RestoreFromSnapshot(SurvivalSnapshot snapshot)
        {
            Health = Clamp(snapshot.Health, 0f, _config.MaxHealth);
            Hunger = Clamp(snapshot.Hunger, 0f, _config.MaxHunger);
            Thirst = Clamp(snapshot.Thirst, 0f, _config.MaxThirst);
            Stamina = Clamp(snapshot.Stamina, 0f, _config.MaxStamina);
            Sleep = Clamp(snapshot.Sleep, 0f, _config.MaxSleep);
            BodyTemperature = snapshot.BodyTemperature > 20f ? snapshot.BodyTemperature : _config.IdealBodyTemperature;
            Radiation = Clamp(snapshot.Radiation, 0f, _config.MaxRadiation);
            Conditions = snapshot.Conditions;
            SurvivalSeconds = Math.Max(0f, snapshot.SurvivalSeconds);
            IsDead = snapshot.IsDead || Health <= 0f;
            LastCauseOfDeath = snapshot.LastCauseOfDeath ?? string.Empty;
        }

        public SurvivalSnapshot CaptureSnapshot()
        {
            return new SurvivalSnapshot
            {
                Health = Health,
                Hunger = Hunger,
                Thirst = Thirst,
                Stamina = Stamina,
                Sleep = Sleep,
                BodyTemperature = BodyTemperature,
                Radiation = Radiation,
                Conditions = Conditions,
                SurvivalSeconds = SurvivalSeconds,
                IsDead = IsDead,
                LastCauseOfDeath = LastCauseOfDeath
            };
        }

        public bool TryConsumeStamina(float amount)
        {
            if (IsDead || amount <= 0f) return !IsDead;
            if (Stamina < amount) return false;
            Stamina = Clamp(Stamina - amount, 0f, _config.MaxStamina);
            return true;
        }

        public void Tick(float deltaTime, bool isSprinting, float ambientTemperatureCelsius, float radiationExposurePerSecond)
        {
            if (IsDead || deltaTime <= 0f) return;

            SurvivalSeconds += deltaTime;

            // Body temperature drifts smoothly toward ambient influence (+ fever if infected).
            float feverOffset = (Conditions & MedicalCondition.Infected) != 0 ? 1.1f : 0f;
            float targetBodyTemp = _config.IdealBodyTemperature + feverOffset + (ambientTemperatureCelsius - 22f) * 0.08f;
            BodyTemperature += (targetBodyTemp - BodyTemperature) * Math.Min(1f, deltaTime * 0.25f);

            float heatThirstMultiplier = ambientTemperatureCelsius > 30f ? 1.5f : 1.0f;
            float exertionMultiplier = isSprinting ? 1.35f : 1.0f;

            Hunger = Clamp(Hunger - _config.HungerDecayPerSecond * exertionMultiplier * deltaTime, 0f, _config.MaxHunger);
            Thirst = Clamp(Thirst - _config.ThirstDecayPerSecond * heatThirstMultiplier * exertionMultiplier * deltaTime, 0f, _config.MaxThirst);
            Sleep = Clamp(Sleep - _config.SleepDecayPerSecond * deltaTime, 0f, _config.MaxSleep);

            float staminaRegenFactor = (Thirst < 20f ? 0.5f : 1f) * (Sleep < 20f ? 0.65f : 1f);
            if ((Conditions & MedicalCondition.Infected) != 0) staminaRegenFactor *= 0.75f;

            if (isSprinting && Stamina > 0f)
            {
                Stamina = Clamp(Stamina - _config.StaminaSprintCostPerSecond * deltaTime, 0f, _config.MaxStamina);
            }
            else
            {
                Stamina = Clamp(Stamina + _config.StaminaRegenPerSecond * staminaRegenFactor * deltaTime, 0f, _config.MaxStamina);
            }

            if (radiationExposurePerSecond > 0f)
            {
                Radiation = Clamp(Radiation + radiationExposurePerSecond * deltaTime, 0f, _config.MaxRadiation);
            }
            else if (Radiation > 0f)
            {
                Radiation = Clamp(Radiation - _config.NaturalRadiationDecayPerSecond * deltaTime, 0f, _config.MaxRadiation);
            }

            UpdateConditions();

            if (Hunger <= 0f)
                ApplyDamage(_config.StarvationDamagePerSecond * deltaTime, "Fome extrema");
            if (!IsDead && Thirst <= 0f)
                ApplyDamage(_config.DehydrationDamagePerSecond * deltaTime, "Desidratação");
            if (!IsDead && (Conditions & MedicalCondition.RadiationSickness) != 0)
            {
                float severity = Radiation / Math.Max(1f, _config.MaxRadiation);
                ApplyDamage(_config.RadiationDamagePerSecond * severity * deltaTime, "Intoxicação radioativa");
            }
            if (!IsDead && ((Conditions & MedicalCondition.Hypothermia) != 0 || (Conditions & MedicalCondition.Hyperthermia) != 0))
            {
                string cause = (Conditions & MedicalCondition.Hypothermia) != 0 ? "Hipotermia" : "Hipertermia";
                ApplyDamage(_config.TemperatureDamagePerSecond * deltaTime, cause);
            }
            if (!IsDead && (Conditions & MedicalCondition.Bleeding) != 0)
                ApplyDamage(_config.BleedingDamagePerSecond * deltaTime, "Hemorragia");
            if (!IsDead && (Conditions & MedicalCondition.Infected) != 0 && _config.InfectionDamagePerSecond > 0f)
                ApplyDamage(_config.InfectionDamagePerSecond * deltaTime, "Infecção grave");
            if (!IsDead && (Conditions & MedicalCondition.Poisoned) != 0 && _config.PoisonDamagePerSecond > 0f)
                ApplyDamage(_config.PoisonDamagePerSecond * deltaTime, "Intoxicação");
            if (!IsDead && (Conditions & MedicalCondition.Burn) != 0 && _config.BurnDamagePerSecond > 0f)
                ApplyDamage(_config.BurnDamagePerSecond * deltaTime, "Queimaduras graves");
        }

        private void UpdateConditions()
        {
            SetCondition(MedicalCondition.Dehydrated, Thirst <= 15f);
            SetCondition(MedicalCondition.Hypothermia, BodyTemperature <= _config.HypothermiaThreshold);
            SetCondition(MedicalCondition.Hyperthermia, BodyTemperature >= _config.HyperthermiaThreshold);
            SetCondition(MedicalCondition.RadiationSickness, Radiation >= 35f);
        }

        public void SetCondition(MedicalCondition condition, bool active)
        {
            if (active) Conditions |= condition;
            else Conditions &= ~condition;
        }

        public void ApplyConsumable(ItemData item)
        {
            if (IsDead || item == null) return;

            if (item.HealthRestore != 0f) Health = Clamp(Health + item.HealthRestore, 0f, _config.MaxHealth);
            if (item.HungerRestore != 0f) Hunger = Clamp(Hunger + item.HungerRestore, 0f, _config.MaxHunger);
            if (item.ThirstRestore != 0f) Thirst = Clamp(Thirst + item.ThirstRestore, 0f, _config.MaxThirst);
            if (item.StaminaRestore != 0f) Stamina = Clamp(Stamina + item.StaminaRestore, 0f, _config.MaxStamina);
            if (item.RadiationDelta != 0f) Radiation = Clamp(Radiation + item.RadiationDelta, 0f, _config.MaxRadiation);
            if (item.CuresCondition != MedicalCondition.None) Conditions &= ~item.CuresCondition;

            UpdateConditions();
        }

        public void ApplyDamage(float amount, string cause)
        {
            if (IsDead || amount <= 0f) return;

            Health = Clamp(Health - amount, 0f, _config.MaxHealth);
            if (Health <= 0f)
            {
                IsDead = true;
                LastCauseOfDeath = string.IsNullOrWhiteSpace(cause) ? "Ferimentos fatais" : cause;
                OnDied?.Invoke(LastCauseOfDeath, SurvivalSeconds);
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Health = Clamp(Health + amount, 0f, _config.MaxHealth);
        }

        public bool CanSprint()
        {
            return !IsDead && Stamina > 5f && (Conditions & MedicalCondition.Fracture) == 0;
        }

        public float GetMovementSpeedMultiplier()
        {
            float mult = 1f;
            if (Hunger < 15f) mult *= 0.85f;
            if (Thirst < 15f) mult *= 0.85f;
            if (Sleep < 15f) mult *= 0.90f;
            if ((Conditions & MedicalCondition.Hypothermia) != 0) mult *= 0.80f;
            if ((Conditions & MedicalCondition.Fracture) != 0) mult *= 0.55f;
            return mult;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
