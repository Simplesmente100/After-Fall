using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum PowerNodeType
    {
        FuelGenerator = 0,
        SolarPanel = 1,
        BatteryBank = 2,
        Worklight = 3,
        WaterPurifier = 4,
        AutoTurret = 5
    }

    [Serializable]
    public sealed class PowerNodeRecord
    {
        public string NodeId;
        public PowerNodeType NodeType;
        public string DisplayName;
        public float BaseGenerationWatts;
        public float BaseConsumptionWatts;
        public float MaxStorageWh;
        public float StoredWh;
        public float FuelLevel;
        public float MaxFuel = 100f;
        public float FuelBurnPerHour = 10f;
        public int Priority = 1; // Higher priority stays powered first during load shedding
        public bool IsEnabled = true;
        public bool IsPowered;
        public Vector3Dto Position;
    }

    /// <summary>
    /// Pure C# electrical grid simulation: solar scaling, fuel generators, battery charge/discharge, and priority load shedding.
    /// </summary>
    public sealed class PowerGridModel
    {
        private readonly List<PowerNodeRecord> _nodes = new List<PowerNodeRecord>();

        public IReadOnlyList<PowerNodeRecord> Nodes => _nodes;
        public float TotalGenerationWatts { get; private set; }
        public float TotalConsumptionWatts { get; private set; }
        public float TotalStoredWh { get; private set; }
        public float TotalMaxStorageWh { get; private set; }

        public void RegisterNode(PowerNodeRecord node)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.NodeId)) return;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].NodeId == node.NodeId)
                {
                    _nodes[i] = node;
                    return;
                }
            }
            _nodes.Add(node);
        }

        public PowerNodeRecord FindNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return null;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].NodeId == nodeId) return _nodes[i];
            }
            return null;
        }

        public bool RefuelNode(string nodeId, float amount)
        {
            if (amount <= 0f) return false;
            var node = FindNode(nodeId);
            if (node == null || node.NodeType != PowerNodeType.FuelGenerator) return false;
            node.FuelLevel = Math.Min(node.MaxFuel, node.FuelLevel + amount);
            return true;
        }

        public void SetNodeEnabled(string nodeId, bool enabled)
        {
            var node = FindNode(nodeId);
            if (node != null) node.IsEnabled = enabled;
        }

        public void Tick(float deltaSeconds, float sunlightFactor01, float weatherSolarMultiplier = 1f)
        {
            if (deltaSeconds <= 0f) return;

            float deltaHours = deltaSeconds / 3600f;
            float clampedSun = Clamp01(sunlightFactor01) * Clamp01(weatherSolarMultiplier);

            float totalGen = 0f;
            var batteries = new List<PowerNodeRecord>();
            var consumers = new List<PowerNodeRecord>();

            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (!n.IsEnabled)
                {
                    n.IsPowered = false;
                    continue;
                }

                switch (n.NodeType)
                {
                    case PowerNodeType.SolarPanel:
                        float solarW = n.BaseGenerationWatts * clampedSun;
                        totalGen += solarW;
                        n.IsPowered = solarW > 0.1f;
                        break;

                    case PowerNodeType.FuelGenerator:
                        if (n.FuelLevel > 0f)
                        {
                            float burn = n.FuelBurnPerHour * deltaHours;
                            n.FuelLevel = Math.Max(0f, n.FuelLevel - burn);
                            totalGen += n.BaseGenerationWatts;
                            n.IsPowered = true;
                        }
                        else
                        {
                            n.IsPowered = false;
                        }
                        break;

                    case PowerNodeType.BatteryBank:
                        batteries.Add(n);
                        n.IsPowered = n.StoredWh > 0.01f;
                        break;

                    default:
                        consumers.Add(n);
                        break;
                }
            }

            // Sort consumers by descending priority for load shedding.
            consumers.Sort((a, b) => b.Priority.CompareTo(a.Priority));

            float availableWatts = totalGen;
            float totalStored = 0f;
            float totalMaxStorage = 0f;
            for (int i = 0; i < batteries.Count; i++)
            {
                totalStored += batteries[i].StoredWh;
                totalMaxStorage += batteries[i].MaxStorageWh;
            }

            float activeConsumption = 0f;
            float batteryDischargeNeededWh = 0f;

            for (int i = 0; i < consumers.Count; i++)
            {
                var c = consumers[i];
                float reqW = Math.Max(0f, c.BaseConsumptionWatts);
                if (availableWatts >= reqW)
                {
                    availableWatts -= reqW;
                    activeConsumption += reqW;
                    c.IsPowered = true;
                }
                else
                {
                    float deficitW = reqW - availableWatts;
                    float neededWh = deficitW * deltaHours;
                    if (totalStored - batteryDischargeNeededWh >= neededWh)
                    {
                        availableWatts = 0f;
                        batteryDischargeNeededWh += neededWh;
                        activeConsumption += reqW;
                        c.IsPowered = true;
                    }
                    else
                    {
                        c.IsPowered = false;
                    }
                }
            }

            // Charge or discharge batteries
            if (availableWatts > 0f && batteries.Count > 0)
            {
                float surplusWh = availableWatts * deltaHours;
                float perBat = surplusWh / batteries.Count;
                for (int i = 0; i < batteries.Count; i++)
                {
                    batteries[i].StoredWh = Math.Min(batteries[i].MaxStorageWh, batteries[i].StoredWh + perBat);
                }
            }
            else if (batteryDischargeNeededWh > 0f && batteries.Count > 0)
            {
                float remaining = batteryDischargeNeededWh;
                for (int i = 0; i < batteries.Count && remaining > 0f; i++)
                {
                    float take = Math.Min(batteries[i].StoredWh, remaining);
                    batteries[i].StoredWh -= take;
                    remaining -= take;
                }
            }

            TotalGenerationWatts = totalGen;
            TotalConsumptionWatts = activeConsumption;
            TotalStoredWh = 0f;
            TotalMaxStorageWh = totalMaxStorage;
            for (int i = 0; i < batteries.Count; i++) TotalStoredWh += batteries[i].StoredWh;
        }

        public List<PowerNodeRecord> CaptureSnapshot()
        {
            var copy = new List<PowerNodeRecord>(_nodes.Count);
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                copy.Add(new PowerNodeRecord
                {
                    NodeId = n.NodeId,
                    NodeType = n.NodeType,
                    DisplayName = n.DisplayName,
                    BaseGenerationWatts = n.BaseGenerationWatts,
                    BaseConsumptionWatts = n.BaseConsumptionWatts,
                    MaxStorageWh = n.MaxStorageWh,
                    StoredWh = n.StoredWh,
                    FuelLevel = n.FuelLevel,
                    MaxFuel = n.MaxFuel,
                    FuelBurnPerHour = n.FuelBurnPerHour,
                    Priority = n.Priority,
                    IsEnabled = n.IsEnabled,
                    IsPowered = n.IsPowered,
                    Position = n.Position
                });
            }
            return copy;
        }

        public void RestoreSnapshot(IEnumerable<PowerNodeRecord> records)
        {
            if (records == null) return;
            foreach (var r in records)
            {
                if (r == null || string.IsNullOrEmpty(r.NodeId)) continue;
                var existing = FindNode(r.NodeId);
                if (existing != null)
                {
                    existing.StoredWh = Math.Min(existing.MaxStorageWh, Math.Max(0f, r.StoredWh));
                    existing.FuelLevel = Math.Min(existing.MaxFuel, Math.Max(0f, r.FuelLevel));
                    existing.IsEnabled = r.IsEnabled;
                    existing.IsPowered = r.IsPowered;
                }
                else
                {
                    _nodes.Add(r);
                }
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
