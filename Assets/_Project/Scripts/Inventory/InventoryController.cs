using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Survival;

namespace Afterfall.Inventory
{
    public sealed class InventoryController : MonoBehaviour
    {
        [SerializeField] private ItemDatabaseSO itemDatabase;
        [SerializeField] private int maxSlots = 24;
        [SerializeField] private float maxWeightKg = 30f;

        private InventoryModel _model;

        public ItemDatabaseSO Database => itemDatabase;

        public InventoryModel Model
        {
            get
            {
                EnsureInitialized();
                return _model;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            ServiceLocator.Register(this);
        }

        public void SetDatabase(ItemDatabaseSO database)
        {
            itemDatabase = database;
            if (_model != null && itemDatabase != null)
            {
                foreach (var kv in itemDatabase.BuildCatalog())
                {
                    _model.RegisterItem(kv.Value);
                }
            }
        }

        public void EnsureInitialized()
        {
            if (_model != null) return;
            var catalog = itemDatabase != null
                ? itemDatabase.BuildCatalog()
                : new Dictionary<string, ItemData>();

            _model = new InventoryModel(maxSlots, maxWeightKg, catalog);
            _model.OnChanged += BroadcastChanged;
        }

        private void OnDestroy()
        {
            if (_model != null)
            {
                _model.OnChanged -= BroadcastChanged;
            }
        }

        public bool TryAddItem(ItemDefinitionSO definition, int quantity, out int added)
        {
            added = 0;
            if (definition == null) return false;
            EnsureInitialized();
            var data = definition.ToItemData();
            bool ok = _model.TryAddItem(data, quantity, out added);
            if (ok && added > 0)
            {
                EventBus.Publish(new ItemCollectedEvent(data.Id, data.DisplayName, added));
            }
            return ok;
        }

        public bool TryAddItemById(string itemId, int quantity, out int added)
        {
            added = 0;
            if (itemDatabase == null || !itemDatabase.TryGetDefinition(itemId, out var def))
            {
                return false;
            }
            return TryAddItem(def, quantity, out added);
        }

        public bool TryUseItem(string itemId, SurvivalController survivalController)
        {
            EnsureInitialized();
            if (survivalController == null) return false;
            bool consumed = _model.TryConsumeItem(itemId, survivalController.Model);
            if (consumed)
            {
                survivalController.BroadcastSnapshot();
            }
            return consumed;
        }

        public bool TryDropItem(string itemId, int quantity = 1)
        {
            EnsureInitialized();
            return _model.TryRemoveItem(itemId, quantity);
        }

        public void ClearForPermadeath()
        {
            EnsureInitialized();
            _model.Clear();
        }

        public List<InventorySlot> CaptureSnapshot()
        {
            EnsureInitialized();
            return _model.CaptureSnapshot();
        }

        public void RestoreSnapshot(IEnumerable<InventorySlot> snapshot)
        {
            EnsureInitialized();
            _model.RestoreSnapshot(snapshot);
        }

        private void BroadcastChanged()
        {
            EventBus.Publish(new InventoryChangedEvent(
                _model.GetCurrentWeight(),
                _model.MaxWeight,
                _model.Slots.Count));
        }
    }
}
