using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Resources;

namespace Afterfall.Building
{
    /// <summary>
    /// Persistent container storage crate preserving items across saves and permadeath lives.
    /// </summary>
    public sealed class StorageCrateInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private int maxStoredStacks = 12;
        private PlacedBuildingRecord _record;

        public string InteractionPrompt
        {
            get
            {
                int count = _record != null && _record.StoredItems != null ? _record.StoredItems.Count : 0;
                return count > 0
                    ? $"Baú ({count}/{maxStoredStacks} itens) — Retirar item"
                    : "Baú Vazio — Guardar 1º item da mochila";
            }
        }

        public void Configure(PlacedBuildingRecord record)
        {
            _record = record;
            if (_record != null && _record.StoredItems == null)
            {
                _record.StoredItems = new List<InventorySlot>();
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return _record != null && interactor != null && interactor.GetComponent<InventoryController>() != null;
        }

        public void Interact(GameObject interactor)
        {
            var inv = interactor.GetComponent<InventoryController>();
            if (inv == null || _record == null) return;

            if (_record.StoredItems.Count > 0)
            {
                var slot = _record.StoredItems[_record.StoredItems.Count - 1];
                if (inv.TryAddItemById(slot.ItemId, slot.Quantity, out int added) && added > 0)
                {
                    slot.Quantity -= added;
                    if (slot.Quantity <= 0)
                    {
                        _record.StoredItems.RemoveAt(_record.StoredItems.Count - 1);
                    }
                }
                return;
            }

            if (inv.Model.Slots.Count > 0 && _record.StoredItems.Count < maxStoredStacks)
            {
                var playerSlot = inv.Model.Slots[0];
                string id = playerSlot.ItemId;
                int qty = playerSlot.Quantity;
                float dur = playerSlot.Durability;

                if (inv.Model.TryRemoveItem(id, qty))
                {
                    _record.StoredItems.Add(new InventorySlot
                    {
                        ItemId = id,
                        Quantity = qty,
                        Durability = dur
                    });
                    EventBus.Publish(new ItemCollectedEvent(id, $"Guardado no baú: {id}", qty));
                }
            }
        }
    }
}
