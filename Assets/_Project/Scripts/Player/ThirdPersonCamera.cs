using UnityEngine;

namespace Afterfall.Player
{
    /// <summary>
    /// Smooth third-person orbit camera with obstacle collision and future first-person toggle support.
    /// </summary>
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target & Input")]
        [SerializeField] private Transform target;
        [SerializeField] private MobileInputState inputState;

        [Header("Third-Person Framing")]
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.55f, 0f);
        [SerializeField] private float distance = 4.5f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float lookSensitivity = 0.25f;
        [SerializeField] private float followSmoothSpeed = 14f;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float collisionRadius = 0.25f;

        [Header("Perspective Mode")]
        [SerializeField] private bool firstPersonMode;

        private float _yaw;
        private float _pitch = 18f;

        public void SetTarget(Transform followTarget, MobileInputState input)
        {
            target = followTarget;
            inputState = input;
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
            }
        }

        public void TogglePerspective()
        {
            firstPersonMode = !firstPersonMode;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (inputState != null)
            {
                Vector2 delta = inputState.LookDelta;
                _yaw += delta.x * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * lookSensitivity, minPitch, maxPitch);
            }

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;

            if (firstPersonMode)
            {
                transform.position = pivot + target.forward * 0.15f;
                transform.rotation = rotation;
                return;
            }

            Vector3 desiredPosition = pivot - rotation * Vector3.forward * distance;
            Vector3 dir = desiredPosition - pivot;
            float dist = dir.magnitude;

            if (dist > 0.01f && Physics.SphereCast(pivot, collisionRadius, dir.normalized, out RaycastHit hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform != target && !hit.transform.IsChildOf(target))
                {
                    desiredPosition = pivot + dir.normalized * Mathf.Max(0.6f, hit.distance - collisionRadius);
                }
            }

            transform.position = Vector3.Lerp(transform.position, desiredPosition, 1f - Mathf.Exp(-followSmoothSpeed * Time.deltaTime));
            transform.LookAt(pivot);
        }
    }
}
