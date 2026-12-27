using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum TechTier
    {
        Tier1Primitive = 1,
        Tier2Scrap = 2,
        Tier3Electricity = 3,
        Tier4Advanced = 4
    }

    [Serializable]
    public sealed class TechNodeData
    {
        public string TechId;
        public string DisplayName;
        public string Description;
        public TechTier Tier = TechTier.Tier1Primitive;
        public bool UnlockedByDefault;
        public List<string> PrerequisiteIds = new List<string>();
        public List<RecipeIngredient> Costs = new List<RecipeIngredient>();
    }

    /// <summary>
    /// Pure C# tiered technology progression tree.
    /// Keeps Tier 1 starter tech unlocked by default so Stage 1 & 2 mechanics stay immediately accessible.
    /// </summary>
    public sealed class TechTreeModel
    {
        private readonly List<TechNodeData> _nodes = new List<TechNodeData>();
        private readonly HashSet<string> _unlocked = new HashSet<string>();

        public IReadOnlyList<TechNodeData> Nodes => _nodes;

        public void RegisterNode(TechNodeData node)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.TechId)) return;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].TechId == node.TechId)
                {
                    _nodes[i] = node;
                    if (node.UnlockedByDefault) _unlocked.Add(node.TechId);
                    return;
                }
            }
            _nodes.Add(node);
            if (node.UnlockedByDefault) _unlocked.Add(node.TechId);
        }

        public bool IsUnlocked(string techId)
        {
            if (string.IsNullOrWhiteSpace(techId)) return true;
            return _unlocked.Contains(techId);
        }

        public bool CanUnlock(string techId, InventoryModel inventory)
        {
            if (inventory == null || string.IsNullOrWhiteSpace(techId) || _unlocked.Contains(techId)) return false;
            var node = FindNode(techId);
            if (node == null) return false;

            if (node.PrerequisiteIds != null)
            {
                for (int i = 0; i < node.PrerequisiteIds.Count; i++)
                {
                    if (!_unlocked.Contains(node.PrerequisiteIds[i])) return false;
                }
            }

            if (node.Costs != null)
            {
                for (int i = 0; i < node.Costs.Count; i++)
                {
                    var cost = node.Costs[i];
                    if (cost.Quantity > 0 && inventory.GetItemCount(cost.ItemId) < cost.Quantity) return false;
                }
            }

            return true;
        }

        public bool TryUnlock(string techId, InventoryModel inventory)
        {
            if (!CanUnlock(techId, inventory)) return false;
            var node = FindNode(techId);

            if (node.Costs != null)
            {
                for (int i = 0; i < node.Costs.Count; i++)
                {
                    var cost = node.Costs[i];
                    if (cost.Quantity > 0) inventory.TryRemoveItem(cost.ItemId, cost.Quantity);
                }
            }

            _unlocked.Add(node.TechId);
            return true;
        }

        public List<string> CaptureUnlockedSnapshot()
        {
            return new List<string>(_unlocked);
        }

        public void RestoreUnlockedSnapshot(IEnumerable<string> unlockedIds)
        {
            _unlocked.Clear();
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].UnlockedByDefault) _unlocked.Add(_nodes[i].TechId);
            }
            if (unlockedIds == null) return;
            foreach (var id in unlockedIds)
            {
                if (!string.IsNullOrWhiteSpace(id)) _unlocked.Add(id);
            }
        }

        public TechNodeData FindNode(string techId)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].TechId == techId) return _nodes[i];
            }
            return null;
        }

        public static TechTreeModel CreateDefaultAfterfallTree()
        {
            var tree = new TechTreeModel();
            tree.RegisterNode(new TechNodeData
            {
                TechId = "tech_primitive",
                DisplayName = "Sobrevivência Primitiva",
                Description = "Ferramentas de pedra, fogueira e abrigos de madeira.",
                Tier = TechTier.Tier1Primitive,
                UnlockedByDefault = true
            });
            tree.RegisterNode(new TechNodeData
            {
                TechId = "tech_scrap_mechanics",
                DisplayName = "Mecânica de Sucata",
                Description = "Reparo de veículos e peças metálicas reforçadas.",
                Tier = TechTier.Tier2Scrap,
                PrerequisiteIds = new List<string> { "tech_primitive" },
                Costs = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "scrap", Quantity = 3 },
                    new RecipeIngredient { ItemId = "wood", Quantity = 2 }
                }
            });
            tree.RegisterNode(new TechNodeData
            {
                TechId = "tech_electricity",
                DisplayName = "Energia Elétrica",
                Description = "Painéis solares, geradores a combustível e baterias.",
                Tier = TechTier.Tier3Electricity,
                PrerequisiteIds = new List<string> { "tech_scrap_mechanics" },
                Costs = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "copper_wire", Quantity = 2 },
                    new RecipeIngredient { ItemId = "electronic_parts", Quantity = 2 }
                }
            });
            tree.RegisterNode(new TechNodeData
            {
                TechId = "tech_advanced_survival",
                DisplayName = "Sobrevivência Avançada",
                Description = "Purificadores elétricos, torres defensivas e medicina avançada.",
                Tier = TechTier.Tier4Advanced,
                PrerequisiteIds = new List<string> { "tech_electricity" },
                Costs = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "electronic_parts", Quantity = 3 },
                    new RecipeIngredient { ItemId = "battery_cell", Quantity = 2 }
                }
            });
            return tree;
        }
    }
}
