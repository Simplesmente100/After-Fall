using UnityEngine;
using Afterfall.Core;
using Afterfall.Survival;

namespace Afterfall.Radiation
{
    /// <summary>
    /// Trigger volume that exposes players inside it to progressive radiation.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RadiationZone : MonoBehaviour
    {
        [SerializeField] private string zoneName = "Zona Contaminada";
        [SerializeField] private float radiationPerSecond = 3.5f;

        public void Configure(string nameLabel, float intensity)
        {
            zoneName = nameLabel;
            radiationPerSecond = Mathf.Max(0.1f, intensity);
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<SurvivalController>(out var survival))
            {
                survival.SetRadiationExposure(radiationPerSecond);
                EventBus.Publish(new RadiationZoneChangedEvent(true, radiationPerSecond, zoneName));
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent<SurvivalController>(out var survival))
            {
                survival.SetRadiationExposure(radiationPerSecond);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SurvivalController>(out var survival))
            {
                survival.SetRadiationExposure(0f);
                EventBus.Publish(new RadiationZoneChangedEvent(false, 0f, zoneName));
            }
        }
    }
}
