using UnityEngine;
using Afterfall.Combat;
using Afterfall.Core;

namespace Afterfall.Multiplayer
{
    /// <summary>
    /// Interpolated 3D representation of a nearby remote player (filtered by ProximityInterestManager).
    /// Implements IDamageable enforcing MultiplayerRulesEngine PvP/PvE friendly-fire policies.
    /// </summary>
    public sealed class RemotePlayerAvatar : MonoBehaviour, IDamageable
    {
        private MultiplayerSessionController _session;
        private Vector3 _targetPosition;
        private Quaternion _targetRotation;

        public string PlayerId { get; private set; }
        public string DisplayName { get; private set; }
        public string AllianceId { get; private set; }
        public float CurrentHealth { get; private set; } = 100f;
        public bool IsAlive => CurrentHealth > 0f;

        public void Initialize(MultiplayerSessionController session, PlayerSnapshotDto snapshot)
        {
            _session = session;
            ApplySnapshot(snapshot, immediate: true);
        }

        public void ApplySnapshot(PlayerSnapshotDto snapshot, bool immediate = false)
        {
            if (snapshot == null) return;
            PlayerId = snapshot.PlayerId;
            DisplayName = string.IsNullOrWhiteSpace(snapshot.DisplayName) ? snapshot.PlayerId : snapshot.DisplayName;
            AllianceId = snapshot.AllianceId ?? string.Empty;
            CurrentHealth = snapshot.IsDead ? 0f : snapshot.Health;

            _targetPosition = new Vector3(snapshot.Position.X, snapshot.Position.Y, snapshot.Position.Z);
            _targetRotation = Quaternion.Euler(0f, snapshot.Yaw, 0f);

            if (immediate)
            {
                transform.position = _targetPosition;
                transform.rotation = _targetRotation;
            }
        }

        private void Update()
        {
            transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * 12f);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, Time.deltaTime * 12f);
        }

        public void TakeDamage(float amount, string source)
        {
            if (!IsAlive || _session == null || amount <= 0f) return;

            bool allowed = MultiplayerRulesEngine.CanDamagePlayer(
                _session.ActiveMode,
                _session.LocalPlayerId,
                PlayerId,
                _session.AllianceId,
                AllianceId);

            if (!allowed) return;

            _session.SendPvpAttackCommand(PlayerId, amount, source);
            EventBus.Publish(new CombatHitEvent(DisplayName, amount));
        }
    }
}
