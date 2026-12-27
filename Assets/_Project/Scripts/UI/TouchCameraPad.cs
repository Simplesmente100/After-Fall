using UnityEngine;
using UnityEngine.EventSystems;
using Afterfall.Player;

namespace Afterfall.UI
{
    /// <summary>
    /// Right-side touch drag surface for smooth Android third-person camera orbiting.
    /// Automatically yields when a modal UI panel is open.
    /// </summary>
    public sealed class TouchCameraPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private float dragMultiplier = 1.0f;

        private int _activePointerId = -1;

        public void Configure(MobileInputState input) => inputState = input;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (inputState != null && inputState.IsModalBlocked) return;
            if (_activePointerId == -1) _activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || inputState == null || inputState.IsModalBlocked) return;
            inputState.AddTouchLookDelta(eventData.delta * dragMultiplier);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId) _activePointerId = -1;
        }
    }
}
