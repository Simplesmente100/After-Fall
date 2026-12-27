using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Inventory
{
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Afterfall/Items/Item Database")]
    public sealed class ItemDatabaseSO : ScriptableObject
    {
        public List<ItemDefinitionSO> items = new List<ItemDefinitionSO>();

        private Dictionary<string, ItemDefinitionSO> _lookup;

        public void RebuildLookup()
        {
            _lookup = new Dictionary<string, ItemDefinitionSO>();
            for (int i = 0; i < items.Count; i++)
            {
                var def = items[i];
                if (def != null && !string.IsNullOrWhiteSpace(def.itemId))
                {
                    _lookup[def.itemId] = def;
                }
            }
        }

        public bool TryGetDefinition(string itemId, out ItemDefinitionSO definition)
        {
            if (_lookup == null) RebuildLookup();
            return _lookup.TryGetValue(itemId, out definition);
        }

        public Dictionary<string, ItemData> BuildCatalog()
        {
            var dict = new Dictionary<string, ItemData>();
            for (int i = 0; i < items.Count; i++)
            {
                var def = items[i];
                if (def != null && !string.IsNullOrWhiteSpace(def.itemId))
                {
                    dict[def.itemId] = def.ToItemData();
                }
            }
            return dict;
        }
    }
}
