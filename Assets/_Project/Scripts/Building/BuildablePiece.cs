using UnityEngine;
using Afterfall.Combat;
using Afterfall.Core;

namespace Afterfall.Building
{
    /// <summary>
    /// Runtime placed structure implementing IBuildable and IDamageable.
    /// Respects OfflineBaseProtectionBridge in multiplayer modes while staying fully damageable in Solo.
    /// </summary>
    public sealed class BuildablePiece : MonoBehaviour, IBuildable, IDamageable
    {
        private BuildingModel _model;
        private PlacedBuildingRecord _record;

        public string StructureId => _record != null ? _record.PieceId : string.Empty;
        public string InstanceId => _record != null ? _record.InstanceId : string.Empty;
        public float Durability => _record != null ? _record.Durability : 0f;
        public float MaxDurability => _record != null ? _record.MaxDurability : 100f;
        public PlacedBuildingRecord Record => _record;

        public float CurrentHealth => Durability;
        public bool IsAlive => Durability > 0f;

        public void Initialize(BuildingModel model, PlacedBuildingRecord record)
        {
            _model = model;
            _record = record;
        }

        public void ApplyDamage(float amount)
        {
            if (_model == null || _record == null || amount <= 0f) return;
            if (OfflineBaseProtectionBridge.IsProtectedFromDamage(_record)) return;

            if (_model.ApplyDamage(_record.InstanceId, amount, out bool destroyed) && destroyed)
            {
                EventBus.Publish(new StructureDestroyedEvent(_record.InstanceId, _record.PieceId));
                Destroy(gameObject);
            }
        }

        public void Repair(float amount)
        {
            if (_model == null || _record == null || amount <= 0f) return;
            _model.Repair(_record.InstanceId, amount);
        }

        public void TakeDamage(float amount, string source)
        {
            ApplyDamage(amount);
        }
    }
}
