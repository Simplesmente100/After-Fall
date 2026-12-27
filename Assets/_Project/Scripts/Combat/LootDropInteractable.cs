using System.Collections.Generic;
using UnityEngine;
using Afterfall.Inventory;
using Afterfall.Resources;

namespace Afterfall.Combat
{
    /// <summary>
    /// Pickupable loot bag dropped by defeated wildlife, infected, or mutants.
    /// </summary>
    public sealed class LootDropInteractable : MonoBehaviour, IInteractable
    {
        private readonly List<(ItemDefinitionSO item, int qty)> _entries = new List<(ItemDefinitionSO, int)>();
        private string _sourceName = "Espólio";

        public string InteractionPrompt => $"Coletar {_sourceName} ({_entries.Count} itens)";

        public void Initialize(string sourceDisplayName, List<(ItemDefinitionSO item, int qty)> loot)
        {
            _sourceName = string.IsNullOrWhiteSpace(sourceDisplayName) ? "Espólio" : sourceDisplayName;
            _entries.Clear();
            if (loot != null)
            {
                _entries.AddRange(loot);
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return _entries.Count > 0 && interactor != null && interactor.GetComponent<InventoryController>() != null;
        }

        public void Interact(GameObject interactor)
        {
            var inv = interactor.GetComponent<InventoryController>();
            if (inv == null) return;

            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                var (item, qty) = _entries[i];
                if (item == null || qty <= 0)
                {
                    _entries.RemoveAt(i);
                    continue;
                }

                if (inv.TryAddItem(item, qty, out int added) && added >= qty)
                {
                    _entries.RemoveAt(i);
                }
                else if (added > 0)
                {
                    _entries[i] = (item, qty - added);
                }
            }

            if (_entries.Count == 0)
            {
                Destroy(gameObject);
            }
        }
    }
}
