using UnityEngine;
using Afterfall.Inventory;

namespace Afterfall.Resources
{
    /// <summary>
    /// Harvestable 3D world resource node (wood, stone, berries, scrap, medical crates).
    /// Supports finite harvests with automatic respawn timer so the open world stays renewable.
    /// </summary>
    public sealed class ResourceNode : MonoBehaviour, IInteractable
    {
        [Header("Resource Yield")]
        [SerializeField] private string displayName = "Recurso";
        [SerializeField] private ItemDefinitionSO rewardItem;
        [SerializeField] private int yieldPerHarvest = 2;
        [SerializeField] private int maxHarvests = 3;
        [SerializeField] private float respawnSeconds = 90f;

        private int _remainingHarvests;
        private float _respawnTimer;
        private Vector3 _initialScale;
        private Collider _collider;
        private Renderer[] _renderers;

        public string InteractionPrompt => $"Coletar {displayName} (+{yieldPerHarvest})";

        private void Awake()
        {
            _remainingHarvests = Mathf.Max(1, maxHarvests);
            _initialScale = transform.localScale;
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void Configure(string nodeName, ItemDefinitionSO item, int yield, int harvests, float respawnTime = 90f)
        {
            displayName = nodeName;
            rewardItem = item;
            yieldPerHarvest = Mathf.Max(1, yield);
            maxHarvests = Mathf.Max(1, harvests);
            respawnSeconds = Mathf.Max(10f, respawnTime);
            _remainingHarvests = maxHarvests;
        }

        public bool CanInteract(GameObject interactor)
        {
            return _remainingHarvests > 0 && rewardItem != null;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;

            var inventory = interactor.GetComponent<InventoryController>();
            if (inventory == null) return;

            if (!inventory.TryAddItem(rewardItem, yieldPerHarvest, out int added) || added <= 0)
            {
                return;
            }

            _remainingHarvests--;
            if (_remainingHarvests <= 0)
            {
                SetDepletedState(true);
                _respawnTimer = respawnSeconds;
            }
            else
            {
                float ratio = 0.72f + 0.28f * ((float)_remainingHarvests / maxHarvests);
                transform.localScale = _initialScale * ratio;
            }
        }

        private void Update()
        {
            if (_remainingHarvests > 0) return;

            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                _remainingHarvests = maxHarvests;
                transform.localScale = _initialScale;
                SetDepletedState(false);
            }
        }

        private void SetDepletedState(bool depleted)
        {
            if (_collider != null) _collider.enabled = !depleted;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null) _renderers[i].enabled = !depleted;
                }
            }
        }
    }
}
