using UnityEngine;
using Afterfall.Combat;
using Afterfall.Core;
using Afterfall.Resources;
using Afterfall.Survival;

namespace Afterfall.AI
{
    /// <summary>
    /// AI Survivor NPC who trades/cooperates when neutral or friendly, and retaliates + reduces reputation if attacked.
    /// </summary>
    public sealed class SurvivorNpcAI : MonoBehaviour, IInteractable, IDamageable
    {
        [SerializeField] private string npcName = "Mercador Elias";
        [SerializeField] private string factionId = "traders_guild";
        [SerializeField] private float maxHealth = 90f;
        [SerializeField] private float retaliationDamage = 15f;
        [SerializeField] private float attackRange = 2.6f;
        [SerializeField] private float moveSpeed = 3.8f;

        private float _currentHealth;
        private float _attackCooldown;
        private CommunityManager _communityManager;
        private SurvivalController _playerSurvival;

        public float CurrentHealth => _currentHealth;
        public bool IsAlive => _currentHealth > 0f;

        public string InteractionPrompt
        {
            get
            {
                var stance = GetStance();
                return stance == FactionStance.Hostile
                    ? $"{npcName} (Hostil!)"
                    : $"Negociar com {npcName} ({FormatStancePtBr(stance)})";
            }
        }

        public void Configure(string displayName, string faction, CommunityManager manager)
        {
            npcName = displayName;
            factionId = faction;
            _communityManager = manager;
        }

        private void Awake()
        {
            _currentHealth = maxHealth;
        }

        private void Update()
        {
            if (!IsAlive || Time.deltaTime <= 0f) return;
            if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;

            if (GetStance() != FactionStance.Hostile) return;

            if (_playerSurvival == null && ServiceLocator.TryGet<SurvivalController>(out var s))
            {
                _playerSurvival = s;
            }

            if (_playerSurvival == null || _playerSurvival.Model.IsDead) return;

            float dist = Vector3.Distance(transform.position, _playerSurvival.transform.position);
            if (dist <= 16f && dist > attackRange)
            {
                Vector3 dir = _playerSurvival.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    dir.Normalize();
                    transform.position += dir * (moveSpeed * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
                }
            }
            else if (dist <= attackRange && _attackCooldown <= 0f)
            {
                _playerSurvival.ApplyDamage(retaliationDamage, $"Combate com {npcName}");
                _attackCooldown = 1.3f;
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return IsAlive && interactor != null &&
                   GetStance() != FactionStance.Hostile &&
                   Vector3.Distance(transform.position, interactor.transform.position) <= 3.5f;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            EventBus.Publish(new TradeRequestedEvent(factionId, npcName));
        }

        public void TakeDamage(float amount, string source)
        {
            if (!IsAlive || amount <= 0f) return;
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            EventBus.Publish(new CombatHitEvent(npcName, amount));

            EnsureCommunityManager();
            if (_communityManager != null)
            {
                _communityManager.ModifyReputation(factionId, -35);
            }

            if (_currentHealth <= 0f)
            {
                EventBus.Publish(new CreatureKilledEvent(factionId, npcName));
                gameObject.SetActive(false);
            }
        }

        private FactionStance GetStance()
        {
            EnsureCommunityManager();
            return _communityManager != null ? _communityManager.Model.GetStance(factionId) : FactionStance.Neutral;
        }

        private void EnsureCommunityManager()
        {
            if (_communityManager == null && ServiceLocator.TryGet<CommunityManager>(out var cm))
            {
                _communityManager = cm;
            }
        }

        public static string FormatStancePtBr(FactionStance stance)
        {
            return stance switch
            {
                FactionStance.Hostile => "Hostil",
                FactionStance.Suspicious => "Desconfiado",
                FactionStance.Neutral => "Neutro",
                FactionStance.Friendly => "Amigável",
                FactionStance.Allied => "Aliado",
                _ => "Neutro"
            };
        }
    }
}
