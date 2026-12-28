using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Afterfall.Combat;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Survival;

namespace Afterfall.AI
{
    /// <summary>
    /// 7-state machine creature AI (Idle, Patrol, Investigate, Chase, Attack, Flee, Dead).
    /// Uses NavMeshAgent when a baked NavMesh is present, and seamlessly falls back to ground-plane locomotion otherwise.
    /// </summary>
    public sealed class CreatureAI : MonoBehaviour, ICreatureAI, IDamageable
    {
        [SerializeField] private CreatureDefinitionSO definition;
        [SerializeField] private float patrolRadius = 12f;
        [SerializeField] private float idleDuration = 3f;
        [SerializeField] private float respawnDelaySeconds = 120f;

        private CreatureStatsData _stats;
        private NavMeshAgent _agent;
        private Transform _playerTarget;
        private SurvivalController _playerSurvival;
        private Vector3 _homePosition;
        private Vector3 _waypoint;
        private float _currentHealth;
        private float _stateTimer;
        private float _attackCooldownTimer;
        private float _respawnTimer;
        private Collider _collider;
        private Renderer[] _renderers;

        public CreatureState CurrentState { get; private set; } = CreatureState.Idle;
        public float CurrentHealth => _currentHealth;
        public bool IsAlive => CurrentState != CreatureState.Dead && _currentHealth > 0f;
        public string DisplayName => _stats != null ? _stats.DisplayName : gameObject.name;

        public void Configure(CreatureDefinitionSO def, float roamRadius = 12f)
        {
            definition = def;
            patrolRadius = Mathf.Max(3f, roamRadius);
            InitializeStats();
        }

        private void Awake()
        {
            _homePosition = transform.position;
            _agent = GetComponent<NavMeshAgent>();
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            InitializeStats();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NoiseEmittedEvent>(OnNoiseEmitted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NoiseEmittedEvent>(OnNoiseEmitted);
        }

        private void InitializeStats()
        {
            _stats = definition != null ? definition.ToData() : new CreatureStatsData
            {
                CreatureId = "default_creature",
                DisplayName = "Criatura",
                MaxHealth = 50f
            };
            _currentHealth = _stats.MaxHealth;
            CurrentState = CreatureState.Idle;
            _stateTimer = Random.Range(1f, idleDuration);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;

            if (CurrentState == CreatureState.Dead)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    Respawn();
                }
                return;
            }

            if (_attackCooldownTimer > 0f) _attackCooldownTimer -= Time.deltaTime;
            EnsurePlayerReference();

            bool playerAlive = _playerTarget != null && (_playerSurvival == null || !_playerSurvival.Model.IsDead);
            float distToPlayer = playerAlive ? Vector3.Distance(transform.position, _playerTarget.position) : float.MaxValue;

            if (playerAlive && distToPlayer <= _stats.DetectionRadius)
            {
                if (_stats.IsHostile && CurrentState != CreatureState.Flee)
                {
                    CurrentState = distToPlayer <= _stats.AttackRange ? CreatureState.Attack : CreatureState.Chase;
                }
                else if (!_stats.IsHostile && distToPlayer <= _stats.DetectionRadius * 0.55f)
                {
                    BeginFleeFrom(_playerTarget.position);
                }
            }

            switch (CurrentState)
            {
                case CreatureState.Idle:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f)
                    {
                        PickPatrolWaypoint();
                        CurrentState = CreatureState.Patrol;
                    }
                    break;

                case CreatureState.Patrol:
                    MoveToward(_waypoint, _stats.PatrolSpeed);
                    if (FlatDistance(transform.position, _waypoint) <= 1.2f)
                    {
                        CurrentState = CreatureState.Idle;
                        _stateTimer = Random.Range(1.5f, idleDuration);
                    }
                    break;

                case CreatureState.Investigate:
                    MoveToward(_waypoint, _stats.PatrolSpeed * 1.15f);
                    _stateTimer -= Time.deltaTime;
                    if (FlatDistance(transform.position, _waypoint) <= 1.5f || _stateTimer <= 0f)
                    {
                        CurrentState = CreatureState.Idle;
                        _stateTimer = idleDuration;
                    }
                    break;

                case CreatureState.Chase:
                    if (!playerAlive || distToPlayer > _stats.DetectionRadius * 1.8f)
                    {
                        CurrentState = CreatureState.Patrol;
                        PickPatrolWaypoint();
                        break;
                    }
                    if (distToPlayer <= _stats.AttackRange)
                    {
                        CurrentState = CreatureState.Attack;
                        break;
                    }
                    MoveToward(_playerTarget.position, _stats.ChaseSpeed);
                    break;

                case CreatureState.Attack:
                    if (!playerAlive || distToPlayer > _stats.AttackRange * 1.35f)
                    {
                        CurrentState = playerAlive ? CreatureState.Chase : CreatureState.Idle;
                        break;
                    }
                    FaceTarget(_playerTarget.position);
                    if (_attackCooldownTimer <= 0f)
                    {
                        PerformAttack();
                        _attackCooldownTimer = _stats.AttackCooldown;
                    }
                    break;

                case CreatureState.Flee:
                    MoveToward(_waypoint, _stats.ChaseSpeed);
                    _stateTimer -= Time.deltaTime;
                    if (FlatDistance(transform.position, _waypoint) <= 1.8f || _stateTimer <= 0f)
                    {
                        CurrentState = CreatureState.Idle;
                        _stateTimer = idleDuration;
                    }
                    break;
            }
        }

        public void AlertToNoise(Vector3 worldPosition, float loudness)
        {
            if (!IsAlive) return;
            float dist = Vector3.Distance(transform.position, worldPosition);
            if (dist > Mathf.Max(_stats.HearingRadius, loudness)) return;

            if (_stats.IsHostile && CurrentState != CreatureState.Chase && CurrentState != CreatureState.Attack)
            {
                _waypoint = worldPosition;
                _stateTimer = 6f;
                CurrentState = CreatureState.Investigate;
            }
            else if (!_stats.IsHostile)
            {
                BeginFleeFrom(worldPosition);
            }
        }

        public void TakeDamage(float amount, string source)
        {
            if (!IsAlive || amount <= 0f) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            EventBus.Publish(new CombatHitEvent(_stats.DisplayName, amount));

            if (_currentHealth <= 0f)
            {
                Die();
                return;
            }

            if (_stats.FleesOnDamage || !_stats.IsHostile)
            {
                Vector3 threatPos = _playerTarget != null ? _playerTarget.position : transform.position - transform.forward;
                BeginFleeFrom(threatPos);
            }
            else if (_playerTarget != null)
            {
                CurrentState = CreatureState.Chase;
            }
        }

        private void PerformAttack()
        {
            if (_playerSurvival == null) return;
            _playerSurvival.ApplyDamage(_stats.AttackDamage, $"Ataque de {_stats.DisplayName}");

            if (_stats.InflictedCondition != MedicalCondition.None &&
                CombatCalculator.ShouldInflictCondition(_stats.ConditionChance, Random.value))
            {
                _playerSurvival.Model.SetCondition(_stats.InflictedCondition, true);
                _playerSurvival.BroadcastSnapshot();
            }
        }

        private void Die()
        {
            CurrentState = CreatureState.Dead;
            _respawnTimer = respawnDelaySeconds;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
            }

            SpawnLootDrop();
            SetAliveVisuals(false);
            EventBus.Publish(new CreatureKilledEvent(_stats.CreatureId, _stats.DisplayName));
        }

        private void Respawn()
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh) _agent.Warp(_homePosition);
            else transform.position = _homePosition;
            _currentHealth = _stats.MaxHealth;
            CurrentState = CreatureState.Idle;
            _stateTimer = idleDuration;
            SetAliveVisuals(true);
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
            }
        }

        private void SpawnLootDrop()
        {
            if (definition == null || definition.lootTable == null || definition.lootTable.Count == 0) return;

            var rolled = new List<(ItemDefinitionSO item, int qty)>();
            for (int i = 0; i < definition.lootTable.Count; i++)
            {
                var entry = definition.lootTable[i];
                if (entry.item == null) continue;
                if (Random.value <= entry.dropChance)
                {
                    int qty = Random.Range(Mathf.Max(1, entry.minQuantity), Mathf.Max(entry.minQuantity, entry.maxQuantity) + 1);
                    rolled.Add((entry.item, qty));
                }
            }

            if (rolled.Count == 0) return;

            var bag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bag.name = $"Loot_{_stats.CreatureId}";
            bag.transform.position = transform.position + new Vector3(0f, 0.3f, 0f);
            bag.transform.localScale = new Vector3(0.55f, 0.4f, 0.55f);
            bag.GetComponent<Collider>().isTrigger = true;
            var drop = bag.AddComponent<LootDropInteractable>();
            drop.Initialize($"Espólio ({_stats.DisplayName})", rolled);
        }

        private void BeginFleeFrom(Vector3 threatPosition)
        {
            Vector3 away = (transform.position - threatPosition);
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            away.y = 0f;
            away.Normalize();

            _waypoint = transform.position + away * 14f;
            _waypoint.y = _homePosition.y;
            _stateTimer = 5f;
            CurrentState = CreatureState.Flee;
        }

        private void PickPatrolWaypoint()
        {
            Vector2 rnd = Random.insideUnitCircle * patrolRadius;
            _waypoint = new Vector3(_homePosition.x + rnd.x, _homePosition.y, _homePosition.z + rnd.y);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void MoveToward(Vector3 destination, float speed)
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.speed = speed;
                _agent.isStopped = false;
                _agent.SetDestination(destination);
                return;
            }

            // Safe fallback locomotion when NavMesh is not baked yet.
            Vector3 flatTarget = new Vector3(destination.x, transform.position.y, destination.z);
            Vector3 dir = flatTarget - transform.position;
            if (dir.sqrMagnitude > 0.02f)
            {
                dir.Normalize();
                transform.position += dir * (speed * Time.deltaTime);
                FaceTarget(flatTarget);
            }
        }

        private void FaceTarget(Vector3 targetPos)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
            }
        }

        private void EnsurePlayerReference()
        {
            if (_playerSurvival == null && ServiceLocator.TryGet<SurvivalController>(out var survival))
            {
                _playerSurvival = survival;
                _playerTarget = survival.transform;
            }
        }

        private void OnNoiseEmitted(NoiseEmittedEvent evt)
        {
            AlertToNoise(new Vector3(evt.Position.X, evt.Position.Y, evt.Position.Z), evt.Radius);
        }

        private void SetAliveVisuals(bool alive)
        {
            if (_collider != null) _collider.enabled = alive;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null) _renderers[i].enabled = alive;
                }
            }
        }
    }
}
