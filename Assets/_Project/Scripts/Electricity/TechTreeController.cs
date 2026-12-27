using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.Electricity
{
    /// <summary>
    /// Manages technology tier unlocks and integrates with Crafting, Building, and Persistence.
    /// </summary>
    public sealed class TechTreeController : MonoBehaviour
    {
        [SerializeField] private InventoryController inventoryController;

        private TechTreeModel _model;

        public TechTreeModel Model
        {
            get
            {
                EnsureInitialized();
                return _model;
            }
        }

        public void Configure(InventoryController inventory)
        {
            inventoryController = inventory;
            EnsureInitialized();
        }

        private void Awake()
        {
            EnsureInitialized();
            ServiceLocator.Register(this);
        }

        public void EnsureInitialized()
        {
            if (_model == null)
            {
                _model = TechTreeModel.CreateDefaultAfterfallTree();
            }
        }

        public bool IsUnlocked(string techId) => Model.IsUnlocked(techId);

        public bool CanUnlock(string techId)
        {
            return inventoryController != null && Model.CanUnlock(techId, inventoryController.Model);
        }

        public bool TryUnlock(string techId)
        {
            if (inventoryController == null) return false;
            if (!Model.TryUnlock(techId, inventoryController.Model)) return false;

            var node = Model.FindNode(techId);
            EventBus.Publish(new TechUnlockedEvent(techId, node != null ? node.DisplayName : techId));
            return true;
        }

        public List<string> CaptureUnlockedSnapshot() => Model.CaptureUnlockedSnapshot();
        public void RestoreUnlockedSnapshot(IEnumerable<string> ids) => Model.RestoreUnlockedSnapshot(ids);
    }
}
