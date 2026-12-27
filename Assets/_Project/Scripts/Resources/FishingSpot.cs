using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Survival;

namespace Afterfall.Resources
{
    /// <summary>
    /// Interactive fishing spot requiring a crafted Fishing Rod or Stone Spear.
    /// Consumes stamina and awards Raw Fish ready to be cooked on a Campfire.
    /// </summary>
    public sealed class FishingSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private string spotName = "Ponto de Pesca";
        [SerializeField] private ItemDefinitionSO rawFishItem;
        [SerializeField] private float staminaCost = 14f;
        [SerializeField] [Range(0.1f, 1f)] private float rodCatchChance = 0.78f;
        [SerializeField] [Range(0.1f, 1f)] private float spearCatchChance = 0.48f;
        [SerializeField] private float cooldownSeconds = 3.0f;

        private float _cooldownTimer;

        public string InteractionPrompt => _cooldownTimer > 0f
            ? $"Aguarde para pescar ({_cooldownTimer:0.0}s)"
            : $"Pescar ({spotName} — requer Vara ou Lança)";

        public void Configure(string label, ItemDefinitionSO fishItem)
        {
            spotName = label;
            rawFishItem = fishItem;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
        }

        public bool CanInteract(GameObject interactor)
        {
            return _cooldownTimer <= 0f && rawFishItem != null && interactor != null;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;

            var inv = interactor.GetComponent<InventoryController>();
            var survival = interactor.GetComponent<SurvivalController>();
            if (inv == null || survival == null) return;

            bool hasRod = inv.Model.GetItemCount("fishing_rod") > 0;
            bool hasSpear = inv.Model.GetItemCount("stone_spear") > 0;

            if (!hasRod && !hasSpear)
            {
                EventBus.Publish(new FishingResultEvent(false, "Fabrique uma Vara de Pesca ou Lança de Pedra para pescar."));
                return;
            }

            if (!survival.TryConsumeStamina(staminaCost))
            {
                EventBus.Publish(new FishingResultEvent(false, "Energia insuficiente para pescar."));
                return;
            }

            _cooldownTimer = cooldownSeconds;
            float chance = hasRod ? rodCatchChance : spearCatchChance;
            if (Random.value <= chance)
            {
                inv.TryAddItem(rawFishItem, 1, out _);
                EventBus.Publish(new FishingResultEvent(true, "Você pescou 1 Peixe Cru!"));
            }
            else
            {
                EventBus.Publish(new FishingResultEvent(false, "O peixe escapou. Tente novamente."));
            }
        }
    }
}
