using UnityEngine;
using UnityEngine.EventSystems;
using Afterfall.Player;

namespace Afterfall.UI
{
    /// <summary>
    /// Responsive Android virtual thumbstick using Unity EventSystems.
    /// Supports runtime scale customization for ergonomic mobile layouts.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 64f;
        [SerializeField] private MobileInputState inputState;

        private Vector2 _currentValue;

        public Vector2 Value => _currentValue;

        public void Configure(RectTransform bg, RectTransform knob, MobileInputState input)
        {
            background = bg;
            handle = knob;
            inputState = input;
        }

        public void SetScale(float scale)
        {
            if (background != null)
            {
                background.localScale = Vector3.one * Mathf.Clamp(scale, 0.7f, 1.5f);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPoint, handleRange);
                _currentValue = clamped / Mathf.Max(1f, handleRange);

                if (handle != null)
                {
                    handle.anchoredPosition = clamped;
                }

                if (inputState != null)
                {
                    inputState.SetTouchMove(_currentValue);
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _currentValue = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
            if (inputState != null)
            {
                inputState.SetTouchMove(Vector2.zero);
            }
        }
    }
}
