using UnityEngine;
using Afterfall.Core;
using Afterfall.Resources;
using Afterfall.Vehicles;

namespace Afterfall.Player
{
    /// <summary>
    /// Detects the nearest interactable resource node or water source and triggers interaction.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private float interactRadius = 2.8f;
        [SerializeField] private LayerMask interactLayerMask = ~0;

        private readonly Collider[] _overlapBuffer = new Collider[16];
        private IInteractable _currentTarget;
        private string _lastPrompt = string.Empty;
        private bool _hadTarget;

        public IInteractable CurrentTarget => _currentTarget;

        private void Awake()
        {
            if (inputState == null) inputState = GetComponent<MobileInputState>();
        }

        public void SetInputState(MobileInputState input)
        {
            inputState = input;
        }

        private void Update()
        {
            if (DrivableVehicle.ActiveDrivenVehicle != null) return;
            ScanNearestInteractable();

            if (inputState != null && inputState.ConsumeInteract())
            {
                TryInteractCurrent();
            }
        }

        public void TryInteractCurrent()
        {
            if (_currentTarget != null && _currentTarget.CanInteract(gameObject))
            {
                _currentTarget.Interact(gameObject);
            }
        }

        private void ScanNearestInteractable()
        {
            int hits = Physics.OverlapSphereNonAlloc(
                transform.position + Vector3.up * 0.9f,
                interactRadius,
                _overlapBuffer,
                interactLayerMask,
                QueryTriggerInteraction.Collide);

            IInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < hits; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;
                if (!col.TryGetComponent<IInteractable>(out var candidate))
                {
                    candidate = col.GetComponentInParent<IInteractable>();
                }

                if (candidate == null || !candidate.CanInteract(gameObject)) continue;

                float distSq = (col.transform.position - transform.position).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = candidate;
                }
            }

            _currentTarget = best;
            bool hasTarget = _currentTarget != null;
            string prompt = hasTarget ? _currentTarget.InteractionPrompt : string.Empty;

            if (hasTarget != _hadTarget || prompt != _lastPrompt)
            {
                _hadTarget = hasTarget;
                _lastPrompt = prompt;
                EventBus.Publish(new InteractionPromptEvent(hasTarget, prompt));
            }
        }
    }
}
