using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Resources;

namespace Afterfall.Events
{
    /// <summary>
    /// Physical world event site (Helicopter Crash, Military Supply Drop, Abandoned Convoy) containing rare loot.
    /// Implements IWorldEvent and IInteractable.
    /// </summary>
    public sealed class WorldEventSite : MonoBehaviour, IWorldEvent, IInteractable
    {
        private WorldEventModel _model;
        private WorldEventRecord _record;

        public string EventId => _record != null ? _record.EventId : string.Empty;
        public bool IsActive => _record != null && _record.IsActive && !_record.IsLooted;

        public string InteractionPrompt => _record != null
            ? $"Saquear {_record.Title} (Suprimentos Raros)"
            : "Saquear Evento Mundial";

        public void Initialize(WorldEventModel model, WorldEventRecord record)
        {
            _model = model;
            _record = record;
        }

        public void Trigger()
        {
            if (_record != null)
            {
                _record.IsActive = true;
                EventBus.Publish(new WorldEventTriggeredEvent(_record.Title, _record.RadioMessage));
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return IsActive && interactor != null && interactor.GetComponent<InventoryController>() != null;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            var inv = interactor.GetComponent<InventoryController>();
            if (inv == null) return;

            inv.TryAddItemById("fuel_can", 1, out _);
            inv.TryAddItemById("electronic_parts", 2, out _);
            inv.TryAddItemById("copper_wire", 2, out _);
            inv.TryAddItemById("antibiotics", 1, out _);

            if (_model != null && _record != null)
            {
                _model.MarkLooted(_record.EventId);
            }

            EventBus.Publish(new ItemCollectedEvent("world_event_loot", $"Suprimentos de {_record?.Title ?? "Evento"}", 4));
            Destroy(gameObject);
        }
    }
}
