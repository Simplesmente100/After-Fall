using UnityEngine;
using Afterfall.Building;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Player;
using Afterfall.Survival;
using Afterfall.Vehicles;

namespace Afterfall.Combat
{
    /// <summary>
    /// Handles player melee and improvised ranged spear/tool attacks, stamina consumption, and AI noise alerts.
    /// </summary>
    public sealed class PlayerCombatController : MonoBehaviour
    {
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private SurvivalController survivalController;
        [SerializeField] private InventoryController inventoryController;
        [SerializeField] private BuildingPlacementController buildingController;
        [SerializeField] private LayerMask targetLayerMask = ~0;

        private readonly Collider[] _hitBuffer = new Collider[12];
        private float _cooldownTimer;

        private static readonly WeaponStatsData BareHands = new WeaponStatsData
        {
            ItemId = "fists",
            BaseDamage = 10f,
            Range = 2.3f,
            StaminaCost = 10f,
            CooldownSeconds = 0.55f,
            NoiseRadius = 7f,
            IsRanged = false
        };

        private static readonly WeaponStatsData StoneAxeWeapon = new WeaponStatsData
        {
            ItemId = "stone_axe",
            BaseDamage = 22f,
            Range = 2.6f,
            StaminaCost = 14f,
            CooldownSeconds = 0.7f,
            NoiseRadius = 11f,
            IsRanged = false
        };

        private static readonly WeaponStatsData StoneSpearWeapon = new WeaponStatsData
        {
            ItemId = "stone_spear",
            BaseDamage = 28f,
            Range = 4.2f,
            StaminaCost = 15f,
            CooldownSeconds = 0.75f,
            NoiseRadius = 10f,
            IsRanged = true
        };

        private void Awake()
        {
            if (inputState == null) inputState = GetComponent<MobileInputState>();
            if (survivalController == null) survivalController = GetComponent<SurvivalController>();
            if (inventoryController == null) inventoryController = GetComponent<InventoryController>();
            if (buildingController == null) buildingController = GetComponent<BuildingPlacementController>();
        }

        public void Configure(
            MobileInputState input,
            SurvivalController survival,
            InventoryController inventory,
            BuildingPlacementController building)
        {
            inputState = input;
            survivalController = survival;
            inventoryController = inventory;
            buildingController = building;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

            if (inputState != null && inputState.ConsumeAttack())
            {
                TryAttack();
            }
        }

        public bool TryAttack()
        {
            if (_cooldownTimer > 0f) return false;
            if (survivalController != null && survivalController.Model.IsDead) return false;
            if (buildingController != null && buildingController.IsBuildMode) return false;
            if (DrivableVehicle.ActiveDrivenVehicle != null) return false;

            WeaponStatsData weapon = ResolveBestWeapon();
            if (survivalController != null && !survivalController.TryConsumeStamina(weapon.StaminaCost))
            {
                return false;
            }

            _cooldownTimer = weapon.CooldownSeconds;
            Vector3 pos = transform.position;
            EventBus.Publish(new NoiseEmittedEvent(new Vector3Dto(pos.x, pos.y, pos.z), weapon.NoiseRadius));

            float damage = CombatCalculator.ComputeMeleeDamage(weapon, survivalController != null ? survivalController.Model : null);
            Vector3 attackOrigin = transform.position + Vector3.up * 1.0f + transform.forward * (weapon.Range * 0.5f);

            int hits = Physics.OverlapSphereNonAlloc(
                attackOrigin,
                weapon.Range * 0.65f,
                _hitBuffer,
                targetLayerMask,
                QueryTriggerInteraction.Ignore);

            bool hitAny = false;
            for (int i = 0; i < hits; i++)
            {
                var col = _hitBuffer[i];
                if (col == null || col.transform == transform || col.transform.IsChildOf(transform)) continue;

                if (!col.TryGetComponent<IDamageable>(out var damageable))
                {
                    damageable = col.GetComponentInParent<IDamageable>();
                }

                if (damageable != null && damageable.IsAlive)
                {
                    damageable.TakeDamage(damage, weapon.ItemId);
                    hitAny = true;
                    break; // Single primary target per swing
                }
            }

            return hitAny;
        }

        private WeaponStatsData ResolveBestWeapon()
        {
            if (inventoryController == null) return BareHands;
            if (inventoryController.Model.GetItemCount("stone_spear") > 0) return StoneSpearWeapon;
            if (inventoryController.Model.GetItemCount("stone_axe") > 0) return StoneAxeWeapon;
            return BareHands;
        }
    }
}
