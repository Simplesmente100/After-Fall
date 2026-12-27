using UnityEngine;
using UnityEngine.EventSystems;
using Afterfall.Player;

namespace Afterfall.UI
{
    /// <summary>
    /// Full-right-side touch drag surface for smooth Android third-person camera orbiting.
    /// </summary>
    public sealed class TouchCameraPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private float dragMultiplier = 1.0f;

        private int _activePointerId = -1;

        public void Configure(MobileInputState input)
        {
            inputState = input;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId == -1)
            {
                _activePointerId = eventData.pointerId;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || inputState == null) return;
            inputState.AddTouchLookDelta(eventData.delta * dragMultiplier);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                _activePointerId = -1;
            }
        }
    }
}
