using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum BuildingPieceType
    {
        Tent = 0,
        WoodFoundation = 1,
        WoodWall = 2,
        WoodDoorway = 3,
        WoodRoof = 4,
        Campfire = 5,
        StorageCrate = 6,
        DefensiveWall = 7
    }

    [Serializable]
    public sealed class BuildingPieceData
    {
        public string PieceId;
        public string DisplayName;
        public BuildingPieceType PieceType;
        public float MaxDurability = 100f;
        public float DecayPerHour = 0.5f;
        public float SnapGridSize = 2.0f;
        public bool AllowsFreePlacement = true;
        public List<RecipeIngredient> Costs = new List<RecipeIngredient>();
    }

    [Serializable]
    public sealed class PlacedBuildingRecord
    {
        public string InstanceId;
        public string PieceId;
        public Vector3Dto Position;
        public float Yaw;
        public float Durability;
        public float MaxDurability;
        public int OwnerLifeNumber;
        public bool IsLegacyRemnant;
        public bool IsLit;
        public List<InventorySlot> StoredItems = new List<InventorySlot>();
    }

    /// <summary>
    /// Pure C# modular building registry handling material consumption, durability, decay, repair, and permadeath legacy preservation.
    /// </summary>
    public sealed class BuildingModel
    {
        private readonly Dictionary<string, BuildingPieceData> _catalog = new Dictionary<string, BuildingPieceData>();
        private readonly List<PlacedBuildingRecord> _placed = new List<PlacedBuildingRecord>();

        public IReadOnlyList<PlacedBuildingRecord> PlacedBuildings => _placed;

        public void RegisterPiece(BuildingPieceData piece)
        {
            if (piece == null || string.IsNullOrWhiteSpace(piece.PieceId)) return;
            _catalog[piece.PieceId] = piece;
        }

        public bool TryGetPieceData(string pieceId, out BuildingPieceData data)
        {
            return _catalog.TryGetValue(pieceId, out data);
        }

        public bool CanBuild(string pieceId, InventoryModel inventory)
        {
            if (inventory == null || !_catalog.TryGetValue(pieceId, out var piece)) return false;
            if (piece.Costs == null) return true;

            for (int i = 0; i < piece.Costs.Count; i++)
            {
                var cost = piece.Costs[i];
                if (cost.Quantity > 0 && inventory.GetItemCount(cost.ItemId) < cost.Quantity)
                {
                    return false;
                }
            }
            return true;
        }

        public bool TryPlaceBuilding(
            string pieceId,
            Vector3Dto position,
            float yaw,
            int lifeNumber,
            InventoryModel inventory,
            out PlacedBuildingRecord record)
        {
            record = null;
            if (!CanBuild(pieceId, inventory)) return false;

            var piece = _catalog[pieceId];
            if (piece.Costs != null)
            {
                for (int i = 0; i < piece.Costs.Count; i++)
                {
                    var cost = piece.Costs[i];
                    if (cost.Quantity > 0)
                    {
                        inventory.TryRemoveItem(cost.ItemId, cost.Quantity);
                    }
                }
            }

            record = new PlacedBuildingRecord
            {
                InstanceId = Guid.NewGuid().ToString("N"),
                PieceId = piece.PieceId,
                Position = position,
                Yaw = yaw,
                Durability = piece.MaxDurability,
                MaxDurability = piece.MaxDurability,
                OwnerLifeNumber = Math.Max(1, lifeNumber),
                IsLegacyRemnant = false,
                IsLit = piece.PieceType == BuildingPieceType.Campfire,
                StoredItems = new List<InventorySlot>()
            };

            _placed.Add(record);
            return true;
        }

        public bool ApplyDamage(string instanceId, float amount, out bool destroyed)
        {
            destroyed = false;
            if (amount <= 0f) return false;
            var rec = FindRecord(instanceId);
            if (rec == null) return false;

            rec.Durability = Math.Max(0f, rec.Durability - amount);
            if (rec.Durability <= 0f)
            {
                _placed.Remove(rec);
                destroyed = true;
            }
            return true;
        }

        public bool Repair(string instanceId, float amount)
        {
            if (amount <= 0f) return false;
            var rec = FindRecord(instanceId);
            if (rec == null) return false;

            rec.Durability = Math.Min(rec.MaxDurability, rec.Durability + amount);
            return true;
        }

        public List<string> TickDecay(float elapsedGameHours)
        {
            var destroyedIds = new List<string>();
            if (elapsedGameHours <= 0f) return destroyedIds;

            for (int i = _placed.Count - 1; i >= 0; i--)
            {
                var rec = _placed[i];
                float decayRate = _catalog.TryGetValue(rec.PieceId, out var data) ? data.DecayPerHour : 0.25f;
                rec.Durability -= decayRate * elapsedGameHours;
                if (rec.Durability <= 0f)
                {
                    destroyedIds.Add(rec.InstanceId);
                    _placed.RemoveAt(i);
                }
            }
            return destroyedIds;
        }

        public void MarkAllAsLegacyOnPermadeath()
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                _placed[i].IsLegacyRemnant = true;
            }
        }

        public PlacedBuildingRecord FindRecord(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return null;
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].InstanceId == instanceId) return _placed[i];
            }
            return null;
        }

        public List<PlacedBuildingRecord> CaptureSnapshot()
        {
            var copy = new List<PlacedBuildingRecord>(_placed.Count);
            for (int i = 0; i < _placed.Count; i++)
            {
                var r = _placed[i];
                var itemsCopy = new List<InventorySlot>();
                if (r.StoredItems != null)
                {
                    for (int j = 0; j < r.StoredItems.Count; j++)
                    {
                        var s = r.StoredItems[j];
                        if (s != null && !s.IsEmpty)
                        {
                            itemsCopy.Add(new InventorySlot
                            {
                                ItemId = s.ItemId,
                                Quantity = s.Quantity,
                                Durability = s.Durability
                            });
                        }
                    }
                }

                copy.Add(new PlacedBuildingRecord
                {
                    InstanceId = r.InstanceId,
                    PieceId = r.PieceId,
                    Position = r.Position,
                    Yaw = r.Yaw,
                    Durability = r.Durability,
                    MaxDurability = r.MaxDurability,
                    OwnerLifeNumber = r.OwnerLifeNumber,
                    IsLegacyRemnant = r.IsLegacyRemnant,
                    IsLit = r.IsLit,
                    StoredItems = itemsCopy
                });
            }
            return copy;
        }

        public void RestoreSnapshot(IEnumerable<PlacedBuildingRecord> snapshot)
        {
            _placed.Clear();
            if (snapshot == null) return;
            foreach (var r in snapshot)
            {
                if (r != null && !string.IsNullOrEmpty(r.PieceId) && r.Durability > 0f)
                {
                    if (string.IsNullOrEmpty(r.InstanceId)) r.InstanceId = Guid.NewGuid().ToString("N");
                    if (r.StoredItems == null) r.StoredItems = new List<InventorySlot>();
                    _placed.Add(r);
                }
            }
        }
    }
}
