using UnityEngine;
using Afterfall.Survival;

namespace Afterfall.Resources
{
    /// <summary>
    /// Interactable water body (river, lake, rain collector). Supports optional radiation contamination.
    /// </summary>
    public sealed class WaterSource : MonoBehaviour, IInteractable
    {
        [SerializeField] private string sourceName = "Lago";
        [SerializeField] private float thirstRestorePerDrink = 30f;
        [SerializeField] private float radiationPerDrink = 4f;
        [SerializeField] private bool isCleanWater;

        public string InteractionPrompt => isCleanWater
            ? $"Beber água limpa ({sourceName})"
            : $"Beber água ({sourceName} — risco de radiação)";

        public void Configure(string nameLabel, float thirstRestore, float radiationGain, bool clean)
        {
            sourceName = nameLabel;
            thirstRestorePerDrink = thirstRestore;
            radiationPerDrink = clean ? 0f : radiationGain;
            isCleanWater = clean;
        }

        public bool CanInteract(GameObject interactor)
        {
            return interactor != null && interactor.GetComponent<SurvivalController>() != null;
        }

        public void Interact(GameObject interactor)
        {
            var survival = interactor.GetComponent<SurvivalController>();
            if (survival == null) return;
            survival.DrinkWater(thirstRestorePerDrink, isCleanWater ? 0f : radiationPerDrink);
        }
    }
}
