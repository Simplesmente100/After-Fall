using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Resources;
using Afterfall.Survival;

namespace Afterfall.Building
{
    /// <summary>
    /// Interactive campfire: cooks raw meat/fish, purifies dirty water, and radiates warmth to counter hypothermia.
    /// </summary>
    public sealed class CampfireInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private float warmthCelsiusBonus = 14f;
        [SerializeField] private float warmthRadius = 5.5f;

        private PlacedBuildingRecord _record;
        private SurvivalController _warmedPlayer;
        private Light _fireLight;

        public bool IsLit => _record == null || _record.IsLit;

        public string InteractionPrompt => IsLit
            ? "Fogueira: Cozinhar / Purificar Água"
            : "Acender Fogueira (1 Madeira)";

        public void Configure(PlacedBuildingRecord record, Light fireLight)
        {
            _record = record;
            _fireLight = fireLight;
            if (_fireLight != null) _fireLight.enabled = IsLit;

            var trigger = gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = warmthRadius;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsLit) return;
            if (other.TryGetComponent<SurvivalController>(out var survival) && _warmedPlayer == null)
            {
                _warmedPlayer = survival;
                _warmedPlayer.AddWarmthOffset(warmthCelsiusBonus);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_warmedPlayer != null && other.TryGetComponent<SurvivalController>(out var survival) && survival == _warmedPlayer)
            {
                _warmedPlayer.RemoveWarmthOffset(warmthCelsiusBonus);
                _warmedPlayer = null;
            }
        }

        private void OnDestroy()
        {
            if (_warmedPlayer != null)
            {
                _warmedPlayer.RemoveWarmthOffset(warmthCelsiusBonus);
                _warmedPlayer = null;
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return interactor != null && Vector3.Distance(transform.position, interactor.transform.position) <= 3.2f && interactor.GetComponent<InventoryController>() != null;
        }

        public void Interact(GameObject interactor)
        {
            var inv = interactor.GetComponent<InventoryController>();
            if (inv == null) return;

            if (!IsLit)
            {
                if (inv.Model.TryRemoveItem("wood", 1))
                {
                    if (_record != null) _record.IsLit = true;
                    if (_fireLight != null) _fireLight.enabled = true;
                    EventBus.Publish(new StructurePlacedEvent("campfire", "Fogueira Acesa"));
                }
                return;
            }

            // Priority cooking/purification conversions
            if (TryConvert(inv, "raw_meat", "cooked_meat", "Carne Assada")) return;
            if (TryConvert(inv, "raw_fish", "cooked_fish", "Peixe Assado")) return;
            if (TryConvert(inv, "dirty_water", "clean_water", "Água Purificada")) return;

            EventBus.Publish(new ItemCollectedEvent("campfire_info", "Sem carne/peixe cru ou água suja para preparar", 1));
        }

        private static bool TryConvert(InventoryController inv, string inputId, string outputId, string label)
        {
            if (inv.Model.GetItemCount(inputId) <= 0) return false;
            if (!inv.Model.TryRemoveItem(inputId, 1)) return false;
            inv.TryAddItemById(outputId, 1, out _);
            EventBus.Publish(new ItemCraftedEvent("campfire_cook", label, 1));
            return true;
        }
    }
}
