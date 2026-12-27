using System;
using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.AI
{
    [Serializable]
    public struct CreatureLootEntry
    {
        public ItemDefinitionSO item;
        [Min(1)] public int minQuantity;
        [Min(1)] public int maxQuantity;
        [Range(0f, 1f)] public float dropChance;
    }

    [CreateAssetMenu(fileName = "NewCreature", menuName = "Afterfall/AI/Creature Definition")]
    public sealed class CreatureDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string creatureId = "creature_id";
        public string displayName = "Criatura";
        public Color tintColor = new Color(0.55f, 0.35f, 0.25f);
        public Vector3 visualScale = new Vector3(1f, 1f, 1f);

        [Header("Stats")]
        [Min(10f)] public float maxHealth = 60f;
        public float patrolSpeed = 2.2f;
        public float chaseSpeed = 5.0f;
        public float detectionRadius = 12f;
        public float hearingRadius = 16f;
        public float attackRange = 2.0f;
        public float attackDamage = 14f;
        public float attackCooldown = 1.4f;

        [Header("Behavior & Medical Effect")]
        public bool isHostile = true;
        public bool fleesOnDamage;
        public MedicalCondition inflictedCondition = MedicalCondition.None;
        [Range(0f, 1f)] public float conditionChance = 0.35f;

        [Header("Loot Table")]
        public List<CreatureLootEntry> lootTable = new List<CreatureLootEntry>();

        public CreatureStatsData ToData()
        {
            return new CreatureStatsData
            {
                CreatureId = creatureId,
                DisplayName = displayName,
                MaxHealth = maxHealth,
                PatrolSpeed = patrolSpeed,
                ChaseSpeed = chaseSpeed,
                DetectionRadius = detectionRadius,
                HearingRadius = hearingRadius,
                AttackRange = attackRange,
                AttackDamage = attackDamage,
                AttackCooldown = attackCooldown,
                InflictedCondition = inflictedCondition,
                ConditionChance = conditionChance,
                IsHostile = isHostile,
                FleesOnDamage = fleesOnDamage
            };
        }
    }
}
