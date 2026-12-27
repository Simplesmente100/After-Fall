using System;

namespace Afterfall.Core
{
    [Serializable]
    public sealed class WeaponStatsData
    {
        public string ItemId;
        public float BaseDamage = 12f;
        public float Range = 2.4f;
        public float StaminaCost = 12f;
        public float CooldownSeconds = 0.65f;
        public float NoiseRadius = 8f;
        public bool IsRanged;
    }

    [Serializable]
    public sealed class CreatureStatsData
    {
        public string CreatureId;
        public string DisplayName;
        public float MaxHealth = 60f;
        public float PatrolSpeed = 2.2f;
        public float ChaseSpeed = 5.0f;
        public float DetectionRadius = 12f;
        public float HearingRadius = 16f;
        public float AttackRange = 2.0f;
        public float AttackDamage = 14f;
        public float AttackCooldown = 1.4f;
        public MedicalCondition InflictedCondition = MedicalCondition.None;
        public float ConditionChance = 0.35f;
        public bool IsHostile = true;
        public bool FleesOnDamage;
    }

    /// <summary>
    /// Pure C# combat calculation helpers decoupled from Unity physics.
    /// </summary>
    public static class CombatCalculator
    {
        public static float ComputeMeleeDamage(WeaponStatsData weapon, SurvivalModel attackerSurvival)
        {
            float baseDmg = weapon != null ? Math.Max(1f, weapon.BaseDamage) : 8f;
            if (attackerSurvival == null) return baseDmg;

            float mult = 1f;
            if (attackerSurvival.Stamina < 15f) mult *= 0.75f;
            if (attackerSurvival.Hunger < 15f) mult *= 0.85f;
            if ((attackerSurvival.Conditions & MedicalCondition.Fracture) != 0) mult *= 0.70f;
            if ((attackerSurvival.Conditions & MedicalCondition.Infected) != 0) mult *= 0.85f;
            return baseDmg * mult;
        }

        public static bool ShouldInflictCondition(float conditionChance, float roll01)
        {
            return conditionChance > 0f && roll01 <= Math.Min(1f, conditionChance);
        }
    }
}
