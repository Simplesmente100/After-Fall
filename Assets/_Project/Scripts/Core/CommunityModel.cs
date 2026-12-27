using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum FactionStance
    {
        Hostile = 0,
        Suspicious = 1,
        Neutral = 2,
        Friendly = 3,
        Allied = 4
    }

    [Serializable]
    public sealed class FactionRecord
    {
        public string FactionId;
        public string DisplayName;
        public int Reputation; // -100..+100
    }

    [Serializable]
    public sealed class TradeOfferData
    {
        public string OfferId;
        public string GiveItemId;
        public int GiveQuantity = 1;
        public string ReceiveItemId;
        public int ReceiveQuantity = 1;
    }

    /// <summary>
    /// Pure C# NPC community & faction reputation model with stance-adjusted barter pricing.
    /// </summary>
    public sealed class CommunityModel
    {
        private readonly Dictionary<string, FactionRecord> _factions = new Dictionary<string, FactionRecord>();

        public IEnumerable<FactionRecord> AllFactions => _factions.Values;

        public void RegisterFaction(string factionId, string displayName, int initialReputation = 0)
        {
            if (string.IsNullOrWhiteSpace(factionId)) return;
            _factions[factionId] = new FactionRecord
            {
                FactionId = factionId,
                DisplayName = displayName ?? factionId,
                Reputation = ClampRep(initialReputation)
            };
        }

        public int GetReputation(string factionId)
        {
            return _factions.TryGetValue(factionId, out var rec) ? rec.Reputation : 0;
        }

        public FactionStance GetStance(string factionId)
        {
            int rep = GetReputation(factionId);
            if (rep <= -40) return FactionStance.Hostile;
            if (rep < -10) return FactionStance.Suspicious;
            if (rep < 25) return FactionStance.Neutral;
            if (rep < 65) return FactionStance.Friendly;
            return FactionStance.Allied;
        }

        public int ModifyReputation(string factionId, int delta)
        {
            if (!_factions.TryGetValue(factionId, out var rec))
            {
                rec = new FactionRecord { FactionId = factionId, DisplayName = factionId, Reputation = 0 };
                _factions[factionId] = rec;
            }
            rec.Reputation = ClampRep(rec.Reputation + delta);
            return rec.Reputation;
        }

        public int GetAdjustedGiveQuantity(int baseQty, FactionStance stance)
        {
            int qty = Math.Max(1, baseQty);
            return stance switch
            {
                FactionStance.Suspicious => qty + 1,
                FactionStance.Allied => Math.Max(1, qty - 1),
                _ => qty
            };
        }

        public bool TryExecuteTrade(string factionId, TradeOfferData offer, InventoryModel playerInventory, ItemData receiveItemData)
        {
            if (offer == null || playerInventory == null || receiveItemData == null) return false;
            var stance = GetStance(factionId);
            if (stance == FactionStance.Hostile) return false;

            int requiredGive = GetAdjustedGiveQuantity(offer.GiveQuantity, stance);
            if (!playerInventory.TryRemoveItem(offer.GiveItemId, requiredGive)) return false;

            playerInventory.TryAddItem(receiveItemData, Math.Max(1, offer.ReceiveQuantity), out _);
            ModifyReputation(factionId, 5);
            return true;
        }

        public List<FactionRecord> CaptureSnapshot()
        {
            var list = new List<FactionRecord>(_factions.Count);
            foreach (var kv in _factions)
            {
                list.Add(new FactionRecord
                {
                    FactionId = kv.Value.FactionId,
                    DisplayName = kv.Value.DisplayName,
                    Reputation = kv.Value.Reputation
                });
            }
            return list;
        }

        public void RestoreSnapshot(IEnumerable<FactionRecord> saved)
        {
            if (saved == null) return;
            foreach (var rec in saved)
            {
                if (rec != null && !string.IsNullOrWhiteSpace(rec.FactionId))
                {
                    _factions[rec.FactionId] = new FactionRecord
                    {
                        FactionId = rec.FactionId,
                        DisplayName = rec.DisplayName,
                        Reputation = ClampRep(rec.Reputation)
                    };
                }
            }
        }

        private static int ClampRep(int v) => v < -100 ? -100 : (v > 100 ? 100 : v);
    }
}
