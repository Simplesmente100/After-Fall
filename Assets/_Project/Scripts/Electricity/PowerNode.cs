using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Resources;

namespace Afterfall.Electricity
{
    /// <summary>
    /// World electrical node (Solar Panel, Fuel Generator, Battery Bank, Worklight, Water Purifier, Auto-Turret).
    /// Implements IPowerNode and IInteractable.
    /// </summary>
    public sealed class PowerNode : MonoBehaviour, IPowerNode, IInteractable
    {
        [SerializeField] private string nodeId = "power_node_1";
        [SerializeField] private string displayName = "Gerador";
        [SerializeField] private PowerNodeType nodeType = PowerNodeType.FuelGenerator;
        [SerializeField] private float baseGenerationWatts = 120f;
        [SerializeField] private float baseConsumptionWatts;
        [SerializeField] private float maxStorageWh;
        [SerializeField] private float initialFuel = 30f;
        [SerializeField] private int priority = 1;
        [SerializeField] private Light poweredLight;

        private PowerNodeRecord _record;
        private PowerGridManager _gridManager;

        public string NodeId => nodeId;
        public float GenerationWatts => _record != null && _record.IsPowered ? _record.BaseGenerationWatts : 0f;
        public float ConsumptionWatts => _record != null && _record.IsPowered ? _record.BaseConsumptionWatts : 0f;
        public float StoredWattHours => _record != null ? _record.StoredWh : 0f;
        public bool IsPowered => _record != null && _record.IsPowered;

        public string InteractionPrompt
        {
            get
            {
                EnsureRecord();
                if (_record.NodeType == PowerNodeType.FuelGenerator)
                {
                    return $"{displayName} (Combustível {_record.FuelLevel:0}% | {(_record.IsEnabled ? "Ligado" : "Desligado")}) — Abastecer / Alternar";
                }
                if (_record.NodeType == PowerNodeType.BatteryBank)
                {
                    return $"{displayName} ({_record.StoredWh:0}/{_record.MaxStorageWh:0} Wh)";
                }
                return $"{displayName} ({(_record.IsPowered ? "Energizado" : "Sem Energia")}) — {(_record.IsEnabled ? "Desligar" : "Ligar")}";
            }
        }

        public void Configure(
            string id, string label, PowerNodeType type,
            float genW, float consW, float maxWh, float startFuel, int prio,
            Light controlledLight, PowerGridManager manager)
        {
            nodeId = id;
            displayName = label;
            nodeType = type;
            baseGenerationWatts = genW;
            baseConsumptionWatts = consW;
            maxStorageWh = maxWh;
            initialFuel = startFuel;
            priority = prio;
            poweredLight = controlledLight;
            _gridManager = manager;
            _record = null;
            EnsureRecord();
        }

        private void Awake()
        {
            EnsureRecord();
            if (_gridManager == null) _gridManager = FindFirstObjectByType<PowerGridManager>();
            if (_gridManager != null) _gridManager.RegisterNode(_record);
        }

        private void Update()
        {
            if (poweredLight != null && _record != null)
            {
                bool shouldLit = _record.IsEnabled && _record.IsPowered;
                if (poweredLight.enabled != shouldLit)
                {
                    poweredLight.enabled = shouldLit;
                }
            }
        }

        public PowerNodeRecord EnsureRecord()
        {
            if (_record == null)
            {
                Vector3 p = transform.position;
                _record = new PowerNodeRecord
                {
                    NodeId = nodeId,
                    NodeType = nodeType,
                    DisplayName = displayName,
                    BaseGenerationWatts = baseGenerationWatts,
                    BaseConsumptionWatts = baseConsumptionWatts,
                    MaxStorageWh = maxStorageWh,
                    StoredWh = nodeType == PowerNodeType.BatteryBank ? maxStorageWh * 0.25f : 0f,
                    FuelLevel = nodeType == PowerNodeType.FuelGenerator ? initialFuel : 0f,
                    MaxFuel = 100f,
                    FuelBurnPerHour = 12f,
                    Priority = priority,
                    IsEnabled = true,
                    IsPowered = false,
                    Position = new Vector3Dto(p.x, p.y, p.z)
                };
            }
            return _record;
        }

        public bool CanInteract(GameObject interactor)
        {
            return interactor != null && Vector3.Distance(transform.position, interactor.transform.position) <= 3.5f;
        }

        public void Interact(GameObject interactor)
        {
            EnsureRecord();
            var inv = interactor.GetComponent<InventoryController>();

            if (_record.NodeType == PowerNodeType.FuelGenerator && inv != null &&
                _record.FuelLevel < _record.MaxFuel - 1f && inv.Model.TryRemoveItem("fuel_can", 1))
            {
                _record.FuelLevel = Mathf.Min(_record.MaxFuel, _record.FuelLevel + 45f);
                EventBus.Publish(new ItemCollectedEvent("fuel_refill", $"{displayName} abastecido ({_record.FuelLevel:0}%)", 1));
                return;
            }

            if (_record.NodeType == PowerNodeType.WaterPurifier && _record.IsPowered && inv != null &&
                inv.Model.TryRemoveItem("dirty_water", 1))
            {
                inv.TryAddItemById("clean_water", 1, out _);
                EventBus.Publish(new ItemCraftedEvent("electric_purify", "Água Purificada (Elétrico)", 1));
                return;
            }

            _record.IsEnabled = !_record.IsEnabled;
        }
    }
}
