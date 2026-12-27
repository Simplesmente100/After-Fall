using UnityEngine;
using Afterfall.Building;
using Afterfall.Combat;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Player;
using Afterfall.Resources;

namespace Afterfall.Vehicles
{
    /// <summary>
    /// Findable, repairable, refuelable, and drivable post-apocalyptic vehicle.
    /// Performs a clean handoff of player controller, CharacterController, and ThirdPersonCamera on enter/exit/permadeath.
    /// </summary>
    public sealed class DrivableVehicle : MonoBehaviour, IVehicle, IDamageable, IInteractable
    {
        public static DrivableVehicle ActiveDrivenVehicle { get; private set; }

        [SerializeField] private VehicleDefinitionSO definition;
        [SerializeField] private string instanceVehicleId = "pickup_1";
        [SerializeField] private Vector3 driverExitOffset = new Vector3(-2.2f, 0.8f, 0f);
        [SerializeField] private LayerMask groundLayerMask = ~0;

        private VehicleModel _model;
        private GameObject _driverObject;
        private MobileInputState _driverInput;
        private ThirdPersonController _driverLocomotion;
        private CharacterController _driverCharController;
        private ThirdPersonCamera _mainCamera;
        private Renderer[] _driverRenderers;
        private float _broadcastTimer;

        public string VehicleId => _model != null ? _model.Record.VehicleId : instanceVehicleId;
        public float FuelLevel => _model != null ? _model.Record.FuelLevel : 0f;
        public float Durability => _model != null ? _model.Record.Durability : 0f;
        public bool CanOperate => _model != null && _model.CanOperate;
        public bool IsBeingDriven => _driverObject != null;

        public float CurrentHealth => Durability;
        public bool IsAlive => Durability > 0f;

        public string InteractionPrompt
        {
            get
            {
                EnsureInitialized();
                if (IsBeingDriven) return "Sair do Veículo";
                var r = _model.Record;
                if (r.Durability < 20f)
                    return $"{r.DisplayName} (Quebrado {r.Durability:0}%) — Reparar (2 Sucatas)";
                if (r.FuelLevel <= 0.1f)
                    return $"{r.DisplayName} (Sem Combustível) — Abastecer (1 Galão)";
                return $"Dirigir {r.DisplayName} (Combustível {r.FuelLevel:0}% | Int. {r.Durability:0}%)";
            }
        }

        public void Configure(VehicleDefinitionSO def, string id)
        {
            definition = def;
            instanceVehicleId = id;
            _model = null;
            EnsureInitialized();
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDestroy()
        {
            if (IsBeingDriven) ExitVehicle();
            if (ActiveDrivenVehicle == this) ActiveDrivenVehicle = null;
        }

        public void EnsureInitialized()
        {
            if (_model != null) return;
            Vector3 p = transform.position;
            var rec = new VehicleRecord
            {
                VehicleId = string.IsNullOrWhiteSpace(instanceVehicleId) ? "pickup_1" : instanceVehicleId,
                DisplayName = definition != null ? definition.displayName : "Caminhonete Abandonada",
                Position = new Vector3Dto(p.x, p.y, p.z),
                Yaw = transform.eulerAngles.y,
                FuelLevel = definition != null ? definition.initialFuel : 15f,
                MaxFuel = definition != null ? definition.maxFuel : 100f,
                Durability = definition != null ? definition.initialDurability : 25f,
                MaxDurability = definition != null ? definition.maxDurability : 100f,
                FuelBurnPerSecondMoving = definition != null ? definition.fuelBurnPerSecondMoving : 1.2f,
                MaxSpeed = definition != null ? definition.maxSpeed : 13.5f
            };
            _model = new VehicleModel(rec);
        }

        public bool CanInteract(GameObject interactor)
        {
            if (interactor == null) return false;
            return IsBeingDriven || Vector3.Distance(transform.position, interactor.transform.position) <= 4.2f;
        }

        public void Interact(GameObject interactor)
        {
            EnsureInitialized();
            if (IsBeingDriven)
            {
                ExitVehicle();
                return;
            }

            var inv = interactor.GetComponent<InventoryController>();
            int scrapCost = definition != null ? definition.repairScrapCost : 2;

            if (_model.Record.Durability < 20f)
            {
                if (inv != null && _model.TryRepair(inv.Model, "scrap", scrapCost, 40f))
                {
                    EventBus.Publish(new ItemCollectedEvent("vehicle_repair", $"{_model.Record.DisplayName} reparado ({_model.Record.Durability:0}%)", 1));
                }
                else
                {
                    EventBus.Publish(new ItemCollectedEvent("vehicle_need_scrap", $"Precisa de {scrapCost} Sucatas para reparar", 1));
                }
                return;
            }

            if (_model.Record.FuelLevel <= 0.1f)
            {
                if (inv != null && _model.TryRefuel(inv.Model, "fuel_can", 45f))
                {
                    EventBus.Publish(new ItemCollectedEvent("vehicle_fuel", $"{_model.Record.DisplayName} abastecido ({_model.Record.FuelLevel:0}%)", 1));
                }
                else
                {
                    EventBus.Publish(new ItemCollectedEvent("vehicle_need_fuel", "Precisa de 1 Galão de Combustível", 1));
                }
                return;
            }

            EnterVehicle(interactor);
        }

        public void EnterVehicle(GameObject driver)
        {
            if (driver == null || IsBeingDriven || !CanOperate) return;

            if (driver.TryGetComponent<BuildingPlacementController>(out var buildCtrl) && buildCtrl.IsBuildMode)
            {
                buildCtrl.ExitBuildMode();
            }

            _driverObject = driver;
            _driverInput = driver.GetComponent<MobileInputState>();
            _driverLocomotion = driver.GetComponent<ThirdPersonController>();
            _driverCharController = driver.GetComponent<CharacterController>();
            _mainCamera = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : FindFirstObjectByType<ThirdPersonCamera>();

            if (_driverLocomotion != null) _driverLocomotion.enabled = false;
            if (_driverCharController != null) _driverCharController.enabled = false;

            _driverRenderers = driver.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _driverRenderers.Length; i++)
            {
                if (_driverRenderers[i] != null) _driverRenderers[i].enabled = false;
            }

            driver.transform.SetParent(transform, true);
            driver.transform.localPosition = new Vector3(0f, 0.8f, 0f);

            if (_mainCamera != null && _driverInput != null)
            {
                _mainCamera.SetTarget(transform, _driverInput);
            }

            ActiveDrivenVehicle = this;
            PublishVehicleState(true);
        }

        public void ExitVehicle()
        {
            if (!IsBeingDriven) return;

            GameObject driver = _driverObject;
            _driverObject = null;

            driver.transform.SetParent(null, true);
            Vector3 safeExit = transform.TransformPoint(driverExitOffset);
            if (Physics.Raycast(safeExit + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 10f, groundLayerMask, QueryTriggerInteraction.Ignore))
            {
                safeExit.y = hit.point.y + 0.15f;
            }
            else
            {
                safeExit.y = Mathf.Max(0.5f, transform.position.y + 0.2f);
            }

            driver.transform.position = safeExit;

            if (_driverRenderers != null)
            {
                for (int i = 0; i < _driverRenderers.Length; i++)
                {
                    if (_driverRenderers[i] != null) _driverRenderers[i].enabled = true;
                }
            }

            if (_driverCharController != null) _driverCharController.enabled = true;
            if (_driverLocomotion != null) _driverLocomotion.enabled = true;
            if (_mainCamera != null && _driverInput != null)
            {
                _mainCamera.SetTarget(driver.transform, _driverInput);
            }

            if (ActiveDrivenVehicle == this) ActiveDrivenVehicle = null;
            PublishVehicleState(false);

            _driverInput = null;
            _driverLocomotion = null;
            _driverCharController = null;
            _driverRenderers = null;
        }

        private void Update()
        {
            if (!IsBeingDriven || _driverInput == null) return;

            // Allow exiting via Interact button while driving
            if (_driverInput.ConsumeInteract())
            {
                ExitVehicle();
                return;
            }

            if (!CanOperate)
            {
                ExitVehicle();
                return;
            }

            Vector2 move = _driverInput.MoveInput;
            float throttle = move.y;
            float steer = move.x;

            float maxSpeed = _model.Record.MaxSpeed;
            float turnSpeed = definition != null ? definition.turnSpeedDegrees : 85f;

            if (Mathf.Abs(throttle) > 0.05f)
            {
                float speed = throttle * maxSpeed;
                transform.position += transform.forward * (speed * Time.deltaTime);

                // Keep grounded on terrain
                if (Physics.Raycast(transform.position + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, groundLayerMask, QueryTriggerInteraction.Ignore))
                {
                    Vector3 p = transform.position;
                    p.y = hit.point.y + 0.75f;
                    transform.position = p;
                }

                float steerDir = throttle >= 0f ? 1f : -1f;
                transform.Rotate(0f, steer * steerDir * turnSpeed * Time.deltaTime, 0f);
            }

            _model.TickDrive(Time.deltaTime, Mathf.Abs(throttle));

            _broadcastTimer += Time.deltaTime;
            if (_broadcastTimer >= 0.4f)
            {
                _broadcastTimer = 0f;
                PublishVehicleState(true);
            }
        }

        public void TakeDamage(float amount, string source)
        {
            EnsureInitialized();
            _model.ApplyDamage(amount);
            if (!CanOperate && IsBeingDriven) ExitVehicle();
        }

        public VehicleRecord CaptureSnapshot()
        {
            EnsureInitialized();
            Vector3 p = transform.position;
            return _model.CaptureSnapshot(new Vector3Dto(p.x, p.y, p.z), transform.eulerAngles.y);
        }

        public void RestoreSnapshot(VehicleRecord saved)
        {
            EnsureInitialized();
            if (saved == null) return;
            _model.RestoreSnapshot(saved);
            transform.position = new Vector3(saved.Position.X, saved.Position.Y, saved.Position.Z);
            transform.rotation = Quaternion.Euler(0f, saved.Yaw, 0f);
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (IsBeingDriven) ExitVehicle();
        }

        private void PublishVehicleState(bool driving)
        {
            var r = _model.Record;
            float fuelPct = r.MaxFuel > 0f ? (r.FuelLevel / r.MaxFuel) * 100f : 0f;
            float durPct = r.MaxDurability > 0f ? (r.Durability / r.MaxDurability) * 100f : 0f;
            EventBus.Publish(new VehicleStateChangedEvent(driving, r.DisplayName, fuelPct, durPct));
        }
    }
}
