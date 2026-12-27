using UnityEngine;
using Afterfall.Survival;

namespace Afterfall.Player
{
    /// <summary>
    /// Third-person survivor locomotion using CharacterController.
    /// Integrates stamina/sprint/crouch/survival speed modifiers for Android and Editor.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private SurvivalController survivalController;
        [SerializeField] private Transform cameraTransform;

        [Header("Movement Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.8f;
        [SerializeField] private float crouchSpeed = 2.3f;
        [SerializeField] private float rotationSpeed = 12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.25f;
        [SerializeField] private float gravity = -20f;

        [Header("Crouch Dimensions")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchingHeight = 1.15f;

        private CharacterController _controller;
        private float _verticalVelocity;

        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (inputState == null) inputState = GetComponent<MobileInputState>();
            if (survivalController == null) survivalController = GetComponent<SurvivalController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        public void SetReferences(MobileInputState input, SurvivalController survival, Transform cam)
        {
            inputState = input;
            survivalController = survival;
            cameraTransform = cam;
        }

        private void Update()
        {
            if (_controller == null || inputState == null) return;
            if (survivalController != null && survivalController.Model.IsDead)
            {
                survivalController.SetSprinting(false);
                return;
            }

            bool wantsCrouch = inputState.IsCrouching;
            IsCrouching = wantsCrouch;
            UpdateControllerHeight(IsCrouching);

            bool canSprint = survivalController == null || survivalController.Model.CanSprint();
            IsSprinting = inputState.IsSprinting && !IsCrouching && canSprint;
            if (survivalController != null)
            {
                survivalController.SetSprinting(IsSprinting);
            }

            Vector2 moveInput = inputState.MoveInput;
            Vector3 moveDir = ComputeCameraRelativeDirection(moveInput);

            float baseSpeed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
            float survivalMult = survivalController != null ? survivalController.Model.GetMovementSpeedMultiplier() : 1f;
            float speed = baseSpeed * survivalMult;

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (inputState.ConsumeJump() && !IsCrouching)
                {
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                }
            }
            else
            {
                inputState.ConsumeJump();
            }

            _verticalVelocity += gravity * Time.deltaTime;
            Vector3 finalVelocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(finalVelocity * Time.deltaTime);
        }

        public void TeleportTo(Vector3 position, float yaw)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _controller.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _verticalVelocity = 0f;
            _controller.enabled = true;
        }

        private Vector3 ComputeCameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;

            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            return (forward * input.y + right * input.x).normalized;
        }

        private void UpdateControllerHeight(bool crouching)
        {
            float targetHeight = crouching ? crouchingHeight : standingHeight;
            if (Mathf.Abs(_controller.height - targetHeight) > 0.01f)
            {
                _controller.height = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * 10f);
                _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);
            }
        }
    }
}
