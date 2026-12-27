using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    [Serializable]
    public sealed class InventorySlot
    {
        public string ItemId;
        public int Quantity;
        public float Durability;

        public bool IsEmpty => string.IsNullOrEmpty(ItemId) || Quantity <= 0;
    }

    /// <summary>
    /// Pure C# weight-limited and slot-limited inventory system.
    /// </summary>
    public sealed class InventoryModel
    {
        private readonly List<InventorySlot> _slots;
        private readonly Dictionary<string, ItemData> _catalog;

        public int MaxSlots { get; }
        public float MaxWeight { get; private set; }
        public IReadOnlyList<InventorySlot> Slots => _slots;

        public event Action OnChanged;

        public InventoryModel(int maxSlots, float maxWeight, IDictionary<string, ItemData> catalog = null)
        {
            MaxSlots = Math.Max(1, maxSlots);
            MaxWeight = Math.Max(1f, maxWeight);
            _slots = new List<InventorySlot>(MaxSlots);
            _catalog = catalog != null
                ? new Dictionary<string, ItemData>(catalog)
                : new Dictionary<string, ItemData>();
        }

        public void RegisterItem(ItemData item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Id)) return;
            _catalog[item.Id] = item;
        }

        public bool TryGetItemData(string itemId, out ItemData data)
        {
            return _catalog.TryGetValue(itemId, out data);
        }

        public void SetMaxWeight(float newMaxWeight)
        {
            MaxWeight = Math.Max(1f, newMaxWeight);
            OnChanged?.Invoke();
        }

        public float GetCurrentWeight()
        {
            float total = 0f;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot.IsEmpty) continue;
                float unitWeight = _catalog.TryGetValue(slot.ItemId, out var data) ? data.Weight : 0.5f;
                total += unitWeight * slot.Quantity;
            }
            return total;
        }

        public int GetItemCount(string itemId)
        {
            int count = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].ItemId == itemId)
                {
                    count += _slots[i].Quantity;
                }
            }
            return count;
        }

        public bool TryAddItem(ItemData item, int quantity, out int addedAmount)
        {
            addedAmount = 0;
            if (item == null || string.IsNullOrWhiteSpace(item.Id) || quantity <= 0)
            {
                return false;
            }

            RegisterItem(item);

            float remainingWeight = MaxWeight - GetCurrentWeight();
            int maxByWeight = item.Weight <= 0f
                ? quantity
                : (int)Math.Floor((remainingWeight + 0.0001f) / item.Weight);

            int toAdd = Math.Min(quantity, Math.Max(0, maxByWeight));
            if (toAdd <= 0)
            {
                return false;
            }

            int maxStack = Math.Max(1, item.MaxStack);

            // Fill existing stacks first.
            for (int i = 0; i < _slots.Count && toAdd > 0; i++)
            {
                var slot = _slots[i];
                if (slot.ItemId == item.Id && slot.Quantity < maxStack)
                {
                    int space = maxStack - slot.Quantity;
                    int delta = Math.Min(space, toAdd);
                    slot.Quantity += delta;
                    toAdd -= delta;
                    addedAmount += delta;
                }
            }

            // Allocate new slots as needed.
            while (toAdd > 0 && _slots.Count < MaxSlots)
            {
                int delta = Math.Min(maxStack, toAdd);
                _slots.Add(new InventorySlot
                {
                    ItemId = item.Id,
                    Quantity = delta,
                    Durability = item.MaxDurability
                });
                toAdd -= delta;
                addedAmount += delta;
            }

            if (addedAmount > 0)
            {
                OnChanged?.Invoke();
                return true;
            }

            return false;
        }

        public bool TryRemoveItem(string itemId, int quantity)
        {
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0) return false;
            if (GetItemCount(itemId) < quantity) return false;

            int remaining = quantity;
            for (int i = _slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                var slot = _slots[i];
                if (slot.ItemId != itemId) continue;

                int take = Math.Min(slot.Quantity, remaining);
                slot.Quantity -= take;
                remaining -= take;

                if (slot.Quantity <= 0)
                {
                    _slots.RemoveAt(i);
                }
            }

            OnChanged?.Invoke();
            return true;
        }

        public bool TryConsumeItem(string itemId, SurvivalModel survival)
        {
            if (survival == null || survival.IsDead) return false;
            if (!_catalog.TryGetValue(itemId, out var data) || !data.IsConsumable) return false;
            if (!TryRemoveItem(itemId, 1)) return false;

            survival.ApplyConsumable(data);
            return true;
        }

        public void Clear()
        {
            _slots.Clear();
            OnChanged?.Invoke();
        }

        public List<InventorySlot> CaptureSnapshot()
        {
            var copy = new List<InventorySlot>(_slots.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                copy.Add(new InventorySlot
                {
                    ItemId = _slots[i].ItemId,
                    Quantity = _slots[i].Quantity,
                    Durability = _slots[i].Durability
                });
            }
            return copy;
        }

        public void RestoreSnapshot(IEnumerable<InventorySlot> snapshot)
        {
            _slots.Clear();
            if (snapshot != null)
            {
                foreach (var slot in snapshot)
                {
                    if (slot != null && !slot.IsEmpty && _slots.Count < MaxSlots)
                    {
                        _slots.Add(new InventorySlot
                        {
                            ItemId = slot.ItemId,
                            Quantity = slot.Quantity,
                            Durability = slot.Durability
                        });
                    }
                }
            }
            OnChanged?.Invoke();
        }
    }
}
