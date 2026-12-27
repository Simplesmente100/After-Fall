using UnityEngine;
#if AFTERFALL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Afterfall.Player
{
    /// <summary>
    /// Unified input bridge fed by Android touch controls and optional Unity Editor keyboard/mouse testing.
    /// Coordinates modal UI panels so inventory/crafting/settings overlays never fight gameplay controls.
    /// </summary>
    public sealed class MobileInputState : MonoBehaviour
    {
        [Header("Editor Keyboard/Mouse Testing")]
        [SerializeField] private bool allowKeyboardInEditor = true;
        [SerializeField] private float mouseLookSensitivity = 0.25f;

        private Vector2 _touchMove;
        private Vector2 _touchLookDelta;
        private bool _touchSprintHeld;
        private bool _touchCrouchToggled;
        private bool _jumpQueued;
        private bool _interactQueued;
        private bool _attackQueued;
        private bool _isModalBlocked;

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsModalBlocked => _isModalBlocked;

        public void SetModalBlocked(bool blocked)
        {
            _isModalBlocked = blocked;
            if (blocked)
            {
                _touchMove = Vector2.zero;
                _touchLookDelta = Vector2.zero;
                _jumpQueued = false;
                _interactQueued = false;
                _attackQueued = false;
            }
        }

        public void SetTouchMove(Vector2 move) => _touchMove = _isModalBlocked ? Vector2.zero : Vector2.ClampMagnitude(move, 1f);
        public void AddTouchLookDelta(Vector2 delta) { if (!_isModalBlocked) _touchLookDelta += delta; }
        public void SetSprintHeld(bool held) => _touchSprintHeld = held;
        public void ToggleSprint() => _touchSprintHeld = !_touchSprintHeld;
        public void ToggleCrouch()
        {
            _touchCrouchToggled = !_touchCrouchToggled;
            if (_touchCrouchToggled) _touchSprintHeld = false;
        }
        public void TriggerJump() { if (!_isModalBlocked) _jumpQueued = true; }
        public void TriggerInteract() { if (!_isModalBlocked) _interactQueued = true; }
        public void TriggerAttack() { if (!_isModalBlocked) _attackQueued = true; }

        public bool ConsumeJump()
        {
            if (!_jumpQueued) return false;
            _jumpQueued = false;
            return true;
        }

        public bool ConsumeInteract()
        {
            if (!_interactQueued) return false;
            _interactQueued = false;
            return true;
        }

        public bool ConsumeAttack()
        {
            if (!_attackQueued) return false;
            _attackQueued = false;
            return true;
        }

        private void Update()
        {
            if (_isModalBlocked)
            {
                MoveInput = Vector2.zero;
                LookDelta = Vector2.zero;
                IsSprinting = false;
                IsCrouching = _touchCrouchToggled;
                return;
            }

            Vector2 move = _touchMove;
            Vector2 look = _touchLookDelta;
            _touchLookDelta = Vector2.zero;

            bool sprint = _touchSprintHeld;
            bool crouch = _touchCrouchToggled;

            if (allowKeyboardInEditor && !Application.isMobilePlatform)
            {
                ReadDesktopFallback(ref move, ref look, ref sprint, ref crouch);
            }

            MoveInput = Vector2.ClampMagnitude(move, 1f);
            LookDelta = look;
            IsSprinting = sprint && !crouch && MoveInput.sqrMagnitude > 0.05f;
            IsCrouching = crouch;
        }

        private void ReadDesktopFallback(ref Vector2 move, ref Vector2 look, ref bool sprint, ref bool crouch)
        {
#if AFTERFALL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                if (x != 0f || y != 0f) move = new Vector2(x, y);

                if (kb.leftShiftKey.isPressed) sprint = true;
                if (kb.cKey.wasPressedThisFrame)
                {
                    _touchCrouchToggled = !_touchCrouchToggled;
                    crouch = _touchCrouchToggled;
                }
                if (kb.spaceKey.wasPressedThisFrame) _jumpQueued = true;
                if (kb.eKey.wasPressedThisFrame) _interactQueued = true;
                if (kb.fKey.wasPressedThisFrame) _attackQueued = true;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                look += mouse.delta.ReadValue() * mouseLookSensitivity;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            float x = Input.GetAxisRaw("Horizontal");
            float y = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(x) > 0.01f || Mathf.Abs(y) > 0.01f) move = new Vector2(x, y);

            if (Input.GetKey(KeyCode.LeftShift)) sprint = true;
            if (Input.GetKeyDown(KeyCode.C))
            {
                _touchCrouchToggled = !_touchCrouchToggled;
                crouch = _touchCrouchToggled;
            }
            if (Input.GetKeyDown(KeyCode.Space)) _jumpQueued = true;
            if (Input.GetKeyDown(KeyCode.E)) _interactQueued = true;
            if (Input.GetKeyDown(KeyCode.F)) _attackQueued = true;
            if (Input.GetMouseButton(1))
            {
                look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * (mouseLookSensitivity * 12f);
            }
#endif
        }
    }
}
